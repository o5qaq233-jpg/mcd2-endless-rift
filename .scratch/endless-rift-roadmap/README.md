# 无尽裂隙 · 本地工单中心

[仓库首页](../../README.md) · [看板](TASKBOARD.md) · [依赖](DEPENDENCIES.md) · [路线与约束](ROADMAP.md) · [模型](MODEL-ROUTING.md) · [资料库入口](KNOWLEDGE.md)

这里是各平台共用的项目记录。工单原文在 [issues](issues/)，本地可直接阅读，通过 Git 同步。无需创建同名 GitHub Issues。

## 认领和交接

- 开始前检查最新 main 与本机工作目录的差异。已有本地工作时保留原内容，避免覆盖尚未提交的版本。
- 先读看板和依赖表。只有前置全部为 done、负责人为待认领且状态为 ready-for-agent 的任务可认领。无工单依赖仍需具备相应版本和环境。
- 修改工单的 Status 和负责人，保留字段后的全角空格。同步认领结果后再由一位执行者开展工作。分支并行时留意同一源码文件的交叉改动。
- 进行中用 in-progress，需玩家测试用 playtest，待复核用 review，暂缓用 paused。完成全部验收后勾选复选框，填上版本、证据与反馈，再设为 done。未具备真机证据时保留待验状态。
- 等待玩家时给出准备好的目标、最少操作和预期结果。示例为“已准备 1 点生命首领，请挥砍一次，观察是否只结算一次”。收到反馈后再调整。
- 变更依赖时沿用“编号 标题”的相对链接格式，以顿号分隔。前置编号必须小于本单编号。无前置写 None。

## 刷新和自检

在仓库根目录用 Node.js 18 或更高版本执行。阅读 Markdown 无需安装工具。

```sh
node .scratch/endless-rift-roadmap/refresh.mjs
node .scratch/endless-rift-roadmap/refresh.mjs --check
```

第一条从工单生成看板与依赖表，第二条只读检查编号、依赖、模型和生成结果。一起同步工单和两张表。手工修改生成的表格会在刷新时被覆盖。

## 可复制给其他 AI 的开工指令

> 在当前仓库读 README.md 和 .scratch/endless-rift-roadmap/README.md。核对实际版本，按 TASKBOARD.md 找到我指定的编号。检查 Blocked by 与负责人，按 ROADMAP.md 和该单验收目标工作。返回变更范围、复现步骤、实际证据和待验证项，更新工单并刷新看板。
