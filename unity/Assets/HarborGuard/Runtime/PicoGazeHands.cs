using System;
using ByteDance.PICO.XR;
using UnityEngine;
using UnityEngine.Android;

namespace HarborGuard
{
    /// <summary>SDK 6.1.1 eye poses and modern PicoHandInteraction. No controller/body tracker dependency.</summary>
    public sealed class PicoGazeHands : IDisposable
    {
        private const string EyePermission = "com.picovr.permission.EYE_TRACKING";
        private const string HandPermission = "com.picovr.permission.HAND_TRACKING";
        private readonly Transform trackingSpace;
        private readonly Camera camera;
        private readonly PermissionCallbacks callbacks = new PermissionCallbacks();
        private EyeTrackingData eyeData;
        private bool requested, started, disposed;
        
        private float retryAt;
        private string previousStatus;
        private float nextStatusLog;
        public string EyeStatus { get; private set; } = "not sampled";
        public string Diagnostics => $"eyeStatus={EyeStatus}, left={HandStatus(PicoHandInteraction.left)}, right={HandStatus(PicoHandInteraction.right)}, source={leftSource}/{rightSource}";
        private static string HandStatus(PicoHandInteraction hand) => hand==null?"absent":
            $"enabled:{hand.enabled}/tracked:{hand.isTracked.isPressed}/poseFlags:{hand.trackingState.ReadValue()}/pinchReady:{hand.pinchReady.isPressed}";
        public bool EyeReady { get; private set; }
        public bool HandReady { get; private set; }
        public Ray Aim { get; private set; }
        public bool LeftReady { get; private set; }
        public bool RightReady { get; private set; }
        public float LeftPinch { get; private set; }
        public float RightPinch { get; private set; }
        private string leftSource="none",rightSource="none";
        public string Hint { get; private set; } = "请将手放在头显能看到的位置";

        public PicoGazeHands(Camera camera, Transform trackingSpace)
        {
            this.camera = camera; this.trackingSpace = trackingSpace;
            eyeData.eyeDatas = new PerEyeData[(int)PerEyeUsage.EyeCount];
            for (int i = 0; i < eyeData.eyeDatas.Length; i++) eyeData.eyeDatas[i].SetVersion(PXR_MotionTracking.PXR_EYE_TRACKING_API_VERSION);
            callbacks.PermissionGranted += Granted;
            callbacks.PermissionDenied += Denied;
            callbacks.PermissionDeniedAndDontAskAgain += Denied;
        }
        private void Granted(string permission) { retryAt = 0; }
        private void Denied(string permission) { SetHint("请在系统为码头守卫开启眼动和手势权限，然后重新打开游戏"); }
        private void SetHint(string hint)
        {
            Hint = hint;
            if (hint == previousStatus || Time.unscaledTime<nextStatusLog) return;
            previousStatus = hint; nextStatusLog=Time.unscaledTime+2;
            Debug.Log("[HarborGuard] Hands input: " + hint);
        }
        public void Sample(bool focused)
        {
            EyeReady=HandReady=LeftReady=RightReady=false;LeftPinch=RightPinch=0;
            Aim = new Ray(camera.transform.position, camera.transform.forward);
            if (disposed) return;
            if (!focused) { Suspend(); SetHint("已暂停 · 返回游戏后松开手指，再捏合继续"); return; }
            bool eyePermission = Permission.HasUserAuthorizedPermission(EyePermission);
            bool handPermission = Permission.HasUserAuthorizedPermission(HandPermission);
            if (!eyePermission || !handPermission)
            {
                if (!requested)
                {
                    requested = true;
                    Permission.RequestUserPermissions(new[] { EyePermission, HandPermission }, callbacks);
                }
                SetHint("请允许眼动与手势访问；若已拒绝，请在系统应用权限中开启"); return;
            }
            if (!started)
            {
                if (Time.unscaledTime < retryAt) return;
                retryAt = Time.unscaledTime + 3;
                bool supported = false; int count = 0; EyeTrackingMode[] modes = null;
                int supportResult = PXR_MotionTracking.GetEyeTrackingSupported(ref supported, ref count, ref modes);
                if (supportResult != 0 || !supported)
                { SetHint("设备尚未报告眼动可用，请检查系统眼动功能与权限"); return; }
                var startInfo = new EyeTrackingStartInfo { needCalibration = 1, mode = EyeTrackingMode.PXR_ETM_BOTH };
                int result = PXR_MotionTracking.StartEyeTracking(ref startInfo);
                started = result == 0;
                Debug.Log("[HarborGuard] Eye service: supported=" + supported + ", modes=" + count + ", startResult=" + result);
                if (!started) { SetHint("眼动服务暂不可用，请检查系统眼动校准"); return; }
            }
            EyeReady = ReadEye();
            LeftReady=ReadHand(PicoHandInteraction.left,HandType.HandLeft,out float left,out leftSource);
            RightReady=ReadHand(PicoHandInteraction.right,HandType.HandRight,out float right,out rightSource);
            LeftPinch=left;RightPinch=right;HandReady=LeftReady||RightReady;
            SetHint(!EyeReady ? "眼动信号暂不可用，请睁眼并检查系统眼动校准" :
                !HandReady ? "未追踪到手 · 请在系统开启手势，并将手举到前方" :
                "手势已就绪 · 食指拇指先张开再捏合，空弹匣自动换弹");
        }
        private static bool ReadHand(PicoHandInteraction modern,HandType side,out float strength,out string source)
        {
            strength=0;source="none";
            if(Ready(modern)){strength=modern.pinchValue.ReadValue();source="interaction";return true;}
            // SDK's own PXR_Hand uses this public native API when reading ray pinches.
            // Use a fresh structure so a failed/untracked sample cannot replay an old pinch.
            var sample=new HandAimState();
            if(!PXR_HandTracking.GetAimState(side,ref sample))return false;
            if((sample.aimStatus&HandAimStatus.AimComputed)==0)return false;
            if(!Finite(sample.touchStrengthRay))return false;
            bool pinched=(sample.aimStatus&(HandAimStatus.AimRayTouched|HandAimStatus.AimIndexPinching))!=0;
            strength=pinched?1:Mathf.Clamp01(sample.touchStrengthRay);
            source="native aim";return true;
        }
        // A tracked open hand is an explicit release even before pinchReady becomes true.
        // Rejecting it kept the release-before-click gate blocked on some native hand providers.
        private static bool Ready(PicoHandInteraction hand) => hand != null && hand.added && hand.enabled &&
            HarborGuard.Core.PinchGesture.SampleUsable(hand.isTracked.isPressed,hand.pinchReady.isPressed,hand.pinchTouched.isPressed,hand.pinchValue.ReadValue());
        private bool ReadEye()
        {
            bool tracking = false; var state = new EyeTrackingState();
            int stateResult=PXR_MotionTracking.GetEyeTrackingState(ref tracking,ref state);
            EyeStatus=$"state:{stateResult}/tracking:{tracking}/code:{state.code}";
            if(stateResult!=0||!tracking)return false;
            var info = new EyeTrackingDataGetInfo { displayTime = 0,
                flags = EyeTrackingDataGetFlags.PXR_EYE_POSITION | EyeTrackingDataGetFlags.PXR_EYE_ORIENTATION };
            if (PXR_MotionTracking.GetEyeTrackingData(ref info, ref eyeData) != 0 || eyeData.eyeDatas == null ||
                eyeData.eyeDatas.Length <= (int)PerEyeUsage.Combined) return false;
            var combined = eyeData.eyeDatas[(int)PerEyeUsage.Combined];
            if (combined.isPoseValid == 0) {EyeStatus="combined pose invalid";return false;}
            var q = combined.pose.orientation;
            // Same right-handed -> Unity conversion used by SDK 6.1.1's PXR_EyeGazeCursorDriver.
            var rotation = new Quaternion(q.x, q.y, -q.z, -q.w);
            Vector3 direction = trackingSpace.TransformDirection(rotation * Vector3.forward);
            if (!Finite(direction.x) || !Finite(direction.y) || !Finite(direction.z) || direction.sqrMagnitude < .5f) return false;
            EyeStatus="valid";
            Aim = new Ray(camera.transform.position, direction.normalized);
            return true;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public void Suspend()
        {
            EyeReady=HandReady=LeftReady=RightReady=false;LeftPinch=RightPinch=0;
            if (!started || disposed) return;
            var stop = new EyeTrackingStopInfo(); PXR_MotionTracking.StopEyeTracking(ref stop);
            started = false; retryAt = 0;
        }
        public void Dispose()
        {
            if (disposed) return;
            Suspend(); disposed = true;
            callbacks.PermissionGranted -= Granted; callbacks.PermissionDenied -= Denied;
            callbacks.PermissionDeniedAndDontAskAgain -= Denied;
        }
    }
}
