using Inktober2026.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Inktober2026.Tests.EditMode
{
    public class RelicEmissionPulseTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void IntensityGoesBetweenTheTwoLimitsOnceInAPeriod()
        {
            Assert.AreEqual(1f, RelicEmissionPulse.CalculateIntensity(0f, 2f, 0.5f, 1.5f), Tolerance);
            Assert.AreEqual(1.5f, RelicEmissionPulse.CalculateIntensity(0.5f, 2f, 0.5f, 1.5f), Tolerance);
            Assert.AreEqual(0.5f, RelicEmissionPulse.CalculateIntensity(1.5f, 2f, 0.5f, 1.5f), Tolerance);
            Assert.AreEqual(1.5f, RelicEmissionPulse.CalculateIntensity(2.5f, 2f, 0.5f, 1.5f), Tolerance);
        }

        [Test]
        public void EveryRelicPrefabHasTheGlow()
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Relics" });

            Assert.AreEqual(9, guids.Length);
            foreach (var guid in guids)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(prefab.GetComponent<RelicEmissionPulse>(), prefab.name);
            }
        }
    }
}
