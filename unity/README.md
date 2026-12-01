# Harbor Guard · 码头守卫

面向 PICO B3110 的固定机位怪物射击游戏，基于 Unity 6000.3.25f1、URP 与 PICO Unity SDK。0.4.0 加入动态威胁标记与战役评价：怪物沿中央货运通道逼近，离防线最近的目标会出现由琥珀色逐渐转红的旋转菱形，玩家在青色防线内使用眼动瞄准，并以左右手捏合完成单发射击。

## 打开和试玩

1. 在 Unity Hub 添加本目录，使用 Unity **6000.3.25f1 Apple Silicon**。
2. 运行菜单 **Harbor Guard > Prepare playable scene**，生成并打开 `Assets/Scenes/HarborGuard.unity`。
3. 点击 Play。鼠标移动准星、左键单发、R 换弹、Esc 暂停；真机使用眼动瞄准与裸手捏合。

入口提供三目标瞄准练习，也可直接开始八关战役。每次捏合只射击一发，松开后才能再次开火；头部造成 2 点伤害，身体造成 1 点伤害。怪物在防线外停下并持续攻击，优先处理红色预警目标。

连续 3 次爆头会返还 1 发弹药；保持 4 连击进入火力超载，每发额外造成 1 点伤害。漏射、身体命中或遭受攻击会打断相应连击。HUD 的三格精准充能、橙色准星和命中提示会显示当前状态。菱形轮廓始终指向离防线最近的存活目标，距离越近越红；进入 3.2 米警戒范围后 HUD 会显示敌人名称和剩余距离。

## 八关港区战役

晨雾码头、双栈桥警戒、货柜区增援、落日航道、红港封锁、暮色警报、蓝夜守望与零号码头决战共 97 名敌人。敌人数从 5 增至 20，并发上限从 1 增至 4。关间补给持续 5 秒，回复 12 点生命并补满弹药。

场景由货柜、船舶、起重机、港灯、水面和工业建筑组成，关卡会改变天色、雾、环境光和边缘货物布置。Bloom、ACES 色调映射、轻度调色和 FXAA 用于加强灯光与夜景层次。

通关获得基础战役星；剩余生命不低于 70、命中率不低于 60% 会分别追加一颗，组成最高三星“王牌守卫”评价。最高分、最好星级、最佳命中率和守住港区次数保存在设备本地，并显示在入口和结算页。

## 构建 APK

运行 **Harbor Guard > Build Android first edition**，或执行：

```sh
"/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -projectPath "$PWD" -buildTarget Android \
  -executeMethod HarborGuard.Editor.HarborBuild.Android \
  -quit -logFile /tmp/harbor-build.log
```

输出为 `Builds/Android/harbor-guard-0.4.0.apk`，包名 `com.spatial.harborguard`，使用 ARM64、IL2CPP，最低 Android API 29。0.4.0 使用非 Development Player，并关闭 `runInBackground`，以降低头显休眠恢复时 PICO 运行时调试回调引发异常的风险。

## 测试与预览

- EditMode：27 项规则测试，包含战役星级与设备纪录计算。
- PlayMode：11 项集成测试，覆盖场景切换、移动目标命中、最近威胁标记、近身攻击、开始/重开与焦点恢复。
- 实际渲染：[菜单](Screenshots/menu.png)、[游戏画面](Screenshots/gameplay.png)、[港区侧景](Screenshots/quayside.png)、[第八关](Screenshots/stage-08.png)。
- 0.4.0 构建、测试和设备验证见[验收记录](../docs/harbor-guard-040.md)。

素材来源和许可见 `Assets/HarborGuard/Art/Quaternius/LICENSES.md` 与 [素材记录](../docs/harbor-guard-assets-018.md)。
