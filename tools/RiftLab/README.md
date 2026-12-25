# RiftLab 一号房实验台

双击 [index.html](index.html) 即可在本地打开。WASD 移动，R 重置。蓝点表示玩家，金点表示目标。滑杆能改动远侧掩体的位置和目标生命。此版本没有攻击、怪物 AI、存档、自动代码重载和三维编辑。无需启动二代。

## 给接手者

- 以 [scene.json](scene.json) 为场景源。坐标相对地板中心，单位为厘米。盒体顺序为中心 X、中心 Y、宽、深、高。改动后运行 `node tools/RiftLab/convert.cjs`，输出 scene.js 和模组的 RiftSharedRoom.cs。检查固定样本时使用 --check。
- 以 [cards.json](cards.json) 为卡池源。修改后运行 `node tools/RiftLab/cards.cjs` 生成 RiftCardPool.cs。各池首项为首轮保底装备卡，效果跟随标识。
- 运行 `node tools/RiftLab/bench.cjs` 测模型，再运行 `node tools/RiftLab/view-test.cjs` 以模拟文档检查页面脚本的移动、改墙、改血量和重置。后者不检查真实渲染。
- 模组回归用 [Auto046.ps1](../../tests/Auto046.ps1)。[两端基准](../../.scratch/endless-rift-roadmap/evidence/016-runtime.md) 与 [共享数据验证](../../.scratch/endless-rift-roadmap/evidence/046-validation.md) 记录了测试范围和限制。
