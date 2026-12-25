# 003 · 建立二代接口与资产索引

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#知识库) · [开发约束](../ROADMAP.md#开发约束)

- 模块　A · 游戏研究与知识库
- Priority　P0
- Model　A1 / Antigravity · Gemini 4 Neon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合跨模块分析、运行环境设计与三维视觉验证
- Status　done
- 负责人　Antigravity
- 验证　离线核查
- Blocked by　None

## 交付目标

对可访问的 1.2.2.0 SDK、绑定和资产目录进行可重复的本地扫描。

## 验收标准

- [x] 同一输入重复生成稳定标识，报告成功、缺失和未识别数量。
- [x] 用刷怪、背包、光照各一个例子定位类型、接口和相关资产。
- [x] 区分仅有名称、接口可调用及实机验证，更新版本可输出差异。

## 验证与交接

用可复现样例记录输入、结果与局限。不得因静态检查通过而宣称真实游戏行为已验证。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`node tools/Mcd2Index/test-index.mjs`（MCD2 1.2.2.0 / NeoRuneExtended.Sdk 1.2.0，对照 1.1.2.0 / NeoRune.Sdk 1.0.0），详见 [索引指南](../research/003-mcd2-index.md) 与 [验证证据](../evidence/003-game-index.md)
- 变更和验证证据　新增 `tools/Mcd2Index/` 离线扫描与版本比对工具及 `catalog/` 脱敏清单/三域样例/差异报告；扫描 18,290 反射类型、17,968 函数、48,947 属性与 50,367 主资产（检出 2 个缺失主文件的孤立 `.ubulk`、4 个 `.ushaderbytecode`），两轮重复扫描哈希一致（`e66d5b19...`），真实跨版本 `1.1.2.0→1.2.2.0` 与模拟资产增删 diff 全通过。
- 玩家反馈、风险及知识库更新　本单仅离线核查，未提升未实机项级别；顺带发现 `ModActor.cs` 刷怪音效路径 `SpiceWood` 与磁盘规范 `Spicewood` 大小写不一致（交 064 核查）。已更新 `KNOWLEDGE.md`，可解锁 050（与 002 共同解锁 004）。
