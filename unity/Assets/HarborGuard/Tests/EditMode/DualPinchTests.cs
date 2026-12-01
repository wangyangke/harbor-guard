using HarborGuard.Core;
using NUnit.Framework;
namespace HarborGuard.Tests
{
    public class DualPinchTests
    {
        [Test] public void FirstLeftPinchWorksWhileRightHandIsAlsoOpen()
        {
            var gesture=new DualPinchGesture();gesture.Sample(true,true,0,true,0,.02f);
            gesture.Sample(true,true,1,true,0,.02f);Assert.True(gesture.Pressed);
            gesture.Sample(true,true,1,true,0,.02f);Assert.False(gesture.Pressed);
            gesture.Sample(true,true,0,true,0,.02f);gesture.Sample(true,true,0,true,1,.02f);
            Assert.True(gesture.Pressed);
        }
        [Test] public void TrackingLossAndMenuBlockRequireFreshReleaseOnBothHands()
        {
            var gesture=new DualPinchGesture();gesture.Sample(true,true,0,true,0,.02f);
            gesture.Block();gesture.Sample(true,true,1,true,1,.02f);Assert.False(gesture.Pressed);
            gesture.Sample(true,true,0,true,0,.02f);gesture.Sample(true,true,1,true,0,.02f);Assert.True(gesture.Pressed);
            gesture.Sample(false,true,1,true,0,.02f);Assert.False(gesture.WantsFire);
            gesture.Sample(true,true,1,true,0,.02f);Assert.False(gesture.Pressed);
        }
    }
}
