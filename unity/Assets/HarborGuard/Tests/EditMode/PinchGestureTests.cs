using HarborGuard.Core;
using NUnit.Framework;

namespace HarborGuard.Tests
{
    public class PinchGestureTests
    {
        [Test] public void TrackedOpenHandCanReleaseBeforePinchReadyButLostTrackingCannot()
        {
            var gate=new PinchGesture();
            Assert.True(PinchGesture.SampleUsable(true,false,false,0));
            gate.Sample(1,0,PinchGesture.SampleUsable(true,false,false,0));
            gate.Sample(1,1,PinchGesture.SampleUsable(true,true,true,1));
            Assert.True(gate.Pressed);
            Assert.False(PinchGesture.SampleUsable(false,true,true,1));
            Assert.False(PinchGesture.SampleUsable(true,false,false,1));
            Assert.False(PinchGesture.SampleUsable(true,true,true,float.NaN));
        }
        [Test] public void ClosingOnEntryCannotStartUntilAnExplicitOpen()
        {
            var input=new PinchGesture();input.Sample(1,1,true);
            Assert.False(input.Pressed);Assert.False(input.Held);
            input.Sample(1,.6f,true);Assert.False(input.Held);
            input.Sample(1,.2f,true);input.Sample(1,.9f,true);
            Assert.True(input.Pressed);Assert.True(input.Held);
        }
        [Test] public void PinchThresholdJitterDoesNotRepeatAButtonClick()
        {
            var input=new PinchGesture();input.Sample(0,0,true);input.Sample(0,.9f,true);
            Assert.True(input.Pressed);
            foreach(float value in new[]{.78f,.61f,.81f,.50f})
            {input.Sample(0,value,true);Assert.False(input.Pressed);Assert.True(input.Held);}
            input.Sample(0,.4f,true);Assert.False(input.Held);
            input.Sample(0,.85f,true);Assert.True(input.Pressed);
        }
        [Test] public void LostGazeOrChangedHandRequiresReleaseBeforeFiring()
        {
            var input=new PinchGesture();input.Sample(0,0,true);input.Sample(0,1,true);
            input.Sample(0,1,false);Assert.False(input.Held);
            input.Sample(0,1,true);Assert.False(input.Held);
            input.Sample(0,0,true);input.Sample(0,1,true);Assert.True(input.Held);
            input.Sample(1,1,true);Assert.False(input.Held);
            input.Sample(1,0,true);input.Sample(1,1,true);Assert.True(input.Pressed);
        }
        [Test] public void InvalidPinchValuesNeverProduceShots()
        {
            var input=new PinchGesture();input.Sample(0,0,true);
            input.Sample(0,float.NaN,true);Assert.False(input.Held);
            input.Sample(0,float.PositiveInfinity,true);Assert.False(input.Pressed);
            input.Sample(-1,1,true);Assert.False(input.Held);
        }
    }
}
