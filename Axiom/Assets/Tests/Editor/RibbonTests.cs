using System.Collections.Generic;
using System.Reflection;
using GeometricFlight.Combat;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class RibbonTests
    {
        [Test]
        public void ALaidSectionGainsHeightAlongItsOwnBankAndKeepsItsTopRail()
        {
            var up = Vector3.right;
            var seam = new RibbonSample(-up, -0.4f * up, Vector3.zero, Vector3.forward * 0.05f, 2f, 1, 5f);
            Assert.That(RibbonRules.SettledSection(seam, up, 0f).Low, Is.EqualTo(seam.Low));
            var wall = RibbonRules.SettledSection(seam, up, 4f);
            Assert.That(wall.Low.x, Is.EqualTo(-1.18f).Within(0.0001f));
            Assert.That(wall.Bend.x, Is.EqualTo(-0.472f).Within(0.0001f));
            Assert.That(wall.High, Is.EqualTo(seam.High));
            Assert.That(wall.HalfWidth, Is.EqualTo(seam.HalfWidth));
            Assert.That(wall.Bounds.Contains(wall.Low), Is.True);
        }

        /// <summary>A straight upright ribbon laid north along x = 0 at 50 m up, 6 m tall, one cross-section every 2.5 m
        /// from z = 0 to z = 100, laid one second apart per 30 m (the jet at cruise).</summary>
        private static List<RibbonSample> Straight(int stroke = 1, float startTime = 0f)
        {
            var samples = new List<RibbonSample>();
            for (int i = 0; i <= 40; i++)
            {
                float z = 2.5f * i;
                samples.Add(new RibbonSample(new Vector3(0f, 47f, z), new Vector3(0f, 53f, z), startTime + z / 30f, stroke));
            }
            return samples;
        }

        [Test]
        public void EachStripKeepsTheJetsBank()
        {
            RibbonRules.Strip(Vector3.zero, Quaternion.identity, 6f, out Vector3 low, out Vector3 high);
            Assert.That(high, Is.EqualTo(Vector3.zero), "Its top edge is the jet's path.");
            Assert.That(high - low, Is.EqualTo(new Vector3(0f, 6f, 0f)), "Level flight lays an upright wall below it.");
            RibbonRules.Strip(Vector3.zero, Quaternion.Euler(0f, 0f, -90f), 6f, out low, out high);
            Assert.That(Mathf.Abs((high - low).y), Is.LessThan(0.001f), "Banked 90 degrees, the sheet lies flat.");
            Assert.That((high - low).magnitude, Is.EqualTo(6f).Within(0.001f));
        }

        [Test]
        public void FlyingThroughTheSheetTouchesIt()
        {
            List<RibbonSample> ribbon = Straight();
            bool hit = RibbonRules.Hits(ribbon, 10f, Ribbon.Spared, false, new Vector3(-2f, 50f, 40f),
                new Vector3(2f, 50f, 40f), 1.4f);
            Assert.That(hit, Is.True);
        }

        [Test]
        public void FlyingBesideTheSheetDoesNot()
        {
            List<RibbonSample> ribbon = Straight();
            Assert.That(RibbonRules.Hits(ribbon, 10f, Ribbon.Spared, false, new Vector3(5f, 50f, 30f),
                new Vector3(5f, 50f, 31f), 1.4f), Is.False, "Five metres to the side.");
            Assert.That(RibbonRules.Hits(ribbon, 10f, Ribbon.Spared, false, new Vector3(-2f, 56f, 40f),
                new Vector3(2f, 56f, 40f), 1.4f), Is.False, "Over the top of the sheet.");
        }

        [Test]
        public void EndingAFrameTooCloseTouchesIt()
        {
            List<RibbonSample> ribbon = Straight();
            Assert.That(RibbonRules.Hits(ribbon, 10f, Ribbon.Spared, false, new Vector3(3f, 50f, 40f),
                new Vector3(1f, 50f, 40f), 1.4f), Is.True);
        }

        [Test]
        public void OnlyTheNewestStretchOfYourOwnRibbonIsSpared()
        {
            List<RibbonSample> ribbon = Straight();
            float now = 100f / 30f; // the last cross-section was laid just now
            Vector3 newest = new Vector3(0f, 52.5f, 99f), older = new Vector3(0f, 50f, 40f);
            Assert.That(RibbonRules.Hits(ribbon, now, Ribbon.Spared, true, newest + Vector3.left * 2f,
                newest + Vector3.right * 2f, 1.4f), Is.False, "The ribbon you are laying can't touch you.");
            Assert.That(RibbonRules.Hits(ribbon, now, Ribbon.Spared, true, older + Vector3.left * 2f,
                older + Vector3.right * 2f, 1.4f), Is.True, "Your own older ribbon derezzes you.");
            Assert.That(RibbonRules.Hits(ribbon, now, Ribbon.Spared, false, newest + Vector3.left * 2f,
                newest + Vector3.right * 2f, 1.4f), Is.True, "Anyone else's newest ribbon is as deadly as the rest.");
        }

        [Test]
        public void ANewStretchHasItsFullHeightAtBirth()
        {
            var ribbon = new List<RibbonSample>
            {
                new RibbonSample(new Vector3(0f, 44f, 0f), new Vector3(0f, 50f, 0f), 0f, 1),
                new RibbonSample(new Vector3(0f, 44f, 10f), new Vector3(0f, 50f, 10f), 0f, 1),
            };
            Vector3 low = new Vector3(0f, 45.5f, 5f);
            foreach (float age in new[] { 0f, 0.25f, 1f })
                Assert.That(RibbonRules.Hits(ribbon, age, Ribbon.Spared, false, low + Vector3.left * 2f,
                    low + Vector3.right * 2f, 1.4f), Is.True);
        }

        [Test]
        public void TheVeryFirstPanelFollowsTheKeelReturnAndHasPhysicalWidth()
        {
            var high = new Vector3(0f, 0.105f, -1.324f);
            var bend = new Vector3(0f, -0.457f, -0.933f);
            var low = new Vector3(0f, -0.422f, -0.695f);
            Vector3 half = Vector3.right * 0.056f, step = Vector3.forward * 0.15f;
            var samples = new[] { new RibbonSample(low, bend, high, half, 0f, 1, 0f),
                new RibbonSample(low + step, bend + step, high + step, half, 0f, 1, step.magnitude) };
            Vector3 heel = bend + step * 0.5f;
            Assert.That(RibbonRules.Hits(samples, 0f, 0f, false, heel - Vector3.right, heel + Vector3.right, 0.001f), Is.True);
            Vector3 below = heel + Vector3.down * 0.02f;
            Assert.That(RibbonRules.Hits(samples, 0f, 0f, false, below - Vector3.right, below + Vector3.right, 0.001f), Is.False);
            float clearance = RibbonRules.Nearest(samples, 0f, 0f, false, heel + half + Vector3.right * 0.2f, out Vector3 contact);
            Assert.That(clearance, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(contact.x, Is.EqualTo(0.056f).Within(0.0001f));
        }

        [Test]
        public void BentSeamIsSampledInWorldSpaceAndTheLastCutStaysOnRelease()
        {
            var jet = new GameObject("Jet");
            var world = new GameObject("Ribbon");
            try
            {
                Transform Mark(string name, Vector3 local)
                {
                    var marker = new GameObject(name).transform;
                    marker.SetParent(jet.transform, false);
                    marker.localPosition = local;
                    return marker;
                }
                Transform high = Mark("Ribbon_Seam_Upper", new Vector3(0f, 0.12f, -1.35f));
                Transform knee = Mark("Ribbon_Seam_Bend", new Vector3(0f, -0.38f, -0.98f));
                Transform low = Mark("Ribbon_Seam_Lower", new Vector3(0f, -0.42f, -0.70f));
                Transform side = Mark("Ribbon_Seam_Side", high.localPosition + Vector3.right * 0.056f);
                jet.transform.SetPositionAndRotation(new Vector3(11f, 5f, -3f), Quaternion.Euler(9f, 36f, 28f));
                var ribbon = world.AddComponent<Ribbon>();
                ribbon.Configure(jet.transform, null);
                MethodInfo update = typeof(Ribbon).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
                ribbon.Laying = true;
                update.Invoke(ribbon, null);
                RibbonSample first = ribbon.Samples[0];
                Assert.That(first.Bend, Is.EqualTo(knee.position));
                jet.transform.position += jet.transform.forward * 0.21f; // below the fixed-section spacing
                update.Invoke(ribbon, null);
                Assert.That(ribbon.Samples.Count, Is.EqualTo(2));
                RibbonSample tip = ribbon.Samples[1];
                Assert.That(tip.High, Is.EqualTo(high.position));
                Assert.That(tip.Bend, Is.EqualTo(knee.position));
                Assert.That(tip.Low, Is.EqualTo(low.position));
                Assert.That(tip.HalfWidth, Is.EqualTo(side.position - high.position));
                CollectionAssert.Contains(world.GetComponent<MeshFilter>().sharedMesh.vertices, tip.Bend + tip.HalfWidth);
                Vector3 face = (first.Bend + tip.Bend + first.HalfWidth + tip.HalfWidth) * 0.5f;
                Assert.That(ribbon.Nearest(face, null, out _), Is.LessThan(0.0001f));
                Assert.That(ribbon.Hits(face + tip.HalfWidth, face - tip.HalfWidth, 0.001f, world.transform), Is.True);
                ribbon.Laying = false;
                jet.transform.position += jet.transform.forward * 4f;
                update.Invoke(ribbon, null);
                Assert.That(ribbon.Samples[1].Low, Is.EqualTo(tip.Low));
                Assert.That(ribbon.Samples[0].High, Is.EqualTo(first.High));
                ribbon.Laying = true;
                update.Invoke(ribbon, null);
                Assert.That(ribbon.Samples[2].Stroke, Is.Not.EqualTo(tip.Stroke));
            }
            finally
            {
                Object.DestroyImmediate(world);
                Object.DestroyImmediate(jet);
            }
        }

        [Test]
        public void TheForecastFindsTheCrossingAndKnowsWhenAStripWillBeGone()
        {
            List<RibbonSample> ribbon = Straight(); // x = 0, laid over the first 3.3 s, 47 to 53 m up
            var from = new Vector3(-30f, 50f, 40f);
            float t = RibbonRules.FirstContact(ribbon, 10f, Ribbon.Spared, false, 30f, from, Vector3.right * 30f, 1.5f, 1.4f,
                out Vector3 point);
            Assert.That(t, Is.InRange(0.8f, 1.1f), "30 m away at 30 m/s, touching about a second out");
            Assert.That(point.x, Is.EqualTo(0f).Within(0.01f), "the point is on the ribbon");
            Assert.That(RibbonRules.FirstContact(ribbon, 10f, Ribbon.Spared, false, 30f, new Vector3(-30f, 50f, 40f),
                Vector3.forward * 30f, 1.5f, 1.4f, out _), Is.EqualTo(-1f), "flying alongside never meets it");
            Assert.That(RibbonRules.FirstContact(ribbon, 10f, Ribbon.Spared, false, 9.5f, from, Vector3.right * 30f, 1.5f, 1.4f,
                out _), Is.EqualTo(-1f), "a strip that will have faded by then is no threat");
        }

        [Test]
        public void LettingGoLeavesAGap()
        {
            var ribbon = new List<RibbonSample>();
            ribbon.AddRange(Straight(1).GetRange(0, 10));            // z 0 to 22.5
            ribbon.AddRange(Straight(2).GetRange(20, 10));           // z 50 to 72.5, a new stroke
            Vector3 gap = new Vector3(0f, 50f, 35f);
            Assert.That(RibbonRules.Hits(ribbon, 10f, Ribbon.Spared, false, gap + Vector3.left * 2f,
                gap + Vector3.right * 2f, 1.4f), Is.False);
        }

        [Test]
        public void TheNearestDistanceIsToTheSheet()
        {
            List<RibbonSample> ribbon = Straight();
            float d = RibbonRules.Nearest(ribbon, 10f, Ribbon.Spared, false, new Vector3(7f, 50f, 40f), out Vector3 closest);
            Assert.That(d, Is.EqualTo(7f).Within(0.01f));
            Assert.That(closest.x, Is.EqualTo(0f).Within(0.01f));
            Assert.That(RibbonRules.Nearest(new List<RibbonSample>(), 0f, Ribbon.Spared, false, Vector3.zero, out _),
                Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void SkimmingChargesBoostAndAnEnemysRibbonChargesTwice()
        {
            Assert.That(RibbonRules.SkimRate(12f, false), Is.EqualTo(0f), "Too far to skim.");
            Assert.That(RibbonRules.SkimRate(2f, false), Is.EqualTo(0.25f), "Close: the full rate.");
            Assert.That(RibbonRules.SkimRate(2f, true), Is.EqualTo(0.5f), "Beside an enemy's: twice.");
            Assert.That(RibbonRules.SkimRate(6.5f, false), Is.EqualTo(0.125f).Within(0.001f), "Halfway out: half.");
        }
    }
}
