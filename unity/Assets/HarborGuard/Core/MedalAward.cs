namespace HarborGuard.Core
{
    /// <summary>
    /// The campaign medal grades into bronze, silver and gold. Kept free of Unity types so
    /// the payoff contract can be asserted without a scene.
    /// </summary>
    public struct MedalGrade
    {
        public readonly float R, G, B, Glow;
        public MedalGrade(float r, float g, float b, float glow) { R = r; G = g; B = b; Glow = glow; }

        public string Title => Glow<=0f?"":R>.9f&&G>.72f?"黄金奖章":B>=R?"白银奖章":"铜制奖章";
        public static MedalGrade For(int stars)
        {
            switch (stars)
            {
                case 3: return new MedalGrade(.98f, .80f, .38f, .55f);  // gold
                case 2: return new MedalGrade(.86f, .90f, .97f, .38f);  // silver
                case 1: return new MedalGrade(.88f, .56f, .32f, .26f);  // bronze
                default: return new MedalGrade(.55f, .58f, .60f, 0f);   // nothing earned
            }
        }
    }
}
