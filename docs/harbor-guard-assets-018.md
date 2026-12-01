# 码头守卫 0.1.8 · 下载角色素材

依据用户对 0.1.7 程序化建模的反馈，替换为下载的、有明确来源的真实 3D 模型。保留单发、眼动＋裸手捏合、八关战役与移动轨迹。

|类型|作者与来源|许可|运行时三角形|动作|
|---|---|---|---:|---|
|蝙蝠|Quaternius / LowPoly Animated Monsters，作者 itch.io|CC0 1.0|1,046|原包 Bat_Flying 骨骼动作|
|石像鬼|Zuendholz，yd 分享于 OpenGameArt / Gargoyle|CC0 1.0|14,600|原文件 ArmatureAction，转换为 FBX Scene 动作|
|僵尸|Quaternius / Zombie，作者 Poly Pizza 账户|CC0 1.0|7,822|原包 Walk 骨骼动作，转换为 FBX Scene 动作|

原始来源、许可链接、下载文件摘要和转换说明保存在 `Assets/HarborGuard/Art/Quaternius/LICENSES.md` 与 `sources.json`。素材包的 Google Drive 下载入口返回 Quota exceeded，因此蝙蝠改用作者自己的免费 itch.io 发布，僵尸使用作者 Poly Pizza 的 CC0 发布；没有使用收费或不明授权的镜像。石像鬼原始 Blend 与僵尸原始 GLB 保存在 `SourceArt/Quaternius`。

## 导入与运行

使用 Blender 4.5.3 LTS 转换为 FBX：石像鬼排除底座、摄像机、灯光并关闭细分；替换石头与眼睛材质；僵尸保留 Walk 动作并提取其 256 色图集。未执行下载文件中的脚本。导出脚本在临时工具目录，项目没有新增 Unity Package 依赖。

Unity 的 HarborCreatureArt.Prepare 将材质转换为 URP Lit，校正源颜色空间，统一朝向和尺寸，创建共享预制体和 HarborCreatures 目录。为蝙蝠将独立眼睛骨架附到头骨，避免飞行动作时眼睛不随头部。每种角色有实际骨骼动作，运行时按游戏时间采样，暂停时不继续播放；不使用自动 Root Motion 移动玩家或角色站位。

瞄准辅助与精准命中框跟随实际头骨，身体命中框与头部同步。黄色锁定框和攻击预警独立于原模型材质；不需要破坏下载模型的原材质来表现红色预警。源模型仅负责显示，明确的命中代理承担射击判定。

## 验证

PlayMode 验证三个模型的真实骨骼旋转发生变化、各模型不超过 16,000 三角形、移动头部可命中、八个场景中各位置可瞄准、单发和输入恢复门控。Unity 实际渲染为 Screenshots/creatures.png 及 stage-01.png 至 stage-08.png。该三角色合影为实际运行模型展示，不是生成的概念图。

构建、安装和真机验证以 Tests/Results/build-summary.json 为准。编辑器骨骼动作与射击验证通过，不等于物理头显长时间帧率已验收。
