using GeometricFlight.Core;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>What keeps a jet and a Program safe inside the stadium: a lift waits while the jet is over its column,
    /// and computer pilots keep inside the walls.</summary>
    public sealed class StadiumSafetyTests
    {
        [Test]
        public void ALiftsColumnCoversTheJetOverItBelowTheClimbAndNotBesideOrAbove()
        {
            Vector3 foot = new Vector3(100f, 0f, 200f);
            Assert.That(FloorLift.InColumn(foot, new Vector3(110f, 40f, 210f), 60f, 30f), Is.True, "over it, low");
            Assert.That(FloorLift.InColumn(foot, new Vector3(160f, 40f, 200f), 60f, 30f), Is.False, "beside it");
            Assert.That(FloorLift.InColumn(foot, new Vector3(100f, 120f, 200f), 60f, 30f), Is.False, "well above the climb");
        }

        [Test]
        public void ComputerPilotsKeepTheArenasLimitsUntilAStadiumSetsTheirCircle()
        {
            var go = new GameObject("Arena (test)") { hideFlags = HideFlags.DontSave };
            try
            {
                var arena = go.AddComponent<ArenaBounds>();
                Assert.That(arena.PilotLimits.Radius, Is.EqualTo(arena.Limits.Radius), "no stadium: the arena's own");
                arena.Widen(1700f);
                arena.KeepPilotsWithin(new Vector3(0f, 0f, 7008f), 950f);
                Assert.That(arena.Limits.Radius, Is.EqualTo(1700f), "the walls are the player's edge");
                Assert.That(arena.PilotLimits.Radius, Is.EqualTo(950f), "Programs keep inside the walls");
                Assert.That(arena.PilotLimits.Center.z, Is.EqualTo(7008f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
