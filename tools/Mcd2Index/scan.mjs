#!/usr/bin/env node
// MCD2 本地离线接口与资产索引扫描器（工单 003）
// 仅依赖 Node.js 18+ 内置模块与同目录下的 .NET 10 ReflectBindings 辅助工具。
// 所有输出均做路径脱敏，不写入本机用户名或绝对路径，不导出原始游戏资产与二进制。

import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, extname, join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { gunzipSync, gzipSync } from 'node:zlib';

const __filename = fileURLToPath(import.meta.url);
const __dirname = dirname(__filename);
const REPO_ROOT = resolve(__dirname, '..', '..');
const REFLECT_CSPROJ = join(__dirname, 'ReflectBindings', 'ReflectBindings.csproj');
const REFLECT_DLL = join(__dirname, 'ReflectBindings', 'bin', 'Release', 'net10.0', 'ReflectBindings.dll');
const DEFAULT_OVERLAY = join(REPO_ROOT, '.scratch', 'endless-rift-roadmap', 'catalog', 'mcd2-evidence-overlay.json');

const KNOWN_PRIMARY_ASSET_EXTS = new Set(['.uasset', '.umap']);
const KNOWN_COMPANION_ASSET_EXTS = new Set(['.ubulk', '.uexp', '.uptnl']);
const KNOWN_REFLECTION_KINDS = new Set(['class', 'struct', 'enum', 'delegate']);

function sha256Text(text) {
  return createHash('sha256').update(text, 'utf8').digest('hex');
}

function stableJson(obj) {
  return JSON.stringify(obj);
}

function prettyJson(obj) {
  return JSON.stringify(obj, null, 2) + '\n';
}

function cmpStr(a, b) {
  return a < b ? -1 : a > b ? 1 : 0;
}

function readJsonAuto(filePath) {
  const buf = readFileSync(filePath);
  const text = filePath.endsWith('.gz') ? gunzipSync(buf).toString('utf8') : buf.toString('utf8');
  return JSON.parse(text);
}

function writeJsonAuto(filePath, obj, pretty = false) {
  mkdirSync(dirname(resolve(filePath)), { recursive: true });
  const text = pretty ? prettyJson(obj) : stableJson(obj);
  if (filePath.endsWith('.gz')) {
    // 固定 mtime=0 确保 gzip 字节流可复现
    const gz = gzipSync(Buffer.from(text, 'utf8'), { level: 9 });
    gz[4] = 0; gz[5] = 0; gz[6] = 0; gz[7] = 0; // 清零 gzip header MTIME
    gz[9] = 3; // 固定 OS 标记为 Unix，避免跨平台差异
    writeFileSync(filePath, gz);
  } else {
    writeFileSync(filePath, text, 'utf8');
  }
}

function parseArgs(argv) {
  const cmd = argv[0];
  const positional = [];
  const opts = {};
  for (let i = 1; i < argv.length; i++) {
    const a = argv[i];
    if (a.startsWith('--')) {
      const k = a.slice(2);
      const next = argv[i + 1];
      if (!next || next.startsWith('--')) {
        opts[k] = true;
      } else {
        opts[k] = next;
        i++;
      }
    } else {
      positional.push(a);
    }
  }
  return { cmd, positional, opts };
}

function findDotnet10(explicitPath) {
  const candidates = [];
  if (explicitPath) candidates.push(explicitPath);
  const userProfile = process.env.USERPROFILE || process.env.HOME || '';
  if (userProfile) {
    candidates.push(join(userProfile, 'Documents', 'Codex', '2026-12-19', 'new-chat-2', 'work', 'dotnet10', 'dotnet.exe'));
  }
  candidates.push('dotnet');
  for (const cand of candidates) {
    try {
      if (cand !== 'dotnet' && !existsSync(cand)) continue;
      const out = execFileSync(cand, ['--list-sdks'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
      if (/^10\./m.test(out)) return cand;
    } catch {
      // 继续尝试下一个候选
    }
  }
  return null;
}

function ensureReflectBindingsBuilt(dotnetExe) {
  if (existsSync(REFLECT_DLL)) return true;
  execFileSync(dotnetExe, ['build', REFLECT_CSPROJ, '-c', 'Release', '--nologo'], {
    stdio: ['ignore', 'pipe', 'pipe']
  });
  return existsSync(REFLECT_DLL);
}

function runReflectBindings(dotnetExe, dllPath, allPublic = false) {
  const tmpFile = join(tmpdir(), `mcd2_reflect_${process.pid}_${Math.random().toString(36).slice(2)}.json`);
  try {
    const args = [REFLECT_DLL, dllPath, '--out', tmpFile];
    if (allPublic) args.push('--all-public');
    execFileSync(dotnetExe, args, { stdio: ['ignore', 'pipe', 'pipe'] });
    return JSON.parse(readFileSync(tmpFile, 'utf8'));
  } finally {
    if (existsSync(tmpFile)) rmSync(tmpFile, { force: true });
  }
}

function detectSdkDefaults(opts) {
  const userProfile = process.env.USERPROFILE || process.env.HOME || '';
  const sdkDir = opts['sdk-dir']
    ? resolve(opts['sdk-dir'])
    : join(userProfile, '.nuget', 'packages', 'neoruneextended.sdk', '1.2.0');

  let gameJson = null;
  const gameJsonPath = join(sdkDir, 'ref', 'NeoRune.Game.json');
  if (existsSync(gameJsonPath)) {
    gameJson = JSON.parse(readFileSync(gameJsonPath, 'utf8'));
  }

  let apiGzPath = opts['api-gz'] ? resolve(opts['api-gz']) : null;
  if (!apiGzPath && existsSync(join(sdkDir, 'tools', 'api'))) {
    const ver = gameJson?.gameVersion;
    const bid = gameJson?.buildId;
    const candidates = [
      ver ? join(sdkDir, 'tools', 'api', `${ver}.json.gz`) : null,
      bid ? join(sdkDir, 'tools', 'api', `${bid}.json.gz`) : null
    ].filter(Boolean);
    for (const c of candidates) {
      if (existsSync(c)) {
        apiGzPath = c;
        break;
      }
    }
    if (!apiGzPath) {
      const files = readdirSync(join(sdkDir, 'tools', 'api')).filter(f => f.endsWith('.json.gz')).sort();
      if (files.length > 0) apiGzPath = join(sdkDir, 'tools', 'api', files[0]);
    }
  }

  let assetsDir = null;
  if (opts['no-assets']) {
    assetsDir = null;
  } else if (opts['assets-dir']) {
    assetsDir = resolve(opts['assets-dir']);
  } else {
    const sibling = resolve(REPO_ROOT, '..', 'ziyuanwenjian');
    if (existsSync(sibling)) assetsDir = sibling;
  }

  return { sdkDir, gameJsonPath, gameJson, apiGzPath, assetsDir };
}

function scanSdkHelperSources(srcDir) {
  const result = {
    sourcePresent: false,
    filesScanned: 0,
    unrecognizedFiles: [],
    types: []
  };
  if (!existsSync(srcDir)) return result;
  result.sourcePresent = true;
  const files = readdirSync(srcDir).sort();
  for (const file of files) {
    const full = join(srcDir, file);
    if (!statSync(full).isFile()) continue;
    if (!file.endsWith('.cs')) {
      result.unrecognizedFiles.push(file);
      continue;
    }
    result.filesScanned++;
    const content = readFileSync(full, 'utf8').replace(/\r\n/g, '\n');
    const nsMatch = content.match(/^\s*namespace\s+([A-Za-z0-9_.]+)/m);
    const ns = nsMatch ? nsMatch[1] : 'NeoRune';

    // 提取顶层 public class / struct / interface / enum 与其 public 方法/属性名
    const typeRegex = /^\s*public\s+(?:static\s+|abstract\s+|sealed\s+|partial\s+|readonly\s+)*(class|struct|interface|enum)\s+([A-Za-z_][A-Za-z0-9_]*)/gm;
    const typeMatches = [...content.matchAll(typeRegex)];
    for (let idx = 0; idx < typeMatches.length; idx++) {
      const m = typeMatches[idx];
      const kind = m[1];
      const name = m[2];
      const start = m.index;
      const end = idx + 1 < typeMatches.length ? typeMatches[idx + 1].index : content.length;
      const block = content.slice(start, end);
      const fullName = `${ns}.${name}`;
      const members = new Set();

      const methodRegex = /^\s*public\s+(?:static\s+|virtual\s+|override\s+|async\s+|extern\s+|new\s+|readonly\s+)*(?:[A-Za-z0-9_<>,.\[\]?]+\s+)+([A-Za-z_][A-Za-z0-9_]*)\s*(?:<[^>]+>)?\s*\(/gm;
      for (const mm of block.matchAll(methodRegex)) {
        const mn = mm[1];
        if (mn !== name && !['if', 'for', 'while', 'switch', 'catch', 'using', 'return'].includes(mn)) {
          members.add(mn);
        }
      }
      const propRegex = /^\s*public\s+(?:static\s+|virtual\s+|override\s+|readonly\s+|const\s+|new\s+)*(?:[A-Za-z0-9_<>,.\[\]?]+\s+)+([A-Za-z_][A-Za-z0-9_]*)\s*(?:\{|=>|=|;)/gm;
      for (const pm of block.matchAll(propRegex)) {
        const pn = pm[1];
        if (pn !== name && !['class', 'struct', 'interface', 'enum'].includes(pn)) {
          members.add(pn);
        }
      }

      result.types.push({
        id: `mcd2:sdk:${fullName}`,
        fullName,
        kind,
        sourceFile: `sdk/src/${file}`,
        members: [...members].sort(cmpStr).map(mn => ({
          id: `mcd2:sdk:${fullName}#${mn}`,
          name: mn
        }))
      });
    }
  }
  result.types.sort((a, b) => cmpStr(a.id, b.id));
  return result;
}

function toCanonicalAssetPath(relPosix) {
  const noExt = relPosix.slice(0, relPosix.length - extname(relPosix).length);
  if (noExt.startsWith('Dungeons/Content/')) {
    return {
      mountPoint: '/Game',
      unrealPath: '/Game/' + noExt.slice('Dungeons/Content/'.length),
      recognizedMount: true
    };
  }
  if (noExt.startsWith('Engine/Content/')) {
    return {
      mountPoint: '/Engine',
      unrealPath: '/Engine/' + noExt.slice('Engine/Content/'.length),
      recognizedMount: true
    };
  }
  // 插件路径：严格按首个 /Content/ 切分挂载点，避免插件内部子目录名为 Content 时错切
  if (noExt.startsWith('Dungeons/Plugins/') || noExt.startsWith('Engine/Plugins/')) {
    const idx = noExt.indexOf('/Content/');
    if (idx > 0) {
      const before = noExt.slice(0, idx);
      const pluginName = before.slice(before.lastIndexOf('/') + 1);
      const rest = noExt.slice(idx + '/Content/'.length);
      if (pluginName && rest) {
        return {
          mountPoint: `/${pluginName}`,
          unrealPath: `/${pluginName}/${rest}`,
          recognizedMount: true
        };
      }
    }
  }
  return {
    mountPoint: '/Unrecognized',
    unrealPath: `/Unrecognized/${noExt}`,
    recognizedMount: false
  };
}

function classifyAssetCategory(unrealPath, ext) {
  if (ext === '.umap') return 'map';
  const base = unrealPath.split('/').pop() || '';
  if (base.startsWith('BP_') || base.startsWith('WBP_') || base.startsWith('ABP_') || base.startsWith('GA_') || base.startsWith('GE_') || base.startsWith('GCN_')) return 'blueprint';
  if (base.startsWith('SM_')) return 'static_mesh';
  if (base.startsWith('SK_') || base.startsWith('SKM_')) return 'skeletal_mesh';
  if (base.startsWith('MI_') || base.startsWith('M_') || base.startsWith('MPC_')) return 'material';
  if (base.startsWith('T_')) return 'texture';
  if (base.startsWith('NS_') || base.startsWith('NE_')) return 'niagara_fx';
  if (base.startsWith('AM_') || base.startsWith('AS_') || base.startsWith('AC_') || base.startsWith('BS_')) return 'animation';
  if (base.startsWith('DA_') || base.startsWith('DT_') || base.startsWith('CT_')) return 'data_table_or_asset';
  if (base.startsWith('sfx_') || base.startsWith('mus_') || base.startsWith('vo_') || unrealPath.includes('/Audio/')) return 'audio';
  return 'other_uasset';
}

function scanAssetsDirectory(assetsDir, overlayEntries) {
  const summary = {
    sourcePresent: false,
    totalFiles: 0,
    okAssets: 0,
    companionFiles: 0,
    missingPrimaryForCompanion: 0,
    unrecognizedFiles: 0,
    unrecognizedMounts: 0,
    duplicateAssetIds: 0,
    byExtension: {},
    byMountPoint: {},
    byCategory: {},
    byTopDomain: {},
    orphanCompanions: [],
    unrecognizedSamples: [],
    duplicateSamples: [],
    assets: []
  };

  if (!assetsDir || !existsSync(assetsDir)) return summary;
  summary.sourcePresent = true;

  const primaryByStem = new Map();
  const companionsByStem = new Map();
  const seenIds = new Set();

  function walk(dir) {
    const entries = readdirSync(dir, { withFileTypes: true }).sort((a, b) => cmpStr(a.name, b.name));
    for (const ent of entries) {
      const full = join(dir, ent.name);
      if (ent.isDirectory()) {
        walk(full);
      } else if (ent.isFile()) {
        summary.totalFiles++;
        const relPosix = relative(assetsDir, full).replace(/\\/g, '/');
        const ext = extname(ent.name).toLowerCase();
        summary.byExtension[ext || '(none)'] = (summary.byExtension[ext || '(none)'] || 0) + 1;
        const stem = ext ? relPosix.slice(0, -ext.length) : relPosix;

        if (KNOWN_PRIMARY_ASSET_EXTS.has(ext)) {
          primaryByStem.set(stem, { relPosix, ext });
        } else if (KNOWN_COMPANION_ASSET_EXTS.has(ext)) {
          summary.companionFiles++;
          if (!companionsByStem.has(stem)) companionsByStem.set(stem, []);
          companionsByStem.get(stem).push(ext);
        } else {
          summary.unrecognizedFiles++;
          if (summary.unrecognizedSamples.length < 50) {
            summary.unrecognizedSamples.push({ relPath: relPosix, ext: ext || '(none)' });
          }
        }
      }
    }
  }

  walk(assetsDir);

  for (const [stem, exts] of [...companionsByStem.entries()].sort((a, b) => cmpStr(a[0], b[0]))) {
    if (!primaryByStem.has(stem)) {
      summary.missingPrimaryForCompanion++;
      if (summary.orphanCompanions.length < 100) {
        summary.orphanCompanions.push({ stem, companionExts: exts.sort(cmpStr) });
      }
    }
  }

  for (const [stem, info] of [...primaryByStem.entries()].sort((a, b) => cmpStr(a[0], b[0]))) {
    const mapped = toCanonicalAssetPath(info.relPosix);
    if (!mapped.recognizedMount) summary.unrecognizedMounts++;
    const id = `mcd2:asset:${mapped.unrealPath}`;
    if (seenIds.has(id)) {
      summary.duplicateAssetIds++;
      if (summary.duplicateSamples.length < 50) {
        summary.duplicateSamples.push({ id, relPath: info.relPosix });
      }
      continue;
    }
    seenIds.add(id);

    const category = classifyAssetCategory(mapped.unrealPath, info.ext);
    const companions = (companionsByStem.get(stem) || []).sort(cmpStr);
    const ov = overlayEntries[id];
    const level = ov ? ov.level : 'name_only';

    summary.okAssets++;
    summary.byMountPoint[mapped.mountPoint] = (summary.byMountPoint[mapped.mountPoint] || 0) + 1;
    summary.byCategory[category] = (summary.byCategory[category] || 0) + 1;

    const segs = mapped.unrealPath.split('/').filter(Boolean);
    const topDomain = segs.length >= 2 ? `/${segs[0]}/${segs[1]}` : `/${segs[0] || ''}`;
    summary.byTopDomain[topDomain] = (summary.byTopDomain[topDomain] || 0) + 1;

    const record = {
      id,
      unrealPath: mapped.unrealPath,
      mountPoint: mapped.mountPoint,
      ext: info.ext,
      category,
      companions,
      level
    };
    if (ov) {
      record.evidence = ov.evidence;
      record.notes = ov.notes;
    }
    summary.assets.push(record);
  }

  summary.assets.sort((a, b) => cmpStr(a.id, b.id));
  return summary;
}

function buildDomainExamples(fullIndex) {
  const typeById = new Map(fullIndex.types.map(t => [t.id, t]));
  const assetById = new Map(fullIndex.assets.map(a => [a.id, a]));
  const sdkById = new Map(fullIndex.sdkHelpers.map(s => [s.id, s]));

  function pickType(unrealPath, wantedFuncs = [], wantedProps = []) {
    const id = `mcd2:type:${unrealPath}`;
    const t = typeById.get(id);
    if (!t) return { id, missing: true };
    const funcMap = new Map(t.functions.map(f => [f.name, f]));
    const propMap = new Map(t.properties.map(p => [p.name, p]));
    return {
      id: t.id,
      unrealPath: t.unrealPath,
      kind: t.kind,
      superPath: t.superPath,
      csharpFullName: t.csharpFullName,
      level: t.level,
      evidence: t.evidence || null,
      notes: t.notes || null,
      totalFunctions: t.functions.length,
      totalProperties: t.properties.length,
      highlightedFunctions: wantedFuncs.map(name => funcMap.get(name) || { name, missing: true }),
      highlightedProperties: wantedProps.map(name => propMap.get(name) || { name, missing: true })
    };
  }

  function pickAsset(unrealPath) {
    const id = `mcd2:asset:${unrealPath}`;
    const a = assetById.get(id);
    return a ? { ...a } : { id, unrealPath, missing: true };
  }

  function pickSdk(fullName, wantedMembers = []) {
    const id = `mcd2:sdk:${fullName}`;
    const s = sdkById.get(id);
    if (!s) return { id, missing: true };
    const mMap = new Map(s.members.map(m => [m.name, m]));
    return {
      id: s.id,
      fullName: s.fullName,
      sourceFile: s.sourceFile,
      highlightedMembers: wantedMembers.map(mn => mMap.get(mn) || { name: mn, missing: true })
    };
  }

  function findAssetsMatching(pred, limit = 8) {
    return fullIndex.assets.filter(pred).slice(0, limit).map(a => ({
      id: a.id,
      unrealPath: a.unrealPath,
      category: a.category,
      level: a.level
    }));
  }

  return {
    schemaVersion: 1,
    gameVersion: fullIndex.meta.gameVersion,
    sdkPackage: fullIndex.meta.sdkPackage,
    overallHash: fullIndex.hashes.overallHash,
    examples: {
      spawn: {
        chineseName: '刷怪（敌群生成与原生出生视听特效）',
        aliases: ['刷怪', '怪物生成', '波次', 'ActorSpawnSubsystem', 'RequestSpawnActorBP'],
        types: [
          pickType(
            '/Script/SWCoreGameplay.ActorSpawnSubsystem',
            ['RequestSpawnActorBP', 'RequestSpawnActorGroupBP', 'RequestSpawnActorClassBP'],
            ['OnActorSpawned', 'OnConstructedActorSpawnFailed', 'mMaintainedGroupDataMap', 'OngoingSpawners']
          ),
          pickType('/Script/GameplayAbilities.GameplayCueFunctionLibrary', ['ExecuteGameplayCueOnActor'], []),
          pickType('/Script/Niagara.NiagaraFunctionLibrary', ['SpawnSystemAtLocation'], []),
          pickType('/Script/MSAudioRuntime.MSAudioStatics', ['PostEventAtLocation'], [])
        ],
        sdkHelpers: [
          pickSdk('NeoRune.GameUI', ['Tag']),
          pickSdk('NeoRune.Unreal', ['ClassOf', 'ObjectAt'])
        ],
        assets: [
          pickAsset('/Game/Spicewood/Art/Characters/Enemies/Witch/BP_Witch'),
          pickAsset('/Game/Spicewood/FX/Mob/NS_GenericMobSpawn'),
          pickAsset('/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_medium_Play'),
          pickAsset('/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_large_Play')
        ],
        relatedAssetCount: fullIndex.assets.filter(a => a.unrealPath.includes('/Enemies/') || a.unrealPath.includes('MobSpawn')).length,
        sampleRelatedAssets: findAssetsMatching(a => a.unrealPath.includes('/Enemies/Witch/BP_') || a.unrealPath.includes('/Enemies/BabyZombie/BP_'), 6)
      },
      inventory: {
        chineseName: '背包与装备槽（快照、临时穿戴、分解与堆叠清零）',
        aliases: ['背包', '装备', '护符槽', '分解', '绿宝石', 'InventoryManagerComponent', 'SpawnAndEquipItem'],
        types: [
          pickType(
            '/Script/InventorySystem.InventoryManagerComponent',
            ['GetEquippedItems', 'GetAllItems', 'EquipItem', 'UnequipItemFromSlot', 'SetItemStackCount', 'UpgradeItemPower', 'GetEnchantmentEffect'],
            ['OnInventoryChanged', 'ReplicatedItems', 'LastEquippedItem']
          ),
          pickType('/Script/Dungeons.ActorUtil', ['SpawnAndEquipItem', 'SpawnAndAddItem', 'UnequipAllItems'], []),
          pickType('/Script/InventorySystem.InventoryHelperLibrary', ['TrySalvageItems', 'CanSalvageItem', 'IsSlotEmpty'], [])
        ],
        sdkHelpers: [
          pickSdk('NeoRune.GameUI', ['Tag']),
          pickSdk('NeoRune.ModSave', ['Save', 'Load'])
        ],
        assets: [
          pickAsset('/Game/Spicewood/Art/Characters/Player/Equipment/Artifacts/LightningRod/BP_LightningRod'),
          pickAsset('/Game/Spicewood/Art/Characters/Player/Equipment/Artifacts/ElementalQuivers/Quiver_Conductive/BP_LightningQuiver'),
          pickAsset('/Game/Cues/Items/BP_PickupEmeraldNotifyStatic'),
          pickAsset('/Game/Spicewood/Audio/Wwise/Events/Spicewood/UI/UI_Inventory/sfx_item_swordPlace_Play')
        ],
        relatedAssetCount: fullIndex.assets.filter(a => a.unrealPath.includes('/Equipment/') || a.unrealPath.includes('Inventory')).length,
        sampleRelatedAssets: findAssetsMatching(a => a.unrealPath.includes('/Equipment/Artifacts/') && a.category === 'blueprint', 6)
      },
      lighting: {
        chineseName: '维度光照与裂隙深渊背景（光照体、预设与遮挡材质）',
        aliases: ['光照', '天空盒', '裂隙背景', '深渊包围盒', 'BlendableLightingVolume', 'WorldLightRig'],
        types: [
          pickType(
            '/Script/WorldLightRig.BlendableLightingVolume',
            [],
            ['bUnbound', 'Priority', 'BlendWeight', 'BlendRadius', 'AreaPreset', 'bEnabled']
          ),
          pickType('/Script/WorldLightRig.AreaLightPresets', [], ['LightingTag', 'LightPresets', 'LightFunctionMaterial', 'SkyboxMaterial']),
          pickType('/Script/WorldLightRig.OnLightingPropertyChanged__DelegateSignature', ['OnLightingPropertyChanged__DelegateSignature'], []),
          pickType('/Script/Engine.PostProcessVolume', [], ['bUnbound', 'Priority', 'BlendWeight', 'bEnabled', 'Settings'])
        ],
        sdkHelpers: [
          pickSdk('NeoRune.World', ['Spawn']),
          pickSdk('NeoRune.GameUI', ['Tag'])
        ],
        assets: [
          pickAsset('/Game/Spicewood/Materials/Master/M_SolidColour_Unlit'),
          pickAsset('/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftPortal'),
          pickAsset('/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftFog'),
          pickAsset('/Engine/BasicShapes/Cube'),
          pickAsset('/Game/Spicewood/Core/Teleporters/TeleportDoorVisualAssets/Rifts/DestinationMaterials/T_RiftPortalView_DeepDark')
        ],
        relatedAssetCount: fullIndex.assets.filter(a => a.unrealPath.includes('/Rift/') || a.unrealPath.includes('/Lighting/')).length,
        sampleRelatedAssets: findAssetsMatching(a => a.unrealPath.includes('/Rift/Materials/') || a.unrealPath.includes('/DeepDark/Lighting/'), 6)
      }
    }
  };
}

function cmdScan(opts) {
  const defaults = detectSdkDefaults(opts);
  const overlayPath = opts.overlay ? resolve(opts.overlay) : DEFAULT_OVERLAY;
  const overlay = existsSync(overlayPath) ? readJsonAuto(overlayPath) : { entries: {} };
  const overlayEntries = overlay.entries || {};

  const missingSources = [];
  if (!existsSync(defaults.sdkDir)) missingSources.push('sdk_dir');
  if (!defaults.apiGzPath || !existsSync(defaults.apiGzPath)) missingSources.push('reflection_api_gz');

  const gameDllPath = join(defaults.sdkDir, 'ref', 'NeoRune.Game.dll');
  const absDllPath = join(defaults.sdkDir, 'ref', 'NeoRune.Abstractions.dll');
  const sdkSrcDir = join(defaults.sdkDir, 'src');

  if (!existsSync(gameDllPath)) missingSources.push('NeoRune.Game.dll');
  if (!existsSync(absDllPath)) missingSources.push('NeoRune.Abstractions.dll');
  if (!defaults.assetsDir || !existsSync(defaults.assetsDir)) missingSources.push('assets_dir');

  const dotnetExe = findDotnet10(opts.dotnet);
  if (!dotnetExe) {
    throw new Error('未找到 .NET 10 SDK，无法解析 NeoRune.Game.dll 元数据。请通过 --dotnet 指定 dotnet 10 路径。');
  }
  ensureReflectBindingsBuilt(dotnetExe);

  // 1. 解析反射 API (*.json.gz)
  let apiRaw = { formatVersion: 0, game: {}, types: [] };
  if (defaults.apiGzPath && existsSync(defaults.apiGzPath)) {
    apiRaw = readJsonAuto(defaults.apiGzPath);
  }

  // 2. 解析 C# 绑定程序集
  const gameDump = existsSync(gameDllPath) ? runReflectBindings(dotnetExe, gameDllPath, false) : { types: [], totalTypeDefs: 0, malformedCustomAttributes: 0 };
  const absDump = existsSync(absDllPath) ? runReflectBindings(dotnetExe, absDllPath, true) : { types: [], totalTypeDefs: 0, malformedCustomAttributes: 0 };

  const boundByUnrealPath = new Map();
  const bindingOnlyTypes = [];
  for (const bt of gameDump.types) {
    if (bt.unrealPath) {
      boundByUnrealPath.set(bt.unrealPath, bt);
    } else {
      bindingOnlyTypes.push(bt);
    }
  }

  // 3. 合并反射表与 C# 绑定，生成确定性稳定标识与三级证据级别
  const reflStats = {
    total: apiRaw.types.length,
    ok: 0,
    missingPath: 0,
    unrecognizedKind: 0,
    byKind: {},
    byModule: {}
  };
  const memberStats = {
    functionsTotal: 0,
    functionsBindingCallable: 0,
    functionsLiveVerified: 0,
    functionsNameOnly: 0,
    propertiesTotal: 0,
    propertiesBindingCallable: 0,
    propertiesLiveVerified: 0,
    propertiesNameOnly: 0,
    enumValuesTotal: 0
  };
  const typeLevelCounts = { name_only: 0, binding_callable: 0, live_verified: 0 };

  const matchedUnrealPaths = new Set();
  const mergedTypes = [];

  for (const rt of apiRaw.types) {
    const unrealPath = rt.path;
    if (!unrealPath || typeof unrealPath !== 'string') {
      reflStats.missingPath++;
      continue;
    }
    const kind = rt.kind || 'unknown';
    if (!KNOWN_REFLECTION_KINDS.has(kind)) reflStats.unrecognizedKind++;
    reflStats.ok++;
    reflStats.byKind[kind] = (reflStats.byKind[kind] || 0) + 1;

    const modMatch = unrealPath.match(/^\/Script\/([^.]+)\./);
    const modName = modMatch ? modMatch[1] : 'Other';
    reflStats.byModule[modName] = (reflStats.byModule[modName] || 0) + 1;

    const bound = boundByUnrealPath.get(unrealPath) || null;
    if (bound) matchedUnrealPaths.add(unrealPath);

    const boundMethodByName = new Map();
    const boundPropByName = new Map();
    const boundFieldByName = new Map();
    if (bound) {
      for (const m of bound.methods) {
        if (!boundMethodByName.has(m.name)) boundMethodByName.set(m.name, []);
        boundMethodByName.get(m.name).push(m);
      }
      for (const p of bound.properties) boundPropByName.set(p.name, p);
      for (const f of bound.fields) boundFieldByName.set(f.name, f);
    }

    const typeId = `mcd2:type:${unrealPath}`;
    const typeOv = overlayEntries[typeId];
    let typeLevel = bound ? 'binding_callable' : 'name_only';
    if (typeOv && typeOv.level) typeLevel = typeOv.level;
    typeLevelCounts[typeLevel] = (typeLevelCounts[typeLevel] || 0) + 1;

    const functions = [];
    for (const rf of (rt.functions || [])) {
      if (!rf.name) continue;
      memberStats.functionsTotal++;
      const fid = `mcd2:func:${unrealPath}#${rf.name}`;
      const matchedMethods = boundMethodByName.get(rf.name) || [];
      const fov = overlayEntries[fid];
      let fLevel = matchedMethods.length > 0 ? 'binding_callable' : 'name_only';
      if (fov && fov.level) fLevel = fov.level;

      if (fLevel === 'live_verified') memberStats.functionsLiveVerified++;
      else if (fLevel === 'binding_callable') memberStats.functionsBindingCallable++;
      else memberStats.functionsNameOnly++;

      const fRec = {
        id: fid,
        name: rf.name,
        flags: rf.flags ?? 0,
        paramCount: (rf.params || []).length,
        boundSignatures: matchedMethods.map(m => m.signature),
        level: fLevel
      };
      if (fov) {
        fRec.evidence = fov.evidence;
        fRec.notes = fov.notes;
      }
      functions.push(fRec);
    }
    functions.sort((a, b) => cmpStr(a.id, b.id));

    const properties = [];
    for (const rp of (rt.properties || [])) {
      if (!rp.name) continue;
      memberStats.propertiesTotal++;
      const pid = `mcd2:prop:${unrealPath}#${rp.name}`;
      const bp = boundPropByName.get(rp.name);
      const bf = boundFieldByName.get(rp.name);
      const pov = overlayEntries[pid];
      let pLevel = (bp || bf) ? 'binding_callable' : 'name_only';
      if (pov && pov.level) pLevel = pov.level;

      if (pLevel === 'live_verified') memberStats.propertiesLiveVerified++;
      else if (pLevel === 'binding_callable') memberStats.propertiesBindingCallable++;
      else memberStats.propertiesNameOnly++;

      const pRec = {
        id: pid,
        name: rp.name,
        unrealType: rp.type?.path || rp.type?.kind || 'unknown',
        csharpType: bp?.type || bf?.type || null,
        canRead: bp ? bp.canRead : Boolean(bf),
        canWrite: bp ? bp.canWrite : Boolean(bf && !bf.isConst),
        level: pLevel
      };
      if (pov) {
        pRec.evidence = pov.evidence;
        pRec.notes = pov.notes;
      }
      properties.push(pRec);
    }
    properties.sort((a, b) => cmpStr(a.id, b.id));

    const enumCount = Array.isArray(rt.values) ? rt.values.length : 0;
    memberStats.enumValuesTotal += enumCount;

    const tRec = {
      id: typeId,
      unrealPath,
      module: modName,
      kind,
      superPath: rt.super || null,
      csharpFullName: bound ? bound.fullName : null,
      level: typeLevel,
      enumValueCount: enumCount,
      functions,
      properties
    };
    if (typeOv) {
      tRec.evidence = typeOv.evidence;
      tRec.notes = typeOv.notes;
    }
    mergedTypes.push(tRec);
  }
  mergedTypes.sort((a, b) => cmpStr(a.id, b.id));

  const unmatchedBoundUnrealTypes = [...boundByUnrealPath.keys()]
    .filter(p => !matchedUnrealPaths.has(p))
    .sort(cmpStr);

  // 4. 扫描 SDK 源码与 Abstractions 公共接口
  const sdkSrcResult = scanSdkHelperSources(sdkSrcDir);
  const sdkHelperMap = new Map();
  for (const t of sdkSrcResult.types) {
    sdkHelperMap.set(t.id, {
      id: t.id,
      fullName: t.fullName,
      kind: t.kind,
      sourceFile: t.sourceFile,
      level: overlayEntries[t.id]?.level || 'binding_callable',
      members: t.members.map(m => {
        const mov = overlayEntries[m.id];
        return {
          id: m.id,
          name: m.name,
          level: mov ? mov.level : 'binding_callable',
          ...(mov ? { evidence: mov.evidence, notes: mov.notes } : {})
        };
      })
    });
  }
  for (const at of absDump.types) {
    if (!at.isPublic) continue;
    const sid = `mcd2:sdk:${at.fullName}`;
    if (!sdkHelperMap.has(sid)) {
      const mSet = new Map();
      for (const m of at.methods) {
        const mid = `${sid}#${m.name}`;
        const mov = overlayEntries[mid];
        if (!mSet.has(mid)) {
          mSet.set(mid, {
            id: mid,
            name: m.name,
            signature: m.signature,
            level: mov ? mov.level : 'binding_callable',
            ...(mov ? { evidence: mov.evidence, notes: mov.notes } : {})
          });
        }
      }
      for (const p of at.properties) {
        const mid = `${sid}#${p.name}`;
        const mov = overlayEntries[mid];
        if (!mSet.has(mid)) {
          mSet.set(mid, {
            id: mid,
            name: p.name,
            level: mov ? mov.level : 'binding_callable',
            ...(mov ? { evidence: mov.evidence, notes: mov.notes } : {})
          });
        }
      }
      sdkHelperMap.set(sid, {
        id: sid,
        fullName: at.fullName,
        kind: at.kind,
        sourceFile: 'sdk/ref/NeoRune.Abstractions.dll',
        level: overlayEntries[sid]?.level || 'binding_callable',
        members: [...mSet.values()].sort((a, b) => cmpStr(a.id, b.id))
      });
    }
  }
  const sdkHelpers = [...sdkHelperMap.values()].sort((a, b) => cmpStr(a.id, b.id));

  // 5. 扫描解包资产目录
  const assetScan = scanAssetsDirectory(defaults.assetsDir, overlayEntries);
  const assetLevelCounts = { name_only: 0, binding_callable: 0, live_verified: 0 };
  for (const a of assetScan.assets) {
    assetLevelCounts[a.level] = (assetLevelCounts[a.level] || 0) + 1;
  }

  // 6. 计算完全确定性的内容哈希（排除时间戳与本机路径）
  const reflectionHash = sha256Text(stableJson(mergedTypes.map(t => [t.id, t.kind, t.superPath, t.functions.length, t.properties.length])));
  const bindingsHash = sha256Text(stableJson(mergedTypes.map(t => [
    t.id, t.csharpFullName, t.level,
    t.functions.map(f => [f.id, f.level, f.boundSignatures]),
    t.properties.map(p => [p.id, p.level, p.csharpType, p.canRead, p.canWrite])
  ])));
  const sdkHelpersHash = sha256Text(stableJson(sdkHelpers));
  const assetsHash = sha256Text(stableJson(assetScan.assets.map(a => [a.id, a.ext, a.category, a.companions, a.level])));
  const overallHash = sha256Text(stableJson({ reflectionHash, bindingsHash, sdkHelpersHash, assetsHash }));

  const sdkPkgParts = defaults.sdkDir.replace(/\\/g, '/').split('/').slice(-2).join('/');
  const gameVersion = opts['version-label'] || apiRaw.game?.gameVersion || defaults.gameJson?.gameVersion || 'unknown';

  const fullIndex = {
    schemaVersion: 1,
    meta: {
      gameVersion,
      gameBuildId: apiRaw.game?.buildId || defaults.gameJson?.buildId || '',
      apiDumpedAt: apiRaw.game?.dumpedAt || defaults.gameJson?.dumpedAt || '',
      sdkPackage: sdkPkgParts,
      apiSourceFile: defaults.apiGzPath ? defaults.apiGzPath.split(/[\\/]/).pop() : null,
      assetsScanned: assetScan.sourcePresent,
      missingSources
    },
    hashes: {
      overallHash,
      reflectionHash,
      bindingsHash,
      sdkHelpersHash,
      assetsHash
    },
    counts: {
      reflectionTypes: {
        total: reflStats.total,
        ok: reflStats.ok,
        missingPath: reflStats.missingPath,
        unrecognizedKind: reflStats.unrecognizedKind,
        byKind: reflStats.byKind
      },
      bindings: {
        gameTypeDefsTotal: gameDump.totalTypeDefs,
        exportedGameTypes: gameDump.exportedTypes,
        matchedToReflection: matchedUnrealPaths.size,
        unmatchedReflectionTypes: reflStats.ok - matchedUnrealPaths.size,
        unmatchedBoundUnrealTypes: unmatchedBoundUnrealTypes.length,
        nonUnrealBindingTypes: bindingOnlyTypes.length,
        malformedCustomAttributes: gameDump.malformedCustomAttributes,
        abstractionsExportedTypes: absDump.exportedTypes,
        sdkHelperFilesScanned: sdkSrcResult.filesScanned,
        sdkHelperUnrecognizedFiles: sdkSrcResult.unrecognizedFiles.length,
        sdkHelperTypesTotal: sdkHelpers.length,
        sdkHelperMembersTotal: sdkHelpers.reduce((acc, s) => acc + s.members.length, 0)
      },
      members: memberStats,
      assets: {
        sourcePresent: assetScan.sourcePresent,
        totalFiles: assetScan.totalFiles,
        okAssets: assetScan.okAssets,
        companionFiles: assetScan.companionFiles,
        missingPrimaryForCompanion: assetScan.missingPrimaryForCompanion,
        unrecognizedFiles: assetScan.unrecognizedFiles,
        unrecognizedMounts: assetScan.unrecognizedMounts,
        duplicateAssetIds: assetScan.duplicateAssetIds,
        byExtension: assetScan.byExtension,
        byMountPoint: assetScan.byMountPoint,
        byCategory: assetScan.byCategory
      },
      verificationLevels: {
        types: typeLevelCounts,
        functions: {
          name_only: memberStats.functionsNameOnly,
          binding_callable: memberStats.functionsBindingCallable,
          live_verified: memberStats.functionsLiveVerified
        },
        properties: {
          name_only: memberStats.propertiesNameOnly,
          binding_callable: memberStats.propertiesBindingCallable,
          live_verified: memberStats.propertiesLiveVerified
        },
        assets: assetLevelCounts
      }
    },
    diagnostics: {
      missingSources,
      unmatchedBoundUnrealTypes: unmatchedBoundUnrealTypes.slice(0, 50),
      sdkHelperUnrecognizedFiles: sdkSrcResult.unrecognizedFiles,
      orphanCompanions: assetScan.orphanCompanions,
      unrecognizedAssetFiles: assetScan.unrecognizedSamples,
      duplicateAssetIds: assetScan.duplicateSamples
    },
    types: mergedTypes,
    sdkHelpers,
    assets: assetScan.assets
  };

  const topModules = Object.entries(reflStats.byModule)
    .sort((a, b) => b[1] - a[1] || cmpStr(a[0], b[0]))
    .slice(0, 30);

  const topAssetDomains = Object.entries(assetScan.byTopDomain)
    .sort((a, b) => b[1] - a[1] || cmpStr(a[0], b[0]))
    .slice(0, 30);

  const manifest = {
    schemaVersion: fullIndex.schemaVersion,
    meta: fullIndex.meta,
    hashes: fullIndex.hashes,
    counts: fullIndex.counts,
    diagnostics: fullIndex.diagnostics,
    topModules: Object.fromEntries(topModules),
    topAssetDomains: Object.fromEntries(topAssetDomains)
  };

  const examples = buildDomainExamples(fullIndex);

  const outFull = opts['out-full'] || join(REPO_ROOT, '.scratch', 'endless-rift-roadmap', 'catalog', '.local', `mcd2-${gameVersion}-full.json.gz`);
  writeJsonAuto(outFull, fullIndex, false);
  if (opts['out-manifest']) {
    writeJsonAuto(opts['out-manifest'], manifest, true);
  }
  if (opts['out-examples']) {
    writeJsonAuto(opts['out-examples'], examples, true);
  }

  console.log(JSON.stringify({
    gameVersion,
    sdkPackage: fullIndex.meta.sdkPackage,
    overallHash,
    reflectionTypesOk: reflStats.ok,
    matchedBindings: matchedUnrealPaths.size,
    functionsTotal: memberStats.functionsTotal,
    functionsBindingCallable: memberStats.functionsBindingCallable,
    functionsNameOnly: memberStats.functionsNameOnly,
    propertiesTotal: memberStats.propertiesTotal,
    propertiesBindingCallable: memberStats.propertiesBindingCallable,
    propertiesNameOnly: memberStats.propertiesNameOnly,
    assetsOk: assetScan.okAssets,
    assetsMissingPrimary: assetScan.missingPrimaryForCompanion,
    assetsUnrecognized: assetScan.unrecognizedFiles,
    missingSources
  }, null, 2));

  return { fullIndex, manifest, examples, outFull };
}

function cmdDiff(positional, opts) {
  if (positional.length < 2) {
    throw new Error('用法: node tools/Mcd2Index/scan.mjs diff <old-full.json.gz> <new-full.json.gz> [--out <diff.json>]');
  }
  const oldIdx = readJsonAuto(resolve(positional[0]));
  const newIdx = readJsonAuto(resolve(positional[1]));

  const oldTypeMap = new Map(oldIdx.types.map(t => [t.id, t]));
  const newTypeMap = new Map(newIdx.types.map(t => [t.id, t]));

  const typesAdded = [];
  const typesRemoved = [];
  const typesChanged = [];
  const membersAdded = [];
  const membersRemoved = [];
  const membersChanged = [];

  for (const [id, nt] of newTypeMap.entries()) {
    if (!oldTypeMap.has(id)) {
      typesAdded.push({ id, module: nt.module, kind: nt.kind, level: nt.level });
      continue;
    }
    const ot = oldTypeMap.get(id);
    const diffs = [];
    if (ot.kind !== nt.kind) diffs.push(`kind:${ot.kind}->${nt.kind}`);
    if (ot.superPath !== nt.superPath) diffs.push(`super:${ot.superPath}->${nt.superPath}`);
    if (ot.csharpFullName !== nt.csharpFullName) diffs.push(`binding:${ot.csharpFullName}->${nt.csharpFullName}`);
    if (ot.level !== nt.level) diffs.push(`level:${ot.level}->${nt.level}`);

    const oFunc = new Map(ot.functions.map(f => [f.id, f]));
    const nFunc = new Map(nt.functions.map(f => [f.id, f]));
    let fAdded = 0, fRemoved = 0, fChanged = 0;
    for (const [fid, nf] of nFunc.entries()) {
      if (!oFunc.has(fid)) {
        fAdded++;
        membersAdded.push({ id: fid, kind: 'func', level: nf.level });
      } else {
        const of = oFunc.get(fid);
        if (stableJson(of.boundSignatures) !== stableJson(nf.boundSignatures) || of.level !== nf.level) {
          fChanged++;
          membersChanged.push({
            id: fid,
            kind: 'func',
            oldLevel: of.level,
            newLevel: nf.level,
            oldSigCount: of.boundSignatures.length,
            newSigCount: nf.boundSignatures.length
          });
        }
      }
    }
    for (const [fid, of] of oFunc.entries()) {
      if (!nFunc.has(fid)) {
        fRemoved++;
        membersRemoved.push({ id: fid, kind: 'func', level: of.level });
      }
    }

    const oProp = new Map(ot.properties.map(p => [p.id, p]));
    const nProp = new Map(nt.properties.map(p => [p.id, p]));
    let pAdded = 0, pRemoved = 0, pChanged = 0;
    for (const [pid, np] of nProp.entries()) {
      if (!oProp.has(pid)) {
        pAdded++;
        membersAdded.push({ id: pid, kind: 'prop', level: np.level });
      } else {
        const op = oProp.get(pid);
        if (op.csharpType !== np.csharpType || op.unrealType !== np.unrealType || op.level !== np.level) {
          pChanged++;
          membersChanged.push({
            id: pid,
            kind: 'prop',
            oldLevel: op.level,
            newLevel: np.level,
            oldType: op.csharpType || op.unrealType,
            newType: np.csharpType || np.unrealType
          });
        }
      }
    }
    for (const [pid, op] of oProp.entries()) {
      if (!nProp.has(pid)) {
        pRemoved++;
        membersRemoved.push({ id: pid, kind: 'prop', level: op.level });
      }
    }

    if (diffs.length > 0 || fAdded + fRemoved + fChanged + pAdded + pRemoved + pChanged > 0) {
      typesChanged.push({
        id,
        module: nt.module,
        diffs,
        functionsDelta: { added: fAdded, removed: fRemoved, changed: fChanged },
        propertiesDelta: { added: pAdded, removed: pRemoved, changed: pChanged }
      });
    }
  }

  for (const [id, ot] of oldTypeMap.entries()) {
    if (!newTypeMap.has(id)) {
      typesRemoved.push({ id, module: ot.module, kind: ot.kind, level: ot.level });
    }
  }

  // SDK Helpers 差异
  const oSdk = new Map(oldIdx.sdkHelpers.map(s => [s.id, s]));
  const nSdk = new Map(newIdx.sdkHelpers.map(s => [s.id, s]));
  const sdkAdded = [...nSdk.keys()].filter(k => !oSdk.has(k)).sort(cmpStr);
  const sdkRemoved = [...oSdk.keys()].filter(k => !nSdk.has(k)).sort(cmpStr);
  const sdkChanged = [];
  for (const [sid, ns] of nSdk.entries()) {
    if (!oSdk.has(sid)) continue;
    const os = oSdk.get(sid);
    const om = new Set(os.members.map(m => m.id));
    const nm = new Set(ns.members.map(m => m.id));
    const addedM = [...nm].filter(x => !om.has(x)).sort(cmpStr);
    const removedM = [...om].filter(x => !nm.has(x)).sort(cmpStr);
    if (addedM.length || removedM.length) {
      sdkChanged.push({ id: sid, addedMembers: addedM, removedMembers: removedM });
    }
  }

  // 资产差异（仅在两边均扫描到资产目录时执行全量集合对比）
  let assetsDiff;
  if (oldIdx.meta.assetsScanned && newIdx.meta.assetsScanned) {
    const oA = new Map(oldIdx.assets.map(a => [a.id, a]));
    const nA = new Map(newIdx.assets.map(a => [a.id, a]));
    const addedA = [...nA.keys()].filter(k => !oA.has(k)).sort(cmpStr);
    const removedA = [...oA.keys()].filter(k => !nA.has(k)).sort(cmpStr);
    const changedA = [];
    for (const [aid, na] of nA.entries()) {
      const oa = oA.get(aid);
      if (oa && (oa.level !== na.level || stableJson(oa.companions) !== stableJson(na.companions))) {
        changedA.push({ id: aid, oldLevel: oa.level, newLevel: na.level });
      }
    }
    assetsDiff = {
      status: 'compared',
      oldCount: oldIdx.assets.length,
      newCount: newIdx.assets.length,
      addedCount: addedA.length,
      removedCount: removedA.length,
      changedCount: changedA.length,
      addedSamples: addedA.slice(0, 30),
      removedSamples: removedA.slice(0, 30),
      changedSamples: changedA.slice(0, 30)
    };
  } else {
    assetsDiff = {
      status: 'skipped_one_side_missing_assets',
      oldAssetsScanned: oldIdx.meta.assetsScanned,
      newAssetsScanned: newIdx.meta.assetsScanned,
      oldCount: oldIdx.assets.length,
      newCount: newIdx.assets.length,
      note: '旧版未提供对应版本的解包资产目录，本次仅比对反射类型、C# 绑定成员与 SDK 辅助接口；提供两版资产目录后可自动输出资产增删差异。'
    };
  }

  // 重点关注模块（刷怪/背包/光照）的差异切片
  const focusModules = new Set(['SWCoreGameplay', 'InventorySystem', 'WorldLightRig', 'Dungeons']);
  const focusChanges = {
    addedTypes: typesAdded.filter(t => focusModules.has(t.module)).slice(0, 40),
    removedTypes: typesRemoved.filter(t => focusModules.has(t.module)).slice(0, 40),
    changedTypes: typesChanged.filter(t => focusModules.has(t.module)).slice(0, 40)
  };

  typesAdded.sort((a, b) => cmpStr(a.id, b.id));
  typesRemoved.sort((a, b) => cmpStr(a.id, b.id));
  typesChanged.sort((a, b) => cmpStr(a.id, b.id));
  membersAdded.sort((a, b) => cmpStr(a.id, b.id));
  membersRemoved.sort((a, b) => cmpStr(a.id, b.id));
  membersChanged.sort((a, b) => cmpStr(a.id, b.id));

  const diffReport = {
    schemaVersion: 1,
    from: {
      gameVersion: oldIdx.meta.gameVersion,
      sdkPackage: oldIdx.meta.sdkPackage,
      overallHash: oldIdx.hashes.overallHash,
      reflectionTypes: oldIdx.counts.reflectionTypes.ok,
      assets: oldIdx.counts.assets.okAssets
    },
    to: {
      gameVersion: newIdx.meta.gameVersion,
      sdkPackage: newIdx.meta.sdkPackage,
      overallHash: newIdx.hashes.overallHash,
      reflectionTypes: newIdx.counts.reflectionTypes.ok,
      assets: newIdx.counts.assets.okAssets
    },
    summary: {
      typesAdded: typesAdded.length,
      typesRemoved: typesRemoved.length,
      typesChanged: typesChanged.length,
      membersAdded: membersAdded.length,
      membersRemoved: membersRemoved.length,
      membersChanged: membersChanged.length,
      sdkHelpersAdded: sdkAdded.length,
      sdkHelpersRemoved: sdkRemoved.length,
      sdkHelpersChanged: sdkChanged.length
    },
    samples: {
      typesAdded: typesAdded.slice(0, 30),
      typesRemoved: typesRemoved.slice(0, 30),
      typesChanged: typesChanged.slice(0, 30),
      membersAdded: membersAdded.slice(0, 30),
      membersRemoved: membersRemoved.slice(0, 30),
      membersChanged: membersChanged.slice(0, 30)
    },
    focusModulesDelta: focusChanges,
    sdkHelpersDelta: {
      added: sdkAdded,
      removed: sdkRemoved,
      changed: sdkChanged
    },
    assetsDelta: assetsDiff
  };

  if (opts.out) {
    writeJsonAuto(opts.out, diffReport, true);
  }
  console.log(JSON.stringify({
    from: `${diffReport.from.gameVersion} (${diffReport.from.sdkPackage})`,
    to: `${diffReport.to.gameVersion} (${diffReport.to.sdkPackage})`,
    summary: diffReport.summary,
    assetsStatus: diffReport.assetsDelta.status
  }, null, 2));
}

function cmdQuery(positional, opts) {
  if (positional.length < 1 || !opts.q) {
    throw new Error('用法: node tools/Mcd2Index/scan.mjs query <full.json.gz> --q <关键词> [--kind all|type|func|prop|sdk|asset] [--level all|name_only|binding_callable|live_verified] [--limit 30]');
  }
  const idx = readJsonAuto(resolve(positional[0]));
  const q = String(opts.q).toLowerCase();
  const kind = opts.kind || 'all';
  const level = opts.level || 'all';
  const limit = Number(opts.limit || 30);
  const hits = [];

  const matchLevel = lv => level === 'all' || lv === level;

  if (kind === 'all' || kind === 'type' || kind === 'func' || kind === 'prop') {
    for (const t of idx.types) {
      if ((kind === 'all' || kind === 'type') && matchLevel(t.level)) {
        if (t.id.toLowerCase().includes(q) || (t.csharpFullName || '').toLowerCase().includes(q)) {
          hits.push({ kind: 'type', id: t.id, csharp: t.csharpFullName, level: t.level, funcs: t.functions.length, props: t.properties.length });
        }
      }
      if (kind === 'all' || kind === 'func') {
        for (const f of t.functions) {
          if (matchLevel(f.level) && f.id.toLowerCase().includes(q)) {
            hits.push({ kind: 'func', id: f.id, level: f.level, signatures: f.boundSignatures });
          }
        }
      }
      if (kind === 'all' || kind === 'prop') {
        for (const p of t.properties) {
          if (matchLevel(p.level) && p.id.toLowerCase().includes(q)) {
            hits.push({ kind: 'prop', id: p.id, level: p.level, type: p.csharpType || p.unrealType });
          }
        }
      }
      if (hits.length >= limit) break;
    }
  }
  if (hits.length < limit && (kind === 'all' || kind === 'sdk')) {
    for (const s of idx.sdkHelpers) {
      if (matchLevel(s.level) && s.id.toLowerCase().includes(q)) {
        hits.push({ kind: 'sdk', id: s.id, level: s.level, sourceFile: s.sourceFile });
      }
      for (const m of s.members) {
        if (matchLevel(m.level) && m.id.toLowerCase().includes(q)) {
          hits.push({ kind: 'sdk_member', id: m.id, level: m.level });
        }
      }
      if (hits.length >= limit) break;
    }
  }
  if (hits.length < limit && (kind === 'all' || kind === 'asset')) {
    for (const a of idx.assets) {
      if (matchLevel(a.level) && a.id.toLowerCase().includes(q)) {
        hits.push({ kind: 'asset', id: a.id, category: a.category, level: a.level });
        if (hits.length >= limit) break;
      }
    }
  }

  console.log(JSON.stringify({ query: opts.q, kind, level, totalReturned: hits.length, hits }, null, 2));
}

function cmdVerifyRepeatability(opts) {
  const dir = join(tmpdir(), `mcd2_repeat_${process.pid}`);
  mkdirSync(dir, { recursive: true });
  try {
    const run1Full = join(dir, 'run1.json.gz');
    const run2Full = join(dir, 'run2.json.gz');
    const run1Man = join(dir, 'run1-manifest.json');
    const run2Man = join(dir, 'run2-manifest.json');

    const r1 = cmdScan({ ...opts, 'out-full': run1Full, 'out-manifest': run1Man });
    const r2 = cmdScan({ ...opts, 'out-full': run2Full, 'out-manifest': run2Man });

    const b1 = readFileSync(run1Full);
    const b2 = readFileSync(run2Full);
    const m1 = readFileSync(run1Man, 'utf8');
    const m2 = readFileSync(run2Man, 'utf8');

    const fullSha1 = createHash('sha256').update(b1).digest('hex');
    const fullSha2 = createHash('sha256').update(b2).digest('hex');
    const manSha1 = sha256Text(m1);
    const manSha2 = sha256Text(m2);

    const passed =
      r1.fullIndex.hashes.overallHash === r2.fullIndex.hashes.overallHash &&
      fullSha1 === fullSha2 &&
      manSha1 === manSha2;

    const report = {
      repeatabilityPassed: passed,
      overallHashRun1: r1.fullIndex.hashes.overallHash,
      overallHashRun2: r2.fullIndex.hashes.overallHash,
      fullGzipSha256Run1: fullSha1,
      fullGzipSha256Run2: fullSha2,
      manifestSha256Run1: manSha1,
      manifestSha256Run2: manSha2,
      countsRun1: {
        types: r1.fullIndex.counts.reflectionTypes.ok,
        assets: r1.fullIndex.counts.assets.okAssets,
        missingPrimary: r1.fullIndex.counts.assets.missingPrimaryForCompanion,
        unrecognizedAssets: r1.fullIndex.counts.assets.unrecognizedFiles
      }
    };
    console.log('REPEATABILITY_RESULT=' + JSON.stringify(report, null, 2));
    if (!passed) process.exit(1);
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}

try {
  const { cmd, positional, opts } = parseArgs(process.argv.slice(2));
  if (cmd === 'scan') {
    cmdScan(opts);
  } else if (cmd === 'diff') {
    cmdDiff(positional, opts);
  } else if (cmd === 'query') {
    cmdQuery(positional, opts);
  } else if (cmd === 'verify-repeatability') {
    cmdVerifyRepeatability(opts);
  } else {
    console.error('用法: node tools/Mcd2Index/scan.mjs <scan|diff|query|verify-repeatability> [options]');
    process.exit(2);
  }
} catch (err) {
  console.error('ERROR:', err.message);
  process.exit(1);
}
