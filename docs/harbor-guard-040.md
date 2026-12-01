# 码头守卫 0.4.0 验收记录

验证日期：2026-10-29。

## 本版体验

- 最近防线的存活敌人会获得空心旋转菱形标记；标记随危险距离由琥珀色过渡到红色，3.2 米内 HUD 同步显示敌人名称和剩余距离。
- 八关战役新增一至三星评价：通关一星、生命不低于 70 追加一星、命中率不低于 60% 再追加一星。
- 最高分、最好星级、最佳命中率与累计胜利次数保存在设备本地，并在入口和结算页显示。
- 继续使用 PICO XR 模式。该作品是沉浸式射击游戏，使用眼动和双手捏合输入；没有改为平面 Spatial 窗口应用。

## 自动验证

| 检查 | 结果 |
| --- | --- |
| Unity EditMode | 27/27 通过 |
| Unity PlayMode | 11/11 通过 |
| PICO Project Validation | 57 条规则，0 error，9 recommendations |
| Android 构建 | 成功；ARM64、IL2CPP、minSdk 29、targetSdk 35 |
| APK 身份 | `com.spatial.harborguard`，versionCode 40，versionName 0.4.0 |
| APK 签名 | APK Signature Scheme v2 验证通过 |
| PICO OS 6 模拟器启动 | 覆盖安装成功；UnityPlayerActivity 保持前台，PICO XR 双目 Layer 创建成功，无本应用 FATAL/ANR |

最终包：`releases/harbor-guard-unity-0.4.0.apk`

SHA-256：`433d61601766fd0e24a009acc1e627c7866174e856fd6b78afe5cf6a7a861f85`

## 视觉检查

最终预览由 Unity 真实 Metal 图形设备渲染，未使用 `-nographics` 空图形设备。已人工查看 `unity/Screenshots/gameplay.png`：港区、敌人、武器、HUD 和空心威胁标记均正常呈现。

模拟器首次启动的眼动与手势运行时权限已明确授予，随后重新创建干净任务；PICO XR 运行时成功创建 1920×1920 后切换为 1728×1728 的双目交换链，应用进程持续存活。模拟器运行日志只能证明 APK 与 XR 运行时成功启动，不能替代真机输入和画面验收。

桌面预览和自动化不能证明头显中的眼动精度、捏合稳定性、双目舒适度或持续帧率；这些项目仍需在目标 PICO B3110 上佩戴试玩。
