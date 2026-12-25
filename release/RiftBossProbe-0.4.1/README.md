# Endless Rift 0.4.1 (RiftBossProbe)

1. 移除 0.4.0 自定义黑屏淡入淡出 (StartCameraFade) 与文字遮罩 (RiftTransitionOverlay)，改为触发官方 GameplayCue.SW.Ability.ContemplateTeleport 裂隙特效。
2. 传送接入官方 3 步相机瞬切（暂关 LovikaSpringArmComponent.bEnableCameraLag -> K2_TeleportTo + OnLocalPlayerTeleported -> Reinitialize + SetGameCameraCutThisFrame -> 恢复 Lag），彻底消除视角从天而降。
3. 坐标从 Z=-18000 迁至远距正高空 (-600000, -600000, +18000)（白盒 +8000），避开只读 WorldSettings.KillZ，根治怪物 256ms 暴毙引发的连环选卡死循环；并增加 <0.5s 异常秒死熔断。
4. 移除 RiftCage 空气墙与 7.6 米水平拉回，改为进房写入 APlayerCharacter.KnownSafePositions + 房底生成原生 AKillBlockVolume + 坠落发送官方 SW.Event.HandleKillzone，完整复现官方边界坠落扣血与重生动画音效。
5. 修复野怪血量校准顺序（先设 ATR_Health.HealthMax 再设 Health），不再被钳制到 8/12/20。
6. 放大 RiftLoadoutMenu（1120px）与 RiftRewardMenu（1180px）弹窗尺寸及字号（20-34）。
