namespace HarborGuard.Core
{
    /// <summary>Require a physical release after focus/device loss, pause, or a menu action.</summary>
    public sealed class TriggerGate
    {
        private bool awaitRelease = true, previous;
        public bool Pressed { get; private set; }
        public bool Held { get; private set; }
        public void Block() { awaitRelease = true; previous = false; Pressed = Held = false; }
        public void Sample(bool held, bool available)
        {
            Pressed = Held = false;
            if (!available) { Block(); return; }
            if (!held) awaitRelease = false;
            bool allowed = held && !awaitRelease;
            Pressed = allowed && !previous; Held = allowed; previous = allowed;
        }
    }
}
