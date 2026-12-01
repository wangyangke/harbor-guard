# 码头守卫：仅头显的眼动＋捏合玩法

2026-10-19，版本 0.1.2。用户确认只有头显，希望依靠眼动和手指捏合游玩；不具备原配手柄或腿部追踪器。

## 设备事实

本次通过 PICO CLI 检测到型号 B3110、设备代号 swan、PICO 系统 6.2.0、Android 16/API 36、ARM64。机型事实来自设备查询，不将它套入 PICO 4 系列的旧硬件表。

工程沿用 Unity 6000.3.25f1 与 PICO XR SDK 6.1.1。当前会话没有可调用的 PICO 知识库 MCP，依据官方文档及本地已安装 SDK 源码核对。

## 文档与 API 依据

- [PICO 手势追踪文档](https://developer-cn.picoxr.com/document/pico-unity-pico-xr-guide/hand-tracking/)介绍裸手输入；无需腿部追踪器。
- [眼动接口文档](https://developer.picoxr.com/reference/unity/client-api/PXR_EyeTracking/)明确说明旧接口与新接口的区别。旧版 PICO 4/Neo3 支持表不能替代本机的能力检测。
- 本地 SDK 的 `InteractionPack/Scripts/Feature/PXR_EyeGazeCursorDriver.cs` 实际使用 `PXR_MotionTracking.StartEyeTracking`、`GetEyeTrackingState` 和 `GetEyeTrackingData`，并提供眼动坐标到 Unity 的转换方式。
- 本地 SDK 的 `Runtime/Scripts/Hand/PicoHandInteraction.cs` 提供左右手 `pinchValue`、`pinchReady`、`pinchTouched` 和追踪状态。这是当前版本原生手势交互的数据来源。
- SDK 自带构建处理器生成 `com.picovr.permission.EYE_TRACKING` 与 `com.picovr.permission.HAND_TRACKING` 声明。应用运行时使用 Android 标准权限请求，拒绝后引导用户到系统设置；安装时未使用自动授予权限参数。

## 新玩法

1. 戴好头显并允许眼动、手势权限；先张开食指和拇指。
2. 眼睛看向“开始守卫”，食指与拇指捏合确认。
3. 看向敌人，捏合一下单发，按住捏合连发，松开停止。
4. 空弹匣自动换弹；也可看向换弹按钮并捏合提前换弹。
5. 看向暂停按钮并捏合休息，暂停菜单提供继续与重开；结算后可再次开始。

左右手都可操作；切换手、菜单确认、追踪丢失或恢复后，需要先松开手指再触发新的动作。捏合强度使用开合阈值迟滞，减少阈值附近抖动引发的重复点击。

眼动数据无效时立即停止射击，持续失去输入 0.6 秒后暂停；短暂眨眼不立即弹出暂停菜单。没有有效眼动时不会静默改成转头瞄准。游戏显示权限、眼动与手势的准备提示。

考虑眼动瞄准精度，增加最多 1.2° 的目标辅助，且必须通过原有碰撞射线确认目标无遮挡；优先处理菜单按钮，辅助不会穿过掩体。游戏保持固定机位，不依赖站起、蹲伏、走动或腿部传感器。

## 工程修改

- `PicoGazeHands`：权限、眼动服务启动/停止、有效眼动姿态、左右手原生捏合输入。
- `PlayerInput`：Android 默认使用眼动＋裸手，桌面仍可使用鼠标键盘开发验证。
- `PinchGesture`：迟滞、防误触、换手和丢失追踪后的释放门控。
- `HarborGame`：眼动目标辅助、空弹匣自动换弹、焦点生命周期与仅头显的武器展示。
- `HarborHud`：眼动捏合说明、输入就绪/丢失提示、保留换弹和暂停入口。
- `HarborBuild`：开启 eyeTracking、handTracking，采用 HandsOnly，关闭 bodyTracking；保留官方 SDK 的权限生成流程，未手改 AndroidManifest 或包清单。

## 验证状态

Unity EditMode 13 项、PlayMode 3 项通过。另有同一组 13 项纯规则测试通过 .NET/NUnit，不重复计数。新增测试覆盖捏合进入时已经闭合、半开状态、阈值抖动、换手、丢失眼动/追踪及无效数据防误开火。

0.1.2 APK 已构建、签名验证并成功安装至上述 B3110。系统查询确认眼动及手势权限声明已包含在包中，设备目前尚未授予运行时权限。

首次启动验证被系统阻止：`Activity not started because the current activity is being kept for the user`；设备电源状态为 `Asleep`，前台为系统界面。等待用户戴上并唤醒头显后继续启动，实际眼动服务、捏合开火、菜单、换弹和恢复仍需在真机完成验证。安装成功及编辑器测试通过不等于这些步骤已通过。

用户随后确认已戴好，USB/ADB 出现反复上下线，最终检测不到设备。未绕过系统锁定或自动授予眼动/手势权限，等待保持 USB 数据连接后继续。

0.1.3 增加独立无伤练习、锁定与命中反馈；当前玩法及验证以 [0.1.3 记录](harbor-guard-gameplay-013.md) 为准。
