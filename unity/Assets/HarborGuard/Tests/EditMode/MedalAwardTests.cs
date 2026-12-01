using HarborGuard.Core;
using NUnit.Framework;

namespace HarborGuard.Tests
{
    // The medal is the only reward the player ever sees, so its grade must key off the
    // stars actually earned instead of a fixed material.
    public class MedalAwardTests
    {
        [Test] public void AceRunGradesGold()
        {
            var gold = MedalGrade.For(3);
            Assert.Greater(gold.R, gold.G, "Gold must be warm.");
            Assert.Greater(gold.G, gold.B, "Gold must stay out of the cyan range used by the defence core.");
            Assert.Greater(gold.Glow, .4f, "Gold has to visibly glow beside the result panel.");
        }

        [Test] public void SolidRunGradesSilverAndBareClearGradesBronze()
        {
            var silver = MedalGrade.For(2);
            Assert.GreaterOrEqual(silver.B, silver.R, "Silver reads cool, never warm.");
            var bronze = MedalGrade.For(1);
            Assert.Greater(bronze.R, bronze.G, "Bronze stays warm.");
            Assert.Greater(bronze.R, bronze.B, "Bronze stays warm.");
            Assert.Less(bronze.Glow, silver.Glow, "A bare clear must not outshine a solid one.");
        }

        [Test] public void NoStarsMeansNoMedal()
        {
            Assert.AreEqual(0f, MedalGrade.For(0).Glow, "Nothing is handed out for a lost run.");
            Assert.AreEqual(0f, MedalGrade.For(-1).Glow, "Garbage stars must not light the medal.");
        }

        [Test] public void EachGradeIsNamedForItsMetal()
        {
            Assert.AreEqual("黄金奖章", MedalGrade.For(3).Title);
            Assert.AreEqual("白银奖章", MedalGrade.For(2).Title);
            Assert.AreEqual("铜制奖章", MedalGrade.For(1).Title);
            Assert.AreEqual("", MedalGrade.For(0).Title, "A lost run earns no medal name at all.");
        }

        [Test] public void GlowRisesWithEveryStar()
        {
            Assert.Less(MedalGrade.For(1).Glow, MedalGrade.For(2).Glow);
            Assert.Less(MedalGrade.For(2).Glow, MedalGrade.For(3).Glow);
        }
    }
}
