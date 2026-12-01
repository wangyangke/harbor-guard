using System;
using HarborGuard.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace HarborGuard
{
    public sealed class PlayerInput : IDisposable
    {
        private readonly Camera camera;
        private readonly TriggerGate gate = new TriggerGate();
        private readonly DualPinchGesture pinch = new DualPinchGesture();
        private readonly PicoGazeHands hands;
        private bool previousReload, previousPause, hadTracking, lossReported;
        private float invalidSince = -1;
        public Ray Aim { get; private set; }
        public bool FirePressed => HandsMode ? pinch.Pressed : gate.Pressed;
        public bool ReloadPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool LostTracking { get; private set; }
        public bool Available { get; private set; }
        // A valid gaze stays visible while the player raises or opens a hand.
        public bool AimAvailable { get; private set; }
        private float nextDiagnostic;
        public bool HandsMode => !PreviewMode.Flat && Application.platform == RuntimePlatform.Android && !Application.isEditor;
        public bool InXR => XRSettings.isDeviceActive || HandsMode;
        public string Hint => HandsMode ? hands.Hint : "";
        public string Scheme => HandsMode ? "看向目标 · 食指拇指捏合开火 · 每次捏合单发 · 自动换弹" : PreviewMode.Flat ? "触摸/鼠标单击开火 · 自动换弹" : "鼠标单击开火 · R 换弹 · Esc 暂停";

        public PlayerInput(Camera camera, Transform origin)
        {
            this.camera = camera;
            if (HandsMode) hands = new PicoGazeHands(camera, origin);
        }
        public void Block() { gate.Block(); pinch.Block(); previousReload = previousPause = false; }
        public void Suspend() { Block(); hands?.Suspend(); }
        public void Sample(bool focused)
        {
            bool fire = false, reload = false, pause = false;
            Available = AimAvailable = focused;
            Aim = new Ray(camera.transform.position, camera.transform.forward);
            if (HandsMode)
            {
                hands.Sample(focused);
                var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                bool headReady=head.isValid && head.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked) && tracked;
                AimAvailable=focused&&headReady&&hands.EyeReady;
                Available=AimAvailable&&hands.HandReady;
                if(focused&&Time.unscaledTime>=nextDiagnostic)
                {
                    nextDiagnostic=Time.unscaledTime+5;
                    Debug.Log($"[HarborGuard] Input readiness: head={headReady}, eye={hands.EyeReady}, hand={hands.HandReady}, aim={AimAvailable}, click={Available}; {hands.Diagnostics}");
                }
                Aim = hands.Aim;
                pinch.Sample(AimAvailable,hands.LeftReady,hands.LeftPinch,hands.RightReady,hands.RightPinch,Mathf.Min(Time.unscaledDeltaTime,.1f));
            }
            else
            {
                if (Mouse.current != null)
                {
                    Aim = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
                    fire = Mouse.current.leftButton.isPressed;
                }
                // A panel or phone delivers the pointer as one finger, not as a mouse.
                if (PreviewMode.Flat && Touchscreen.current != null)
                {
                    var touch = Touchscreen.current.primaryTouch;
                    if (touch.press.isPressed)
                    {
                        Aim = camera.ScreenPointToRay(touch.position.ReadValue());
                        fire = true;
                    }
                }
                if (Keyboard.current != null)
                {
                    fire |= Keyboard.current.spaceKey.isPressed;
                    reload = Keyboard.current.rKey.isPressed;
                    pause = Keyboard.current.escapeKey.isPressed;
                }
                gate.Sample(fire, Available);
            }
            // A blink stops firing immediately. Only a sustained tracking gap pauses the round.
            LostTracking = false;
            if (Available) { hadTracking = true; invalidSince = -1; lossReported = false; }
            else if (focused && hadTracking)
            {
                if (invalidSince < 0) invalidSince = Time.unscaledTime;
                if (!lossReported && Time.unscaledTime - invalidSince >= .6f)
                { LostTracking = true; lossReported = true; }
            }
            ReloadPressed = Available && reload && !previousReload;
            PausePressed = Available && pause && !previousPause;
            previousReload = reload; previousPause = pause;
        }
        public void Dispose() { hands?.Dispose(); }
    }
}
