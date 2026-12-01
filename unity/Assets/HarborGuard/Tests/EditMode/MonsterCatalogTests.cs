using HarborGuard;
using NUnit.Framework;
using UnityEngine;

namespace HarborGuard.Tests
{
    // The wave mobs used to ship as licensed cartoon models; they are now generated,
    // so the catalog has to carry a playable stand-in for each kind.
    public class MonsterCatalogTests
    {
        private static readonly string[] Mobs = { "dock_bat", "quay_gargoyle", "quay_zombie" };

        [Test] public void CatalogCarriesEveryGeneratedWaveMob()
        {
            var catalog = Resources.Load<HarborTripoModels>("HarborTripoModels");
            Assert.IsNotNull(catalog, "Generated model catalog is missing.");
            foreach (var id in Mobs)
            {
                var entry = catalog.Find(id);
                Assert.IsNotNull(entry, "Missing generated model: " + id);
                Assert.IsNotNull(entry.Prefab, "Prefab is missing for " + id);
                Assert.Greater(entry.Triangles, 200, id + " looks empty.");
                Assert.LessOrEqual(entry.Triangles, 16000, id + " breaks the per-character triangle budget.");
                Assert.Greater(entry.Size.y, 1f, id + " is not scaled to its in-world metre height.");
            }
        }

        [Test] public void MobsKeepTheirSilhouetteOrdering()
        {
            var catalog = Resources.Load<HarborTripoModels>("HarborTripoModels");
            Assert.IsNotNull(catalog, "Generated model catalog is missing.");
            var bat = catalog.Find("dock_bat");
            var zombie = catalog.Find("quay_zombie");
            var gargoyle = catalog.Find("quay_gargoyle");
            Assert.IsNotNull(bat, "Missing generated model: dock_bat");
            Assert.IsNotNull(zombie, "Missing generated model: quay_zombie");
            Assert.IsNotNull(gargoyle, "Missing generated model: quay_gargoyle");
            Assert.Less(bat.Size.y, zombie.Size.y, "The bat must stay the smallest silhouette.");
            Assert.Less(zombie.Size.y, gargoyle.Size.y, "The gargoyle must stay the heavy silhouette.");
        }

        [Test] public void MobsShipWithoutColliders()
        {
            var catalog = Resources.Load<HarborTripoModels>("HarborTripoModels");
            Assert.IsNotNull(catalog, "Generated model catalog is missing.");
            foreach (var id in Mobs)
            {
                var entry = catalog.Find(id);
                Assert.IsNotNull(entry, "Missing generated model: " + id);
                foreach (var collider in entry.Prefab.GetComponentsInChildren<Collider>(true))
                    Assert.Fail(id + " carries a mesh collider: " + collider.name);
            }
        }
    }
}
