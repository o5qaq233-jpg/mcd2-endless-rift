# UE 5.6.1 原生运行《地下城 2》1.2.2.0 与 Mod 可行性实测报告

[返回知识库](../KNOWLEDGE.md) · [016 试玩环境对照](../evidence/016-runtime.md) · [003 二代索引指南](003-mcd2-index.md)

## 一、研究问题与结论

**问题**：在无法获得 Mojang 原版游戏 C++ 模块源码的情况下，能否直接利用本机已安装的《我的世界：地下城 II》v1.2.2.0 文件，在官方 Unreal Engine 5.6.1 编辑器（PIE/命令行）中直接运行原版游戏与 `NeoRune` Mod？

**结论**：
1. **不能在 UE 5.6.1 编辑器中直接运行原版《地下城 2》游戏逻辑或 `NeoRune` Mod**。这不是项目配置或路径问题，而是 5 项架构级硬阻塞共同决定的。
2. **仅静态美术资产（网格、贴图、地形几何）具备离线提取与预览可行性**，且需配套解密/导出链路，不能代替真实战斗、AI、GAS 技能、存档与手柄验收。
3. **确立的三轨分工**：
   - **RiftLab 独立试玩与三维搭建引擎（`tools/RiftLab/`）**：承担毫秒级移动碰撞、一键残血 Boss 试玩、地图/数值热更新、代码自动重载、AI 指定试玩状态、常用场景库及积木式 3D 地图编辑（`017–024`、`048–051`），与 Mod 共用 `scene.json` / `cards.json` 唯一真源。
   - **UE 5.6.1（`RiftLab.uproject` / 社区 `Dungeons-II-Mod-Kit`）**：仅作离线空间/资产预览与静态资源 Cook。
   - **本机《地下城 2》1.2.2.0 实机**：唯一具备完整原版 C++/AngelScript/Havok/Wwise 运行时的环境，承担全部真机战斗、存档隔离与手柄验收。

---

## 二、本机实测证据（2026-12-26）

### 2.1 二进制构建形态：Monolithic Shipping 单体
- 本机主程序 `Dungeons-WinGDK-Shipping.exe` 大小 **185.7 MB**，为 Windows GDK Monolithic Shipping 构建，所有原版游戏模块全部静态编译进单个可执行文件，不存在可供 Modular 形态 `UnrealEditor.exe` 加载的 Editor 模块 DLL 或符号导出。

### 2.2 专有 C++ 模块、AngelScript 运行时与商业中间件缺口
- 离线解析本机 `neoruneextended.sdk/1.2.0/tools/api/1.2.2.0.json.gz`（859 个包、18,290 类型、17,968 函数、48,947 属性），原版游戏大量依赖官方 UE 5.6.1（实测本机 `++UE5+Release-5.6`，CL 44394996）**不存在**的原生运行时与插件：

| 类别 | 模块 / 磁盘文件 | 实测规模 | 缺失影响 |
|---|---|---|---|
| 定制脚本 VM | `/Script/Angelscript`、`/Script/AngelscriptCode`；`Dungeons/Script/PrecompiledScript.Cache`（6.28 MB）、`Binds.Cache`（6.42 MB）、`Binds.Cache.Headers`（2.59 MB） | 1,405 类型、2,973 函数 | 官方 UE 5.6.1 无 UnrealEngine-Angelscript VM，无法解释执行原版脚本缓存 |
| 核心玩法 C++ | `/Script/SpicewoodGAS`（753）、`/Script/SWCoreGameplay`（566）、`/Script/Dungeons`（466）、`/Script/SpicewoodUI`（171）、`/Script/SWUIConfig`（114）、`/Script/SpicewoodLevelGimmicks`（110）、`/Script/QuestsFeature`（95）、`/Script/SWCoreGAS`（84）、`/Script/InventorySystem`（73）、`/Script/WorldLightRig`、`/Script/WorldMesh`、`/Script/WorldTiles`、`/Script/SaveSerialization`、`/Script/GlobalSave`、`/Script/MSAudioRuntime` 等 | 40+ 个 Mojang 专有模块 | 玩家、怪物、技能、背包、刷怪、光照、关卡蓝图均继承自这些 C++ 基类，编辑器加载即缺类崩溃或变空壳 |
| 闭源中间件 | `Engine/Plugins/Havok`、`/Script/AkAudio`（158）、`/Script/WwiseResourceLoader`（30） | 物理与音频全链路 | 碰撞/导航与 Wwise 音频事件无法在标准 UE 5.6.1 中复现 |

### 2.3 容器加密、Cooked Zen 资产与 UE 5.6.1 沙箱探测
- **IoStore 加密**：对本机 `Dungeons-WinGDK.ucas`（10.22 GB）/ `Dungeons-WinGDK.utoc` 运行 `retoc.exe info` 与 `retoc.exe to-legacy --version UE5_6`，实测返回 `Error: missing encryption key`（AES 加密容器）。
- **已解包目录格式**：抽检本机 `ziyuanwenjian/Dungeons/Content/.../*.uasset`（共 50,367 个主资产），前 16 字节均为 `00-00-00-00...`（Cooked Zen 包格式，非未烘焙编辑器资产）。
- **UE 5.6.1 CVar 探测**：在临时沙箱工程开启 `cook.AllowCookedDataInEditorBuilds=True` 与 `s.AllowUnversionedContentInEditor=1` 并运行 `UnrealEditor-Cmd.exe`，日志证实两项 CVar 均生效（`Set CVar [[cook.AllowCookedDataInEditorBuilds:1]]`、`[[s.AllowUnversionedContentInEditor:1]]`），但这仅能允许加载不依赖缺失原生类的常规资产，无法解决闭源 C++ 模块与 AngelScript VM 缺口。

### 2.4 NeoRune Mod 字节码绑定与社区工具印证
- `NeoRuneExtended.Sdk 1.2.0` 将 C# Mod 编译为直接引用 `/Script/SWCoreGameplay`、`/Script/InventorySystem`、`/Script/Dungeons` 等原生符号的 Blueprint 字节码（`.ucas/.utoc`），由游戏内 `BlueprintLoader` 挂载，脱离原版宿主进程不可执行。
- 只读核查 GitHub 社区 `Dokucraft/Dungeons-II-Mod-Kit`：`UE5Project/Dungeons.uproject` 为无源码的空 UE 5.6.1 资产制作/Cook 壳工程，仅用于制作替换贴图与静态资产打包进 `~mods`，未实现在 UE5 编辑器中运行原版游戏。

---

## 三、对项目路线的直接指导

- **不再投入时间尝试在 UE 5.6.1 中强行启动原版游戏/Mod**。
- **全面建设 RiftLab 独立引擎（`tools/RiftLab/`）**：零外部重型依赖、浏览器/独立窗口毫秒级启动，提供 3D/2.5D 试玩渲染、碰撞防穿墙、1 HP 残血首领、实时改墙改值、代码热重载恢复起点、AI 场景指令、常用场景库与积木式 3D 地图编辑（结合 `catalog/mcd2-scene-assets.json` 2,477 条中文地貌资产索引），同时通过 `convert.cjs` 保持与二代 Mod 的 `RiftSharedRoom.cs` 共享真源一致。
- **后续视觉增强路径（可选）**：若需在 RiftLab 3D 视图或 UE 5.6.1 中展示原版真实模型外观，在具备合法本地导出贴图/glTF 的前提下以静态美术缓存挂接，不耦合原版运行逻辑。
