# 004 · 两代知识库中文需求检索指南

[工单 004](../issues/004-knowledge-search.md) · [验证证据](../evidence/004-knowledge-search.md) · [条目源](../catalog/knowledge-entries.json) · [检索索引](../catalog/knowledge-index.json) · [知识库入口](../KNOWLEDGE.md) · [当前规则](../ROADMAP.md)

## 一、交付物与数据流

本单让新接手的 AI 从中文问题直接查到功能、证据与限制，并把两代（含 Mod）重名结果按游戏代际分开。全部离线执行、零第三方依赖，不启动游戏、不读写存档。

| 文件 | 作用 |
|---|---|
| `tools/KnowledgeSearch/knowledge.mjs` | Node.js 18+ ESM 命令行：`build` 重建索引、`search` 中文查询、`show` 单条查看、`check` 校验 |
| `tools/KnowledgeSearch/test-search.mjs` | 自动化验证套件（6 组断言，见第五节） |
| `.scratch/endless-rift-roadmap/catalog/knowledge-entries.json` | **人工核实维护的条目源**（唯一事实来源）：25 条，一代 9 / 二代 11 / Mod 5 |
| `.scratch/endless-rift-roadmap/catalog/knowledge-index.json` | `build` 生成的确定性索引：倒排词表 `terms`、条目快照、统计与 `contentHash` |

```
catalog/knowledge-entries.json（条目源，人工维护）
  └─ build ──> catalog/knowledge-index.json（确定性产物，禁止手改）
        └─ search <中文词> ──> 按代际分组输出：定位方式 / 失败路线 / 验证状态 / 可复用案例 / 出处 / 版本
  └─ check ──> schema + 引用有效性（出处文件与行号、工单编号、稳定标识）+ 索引同步性
```

## 二、常用命令（在仓库根目录执行，Node.js 18+）

```sh
# 1. 重建索引（先做引用校验；存在失效引用时拒绝写出索引并返回非零退出码）
node tools/KnowledgeSearch/knowledge.mjs build

# 2. 按中文需求查询（文本输出按代际分组；--json 输出结构化结果）
node tools/KnowledgeSearch/knowledge.mjs search 掉落
node tools/KnowledgeSearch/knowledge.mjs search 回城 --json
node tools/KnowledgeSearch/knowledge.mjs search 绕墙 --gen mod
node tools/KnowledgeSearch/knowledge.mjs search 掉落 --limit 5

# 3. 查看单条
node tools/KnowledgeSearch/knowledge.mjs show mcd2.loot.native-drops-isolation

# 4. 只读校验（schema、引用、索引与条目源是否同步；不写文件）
node tools/KnowledgeSearch/knowledge.mjs check

# 5. 一键自动化验证（含新增记录重建、索引过期、失效引用与隐私断言）
node tools/KnowledgeSearch/test-search.mjs
```

`build` 与 `check` 均支持 `--entries <path>` 与 `--out/--index <path>`，用于临时副本或测试沙箱；默认路径按脚本位置定位仓库根。

## 三、条目字段与取值约定

每个条目在条目源里必须包含以下字段（`check` 逐项校验，缺失即报错）：

| 字段 | 含义 | 约定 |
|---|---|---|
| `id` | 稳定标识 | `代际.主题.子题`，如 `mcd1.tower.mob-drops`、`mcd2.nav.navmesh-bounds`、`mod.return.blank-world`；全库唯一 |
| `generation` | 游戏代际 | `mcd1`（一代 The Tower）/ `mcd2`（二代 1.2.2.0 本体与接口）/ `mod`（RiftBossProbe 0.4.x 当前 Mod 实现） |
| `title` / `demand` / `aliases` | 标题、主中文需求词与别名 | 查询命中主词与别名；重名主题（掉落、回城、绿宝石、装备等）在两代各建独立条目 |
| `game` / `version` | 游戏与版本 | 版本必填，如 `1.12.0.0–1.17.0.0`、`1.2.2.0（NeoRuneExtended.Sdk 1.2.0）`、`0.4.6（当前测试版 0.4.5）` |
| `locator` | **定位方式** | `type` ∈ `文献核查` / `离线索引` / `源码检查` / `离线仿真` / `实机遥测`；`how` 写具体入口（文档章节、稳定 ID、源码符号） |
| `failureRoutes` | **失败路线** | 非空数组：已知失败案例、踩坑、不可行路径、证据空白/文档冲突 |
| `verification` | **验证状态** | `status` ∈ `实机已验证` / `离线核查·已证实` / `离线核查·待实机` / `留空待证`；`level` ∈ `live_verified` / `binding_callable` / `name_only` / `n/a`；`note` 写依据与边界 |
| `reusableCases` | **可复用案例** | 非空数组：关联工单、源码文件、证据或回归样本 |
| `sources` | 出处 | 仓库根相对路径，可带 `#L起-L止`；`check` 校验路径存在、行号不越界、区间非空、禁止绝对路径与 `..` |
| `ticketRefs` | 关联工单 | 三位编号，`check` 校验 `issues/<编号>-*.md` 存在 |
| `stableIds` | 二代稳定标识 | 仅引用 `catalog/mcd2-1.2.2.0-examples.json` 或 `mcd2-evidence-overlay.json` 中真实存在的 `mcd2:type/func/prop/sdk/asset`；一代与 Mod 条目为空数组 |

`verification.level` 与 003 的三级证据分级一一对应；一代文献条目与 Mod 条目无该分级时填 `n/a`，并在 `note` 写来源可信度（官方 / 社区 / 逆向派生）或离线仿真状态。**不得把离线核查写成实机验证**：当前 25 条中仅 2 条为 `实机已验证`（刷怪子系统、背包快照），13 条为 `离线核查·待实机`，1 条为 `留空待证`。

## 四、检索与评分规则

1. 归一化：去首尾空白并转小写（中文不受影响）。
2. 打分：`demand` 精确命中 +120；别名精确命中 +80；别名部分互含（长度 ≥ 2）+30；标题包含 +20；其余字段（游戏/版本/定位说明/验证说明/失败路线/可复用案例/id）包含 +5。
3. 信噪比规则：当存在直接命中（最高分 ≥ 80）时，只保留标题级及以上命中（≥ 20），过滤正文顺带提及的弱命中；没有直接命中时保留全部正文命中。
4. 排序：分数降序，同分按条目源顺序；`--gen` 可按代际过滤，`--limit` 截断。
5. 输出：文本模式按 `generations` 顺序分组（一代 → 二代 → Mod），每条显式打印 `游戏 / 版本`、`定位方式`、`失败路线`、`验证状态`、`可复用案例`、`出处`、`关联工单` 与 `稳定标识`；`--json` 输出 `{query,total,groups:[{generation,label,short,count,results:[{entry,score,hits}]}]}`。
6. 索引 `terms` 记录 `demand + aliases` 归一化词到条目 id 的倒排；`contentHash = sha256(stableJson({generations, entries}))`，`check` 用重新构建的完整 JSON 与磁盘索引逐字节比对以发现过期或手改。

### 验收样例的实际结果（MCD2 1.2.2.0 / Mod 0.4.6，2026-12-26）

| 查询 | 命中分组 | 代表条目 |
|---|---|---|
| `掉落` | 一代 1 条 + 二代 1 条 | `mcd1.tower.mob-drops`（一代高塔怪物掉落）、`mcd2.loot.native-drops-isolation`（二代原版怪物掉落隔离） |
| `回城` | 一代 1 条 + 二代 1 条 + Mod 1 条 | `mcd1.tower.exit-suspend`（退塔挂起）、`mcd2.dimension.killzone-return`（坠落重生与安全点）、`mod.return.blank-world`（0.4.6 回城空白修复） |
| `绕墙` | 二代 1 条 + Mod 1 条 | `mcd2.nav.navmesh-bounds`（导航体/撞墙根因）、`mod.nav.pathfinding`（绕角兜底与交还原版 StateTree） |

## 五、新增记录、重建与失效引用检测

1. 在 `catalog/knowledge-entries.json` 的 `entries` 中追加一条记录：复制同类条目改写 `id/title/demand/aliases/locator/failureRoutes/verification/reusableCases/sources/ticketRefs/stableIds`，确保 `sources` 指向仓库内真实文件与行号。
2. 运行 `node tools/KnowledgeSearch/knowledge.mjs build`：先全量校验，通过才写出新索引；存在失效引用时打印 JSON 错误列表并返回退出码 1，不写出索引。
3. 运行 `node tools/KnowledgeSearch/knowledge.mjs check`：确认 `indexStatus: "ok"` 与 `errorCount: 0`。
4. 运行 `node tools/KnowledgeSearch/test-search.mjs` 回归。

`test-search.mjs` 的 6 组断言（全部通过，见 [验证证据](../evidence/004-knowledge-search.md)）：

1. 默认条目源与索引同步，`check` 通过（25 条）。
2. 三个验收查询命中预期条目并按代际分组（掉落：一代+二代；回城：一代+二代+Mod；绕墙：二代+Mod）。
3. 每条结果带定位方式、失败路线、验证状态、可复用案例、出处与版本。
4. 临时副本新增 `mod.tmp.added` 后 `build` 成功、`search 临时测试词` 可查到、重建索引 `check` 通过；不重建时 `check` 判索引过期（`indexStatus: "stale"`）。
5. 临时坏条目 `mod.tmp.broken` 的坏路径、越界行号、不存在稳定标识、不存在工单均被 `check` 报出；`build` 拒绝写出索引文件。
6. 入库 JSON 不含本机用户名与绝对用户路径。

## 六、局限与后续

- 本单只做离线检索与引用校验，不产生任何新的实机结论；条目里的「实机已验证」沿用 003 覆写表，其余均为离线核查或待实机。
- 条目是人工核实录入的摘要，不是全文搜索：未覆盖主题需按第三节格式补充；正文级召回只做子串匹配，不做中文分词或同义词扩展（别名需显式登记）。
- 一代条目来源为文献核查（官方 + 社区 + 逆向派生），7 处证据空白单列为 `mcd1.tower.evidence-gaps`（状态 `留空待证`），不得在后续工单当作已证实事实引用。
- 关联问题：`ModActor.cs` 刷怪音效路径 `SpiceWood` 大小写与磁盘规范不一致（已记 064）；008 原版掉落隔离仍待认领与实机。
