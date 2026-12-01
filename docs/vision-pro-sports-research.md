# demo2 选题调研：Vision Pro 体育生态与轻输入街机游戏

调研日期：2026-10-19。面向当前 PICO Spatial Android / Kotlin 项目选题；Apple 应用用于体验参考，不代表其 API、内容或控制器能力能直接迁移到 PICO。本轮只做选题，不实现业务。

## 建议先选哪一个

**若必须留在体育赛道，优先做“羽毛球落点策略挑战”；若更看重爽快、展示效果，以及用户刚提出的《血战上海滩》式体验，优先做“固定机位、纵深波次的原创街机射击”。** 后者也符合无需挥拍、无需全身动作识别的要求。两者都应先做一个完整小关卡，再决定是否扩充。

这里“不需要体感追踪”按“不识别挥拍、拳击姿势、全身动作”理解。XR 显示仍使用头部位姿；控制器射线通常仍依赖控制器位姿。若希望尽量少依赖手部追踪，可考虑头部朝向准星配合按键，但头部朝向不等于眼动。当前 demo2 对 PICO 的连续瞄准、扳机/按键、射线命中映射尚未验证，不能先承诺某种设备输入必然可用。

## 官方可核实的生态样本

以下为公开页面可查的功能，不是本次真机体验结论，也不是下载量、营收或热度排名。App Store 主要查看美区，不能据此保证其他地区可下载或赛事可观看。

| 应用 / 类型 | 可核实事实与平台性质 | 可借鉴的体验 |
| --- | --- | --- |
| NBA / 观赛 | Apple 官方介绍 Vision Pro 专属多画面观赛和实时统计；2026 年部分 Lakers 比赛另提供 Apple Immersive 体验，有地区和内容条件。[Apple 2024](https://www.apple.com/newsroom/2024/02/apple-announces-more-than-600-new-apps-built-for-apple-vision-pro/)、[Apple 2026](https://www.apple.com/newsroom/2026/01/spectrum-front-row-tips-off-january-9-on-apple-vision-pro/) | 主画面旁放比分、统计；不是只把手机页面放大。 |
| PGA TOUR Vision / 三维赛事沙盘 | 独立 visionOS 应用，官方商店说明三维球洞、实时击球轨迹、沉浸模式和排行榜。[App Store](https://apps.apple.com/us/app/pga-tour-vision/id6471858717) | 立体球场、轨迹、可控视角可转化为教学或策略玩法。 |
| MLB / 观赛与轨迹 | Apple 2026 专题介绍 3D Strike Zone 投球轨迹、Mini-Field 球员位置和球场环境；直播内容涉及 MLB.TV。[Apple 专题](https://apps.apple.com/us/vision/story/id1736555177) | 三维能说明“球怎么走、人在何处”，不仅展示数字。 |
| SailGP RaceScape XR / 比赛看板 | visionOS 应用，商店列出比赛视频、实时数据、三维小地图、桌面赛道和时间轴回看。[App Store](https://apps.apple.com/us/app/sailgp-racescape-xr/id6742781005) | 将空间沙盘与回放同步。 |
| Lapz / 赛车观赛 | 官网说明为 Vision Pro 创建，使用 SwiftUI / RealityKit；**官网当前公告因 F1 请求暂停 TestFlight 分发**，不能当作正常可下载的现成上架应用推荐。[官网](https://www.lapz.io/) | 有吸引力的观赛形式仍受内容/服务分发条件影响。 |
| Ping Pong Club / 体育模拟 | 商店明确为 Vision Pro 设计，列出球物理、运动控制、对手和难度设置；当前版本兼容条件为 visionOS。[App Store](https://apps.apple.com/us/app/ping-pong-club-table-tennis/id6739363110) | 拍类运动可形成长线玩法，但本身不符合这次“不做挥拍追踪”的首版约束。 |
| Synth Riders、WHAT THE GOLF? / 节奏与休闲体育 | 两者列于 Apple 的 **Made for Apple Vision Pro** 集合；Apple 官方介绍了前者的手部接音符、后者在现实空间出现的迷你球场。[Made for 集合](https://apps.apple.com/us/vision/collections/eds.36a9d7a1-db4e-4881-9816-e8e2d83d6e96)、[Apple 游戏介绍](https://www.apple.com/newsroom/2024/02/apple-arcade-takes-players-into-a-new-dimension-with-spatial-gaming/) | 短局、即时反馈、清晰三维目标。 |
| Boxing Trainer: Punch Master / 轻健身 | 商店为开发者发布的 visionOS 应用介绍，包含手追踪、连击提示、命中与进度统计。[App Store](https://apps.apple.com/us/app/boxing-trainer-punch-master/id6743240378) | “看提示→操作→连击→结果”闭环可借鉴；其健身宣传不作为训练效果证据。 |

**平台区分：**不能只看商店出现“Apple Vision”就称为原生空间应用。Apple 另有 [iPhone and iPad Apps on Apple Vision Pro 集合](https://apps.apple.com/us/vision/collections/eds.cd70decc-6dea-4148-9b65-45b13ea6b986)，其中包含 ESPN、FotMob、Formula 1 等兼容应用。上表原生/专门空间体验的判断来自官方对三维功能、visionOS 或专门设计的说明；仅兼容 iPad 的比分窗口，不应作为空间交互的同等对标。本次未找到足够可信的一手资料来确认一个可直接对标的原生 Vision Pro 羽毛球战术游戏；这不证明市场上没有。

## 七个可开发方向

下表的适配性、难度和优先级是本项目的判断，不是 App Store 的结论。按个人短期交付、沿用现有 Kotlin Spatial 技术栈估计；此前四天开发节奏仅作为短周期参照，不推定 demo2 仍有四天硬期限。

| 候选方案 | 空间价值 / 参考 | 主要依赖和风险 | 当前建议 |
| --- | --- | --- | --- |
| **羽毛球落点策略挑战** | 球网高度、前后场纵深、飞行弧线和对手位置同时呈现；参考 PGA / MLB 的轨迹表达 | 自制关卡、简化轨迹、透明的游戏评分；不做挥拍、真实人体评估或真实比赛 AI 分析 | **体育方向首选** |
| **固定机位纵深街机射击** | 近中远目标、掩体、波次与空间音效；参考下节 Depth Strike / Spatial Rifts | 连续输入、目标命中、音画反馈和性能验证；原创敌人与场景 | **爽快展示方向首选** |
| 篮球战术决策沙盘 | 从小球场理解空位、传球和跑位 | 需要好题目与解释；首版用符号球员、自编局面、规则判分 | 稳妥备选；这是原创方案，不是本次发现的现成 AVP 教练产品 |
| 桌面迷你高尔夫 | 小球场、瞄准线、障碍物具有直观立体感；参考 WHAT THE GOLF? | 碰撞和球滚动一致性；可按钮定方向/力度，先不挥杆 | 可做，但物理调试成本高于固定轨迹 |
| 球路观察与落点竞猜 | 轨迹回放、暂停看截面、猜落点；参考 MLB / PGA | 内容不足时容易像演示；要有可重复挑战与难度变化 | 可并入羽毛球方向 |
| 节奏反应靶场 | 目标从不同深度出现；参考 Synth Riders / Boxing Trainer 的反馈节奏 | 若用点击而不击打，应明确为反应小游戏；音乐需自制或具备使用条件 | 工程可控，差异点需加强 |
| 体育观赛 / 赛车看板 | 多窗口视频、三维赛道、统计；参考 NBA / SailGP / Lapz | 实时数据、转播内容、同步、网络服务依赖明显；公开可见不等于可复用 | 首版不优先；有合规数据源与内容合作再推进 |

## 羽毛球怎样做才合适

建议产品名暂用“羽球战术实验室”。定位为羽毛球战术与落点决策游戏，不宣传成真实挥拍训练器。首版做单打：桌面三维球场、双方符号角色、慢放轨迹与落点热区。

**最小闭环：**进入挑战 → 看 3–5 秒来球和对手站位 → 局面暂停 → 选高远球/吊球/杀球之一及目标区域 → 播放预制结果 → 简短语音解释本题思路 → 星级与下一题/再来一次。首版 6 个精心编排的局面即可。

关卡可以围绕“拉开前后场”“制造空位”“受压时争取回位时间”等概念，但评分应基于题目明确假设：固定对手反应、移动速度和拦截条件，允许多个合理答案。不要把“打离对手最远的位置”写成任何局面都成立的唯一真理。若计划作为正式教学内容，后续应请有经验的教练审核。

技术上先使用设计好的轨迹和结果，展示区别即可；羽毛球实际飞行不宜直接用普通篮球式抛物线声称为真实模拟。首版不需要接真实赛事、人体数据、联网对战或训练模型。球场/球网/羽毛球可以用原创基础模型，符号角色即可，资源规模容易控制。

**最关键的体验门槛：**玩家能否看清球在网前还是网后，以及选择落点后能否理解为什么。若它只是低头点三个文字按钮，XR 空间价值会很弱；要让球路和站位成为解题信息。

## 类《血战上海滩》的小游戏怎样做才可交付

可以借鉴“固定视点、敌人从掩体出现、快节奏命中与换弹”的街机循环。产品本身应使用原创名称、美术、关卡、角色、声音与故事；先做街机机制，不使用原作资源。若现阶段以交付与展示为目标，个人更倾向这条路线。

能核实的 Apple 生态案例：

- **Depth Strike：**开发者官网描述前方真实景深的敌人队列、捏合发射、多目标连线、波次和短局模式；可坐可站，不需要行走，利用小幅头部移动改变纵深对齐。[官方说明](https://depthstrike.chiptang.com/)。适合参考的是“景深本身参与玩法”和固定机位舒适性；并非要求复制其连线规则。
- **Spatial Rifts：**专为 visionOS 的波次射击，商店列出控制器瞄准、射击、换弹以及手输入，开发者建议使用控制器。[App Store](https://apps.apple.com/us/app/spatial-rifts/id6748875132)。可借鉴命中反馈和小波次结构；不要把本地多人、墙面映射和实体换弹加入第一版。
- **Spatial Ops: Campaign Edition：**开发商官网确认已有 Apple Vision Pro 版本。[Resolution Games](https://www.resolutiongames.com/spatialops)。同页包含其他平台的多人、共处、地图功能，不能默认全部属于 AVP Campaign Edition。

**最小闭环：**开始 → 20 秒瞄准教学 → 90 秒守点 → 三种目标在近/中/远掩体轮流出现 → 命中闪光、音效与分数 → 弹药用尽换弹 → 三波结束结算 → 再来一次。只做一张舞台、单人、固定玩家位置，避免连续镜头平移；首版用机器人/无人机或风格化靶标，不依赖写实人体动作资源。

瞄准方案先验证再定：A. 系统目标点击/捏合，适合验证命中闭环；B. 控制器射线加按键，游戏感更明确，但需要设备和 SDK 输入验证；C. 头部朝向准星配按键，手部依赖更少，但连续转头瞄准的舒适性需要试玩。不能用语义点击测试代替连续射击输入测试，也不能把 AVP 的眼睛瞄准直接等同于 PICO 可读眼动数据。

Apple 的控制器支持是 visionOS 平台事实，涉及 Game Controller、RealityKit / ARKit 和特定空间配件，并不证明 PICO Kotlin 有同样接口。[Apple 官方输入文档](https://developer.apple.com/documentation/gamecontroller/discovering-and-tracking-spatial-game-controllers-and-styli)、[WWDC25 空间配件](https://developer.apple.com/videos/play/wwdc2025/289/)。demo2 首个技术试验应验证：稳定目标命中、按下/抬起重复输入、丢失输入后停止发射，以及目标快速运动时的命中一致性。

## 进入制作前的取舍

选择体育：把核心做成“我看懂场上位置并做出选择”，避免为了省追踪最后做成普通文字问答。选择射击：把核心做成“我瞄得准、打得爽、能连续玩”，优先打磨输入、命中、波次，后做复杂角色、枪械和故事。两条路线都不应首版同时加入排行榜后台、多人、真实赛事数据或大地图。

本报告没有验证目标机型上的 PICO 扳机映射、眼动、控制器射线或持续渲染性能，也不把公开产品的营销描述视为实测结论。选题判断应在一个小关卡的真机试玩后更新。

## PICO 官方技术路线核对

补充核对日期：2026-10-19。[PICO CLI 快速上手](https://developer-cn.picoxr.com/document/pico-cli/quickstart-common/)说明安装 CLI 后仍需执行 setup；setup 配置 Agent 插件、知识服务与工具，**不会下载 Spatial SDK 或 Unity SDK**，完成后还需完全退出并重开 Agent 以加载组件。CLI 是开发工作流工具，不能代替游戏引擎，也不使不同 SDK 的输入/渲染代码自动互通。本次读取官方页面正文核对，没有为选题讨论执行安装或修改环境。

[PICO Unity XR 指南（6.1.x）](https://developer-cn.picoxr.com/document/pico-unity-pico-xr-guide/)明确推荐复杂三维场景、动画、物理、特效、自定义渲染与高级光照等高性能沉浸式游戏使用 **PICO XR 模式**。[官方 Unity 资源页](https://developer-cn.picoxr.com/resources/?platform=unity)区分面向 OS 6 的新 PICO Unity SDK 与旧版 OS 5 Integration SDK；下载与教程应按实际头显系统和 SDK 路线选择，不能把旧 Integration 3.4 教程直接套入新项目。

demo2 当前是 Kotlin Spatial SDK BOM 6.1.9 骨架，没有 Unity 工程。羽毛球落点决策、预设球路与少量目标的轻量靶场可以先保留 Kotlin；这不意味着 Kotlin 不能做三维。若确定要做持续多波敌人、骨骼动画、复杂场景、枪械特效和物理的单机射击，**Unity + PICO XR 是更适合评估的生产路线**，需要另建引擎工程、重新验证输入与资产流程，本轮不自动迁移。真实挥拍羽毛球仍需动作追踪，并增加高速碰撞、飞行模型和延迟调试成本，不符合当前偏好。

因此：**当前兴趣与短期展示优先，选择固定机位原创单机射击；体育赛道必须保留，选择羽毛球落点决策。** 此处“单机”仅排除联网多人，不能消除三维制作成本。活动是否接受纯 XR 模式、如何评级，尚未从给定活动指南得到确定证据；不能把此前的多窗口星级说法直接套给 Unity XR 方案。


### 上手教程的补充核对

已进一步读取 [创建第一个 Spatial 应用](https://developer-cn.picoxr.com/document/pico-cli/quickstart-spatial/)、[创建第一个 Unity 应用](https://developer-cn.picoxr.com/document/pico-cli/quickstart-unity/) 和 [从 0 到 1 搭建 PICO XR 项目](https://developer-cn.picoxr.com/document/pico-unity-pico-xr-guide/unity-tutorial-start-picoxr-project/) 的官方正文。普通网页提取器仅取到页脚，改为读取公开 HTML 中的文章数据，没有依靠页脚推断正文。

- CLI 的 Unity 自动化流程明确要求 Unity 6 及以上，因为依赖 MCP 与 Unity CLI；SDK 资源页的编辑器支持范围和这条自动化工作流的要求要分别看。
- Unity 上手教程区分 PICO XR、PICO OpenXR 和 Unity Spatial；不能仅因使用 Unity 就认定应用属于共享空间应用。
- XR 教程实际覆盖 XR 摄像机、地面、手柄和射线，以 XR Interaction Toolkit 示例为基础；它证明存在官方接入路径，不证明当前目标头显及输入配件已完成本项目实测。
- 单机固定机位射击的首轮技术验证应是一个靶标、稳定瞄准、一次按键一次命中、重复射击与输入丢失后停火，再做场景和波次。真实挥拍羽毛球则还要验证球拍运动采样、快速小物体碰撞和击球手感。
