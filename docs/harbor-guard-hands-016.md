# 码头守卫 0.1.6 · 捏合兼容

用户反馈已看到眼动圆点，但捏合无法操作。本轮未把该反馈误认为眼动失败，也未用头部瞄准或自动点击替代。

## SDK 依据

已安装 PICO XR 6.1.1 的 `PXR_HandSubsystem.CreateHands()` 在 `PXR_HandInteractionNative.GetSupported()` 为 false 时调用 DestroyHands 并返回，不创建 PicoHandInteraction。原输入实现只读取这组设备，因此存在接口兼容缺口；尚不能仅凭源码认定真机一定走到该分支。

补充使用同一安装包的公开 `PXR_HandTracking.GetAimState`，与 SDK 自带 `PXR_Hand.UpdateAimState` 使用的接口一致。优先使用有效的 PicoHandInteraction；不可用时查询原生手势状态。要求调用成功、AimComputed 标志有效且强度为有限值，使用 AimRayTouched / AimIndexPinching 及 touchStrengthRay 读取捏合。每次新建状态结构，失败时清空样本，避免重放旧捏合。无需手柄或身体追踪器。

## 双手输入

原逻辑先选择一只手再记录松开状态，右手张开时左手第一次捏合会切换手身份，从而被“换手必须先松开”门控拦住。现在左右手各自持续记录松开／捏合，已张开的任一手首次捏合均可点击；首次进入已经捏着、菜单点击后或追踪丢失后仍要求重新张开。

新增双手回归覆盖两手张开后第一次左捏合、连续保持不重复点击、换成右手、菜单保护和追踪丢失保护。保留空间固定菜单、眼动独立准星及八关战役。

## 真机边界

本轮电脑重新发现 B3110 时，设备为 Asleep，0.1.5 已安装但无运行进程，尚未读取到新的输入就绪诊断。实际安装和验收状态以 `unity/Tests/Results/build-summary.json` 为准；不能把模拟手势测试当作真机捏合成功。


## 真机连接恢复后的证据

0.1.6 已成功安装到 B3110，versionCode 7，启动进程 PID 13243。日志确认 head=True、eye=True、hand=True、aim=True、click=True，source=native aim/native aim。新 PicoHandInteraction 设备已创建，但其 isTracked.isPressed=False、poseFlags=3、pinchReady=False；因此原来仅依赖该设备按钮状态会拒绝输入，而原生兼容读取能取得有效样本。该观察支持保留原生路径；未擅自修改 SDK 包源码。

输入就绪不等于已经完成真实按钮点击，等待用户试验捏合进入练习和开火。只含布尔状态的证据为 `unity/Tests/Results/device-016-readiness.log`。
