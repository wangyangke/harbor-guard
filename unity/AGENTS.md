<!-- pico-cli:plugin-context:pico-unity-agentic-tools:start -->
## Plugin Context

Also read `./PICO-UNITY-AGENTIC-TOOLS.AGENTS.md` for PICO Spatial plugin guidance.
<!-- pico-cli:plugin-context:pico-unity-agentic-tools:end -->

<!-- pico-cli:plugin-context:pico-general-agentic-tools:start -->
## Plugin Context

Also read `./PICO-GENERAL-AGENTIC-TOOLS.AGENTS.md` for PICO Spatial plugin guidance.
<!-- pico-cli:plugin-context:pico-general-agentic-tools:end -->

## Harbor Guard project

- PICO XR mode; Android ARM64. Runtime builds the fixed-position harbor scene, input and world-space UI.
- `Assets/HarborGuard/Core` contains Unity-independent rules; `Editor/HarborBuild` prepares the scene and APK.
- Follow the plugin package-management boundary and preserve the official template manifest.
- Android uses SDK eye tracking and PicoHandInteraction pinches, configured HandsOnly with body tracking disabled. Do not silently substitute head direction for eye gaze.
- Tracking loss stops shooting immediately; sustained loss or focus loss pauses gameplay. Resuming requires an explicit action and releasing the pinch/fire input.
- `Tests/CoreChecks` runs rule tests through .NET/NUnit. Also run Unity EditMode and PlayMode tests before claiming runtime verification.
