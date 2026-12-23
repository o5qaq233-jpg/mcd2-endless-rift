# Stage G · 0.1.8 实验报告
## 41 · 0.1.6 追加实机证据
在首个 COMPLETED 后出现第二会话 4245de814c6d67b6a936f5957df8e6db。第一轮结束 HeroLast 80.249329，目标复查 invalid，+2519ms 降至 76.259293，post-audit-drop 停止。证据 evidence/live016-closed/events.csv。门槛有效，不能断言伤害来源或残留已清。
## 42 · 存档对照
经用户允许正常关闭本次进程，返回 True。post016 含 38 文件，副本恢复哈希一致。对两个角色逐字段比较：1 级离线角色仅 7 个 ShownHints.Count、GameDataUpdated 变化，10 级角色字节相同。全局 Data 哈希相同。证据 evidence/stageG-compare016.log、stageG-save016-post.log；工具 stageG018/Compare.ps1。未实际击杀、未覆盖正式存档，S 未过。
## 43 · 单次测试设计
本机 IA_Gamepad_MeleeAttack.uasset 对应 Input_MeleeAttack。区别于 IA_KBM_PrimaryAction 的复合交互，选择独立近战动作。只经游戏 EnhancedInput 发出一帧，不操作系统设备、不改伤害。先验证一次常规命中，再考虑强化。单次请求不等于生效，也不等于实际鼠标左键证据。
## 44 · 0.1.8 构建 01
假设：EnhancedInput 具体子系统暴露 InjectInputForAction。结果 CS1061。1.2.2.0 dump 除接口外有 AngelscriptEnhancedInput 静态转接器。证据 evidence/stageG-build018-1.log。改用相同动作的静态转接器验证。
## 45 · 0.1.8 构建 02
AngelscriptEnhancedInput 内部转接编译成功，38 警告、0 错误。只请求一次普通近战，要求英雄 HP≥75、Boss HP≥950、两帧有效、正前方且两米半内、可选中和敌对、角色近战倍率≤1.05。RG018_single_used.png 防止同一环境重复生成。没有操作鼠标或直接扣血。22 项模拟通过，含单次动作、两帧低血量、上下文和已用标记保护。evidence/stageG-build018-2.log、stageG-auto018-1.log、stageG-deploy018.log。测试样本不是实机证据。
## 46 · 实机交接快照
16:13:48 以最小化方式启动一次，Dungeons 51220 / Shipping 7640。Stage-A、BlueprintLoader 保留，已安装 0.1.8 和只读门探针 0.1.0，安装和 Verify 记录 evidence/stageG-switch018.log。RG018 标记启动前不存在。最新 Trail 为 start Menu_Spicewood。用户允许确认标题后短暂激活并按一次 Enter，不动鼠标；Computer Use 未获工具授权，本次没有按键。16:15 尚无 RGP018 数据。已按用户要求停止新实验，留给下一位先核查现有进程和实际读数。见 01-START-HERE.md、02-RUNBOOK.md。
