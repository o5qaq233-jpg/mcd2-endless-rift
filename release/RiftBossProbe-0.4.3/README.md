# Endless Rift 0.4.3 (RiftBossProbe)

1. 根治 0.4.2 实机未进白模、装备未换、怪打一下就消失的连锁 Bug：彻底放弃外部 UE5.6 烘焙 .umap，改用 RiftArenaBuilder 在运行时直接用游戏自带 /Engine/BasicShapes/Cube.Cube + 原生石块/红石材质动态拼装 8 个不同布局的平坦白模房间（100% 稳定加载），同步稳定触发 RiftArmory 实体换装，并在 llowMultiRun 下彻底屏蔽旧探针 hero-drop 清怪。
2. 全面优化 Mod UI 交互排版：开局选装改为 **5 张横向方块流派卡牌**（从左到右排列）；过关选卡改为 **3 张横向强化卡 + 2 张并排裂隙门卡**（选完即锁定隐藏）；顶部 HUD 精简为 3 行清爽中文战术条。
