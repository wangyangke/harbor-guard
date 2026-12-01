# Demo2 project navigation

The accepted product is Harbor Guard, an original fixed-position arcade shooter for PICO XR, implemented in Unity. The user selected this direction after the initial scaffold and sports research.

- Keep `../demo1` unchanged; this game has independent identity and saves.
- `unity/` is the active game project. Read its plugin context before Unity/PICO work.
- `android-reference/` preserves the earlier business-free Kotlin scaffold. Its Gradle build is unrelated to Unity game validation.
- For scope decisions, read `docs/harbor-guard-v1.md`. For selection research, read `docs/vision-pro-sports-research.md`; its alternatives are not additional feature requirements.
- The current target is B3110/swan with eye-gaze aiming and bare-hand pinching, without controllers or body/leg trackers. Gameplay remains fixed-position. Desktop mouse/keyboard are development inputs only. Read `docs/harbor-guard-hands.md` before changing input or device assumptions.
- Report core tests, Unity Editor verification and physical headset verification separately. Check model and serial before installing to a connected Android device.
