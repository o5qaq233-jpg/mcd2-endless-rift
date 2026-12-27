// 053 Forest Theme Room & 054 Jungle Theme Room presets (UMD: Browser + Node).
// All assetIds are verified 1.2.2.0 placeable assets from catalog/mcd2-scene-assets.json (050).
(function (root, factory) {
  const api = factory()
  if (typeof module === 'object' && module.exports) module.exports = api
  else root.RiftThemeRooms = api
})(typeof globalThis !== 'undefined' ? globalThis : this, function () {
  function makeBlock(origin, gx, gy, layer, rotation, assetId, label, biome, kind, color, locked) {
    const px = gx < 0 ? 'm' + Math.abs(gx) : 'p' + gx
    const py = gy < 0 ? 'm' + Math.abs(gy) : 'p' + gy
    return {
      blockId: `thm_${biome}_${origin}_${px}_${py}_L${layer}`,
      gx,
      gy,
      layer,
      rotation,
      assetId,
      label,
      biome,
      kind,
      color,
      origin,
      locked: !!locked,
      revision: 1
    }
  }

  // 053 · 完整森林主题房（林地地标引导 + 开阔中庭战斗空地 + 四角掩体 + 自然树线边缘）
  const FOREST_ROOM = {
    id: 'theme-forest-053',
    ticket: '053',
    biome: 'forest',
    title: '053 森林主题房 · 古道林间空地',
    summary: '西入口木桥直引中央战斗空地，东侧哨站拱门清晰指向出口；四角巨石与云杉掩体不遮挡核心战区，外圈树线自然衔接背景。',
    themeColors: { floor: '#25382c', grid: 'rgba(130,200,150,.15)', wall: '#3c5243', cover: '#54735a' },
    scenario: {
      version: 1,
      seed: 5301,
      map: {
        version: 1,
        id: 'T53-ForestGlade',
        size: [4200, 3200],
        wall: [120, 520],
        cover: [
          [-800, -600, 220, 220, 380],
          [-800, 600, 220, 220, 380],
          [800, -560, 220, 220, 400],
          [800, 560, 220, 220, 400]
        ],
        exit: [1760, 0]
      },
      hero: { pos: [-1760, 0], hp: 120, weapon: 'training-axe', speed: 560 },
      target: { name: '林地巡逻首领', pos: [260, 0], hp: 90 },
      reward: { normal: 1, risk: 2, boss: 2 }
    },
    editorLayout: {
      schemaVersion: 1,
      cellCm: 200,
      seq: 50,
      blocks: [
        // Locked visual landmark guidance from West Entry (-8,0) to East Exit (8,0) via walkable plank bridges
        makeBlock('manual', -8, 0, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Crossroads_Camp/SM_ForestA1_PlainsGate_Frame', '入口石拱门（人工精修）', 'forest', 'block', '#7f8c7a', true),
        makeBlock('manual', -7, 0, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/SM_ForestA1_EntranceBridge', '入口木桥（引导路径）', 'forest', 'block', '#c48f52', true),
        makeBlock('manual', -6, 0, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/SM_ForestA1_PlankBridge', '林间木桥（引导路径）', 'forest', 'block', '#c48f52', true),
        makeBlock('manual', -5, 0, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/SM_ForestA1_SecondBridge', '空地衔接木桥（引导路径）', 'forest', 'block', '#c48f52', true),
        makeBlock('manual', 6, 0, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/SM_ForestA1_WoodcutterBridge', '东侧离场木桥（引导路径）', 'forest', 'block', '#c48f52', true),
        makeBlock('manual', 7, 0, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/SM_ForestA1_PlankBridge', '出口前木桥（引导路径）', 'forest', 'block', '#c48f52', true),
        makeBlock('manual', 8, 0, 1, 180, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Interactables/OutpostGate/SM_OutpostGate_Opened', '出口哨站大门（人工精修）', 'forest', 'block', '#4fd1b5', true),
        // Tactical corner cover matching scenario.map.cover (clear central clearing!)
        makeBlock('manual', -4, -3, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Interactables/Blockers/SM_Forest_Blocker_Boulder_A', '西北苔石掩体', 'forest', 'block', '#6c7c72', true),
        makeBlock('manual', -4, 3, 1, 90, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Interactables/Blockers/SM_Forest_Blocker_Boulder_A', '西南苔石掩体', 'forest', 'block', '#6c7c72', true),
        makeBlock('ai', 4, -3, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/Trees/SM_Tree_Spruce_1x1_Var1', '东北云杉树冠', 'forest', 'decor', '#387d4e', false),
        makeBlock('ai', 4, 3, 1, 90, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/Trees/SM_Tree_Spruce_1x1_Var2', '东南云杉树冠', 'forest', 'decor', '#387d4e', false),
        // Perimeter treeline & landmark hut (layer 1 / perimeter edge -> blends into background, never blocks combat)
        makeBlock('ai', -9, -6, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/BGTree/SM_FA1_BG_Tree', '外缘背景乔木', 'forest', 'decor', '#2e6340', false),
        makeBlock('ai', -5, -7, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/BGTree/SM_FA1_BG_Tree', '外缘背景乔木', 'forest', 'decor', '#2e6340', false),
        makeBlock('ai', 0, -7, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Crossroads_Camp/SM_ForestA1_CrossroadsBuilding01', '北侧林地哨塔地标', 'forest', 'block', '#8f7254', false),
        makeBlock('ai', 5, -7, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/BGTree/SM_FA1_BG_Tree', '外缘背景乔木', 'forest', 'decor', '#2e6340', false),
        makeBlock('ai', 9, -6, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/BGTree/SM_FA1_BG_Tree', '外缘背景乔木', 'forest', 'decor', '#2e6340', false),
        makeBlock('ai', -9, 6, 1, 180, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/BGTree/SM_FA1_BG_Tree', '外缘背景乔木', 'forest', 'decor', '#2e6340', false),
        makeBlock('ai', -2, 7, 1, 90, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Meshfades/SM_FallenLog', '南缘倒木', 'forest', 'decor', '#7d5c3b', false),
        makeBlock('ai', 2, 7, 1, 270, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Meshfades/SM_FallenLog_2', '南缘苔藓倒木', 'forest', 'decor', '#7d5c3b', false),
        makeBlock('ai', 9, 6, 1, 180, 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/BGTree/SM_FA1_BG_Tree', '外缘背景乔木', 'forest', 'decor', '#2e6340', false)
      ]
    },
    wavePreset: { roomSlot: 2, isRiskRoute: false, waveIdx: 1 }
  }

  // 054 · 完整丛林主题房（中央遗迹分流 + 北侧宽阔远程视野通道 + 南侧藤蔓岩石近战绕障通道）
  const JUNGLE_ROOM = {
    id: 'theme-jungle-054',
    ticket: '054',
    biome: 'jungle',
    title: '054 丛林主题房 · 蔓藤双路遗迹',
    summary: '中央遗迹坛将战场分为两条尺度与打法截然不同的接敌路线：北侧宽道适合远程拉扯与清晰视野，南侧错落岩体与滴水叶适合近战卡视野包抄。',
    themeColors: { floor: '#1b332b', grid: 'rgba(80,210,165,.14)', wall: '#284d40', cover: '#3a7a61' },
    scenario: {
      version: 1,
      seed: 5402,
      map: {
        version: 1,
        id: 'T54-JungleRuins',
        size: [4600, 3600],
        wall: [120, 520],
        cover: [
          // Central ruin sanctuary splitting arena into North (wide ranged) & South (staggered melee flanking) lanes
          [0, 0, 560, 820, 460],
          // South staggered cover blocks (melee cover & LOS break while maintaining walkable flanking passage)
          [-780, 740, 260, 260, 400],
          [780, 760, 260, 260, 400],
          // North flanking ruin pillars (leaves wide open LOS lane along y = -1050..-700)
          [-1020, -480, 220, 220, 420],
          [1020, -480, 220, 220, 420]
        ],
        exit: [1920, 0]
      },
      hero: { pos: [-1920, 0], hp: 120, weapon: 'iron-sword', speed: 560 },
      target: { name: '遗迹守卫首领', pos: [1100, 0], hp: 110 },
      reward: { normal: 1, risk: 2, boss: 2 }
    },
    editorLayout: {
      schemaVersion: 1,
      cellCm: 200,
      seq: 60,
      blocks: [
        // Central Ruin Landmark (locked manual core)
        makeBlock('manual', 0, 0, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/DeepDark/Props/Altar/SM_DD_Altar', '中央遗迹祭坛（地标核心）', 'deepdark', 'decor', '#d9a452', true),
        makeBlock('manual', -1, -1, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Interactable/Blocker/SM_Lush_Boulder', '遗迹角岩（锁定）', 'jungle', 'block', '#4d7a64', true),
        makeBlock('manual', 1, 1, 1, 90, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Interactable/Blocker/SM_Lush_Boulder', '遗迹角岩（锁定）', 'jungle', 'block', '#4d7a64', true),
        // North Wide Ranged Lane landmarks (glowing vines + lotus lilypads as walkable visual breadcrumbs)
        makeBlock('manual', -7, -5, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_LilyPadsLotus', '北道莲池路标（可通行）', 'jungle', 'decor', '#43b581', true),
        makeBlock('manual', 0, -5, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_LilyPad', '北道中段睡莲路标（可通行）', 'jungle', 'decor', '#43b581', true),
        makeBlock('manual', 7, -5, 0, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_LilyPadsLotus', '北道东侧睡莲路标（可通行）', 'jungle', 'decor', '#43b581', true),
        makeBlock('ai', -5, -2, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/DeepDark/Props/NoteblockArea/SM_DD_BigPillar', '西北遗迹石柱', 'deepdark', 'decor', '#526b6e', false),
        makeBlock('ai', 5, -2, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/DeepDark/Props/NoteblockArea/SM_DD_BigPillar', '东北遗迹石柱', 'deepdark', 'decor', '#526b6e', false),
        // South Narrow Melee Ambush Lane cover & lush canopy
        makeBlock('manual', -4, 4, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Interactable/Blocker/SM_Lush_Boulder', '南道西侧苔岩掩体', 'jungle', 'block', '#3f6e59', true),
        makeBlock('manual', 4, 4, 1, 90, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Interactable/Blocker/SM_Lush_Boulder', '南道东侧苔岩掩体', 'jungle', 'block', '#3f6e59', true),
        makeBlock('ai', -4, 4, 2, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripLeaves/SM_LushCaves_LargeDripLeaf', '南道高层巨型滴水叶', 'jungle', 'decor', '#2f9b6f', false),
        makeBlock('ai', 4, 4, 2, 180, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripLeaves/SM_LushCaves_LargeDripLeaf', '南道高层巨型滴水叶', 'jungle', 'decor', '#2f9b6f', false),
        makeBlock('ai', 0, 6, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/SporeBlossoms/SM_SporeBlossom', '南道孢子花地标', 'jungle', 'decor', '#d9719f', false),
        // Perimeter lush vines & blossoms (smooth framing with zero sharp cutoffs)
        makeBlock('ai', -10, -7, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripVines/SM_LushCaves_Glow_DripVine_Body', '外缘发光藤蔓', 'jungle', 'decor', '#67d9a7', false),
        makeBlock('ai', -4, -8, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripVines/SM_LushCaves_DripVine_Body', '北缘垂藤', 'jungle', 'decor', '#2f9b6f', false),
        makeBlock('ai', 4, -8, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_LargePink', '北缘粉簇花丛', 'jungle', 'decor', '#d678a3', false),
        makeBlock('ai', 10, -7, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripVines/SM_LushCaves_Glow_DripVine_Head', '外缘发光藤蔓', 'jungle', 'decor', '#67d9a7', false),
        makeBlock('ai', -10, 7, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushBushFlowers', '西南花灌木', 'jungle', 'decor', '#52b87c', false),
        makeBlock('ai', 10, 7, 1, 0, 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_SmallBlue_A', '东南荧光草丛', 'jungle', 'decor', '#48a4c9', false)
      ]
    },
    wavePreset: { roomSlot: 3, isRiskRoute: true, waveIdx: 2 }
  }

  const ROOMS = [FOREST_ROOM, JUNGLE_ROOM]

  function getThemeRoom(id) {
    return ROOMS.find(r => r.id === id) || null
  }

  return {
    FOREST_ROOM,
    JUNGLE_ROOM,
    ROOMS,
    getThemeRoom
  }
})
