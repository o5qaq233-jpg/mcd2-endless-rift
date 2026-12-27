// Auto-generated from tools/RiftLab/scenarios.json by build-asset-palette.mjs
const RIFT_SCENARIO_LIBRARY = {
  "schemaVersion": 1,
  "scenarios": [
    {
      "id": "boss-last-hit",
      "title": "最后一击（1 HP 残血首领）",
      "category": "018 首领验收",
      "precondition": "玩家位于首领正前方 210cm 处，手持训练战斧（伤害 25），面前是仅剩 1 点生命的模拟首领。",
      "actions": "按空格或左键挥砍一次；可先背对挥砍验证挥空不扣血，再正面挥砍并连按验证只结算一次；按 R 立刻重置再试。",
      "expected": "挥空不扣血；正面命中触发唯一一次死亡结算（settlementCount=1），连续攻击不重复触发；按 R 秒回 1 HP。",
      "scenario": {
        "version": 1,
        "seed": 4618,
        "map": {
          "version": 1,
          "id": "R1-EmberGate",
          "size": [3600, 2800],
          "wall": [120, 520],
          "cover": [
            [-950, -540, 200, 200, 440],
            [-950, 540, 200, 200, 440],
            [700, 0, 220, 460, 420]
          ],
          "exit": [1480, 0]
        },
        "hero": { "pos": [-210, 0], "hp": 100, "weapon": "training-axe", "speed": 560 },
        "target": { "name": "残血裂隙首领", "pos": [0, 0], "hp": 1 },
        "reward": { "normal": 1, "risk": 2, "boss": 2 }
      }
    },
    {
      "id": "wall-hug-slide",
      "title": "贴墙移动与窄道碰撞",
      "category": "017 碰撞验收",
      "precondition": "玩家出生在北墙与左掩体之间窄缝附近，检验贴墙滑动与防穿墙。",
      "actions": "按住 W+D / A+W 沿围墙与石柱斜向滑行，再拖动掩体偏移验证热更新与自动挤出；按 R 回到出生点。",
      "expected": "角色绝不穿出围墙或进入掩体内部，单轴贴墙可平滑滑动，重置后精确恢复出生点与朝向。",
      "scenario": {
        "version": 1,
        "seed": 4617,
        "map": {
          "version": 1,
          "id": "R1-EmberGate",
          "size": [3600, 2800],
          "wall": [120, 520],
          "cover": [
            [-950, -540, 200, 200, 440],
            [-950, 540, 200, 200, 440],
            [700, 0, 220, 460, 420]
          ],
          "exit": [1480, 0]
        },
        "hero": { "pos": [-1620, -1180], "hp": 100, "weapon": "iron-sword", "speed": 560 },
        "target": { "name": "演武木桩", "pos": [0, 0], "hp": 100 },
        "reward": { "normal": 1, "risk": 2, "boss": 2 }
      }
    },
    {
      "id": "weapon-damage-compare",
      "title": "武器伤害对比（120 HP 标靶）",
      "category": "019 数值热调",
      "precondition": "玩家面前是 120 点生命的高血标靶，初始持精铁长剑（18 伤），可实时切换训练战斧（25）/ 重击战锤（55）或改伤害值。",
      "actions": "先挥砍一次观察扣血 18，再切换重击战锤或把伤害改为 60，再次挥砍确认下一次攻击即按新值计算。",
      "expected": "无需重开窗口，切换武器或改伤害后下一次攻击立即生效，事件流与版本号同步递增，按 R 恢复 120 HP。",
      "scenario": {
        "version": 1,
        "seed": 4624,
        "map": {
          "version": 1,
          "id": "R1-EmberGate",
          "size": [3600, 2800],
          "wall": [120, 520],
          "cover": [
            [-950, -540, 200, 200, 440],
            [-950, 540, 200, 200, 440],
            [700, 0, 220, 460, 420]
          ],
          "exit": [1480, 0]
        },
        "hero": { "pos": [-220, 0], "hp": 100, "weapon": "iron-sword", "speed": 560 },
        "target": { "name": "高血量测试靶", "pos": [0, 0], "hp": 120 },
        "reward": { "normal": 1, "risk": 2, "boss": 2 }
      }
    },
    {
      "id": "r1-entry-default",
      "title": "一号房余烬之门标准起点",
      "category": "021 共享真源",
      "precondition": "与 tools/RiftLab/scene.json 完全一致的一号房几何、出生点（-1480, 0）与三块掩体。",
      "actions": "从西侧入口移动绕过掩体至房间中心，或切入积木编辑模式微调布局。",
      "expected": "与二代 Mod RiftSharedRoom.cs 几何完全一致。",
      "scenario": {
        "version": 1,
        "seed": 4617,
        "map": {
          "version": 1,
          "id": "R1-EmberGate",
          "size": [3600, 2800],
          "wall": [120, 520],
          "cover": [
            [-950, -540, 200, 200, 440],
            [-950, 540, 200, 200, 440],
            [700, 0, 220, 460, 420]
          ],
          "exit": [1480, 0]
        },
        "hero": { "pos": [-1480, 0], "hp": 100, "weapon": "training-axe", "speed": 560 },
        "target": { "name": "裂隙残影", "pos": [0, 0], "hp": 1 },
        "reward": { "normal": 1, "risk": 2, "boss": 2 }
      }
    },
    {
      "id": "theme-forest-053",
      "title": "053 森林主题房 · 古道林间空地",
      "category": "053 主题房",
      "precondition": "4200x3200 林地空地，西入口木桥直引中央战斗区，东侧哨站拱门清晰指向出口，四角苔石与云杉掩体不遮挡中庭。",
      "actions": "切换「实战引擎 v2」测试林地波次与绕柱走位，或切入「3D 积木编辑」检验人工锁定桥梁与 AI 周边森林合并。",
      "expected": "入口到出口视觉引导明确、中央战区无遮挡、20 个 1.2.2.0 实证资产均可放置且通过通路校验。",
      "scenario": {
        "version": 1,
        "seed": 5301,
        "map": {
          "version": 1,
          "id": "T53-ForestGlade",
          "size": [4200, 3200],
          "wall": [120, 520],
          "cover": [
            [-800, -600, 220, 220, 380],
            [-800, 600, 220, 220, 380],
            [800, -560, 220, 220, 400],
            [800, 560, 220, 220, 400]
          ],
          "exit": [1760, 0]
        },
        "hero": { "pos": [-1760, 0], "hp": 120, "weapon": "training-axe", "speed": 560 },
        "target": { "name": "林地巡逻首领", "pos": [260, 0], "hp": 90 },
        "reward": { "normal": 1, "risk": 2, "boss": 2 }
      }
    },
    {
      "id": "theme-jungle-054",
      "title": "054 丛林主题房 · 蔓藤双路遗迹",
      "category": "054 主题房",
      "precondition": "4600x3600 丛林遗迹，中央祭坛分流为北侧宽阔远程视野通道与南侧苔岩近战包抄通道。",
      "actions": "切入「实战引擎 v2」分别沿北道拉扯射箭、沿南道卡视野绕障近战，或测试锁定的中央祭坛防 AI 覆盖。",
      "expected": "两条独立接敌路线均可达，北道视线通畅而中线受遗迹阻挡，近战敌人可绕障包抄。",
      "scenario": {
        "version": 1,
        "seed": 5402,
        "map": {
          "version": 1,
          "id": "T54-JungleRuins",
          "size": [4600, 3600],
          "wall": [120, 520],
          "cover": [
            [0, 0, 560, 820, 460],
            [-780, 740, 260, 260, 400],
            [780, 760, 260, 260, 400],
            [-1020, -480, 220, 220, 420],
            [1020, -480, 220, 220, 420]
          ],
          "exit": [1920, 0]
        },
        "hero": { "pos": [-1920, 0], "hp": 120, "weapon": "iron-sword", "speed": 560 },
        "target": { "name": "遗迹守卫首领", "pos": [1100, 0], "hp": 110 },
        "reward": { "normal": 1, "risk": 2, "boss": 2 }
      }
    }
  ]
};
if (typeof module !== 'undefined') module.exports = RIFT_SCENARIO_LIBRARY;
