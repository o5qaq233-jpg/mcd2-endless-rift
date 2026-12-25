#!/usr/bin/env node
// 003 离线索引工具自动化验证套件：
// 1) 校验 1.2.2.0 扫描产物完整、三域样例无缺失、无未识别挂载点
// 2) 校验同一输入两次重复扫描字节级/哈希级一致
// 3) 校验 1.1.2.0 -> 1.2.2.0 跨版本差异可正常产出非空真实差异
// 4) 校验模拟资产增删、孤立伴生文件(.ubulk)与未识别扩展名的诊断和 diff 行为
// 5) 校验所有入库 JSON 元数据不含本机用户名或绝对用户路径

import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = dirname(__filename);
const REPO_ROOT = resolve(__dirname, '..', '..');
const SCAN_SCRIPT = join(__dirname, 'scan.mjs');
const CATALOG_DIR = join(REPO_ROOT, '.scratch', 'endless-rift-roadmap', 'catalog');

function runScan(args) {
  return execFileSync(process.execPath, [SCAN_SCRIPT, ...args], {
    cwd: REPO_ROOT,
    encoding: 'utf8'
  });
}

// 1. 重新扫描 1.2.2.0 并校验清单与样例
const manifestPath = join(CATALOG_DIR, 'mcd2-1.2.2.0-manifest.json');
const examplesPath = join(CATALOG_DIR, 'mcd2-1.2.2.0-examples.json');
const full122 = join(CATALOG_DIR, '.local', 'mcd2-1.2.2.0-full.json.gz');

runScan(['scan', '--out-full', full122, '--out-manifest', manifestPath, '--out-examples', examplesPath]);
const manifest = JSON.parse(readFileSync(manifestPath, 'utf8'));
const examples = JSON.parse(readFileSync(examplesPath, 'utf8'));

assert.equal(manifest.meta.gameVersion, '1.2.2.0');
assert.equal(manifest.counts.reflectionTypes.ok, 18290);
assert.equal(manifest.counts.reflectionTypes.missingPath, 0);
assert.equal(manifest.counts.bindings.matchedToReflection, 18290);
assert.equal(manifest.counts.assets.unrecognizedMounts, 0);
assert.ok(manifest.counts.assets.okAssets > 50000);
assert.ok(manifest.counts.assets.missingPrimaryForCompanion >= 2, '应检出缺失主文件的孤立 .ubulk');
assert.ok(manifest.counts.assets.unrecognizedFiles >= 4, '应检出未识别扩展名 (.ushaderbytecode)');
assert.ok(manifest.counts.verificationLevels.functions.name_only > 0);
assert.ok(manifest.counts.verificationLevels.functions.binding_callable > 0);
assert.ok(manifest.counts.verificationLevels.functions.live_verified > 0);
assert.equal(Object.hasOwn(manifest.counts.assets.byMountPoint, '/FTUE'), false, 'FTUE 不应拆出独立挂载点');

// 检查刷怪 / 背包 / 光照三个样例全部定位命中（无 missing）
for (const domain of ['spawn', 'inventory', 'lighting']) {
  const ex = examples.examples[domain];
  assert.ok(ex, `缺少样例域 ${domain}`);
  for (const t of ex.types) {
    assert.ok(!t.missing, `${domain} 样例类型缺失: ${t.id}`);
    for (const f of t.highlightedFunctions) assert.ok(!f.missing, `${domain} 样例函数缺失: ${t.id}#${f.name}`);
    for (const p of t.highlightedProperties) assert.ok(!p.missing, `${domain} 样例属性缺失: ${t.id}#${p.name}`);
  }
  for (const a of ex.assets) {
    assert.ok(!a.missing, `${domain} 样例资产缺失: ${a.id}`);
  }
}

// 2. 重复性校验
const repOut = runScan(['verify-repeatability']);
assert.ok(repOut.includes('"repeatabilityPassed": true'), '重复扫描一致性必须通过');

// 3. 1.1.2.0 -> 1.2.2.0 真实跨版本差异校验
const userProfile = process.env.USERPROFILE || process.env.HOME || '';
const sdk10 = join(userProfile, '.nuget', 'packages', 'neorune.sdk', '1.0.0');
const full112 = join(CATALOG_DIR, '.local', 'mcd2-1.1.2.0-full.json.gz');
const diffPath = join(CATALOG_DIR, 'mcd2-diff-1.1.2.0-to-1.2.2.0.json');
runScan(['scan', '--sdk-dir', sdk10, '--no-assets', '--out-full', full112]);
runScan(['diff', full112, full122, '--out', diffPath]);
const diffData = JSON.parse(readFileSync(diffPath, 'utf8'));
assert.equal(diffData.from.gameVersion, '1.1.2.0');
assert.equal(diffData.to.gameVersion, '1.2.2.0');
assert.ok(diffData.summary.typesAdded > 0 && diffData.summary.typesRemoved > 0 && diffData.summary.typesChanged > 0);
assert.equal(diffData.assetsDelta.status, 'skipped_one_side_missing_assets');

// 4. 模拟两版资产目录验证资产级增删 diff、孤立伴生文件、未识别文件及缺失源告警
const mockRoot = join(tmpdir(), `mcd2_mock_assets_${process.pid}`);
try {
  const dirA = join(mockRoot, 'vA');
  const dirB = join(mockRoot, 'vB');
  mkdirSync(join(dirA, 'Dungeons', 'Content', 'Spicewood', 'Test'), { recursive: true });
  mkdirSync(join(dirB, 'Dungeons', 'Content', 'Spicewood', 'Test'), { recursive: true });
  writeFileSync(join(dirA, 'Dungeons', 'Content', 'Spicewood', 'Test', 'SM_Keep.uasset'), '');
  writeFileSync(join(dirA, 'Dungeons', 'Content', 'Spicewood', 'Test', 'SM_Removed.uasset'), '');
  writeFileSync(join(dirB, 'Dungeons', 'Content', 'Spicewood', 'Test', 'SM_Keep.uasset'), '');
  writeFileSync(join(dirB, 'Dungeons', 'Content', 'Spicewood', 'Test', 'SM_Added.uasset'), '');
  writeFileSync(join(dirB, 'Dungeons', 'Content', 'Spicewood', 'Test', 'SM_Orphan.ubulk'), '');
  writeFileSync(join(dirB, 'Dungeons', 'Content', 'Spicewood', 'Test', 'notes.unknownext'), '');

  const outA = join(mockRoot, 'a.json.gz');
  const outB = join(mockRoot, 'b.json.gz');
  const outMockDiff = join(mockRoot, 'mock-diff.json');
  const manB = join(mockRoot, 'manB.json');

  runScan(['scan', '--assets-dir', dirA, '--out-full', outA]);
  runScan(['scan', '--assets-dir', dirB, '--out-full', outB, '--out-manifest', manB]);
  runScan(['diff', outA, outB, '--out', outMockDiff]);

  const mockManB = JSON.parse(readFileSync(manB, 'utf8'));
  const mockDiff = JSON.parse(readFileSync(outMockDiff, 'utf8'));
  assert.equal(mockManB.counts.assets.okAssets, 2);
  assert.equal(mockManB.counts.assets.missingPrimaryForCompanion, 1);
  assert.equal(mockManB.counts.assets.unrecognizedFiles, 1);
  assert.equal(mockDiff.assetsDelta.status, 'compared');
  assert.equal(mockDiff.assetsDelta.addedCount, 1);
  assert.equal(mockDiff.assetsDelta.removedCount, 1);
  assert.deepEqual(mockDiff.assetsDelta.addedSamples, ['mcd2:asset:/Game/Spicewood/Test/SM_Added']);
  assert.deepEqual(mockDiff.assetsDelta.removedSamples, ['mcd2:asset:/Game/Spicewood/Test/SM_Removed']);
} finally {
  rmSync(mockRoot, { recursive: true, force: true });
}

// 5. 隐私脱敏检查：入库 JSON 不得出现本机用户名或 C:\Users\ 绝对路径
const username = (process.env.USERNAME || '').toLowerCase();
for (const file of ['mcd2-1.2.2.0-manifest.json', 'mcd2-1.2.2.0-examples.json', 'mcd2-diff-1.1.2.0-to-1.2.2.0.json', 'mcd2-evidence-overlay.json']) {
  const txt = readFileSync(join(CATALOG_DIR, file), 'utf8').toLowerCase();
  assert.equal(txt.includes('c:\\users\\') || txt.includes('c:/users/'), false, `${file} 含绝对用户路径`);
  if (username && username.length >= 3) {
    assert.equal(txt.includes(username), false, `${file} 含本机用户名`);
  }
}

console.log(JSON.stringify({
  allAssertionsPassed: true,
  overallHash122: manifest.hashes.overallHash,
  types122: manifest.counts.reflectionTypes.ok,
  assets122: manifest.counts.assets.okAssets,
  orphanAssets122: manifest.counts.assets.missingPrimaryForCompanion,
  unrecognizedAssets122: manifest.counts.assets.unrecognizedFiles,
  diffSummary: diffData.summary
}, null, 2));
