# 遗迹防线 0.1.10：连续捏合漏枪修复

## 已复现的问题

用户确认症状是连续捏合时偶尔不出子弹。PlayMode 回归测试 `RapidSinglePressesNearCooldownAreNotDropped` 通过真实 PlayerInput → HarborGame.Update → CombatSession 链路，输入两次独立按下（中间明确释放）。第二次发生在第一发冷却结束前。

修复前运行：`Unity -batchmode -projectPath <project> -runTests -testPlatform PlayMode -testFilter RapidSinglePressesNearCooldownAreNotDropped`。
结果为失败：预期 2 发，实际 1 发。键鼠与裸手都通过 FirePressed 进入同一开火分支；此测试覆盖游戏丢弃已识别按下事件的路径，不能证明设备所有物理捏合均被识别。

原因是原代码只在输入上升沿那一帧尝试 TryFire；若仍在 0.19 秒冷却内，该次输入会永久丢弃。

## 修复范围

- 在冷却结束前 100 毫秒内，允许保留一个有效的新按下事件，冷却结束后发射一次。
- 使用发射时的当前瞄准射线；不保存旧视线坐标，不重放旧目标。
- 保留 0.19 秒射击间隔；按住不会重复开火，不支持无限积攒操作。
- 追踪不可用、瞄准 UI、暂停、换弹、重开、结束、关间切换均取消待发输入；过期输入不能延迟发射。
- 没有修改 SDK 手势接口、捏合阈值或防误射的松开要求；未对未确认的设备追踪问题作猜测性调整。

## 验证

同一 PlayMode 测试修复后通过，并确认持续按住第二次操作不会发出第三发。Unity EditMode 25 / 25、PlayMode 10 / 10 通过；.NET 相同规则测试 25 / 25 通过。新增规则测试覆盖缓冲消费、超时以及暂停、换弹、重开与输入丢失取消。

本版本仍需实际连续捏合体验反馈。如果有效按下已不再被丢弃，但物理捏合仍未被系统识别，需要另行采集手势状态转换证据；这与本次已复现的冷却丢输入问题分开验证。

交付结果：0.1.10 / versionCode 11 ARM64 APK 构建、签名、ZIP 完整性通过，测试与构建期间源码哈希一致。已在 B3110/swan（1234567）覆盖安装，CLI 返回 Success，设备回读版本一致。设备处于 Asleep，尚未确认本版本启动及用户实际连续捏合体验。
