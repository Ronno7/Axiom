using GeometricFlight.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>The entry's front draws pieces in along their length rather than switching them on whole.</summary>
    public sealed class BuildCrossingTests
    {
        private GameObject piece;
        private Material own, construction;

        [SetUp]
        public void MakeAPieceFromZ10ToZ30()
        {
            piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.hideFlags = HideFlags.DontSave;
            piece.transform.position = new Vector3(0f, 0f, 20f);
            piece.transform.localScale = new Vector3(1f, 1f, 20f);
            own = new Material(Shader.Find("Hidden/InternalErrorShader")) { hideFlags = HideFlags.DontSave };
            construction = new Material(Shader.Find("Hidden/InternalErrorShader")) { hideFlags = HideFlags.DontSave };
            piece.GetComponent<Renderer>().sharedMaterial = own;
        }

        [TearDown]
        public void RemoveThePiece()
        {
            Object.DestroyImmediate(piece);
            Object.DestroyImmediate(own);
            Object.DestroyImmediate(construction);
        }

        [Test]
        public void APieceIsHiddenAheadDrawnInTheConstructionWhileCrossedAndItsOwnOncePassed()
        {
            var renderer = piece.GetComponent<Renderer>();
            var crossing = new BuildCrossing(construction);
            crossing.Add(renderer);

            crossing.Sample(5f);
            Assert.That(renderer.enabled, Is.False, "the front hasn't reached it");

            crossing.Sample(18f);
            Assert.That(renderer.enabled, "the front is partway along it");
            Assert.That(renderer.sharedMaterial, Is.EqualTo(construction));
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Assert.That(block.GetFloat(BuildCrossing.FrontId), Is.EqualTo(18f), "cut off at the front");

            crossing.Sample(31f);
            Assert.That(renderer.enabled);
            Assert.That(renderer.sharedMaterial, Is.EqualTo(own), "back in its own material once passed");
            Assert.That(renderer.HasPropertyBlock(), Is.False);

            crossing.Sample(float.NegativeInfinity);
            Assert.That(renderer.enabled, Is.False, "a front moved back hides it again");
        }

        [Test]
        public void WithoutAConstructionMaterialAPieceAppearsWholeOnceThePassedFront()
        {
            var renderer = piece.GetComponent<Renderer>();
            var crossing = new BuildCrossing(null);
            crossing.Add(renderer);
            crossing.Sample(18f);
            Assert.That(renderer.enabled, Is.False, "nothing stands ahead of the front");
            crossing.Sample(30.5f);
            Assert.That(renderer.enabled);
            Assert.That(renderer.sharedMaterial, Is.EqualTo(own));
        }

        [Test]
        public void AWholeObjectIsDeactivatedAheadOfTheFrontWithItsColliders()
        {
            var crossing = new BuildCrossing(construction);
            crossing.Add(piece);
            crossing.Sample(0f);
            Assert.That(piece.activeSelf, Is.False);
            crossing.Sample(11f);
            Assert.That(piece.activeSelf, "active from its near end");
            crossing.Complete();
            Assert.That(piece.GetComponent<Renderer>().sharedMaterial, Is.EqualTo(own));
        }

        [Test]
        public void TheStageFollowsTheFrontAcrossAPiece()
        {
            Assert.That(BuildCrossing.StageAt(5f, 10f, 30f, true), Is.EqualTo(BuildCrossing.Stage.Hidden));
            Assert.That(BuildCrossing.StageAt(10f, 10f, 30f, true), Is.EqualTo(BuildCrossing.Stage.Crossing));
            Assert.That(BuildCrossing.StageAt(10f, 10f, 30f, false), Is.EqualTo(BuildCrossing.Stage.Hidden));
            Assert.That(BuildCrossing.StageAt(30f, 10f, 30f, true), Is.EqualTo(BuildCrossing.Stage.Built));
        }
    }
}
