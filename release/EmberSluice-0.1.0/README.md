# 烬渠 EmberSluice · 独立短关白盒

Whitebox/RiftLab.uproject 使用 UE 5.6.1，地图为 /Game/Mods/RiftLab/Maps/EmberSluice。36 × 28 米，入口位于西侧，穿过双闸墩，中央两块错位掩体，东侧留交战区，南侧绕行路线通向出口。Entry 为 PlayerStart；Wave、Exit 和 SideRoute 是定位点，没有绑定运行逻辑。
17 块实体的碰撞包围盒已在重载后核对。默认 35 cm 半径 Recast 从入口到三点的路径均有效，结果见 Checks。源文件 make.py 仅供空工程重建，已有地图会拒绝覆盖。运行 verify.py 可复查。地图变更后先用 UE 的 ResavePackages -BuildNavigationData 构建导航再重载。
ExperimentalIoStore 为 Windows unversioned cook 后的独立地图资源。已用 retoc to-zen --version UE5_6 转换并解出 Dungeons/Content/Mods/RiftLab/Maps/EmberSluice.umap。它不是可自行启动的游戏 Mod。未实测游戏挂载、英雄控制、相机、Zombie 导航、击杀、清场或返回。不要直接作为可玩版本安装，也不要强制切图。
