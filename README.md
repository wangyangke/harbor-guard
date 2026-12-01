# Demo2 · 作品二「码头守卫」（Unity PICO XR）

作品二的正式工程位于 `unity/`，使用 Unity 6、URP 和 PICO Unity SDK，目标设备为 PICO B3110。当前 0.3.0 是“码头守卫”的战斗强化版：玩家站在零号码头的青色防线内，以眼动瞄准和裸手捏合射击，通过精准充能与火力超载抵御从货柜通道逼近的怪物。

`android-reference/` 保留 Kotlin + PICO Spatial SDK 多窗口原型，只用于验证空间窗口与状态联动，不再作为作品二的正式游戏。

## 当前 Unity 体验

- 完整港区场景：货柜、栈桥、起重机、仓库、船舶、水面、港灯与防线共同构成空间纵深。
- 八关共 97 名敌人，场景从晨雾推进到落日、暮色和星夜，敌人数量、生命、速度与并发数逐步增加。
- 敌人出生距离约 8～17 米，比旧版更近；靠近防线后持续攻击，玩家无需现实移动。
- 蝙蝠、僵尸和石像鬼使用动画模型，身体与头部有不同伤害，并显示生命条、近身红色警示、命中脉冲和击破动画。
- HUD、菜单、准星、弹道、换弹、连击、受击、关间补给和胜负结算均为世界空间反馈。
- 连续 3 次爆头返还 1 发弹药；保持 4 连击进入火力超载，每发额外造成 1 点伤害。
- 关卡入场卡、精准充能条、橙色超载准星和强化命中特效明确显示战斗状态。
- 应用失焦或头显休眠时自动暂停，恢复后需主动继续，避免意外开火。

## 构建与安装

在 Unity 6000.3.25f1 中运行菜单 **Harbor Guard > Build Android first edition**，或在 `unity/` 目录执行：

```sh
"/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -projectPath "$PWD" -buildTarget Android \
  -executeMethod HarborGuard.Editor.HarborBuild.Android \
  -quit -logFile /tmp/harbor-build.log
```

构建输出为 `unity/Builds/Android/harbor-guard-0.3.0.apk`，归档安装包位于 `releases/harbor-guard-unity-0.3.0.apk`，包名为 `com.spatial.harborguard`。

## Unity 与 Android 的边界

PICO XR 与 PICO Spatial 是应用级运行模式，无法把 Unity 沉浸式场景和 Spatial 多窗口作为两个可随时切换的运行时直接塞进同一个 APK。作品二固定使用 Unity PICO XR，以保留沉浸画面、眼动和裸手输入；若后续展示多窗口能力，应把 Android Spatial 作为独立空间大厅或伴侣应用，通过显式 Intent 启动 Unity 游戏。

## 记录

- [0.3.0 精准充能与画面收敛](docs/harbor-guard-030.md)
- [0.2.0 港区重制与验证](docs/harbor-guard-020.md)
- [八关战役参数](docs/harbor-guard-campaign-014.md)
- [Unity 素材许可记录](docs/harbor-guard-assets-018.md)
