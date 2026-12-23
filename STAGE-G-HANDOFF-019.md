# Stage G 交接方案 019 · 纯后台开发无限裂隙完整雏形

生成时间：2026-12-20 18:11 GMT+8  
适用对象：接手《无限裂隙》Stage G 的下一位 AI  
工作根目录：`C:/Users/juro0/Documents/ChatGPT/无限裂隙`

---

## 0. 用户最新约束（最高优先级）

1. **纯后台开发**：不要启动游戏，不要关闭游戏，不要重启游戏，不要点击游戏窗口，不要抢用户鼠标。
2. 当前游戏实例保持原样；之前已部署的是 `RiftBossProbe 0.2.4`。后续任何新版本**只构建、模拟、静态检查、归档**，不部署到当前游戏。
3. 所有实机门统一标记为“代码/模拟完成，实机待验证”。不得把模拟结果写成实机通过。
4. 只在全部后台开发完成后，才让用户进游戏做最终验证。
5. 本阶段最终目标：做出一个**完整雏形**——能进入正式游戏里的“无限裂隙”，在地图中打怪、击杀、进入下一关；不是只做局部探针。

---

## 1. 最终产品目标

做出可交给用户实机验证的《无限裂隙》完整雏形，至少包含：

- 从正式游戏的可进入路径进入“无限裂隙”流程（不允许靠猜 `OpenLevel`，除非 API 证据和安全门均已确认）。
- 6 个普通空间 + 2 个 Boss 空间的可玩循环。
- 英雄能用游戏原生攻击对怪物/Boss 造成真实伤害。
- Boss 死亡由原生死亡事件或 HP<=0 证据判定，不能把销毁当击杀。
- 召唤物、毒云等临时对象可按归属清理。
- 每关结束后进入下一关，直到完整一轮结束。
- 奖励/存档隔离：不污染用户正式背包、任务、货币、主线进度；交付前用快照/差异工具验证。
- 多轮稳定：至少三轮无异常，重复进入、战斗、过关、退出/回滚。
- 有完整离线验证链：构建、模拟、读取器、安装隔离、哈希、报告，全部通过后再等待用户实机验证。

---

## 2. 已完成事实与证据边界

### 2.1 已实机证明

- 原生 Boss 生成已通过：只请求 `SW.Mob.Witch.Type3`，ticket 回调绑定，构造/生成/清理链有效。
- HP、敌对、可选中仪表已通过：Boss 1000，英雄 100，TARGETABLE/HOSTILE=YES。
- 自动进入测试流程、后台标记采集、连续非击杀测试已通过。
- 存档定位和差异工具已建立：`stageG017/Snapshot.ps1`、`Compare.ps1`，需 pwsh7。

### 2.2 已实机排除

- `IA_KBM_PrimaryAction` 已映射、已实例化、注入事件已触发。
- 英雄和 PlayerController 都有 `InputComponent` 与 `EnhancedInputComponent`。
- 动作值类型 Boolean 与注入值匹配。
- 注入被登记（`LastInjectedActions` 命中），`TriggerEvent` 位标志出现过。
- 但绑定值 `valAny/pcValAny` 始终为 0，动画/Montage 和朝向无响应，Boss 不掉血。
- 结论：继续在 EnhancedInput 注入链路上加变量收益很低，必须转原生 GAS 入口。

证据：
- `STAGE-G-REPORT-018.md` §55–§60
- `evidence/live022-2C4B4F354B38F9582D47E680489768AF/`
- `evidence/live023-B9BFC52948040CECBBA815B13337556C/`
- `evidence/live024-CBC1B227457E17377C245EB1C8B87232/`

### 2.3 地图图片归属

- `STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/assets/Rift-Hall.png` 是原始计划中的**营地背景概念图/参考图**，不是 Stage G 实景，也不是正式《无限裂隙》当前地图截图。
- `stageG017/Whitebox/` 内有 `RiftLab.uproject` 和 `Content/Mods/RiftLab/Maps/EmberSluice.umap`，以及 `blocks.json`、`make.py`、`verify.py`、构建日志。
- 当前没有找到白盒渲染截图。
- 曾尝试 UE5.6 命令行导出白盒预览，但无渲染后端下截图 API 崩溃，游戏预览 `HighResShot` 未产出文件；用户随后要求停止所有进程启动，因此白盒预览记为“未产出”。不要把这当成已证明的地图外观。

---

## 3. 关键技术新发现：原生 GAS 入口确实存在

先前只看了 `RiftBossProbe_P.neorune.json` 的 `uses` 列表，误以为 SDK 没有激活接口。那个列表只是**当前模组已经用到的 API**，不是 SDK 全量能力。

新证据：

1. API dump：

   ```text
   C:/Users/juro0/Documents/ChatGPT/无限裂隙/.dotnet/.nuget/packages/neoruneextended.sdk/1.2.0/tools/api/1.2.2.0.json.gz
   ```

   只读检索结果中明确存在：

   - `UAbilitySystemComponent.TryActivateAbility(FGameplayAbilitySpecHandle, bool)`
   - `UAbilitySystemComponent.TryActivateAbilityByClass(TSubclassOf<UGameplayAbility>, bool)`
   - `UAbilitySystemComponent.TryActivateAbilitiesByTag(FGameplayTagContainer, bool)`
   - `UAbilitySystemBlueprintLibrary.SendGameplayEventToActor(Actor, EventTag, Payload)`
   - `USWCoreGAS.USWAbilitySystemComponent.TryActivateAbilitiesByClass(...)`
   - `USWCoreGAS.USWAbilitySystemComponent.SendSimpleGameplayEvent(FGameplayTag)`

2. 反射验证：

   ```text
   C:/Users/juro0/Documents/ChatGPT/无限裂隙/.dotnet/.nuget/packages/neoruneextended.sdk/1.2.0/ref/NeoRune.Game.dll
   ```

   已创建只读反射工具：

   ```text
   tools/ReflectNeoRuneApi/
   evidence/stageG-api-reflect-asc.log
   evidence/stageG-api-reflect-spec.log
   ```

   反射确认这些方法在 `NeoRune.Game.dll` 中可调用，并确认：

   ```text
   FGameplayAbilitySpec.Handle : FGameplayAbilitySpecHandle
   FGameplayAbilitySpecHandle.Handle : int
   ```

3. 结论：可以实现真正的原生 GAS 单次攻击，路线为：

   ```text
   枚举英雄 ActivatableAbilities.Items
   -> 按技能名/动态标签挑选近战技能
   -> 取 spec.Handle
   -> asc.TryActivateAbility(handle, false)
   -> 观察 Boss HP 下降/死亡事件
   ```

   注意：`false` 表示禁用远程激活，先在离线模拟中保守验证；不要调用 `GiveAbility`，不要改属性，不要直接扣血。

---

## 4. 当前代码状态

### 4.1 0.2.5 / 0.2.6

- `probes/RiftBossProbe-0.2.5`：只读技能枚举版本，已构建、模拟、静态检查，不部署。
- `release/RiftBossProbe-0.2.5`：已归档，不部署。
- `probes/RiftBossProbe-0.2.6`：只读技能候选选择版本，已完成并归档：
  - `FindMeleeAbility()` 只读评分，写 `RGM026_*`。
  - `Read-Input.ps1` 输出 `ability_picks.csv`。
  - Auto026 37 项通过、Reader026 9 项通过、Deploy026 3 项通过。
  - retoc 静态检查通过。
  - 不部署。

### 4.2 0.2.7：原生 GAS 攻击版本，半完成

目录已从 0.2.6 复制并替换版本号：

```text
probes/RiftBossProbe-0.2.7/
release/RiftBossProbe-0.2.7/
tests/Auto027.ps1
tests/Reader027.ps1
tests/Deploy027.ps1
```

已经做的修改：

- `ModActor.cs`：
  - 增加 `FGameplayAbilitySpecHandle meleeHandle;`
  - `FindMeleeAbility()` 记录 `spec.Handle`
  - `StrikeTick()` 已把 EnhancedInput 注入替换为：

    ```csharp
    bool activated = asc.TryActivateAbility(meleeHandle, false);
    ```

  - 新增只读激活标记 `RGN027_<session>_<round>_<0|1>_<name>.png`
  - 若激活失败，只记录 `activate-failed`，不把 `sent` 置真。

- `tests/Auto027.ps1`：
  - 增加 `FGameplayAbilitySpecHandle`、`Handle` 字段、`TryActivateAbility` 桩。
  - 断言改为原生激活路径：无注入、无绑定值、但动画开始且激活调用一次。
  - 增加 `RGN027` 激活标记断言。

- `release/RiftBossProbe-0.2.7/Read-Input.ps1`：
  - 增加 `ability_activations.csv` 解析 `RGN027_*`。

尚未完成（接手者第一步）：

1. 更新 `release/RiftBossProbe-0.2.7/README.md`，当前内容还是 0.2.6 的“无激活入口”描述。
2. 更新 `tests/Reader027.ps1`：
   - 输入诊断断言从 `TrigMask=1/ValAny=1/InjAny=1` 改为 `0/0/0`。
   - 增加 `ability_activations.csv` 断言。
   - 检查是否有遗留 `026` 文案。
3. 构建 0.2.7，修复编译错误，直到 0 error。
4. 跑 Auto027、Reader027、Deploy027。
5. 重新生成 payload 哈希、更新 `Install.ps1`、生成 `SHA256SUMS.txt`。
6. retoc 解包静态检查，确认包含 `TryActivateAbility`/`RGN027_`，不含 `OpenLevel`/`SendInput`/`SetNumericAttributeBase`/`GiveAbility`/`CopyToClipboard`。
7. 写入 `STAGE-G-REPORT-018.md` §63。
8. **仍然不部署**。

---

## 5. 安全红线（不可放宽）

1. 不重复开发已有探针；继承 0.1.8 / 0.2.4 / 0.2.6 / 0.2.7。
2. 不重扫 15GB 游戏资源；需要 API 时读已知 dump 和反射工具。
3. 不猜 `SW.Mob.Boss.*`；沿用已实机证明的 `SW.Mob.Witch.Type3`。
4. 未经明确证据不调用 `OpenLevel` 或任务写接口。
5. 不把 Boss 销毁当真实击杀；必须有 HP<=0 或原生死亡事件。
6. 不把三轮清理当三轮击杀。
7. 不删除无法证明归属的召唤物/毒云。
8. 不为通过测试取消 guard。
9. 不调用 `GiveAbility`，不永久改属性，不写游戏存档/背包/任务/货币。
10. 连续三次同因失败必须停止，查先例、改变量、做最小实验。
11. 不启动游戏，不关闭游戏，不点击游戏窗口。
12. 每次实验写回报告。

---

## 6. 推荐开发顺序

### 阶段 A：完成 0.2.7 原生单次攻击探针

目标：证明代码侧能用 `TryActivateAbility` 调用选中技能，并保持全部 guard。

完成条件：

- 构建 0 error。
- Auto027/Reader027/Deploy027 全通过。
- retoc 安全字符串检查通过。
- 报告 §63 写完。
- 不部署。

### 阶段 B：0.2.8 单次真实掉血判定

在 0.2.7 基础上增加：

- 原生激活返回值标记。
- Boss HP 两次下降观测保留。
- 死亡监听保持独立，不把 `K2_DestroyActor` 当击杀。
- 若激活成功但 HP 不掉，记录为“激活成功但未命中”，不要强行判失败或放宽条件。

### 阶段 C：召唤物与毒云归属

- 使用 ticket/instigator/生成回调建立归属链。
- 只清理当前 ticket 可证明归属的对象。
- 毒云效果通过 `GetActiveEffects` + 类显示名追踪，只记录新增类，不驱散未知效果。
- 房间结束时清理，+1 秒复查，4 秒隔离。

### 阶段 D：杀敌与过关状态机

- 原生死亡事件或 HP<=0 判定 Boss 死亡。
- 普通怪、Boss 分开判定。
- 过关后进入下一空间；不得用 `OpenLevel` 除非 API dump + 安全门确认。
- 状态机保持：Detecting → Preflight → SpawnRequest → Observing → Auditing → Quarantine → Completed/Halted。

### 阶段 E：6+2 空间内容

- 先复用/扩展 `stageG017/Whitebox/RiftLab.uproject` 与 `EmberSluice.umap`。
- 以 `blocks.json` 为布局源，生成 6 普通 + 2 Boss 的白盒数据。
- 构建、导航、cook、pak/ucas/utoc 全离线通过。
- 输出布局示意或 UE 导出图，但不启动游戏。

### 阶段 F：正式接入无限裂隙

- 查 StageF 研究中的场景切换选项：
  - `STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageF-scene-transition-options.md`
  - `takeover/research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz`
- 只允许使用已确认可绑定的入口。
- 接入前提供“进入/退出/回滚”纯代码路径和快照对比。
- 最终交付给用户时，说明需要用户实机验证的具体步骤，但不要求用户现在操作。

---

## 7. 常用命令与路径

工作目录：

```text
C:/Users/juro0/Documents/ChatGPT/无限裂隙
```

.NET10 构建环境（PowerShell）：

```powershell
$env:DOTNET_ROOT='C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\dotnet10'
$env:DOTNET_ROOT_X64=$env:DOTNET_ROOT
$env:DOTNET_HOST_PATH="$env:DOTNET_ROOT\dotnet.exe"
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:NUGET_PACKAGES='C:\Users\juro0\.nuget\packages'
& "$env:DOTNET_ROOT\dotnet.exe" build .\probes\RiftBossProbe-0.2.7\RiftBossProbe.csproj -c Release "-p:RestoreSources=C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\neorune"
```

测试：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tests\Auto027.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tests\Reader027.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tests\Deploy027.ps1
```

API 反射：

```powershell
$dll='C:\Users\juro0\Documents\ChatGPT\无限裂隙\.dotnet\.nuget\packages\neoruneextended.sdk\1.2.0\ref\NeoRune.Game.dll'
$tool='C:\Users\juro0\Documents\ChatGPT\无限裂隙\tools\ReflectNeoRuneApi\bin\Release\net10.0\ReflectNeoRuneApi.dll'
& "$env:DOTNET_ROOT\dotnet.exe" $tool $dll 'AbilitySystemComponent'
& "$env:DOTNET_ROOT\dotnet.exe" $tool $dll 'GameplayAbilitySpec'
```

报告：

```text
STAGE-G-REPORT-018.md
```

当前已写到 §62；0.2.7 完成后写 §63。

---

## 8. 复制给下一位 AI 的提示词

> 请接手《无限裂隙》Stage G，先读取 `C:/Users/juro0/Documents/ChatGPT/无限裂隙/STAGE-G-HANDOFF-019.md`、`STAGE-G-REPORT-018.md` §55–§62，以及 `release/RiftBossProbe-0.2.6/README.md`。
>
> 当前是纯后台开发：不要启动游戏、不要关闭/重启游戏、不要点击游戏窗口、不要部署任何新版本到当前游戏。所有实机门标为“代码/模拟完成，实机待验证”，只在全部完成后让用户进游戏验证。
>
> 先完成 0.2.7：目录已建好，原生 `TryActivateAbility` 代码已部分写入，但 README、Reader027 断言、构建、测试、哈希、retoc 和报告还没完成。按交接文档阶段 A 收尾，仍不部署。
>
> 关键新事实：`NeoRune.Game.dll` 和 1.2.2.0 API dump 明确存在 `TryActivateAbility`、`TryActivateAbilityByClass`、`TryActivateAbilitiesByTag`、`SendSimpleGameplayEvent`，`FGameplayAbilitySpec.Handle` 也存在。证据在 `evidence/stageG-api-reflect-asc.log` 和 `stageG-api-reflect-spec.log`。不要只看 `RiftBossProbe_P.neorune.json` 的 uses 列表，它只是当前模组已用 API，不是 SDK 全量。
>
> 最终目标是做出能进入“无限裂隙”、打怪、Boss 击杀、召唤物清理、过关到下一关、6 普通+2 Boss 空间、奖励/存档隔离、多轮稳定的完整雏形。按顺序推进 0.2.7→0.2.8→召唤物/毒云→过关状态机→6+2 白盒→正式接入。不得放宽安全门，不得把模拟写成实机通过。每次实验写回 `STAGE-G-REPORT-018.md`。全部后台验证完成后，才告诉用户可以进游戏做最终验证。
