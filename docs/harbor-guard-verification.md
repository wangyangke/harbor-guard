# 码头守卫验证记录

## 原生 Android Spatial 0.3.0

2026-10-20。最终参赛入口仍为 `android-reference/`，但运行结构已经从单个平面窗口升级为原生多窗口空间游戏：

- 主窗口为 1440×920×720 dp 的 Volumetric 3D 港区；任务、战绩、语音教官是左、右、上方三个独立 Planar WindowContainer。
- 四个窗口共享一个 HarborViewModel，主窗口启动时会自动展开辅助窗口，关闭后也可用“展开全部窗口”恢复。
- `SpatialView` 内使用 ECS 实体、PBR 材质、可交互碰撞体和空间音频。最多四个目标在近岸、堆场、吊机高位三层纵深中移动；身体和发光核心分别对应普通与精准命中。
- Unity 源工程的 6 个 Kenney CC0 港口 OBJ 已用 `tools/export_unity_harbor_assets.py` 归一化为 GLB，并随 Android APK 加载。Android 工程保留原始许可和 `sources.json`，Unity 不作为运行时嵌入 APK。
- 战役为 8 关、共 97 名敌人，按关卡提升并发数量和攻击速度；支持 8 发弹匣、换弹、连击倍率、敌人突破、12 点关间修复、胜利和失败结算。
- 上方窗口首次进入自动播放离线中文玩法说明，可重新播放或跳过。命中与突破使用实体位置上的空间音效。
- 结算自动写入 SharedPreferences：玩家名、最高分、局数、胜场、最佳命中率、最高连击、最远关卡与完整通关最少射击数。

自动验证结果：

- Gradle `testDebugUnitTest`：3 项通过，覆盖 8 关、97 名敌人、并发上限、弹药、暂停与防线下限。
- `assembleDebug` 与 `lintDebug` 通过。
- SpatialUI design-style：0 errors、0 warnings；保留 PicoTheme 原生 ColorScheme，按钮和进度条使用 SpatialUI 内置组件。
- 设计 JSON 到代码映射：74 / 74 项通过；完整 spatial-design-to-app 工作流为 clean=true，无跳过项。
- 已通过 `installDebug` 安装到连接的 PICO 设备，并成功启动 `com.spatial.demo2/.platform.LaunchActivity`；日志确认主窗口和 `harbor-mission`、`harbor-records`、`harbor-coach` 三个辅助容器均被创建，Spatial SDK 6.1.9 的 ModelComponent 已加载。设备当时屏幕关闭，因此仍需佩戴后主观确认窗口舒适度、中文语音音量、裸手捏合命中和持续帧率。

构建产物为 `releases/harbor-guard-android-0.3.0-debug.apk`，SHA-256 写入同目录 `.sha256` 文件。

## 原生 Android 0.2.0

2026-10-19。当前 Android 交付位于 `android-reference/`，包名 `com.spatial.demo2`，入口为 `SpatialLaunchActivity`。原先只显示“项目已就绪”的空白骨架已替换为完整的原生 PICO Spatial 游戏界面。

- 三波敌人分别为 5、7、9 个；支持普通命中、精准核心命中、8 发弹匣、换弹、连击倍率和敌人定时反击。
- 包含任务介绍、战斗 HUD、暂停、波次过渡、胜利/失败结算；结算显示得分、命中率、最高连击和本机历史最高分。
- 历史最高分使用 Android `SharedPreferences` 保存，退出再进入仍可读取。
- 根窗口使用 SpatialUI `DefaultWindowContainer`，应用内容使用 `PicoTheme`、SpatialUI 按钮、进度条和悬停反馈。

在 `android-reference/` 执行以下命令已通过：

```sh
JAVA_HOME=/Users/kirk/Library/Java/JavaVirtualMachines/jbr-21.0.11/Contents/Home \
  ./gradlew :app:testDebugUnitTest :app:assembleDebug :app:lintDebug --no-daemon --console=plain
```

两项领域规则测试覆盖三波通关、精准计分、弹药耗尽、射偏、暂停与生命下限。PICO SpatialUI 样式检查结果为 0 errors、0 warnings。构建产物为 `releases/harbor-guard-android-0.2.0-debug.apk`，SHA-256 记录在同目录的 `.sha256` 文件中。

本轮安装前，Mac 的 USB 设备树与 `adb devices` 均未检测到头显；此前的 B3110/swan 设备记录不等同于本轮真机启动验证。连接恢复后需继续检查安装版本、启动进程、Android crash buffer、窗口尺寸和头显内射线点击。

## Unity 0.1.4

2026-10-19。当前 Unity 交付版本 0.1.4：正式挑战扩展为八关、共 97 名敌人，每关独立场景布置和光照，难度递增；保留无伤练习与瞄准反馈。本文分别记录编辑器、构建与设备验证。

## 环境与项目

- 工程：`demo2/unity`；Unity 6000.3.25f1，revision `e1dba0a9aba4`，Apple Silicon。
- 使用 PICO XR 沉浸模式、URP 17.3.0、Android ARM64 和 IL2CPP。没有改成 Spatial 窗口模式；SDK 包清单保留官方模板原样。
- 实际导入 PICO XR 6.1.1，锁文件指向 `75699354718f13fc9cb7c0a756bb4508913b7acd`。实际命名空间为 `ByteDance.PICO.XR`。
- 用户已完成 Hub、Editor 与 Google Android SDK/NDK 的许可确认；Editor 图形界面已成功打开本工程并进入 Play 模式。
- Android Build Support、JDK 17、NDK r27c、API 35 及 build-tools 36 已安装并用于实际 APK 构建。
- PICO CLI 0.6.0(public)、Unity 插件 0.1.0。doctor 的 errors 为空；PARTIAL 包含非阻塞诊断。Unity UPM 包不会被该 doctor 当成 Android Spatial SDK。

## 自动化验证

Unity Test Runner 的 EditMode 19 项核心规则测试通过。覆盖弹药、冷却、暂停计时、97 个敌人/八关、逐关难度与关间补给、无伤练习、去重、旧局回调、结算重开及输入恢复门控。

PlayMode 5 项集成测试检查：

1. 开始按钮可被摄像机射线命中，实际鼠标点击能开始；按住开始点击不会立即射击，松开后再按才发射。
2. 八种场景布置下全部 12 个出敌位置的精准命中区均可被玩家射线首先命中，原掩体不遮挡该命中区。
3. 第一波重开后继续出敌；失焦暂停且恢复焦点不会自动继续；场景仅有一个相机与一个 Audio Listener。
4. 练习目标不会攻击或超时，练习结算按钮可以进入正式守卫。
5. 连续八关切换与最终胜利，每次只启用一组场景，玩家相机位置不变；战役后练习可回到第一关场景。

结果位于 `unity/Tests/Results/editmode.xml`、`playmode.xml`。新增场景不会只依赖静态代码检查，使用 Unity 实际运行进行渲染和集成测试。

## 场景与素材

19 个 Kenney CC0 模型已导入，保留原始许可证、来源地址及压缩包校验值。模型、共享 URP 材质与底部居中的预制体由 Editor 准备，手机端不导入模型文件。

实际渲染：`unity/Screenshots/menu.png`、`gameplay.png`、`quayside.png`。截图使用 Unity URP 的 RenderRequest，从运行场景输出 1600×1000 像素，并非设计效果图。`preview-state.json` 记录运行帧数、Playing 状态、波次和在场目标数。侧景为同一站位旋转视角并临时隐藏界面后拍摄。

基础场景合并为 13 个共享材质组、56,890 个三角形；每关附加布置为 1–7 组、60–7,160 个三角形，一次仅启用当前关，因此最多 20 组、64,050 个静态三角形。水面、文字、武器和敌人独立渲染。移动端使用 0.9 渲染比例、4× MSAA 和 ASTC；新增点光源无阴影并采用顶点光照。该数字不包含 UI、阴影重复绘制等，不等于整帧 draw calls。没有使用 Mac Editor 帧率推断头显性能。

侧景检查后补齐了仓库地面与岗亭平台，移开遮挡水域的建筑，并移除了不自然的天空条纹。普通、快速、装甲敌人的规则保持不变。

## SDK 与安装包

Project Validation 查询了 57 条已注册 Android 规则，当前 0 个错误、7 条推荐。原始报告为 `unity/Tests/Results/project-validation.json`。推荐涉及自动 Target API、安装位置、纹理压缩、Pixel Light Count、各向异性、SSAO 和 MRC。当前明确固定 API 35、关闭 MRC；这些推荐不被冒充为全部通过或必需错误，也没有使用 Ignore build errors 跳过检查。

最终 APK：`unity/Builds/Android/harbor-guard-0.1.4.apk`。包名 `com.spatial.harborguard`，版本码 5，启动 Activity 为 `com.unity3d.player.UnityPlayerActivity`，最低 API 29、目标 API 35，仅 `arm64-v8a`。APK 使用 v2 签名验证通过；字节数、SHA-256 与测试状态见 `unity/Tests/Results/build-summary.json`。

使用独立本地开发密钥进行签名，配置在被忽略的 `UserSettings/HarborGuard/` 中。该包为 Development Build，商店发行前须采用正式发布配置。未把密码写入项目说明或报告。

## 设备验证边界

此前已连接 B3110/swan，系统 6.2.0、Android 16，并安装过 0.1.2。当前 0.1.4 已构建但尚未安装到头显，不能声称新版画面或性能已通过真机验证。眼动、手势权限和后续验收步骤见 [仅头显玩法记录](harbor-guard-hands.md)。

PICO 真机仍需验收：启动与头部追踪、眼动有效数据及校准、裸手捏合、坐姿高度及重定位、菜单选择和自动换弹、失焦/追踪丢失恢复、立体渲染、长时间运行、实际帧率与发热。新增水面和天空着色器已采用 Unity 立体渲染宏，但双眼实际显示仍以设备验收为准。

## 复现

工作目录为 `demo2/unity`，避免与另一个打开同工程的 Editor 同时执行批处理。

```sh
unity test . --mode EditMode --output Tests/Results/editmode.xml
unity test . --mode PlayMode --output Tests/Results/playmode.xml
```

构建菜单为 **Harbor Guard > Build Android first edition**。批处理构建和实际截图可使用：

```sh
"/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -projectPath "$PWD" -buildTarget Android \
  -executeMethod HarborGuard.Editor.HarborPreview.CaptureAndBuild \
  -logFile /tmp/harbor-capture-build.log
```

`CaptureAndBuild` 自行退出，不添加 `-quit`。默认场景为 `Assets/Scenes/HarborGuard.unity`；完整环境在 Play 模式由代码搭建。

0.1.3 新增练习、锁定与命中反馈，测试和验收说明见 [本轮玩法记录](harbor-guard-gameplay-013.md)。头显上一次成功安装的是 0.1.2；本轮 ADB 无在线设备，0.1.4 尚未安装到真机。


0.1.4 八关参数、布置与关间补给见 [战役记录](harbor-guard-campaign-014.md)。`unity/Screenshots/stage-01.png` 至 `stage-08.png` 为八关实际 Unity 渲染，非概念图。


## Unity 0.1.5 空间菜单修正

20 项 EditMode 与 6 项 PlayMode 测试通过。菜单世界位置测试在修复前失败（相机转头后按钮移动约 1.20 米），修复后保持固定且仍可射线点击。原八关战役、练习、重开、失焦及精准瞄准回归通过。APK `unity/Builds/Android/harbor-guard-0.1.5.apk`，versionCode 6，ARM64；签名和 ZIP 完整性验证通过，实际截图已重新渲染。

0.1.4 曾在 B3110 真机启动，用户报告菜单随头显移动且无法点击。0.1.5 已成功覆盖安装并由 Package Manager 确认版本；眼动和手势权限保留为 granted=true。本次启动命令没有创建进程，随后 `dumpsys power` 确认 `mWakefulness=Asleep`、`mLastSleepReason=lid_switch`。因此尚未声称 0.1.5 的眼动／捏合操作通过真机验收。需佩戴并唤醒后继续验证。修正细节见 [输入记录](harbor-guard-input-015.md)。


## Unity 0.1.6 捏合兼容

22 项 EditMode、6 项 PlayMode 通过；Android APK 构建成功，签名、ZIP 完整性及构建期间源码稳定性验证通过。新增原生 GetAimState 兼容读取和左右手独立门控，详见 [手势记录](harbor-guard-hands-016.md)。

B3110 短暂重新连接时仍为 Asleep，未运行游戏。0.1.6 安装尝试返回 No online device matched --device 1234567，设备已再次离线，最后确认安装版本为 0.1.5。尚未确认真机捏合成功。


### 0.1.6 真机安装与输入就绪更新

设备重新连接并为 Awake 后，0.1.6 安装成功，应用启动运行，PID 13243。实际日志确认 head=True、eye=True、hand=True、aim=True、click=True，手势来源为 native aim。PicoHandInteraction 设备虽然存在，但 isTracked 按钮为 False、poseFlags 为 3；原生兼容路径成功取得手部样本。最新状态见 build-summary.json 和 device-016-readiness.log。尚待用户确认真实捏合能够点击按钮和开火，不将“输入就绪”计为操作验收通过。


## Unity 0.1.7 单发与怪物

用户确认 0.1.6 真机可捏合进入练习并开火。0.1.7 改为每次按下单发，加入原创蝙蝠、石像鬼与僵尸外形、骨翼／肢体动画及随关卡加速的移动轨迹。23 项 EditMode 与 7 项 PlayMode 通过；长按超过射击冷却仍只扣一发，松开再按可扣下一发，移动头部和八种场景布置的精准命中检查通过。

八关实际画面已重新渲染，`unity/Screenshots/creatures.png` 为三类怪物的 Unity 预览。Android 0.1.7/versionCode 8 已构建、签名和 ZIP 完整性验证通过，确认构建期间源码未变，已成功覆盖安装到 B3110。安装后设备为 Asleep，启动命令未创建进程，因此单发节奏和移动怪物的实际头显体验仍待佩戴唤醒后验证。规则与限制见 [怪物记录](harbor-guard-monsters-017.md)。


## Unity 0.1.8 下载角色替换

替换为下载的 CC0 蝙蝠、石像鬼和僵尸模型。23 项 EditMode 与 8 项 PlayMode 测试通过，新增验证三种真实骨骼动作、模型三角形数和头部绑定。重新渲染了三角色展示与八关画面；APK 为 0.1.8/versionCode 9，签名、ZIP 完整性及构建期间源码稳定性验证通过，大小与 SHA-256 记录在 build-summary.json。

成功覆盖安装到 B3110，app info 确认 versionName=0.1.8、versionCode=9。安装后设备状态 Asleep，进程未运行，因此素材的实际双眼显示和持续帧率尚未验收。许可、下载来源和转换细节见 [素材记录](harbor-guard-assets-018.md)。


## 0.1.9 遗迹防线

八关改为开阔遗迹；怪物向玩家逼近、近身重复攻击、多次命中，实际射线环形准星替代头部锁定框。24 项规则与 9 项场景测试通过，Android APK 签名与真机已安装包 SHA256 一致。启动重试时设备断开，实际运行与性能验收待完成。详见 [0.1.9 交付记录](ruins-defence-019.md)。


## 0.1.10 连续捏合漏枪修复

已通过真实开火链路复现“第二次有效按下遇到冷却即永久丢失”，加入最多 100ms 单次输入缓冲。原回归测试先失败后通过，Unity EditMode 25 / 25、PlayMode 10 / 10。APK 构建和签名通过，真机覆盖安装 Success，版本回读 0.1.10/code11。头显 Asleep，实际连续捏合复测待完成。详见 [修复记录](ruins-defence-fire-0110.md)。
