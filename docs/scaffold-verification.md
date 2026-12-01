# Demo2 骨架验证

日期：2026-10-19。

历史记录：此文对应此前的 Kotlin 空骨架，现保存在 `demo2/android-reference/`。用户随后选择 Unity 射击方向；当前项目入口为 `demo2/unity/`，其验证见 `harbor-guard-verification.md`。下述构建命令需在 `android-reference/` 执行。

## 来源与范围

用户要求参考 demo1 快速创建 demo2，不处理业务代码。当前新建单 app 骨架，复制并调整 demo1 的 Gradle wrapper、仓库、工具链与 SDK 依赖，采用独立包名 com.spatial.demo2；业务代码、资源和存档未复制。应用仅显示启动占位文字。未修改 demo1。

## 本地检查

`JAVA_HOME=/Users/kirk/Library/Java/JavaVirtualMachines/jbr-21.0.11/Contents/Home ./gradlew :app:assembleDebug :app:lintDebug --offline` 返回 BUILD SUCCESSFUL，日志 `/private/tmp/pico-demo2-build.log`。未执行任何体育或射击业务测试。

UI 使用 com.pico.spatial.ui.design.Text、PicoTheme；没有自定义主题色和交互控件，没有改写 hover。单个 DefaultWindowContainer 使用 Manifest 的 materialbackground=1，根 Box 透明，无应用内容材质或边框。未产出新设计 spec。

## CLI 和设备检查边界

已读取已安装 CLI 的版本和 doctor/project create 帮助；CLI 0.6.0(public)、插件 pico-spatial-agentic-tools@0.6.0、demo1 SDK 6.1.9、知识库 6.1。2026-10-19 在迁移后的 demo1 运行只读 `pico-cli doctor --format json` 返回 FAILED：

- PLUGIN_REPAIR_REQUIRED：codex 有 2 项环境记录资源缺失或偏离。
- PROJECT_CONTEXT_DOCTOR：项目插件上下文不完整。

报告位于 `/private/tmp/pico-demo2-doctor.json`。由于用户已撤销先前 AGENTS 指令，本次没有用 context doctor --fix 恢复旧项目指导，也没有更新全局插件配置。停止依赖该环境检查的 CLI 项目创建和设备流程，改为纯本地文件方式参照 demo1 构建配置创建骨架。这不是通过 CLI 创建的模板工程，也不宣称 CLI 工作流完成。

本轮没有安装或启动到头显、没有进行物理输入验证、没有捕获合成截图。后续需要区分环境旧路径关联与新项目上下文，按用户实际需要恢复相关工具记录后再进入设备验证；本地 Gradle 构建可继续使用。
