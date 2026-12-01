namespace HarborGuard.Core
{
    /// <summary>Hysteresis plus release-before-fire, including a change of active hand.</summary>
    public sealed class PinchGesture
    {
        private readonly TriggerGate gate = new TriggerGate();
        private int hand = -1;
        private bool held;
        public bool Pressed => gate.Pressed;
        public bool Held => gate.Held;
        public bool WantsFire => gate.Pressed;
        public static bool SampleUsable(bool tracked,bool ready,bool touched,float strength) =>
            tracked&&!float.IsNaN(strength)&&!float.IsInfinity(strength)&&
            (ready||touched||strength<=.45f);
        public void Block() { hand = -1; held = false; gate.Block(); }
        public void Sample(int activeHand, float strength, bool available, float delta = 0)
        {
            if (!available || activeHand < 0 || float.IsNaN(strength) || float.IsInfinity(strength))
            { Block(); return; }
            if (hand != activeHand)
            {
                gate.Block(); hand = activeHand;
                // An uncertain half-open hand is not an explicit release.
                held = strength > .45f;
            }
            if (strength <= .45f) held = false;
            else if (strength >= .8f) held = true;
            gate.Sample(held, true);

        }
    }
}
