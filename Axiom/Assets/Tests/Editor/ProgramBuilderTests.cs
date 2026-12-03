using System;
using GeometricFlight.Combat;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class ProgramBuilderTests
    {
        private static readonly ArenaLimits Open = new ArenaLimits(Vector3.zero, 5000f, 2f, 1000f);

        private static ProgramPilot Build(ProgramBuilder builder, Transform parent) =>
            builder.Build(parent, Vector3.up * 50f, Quaternion.identity, new ArenaFlightTuning(), Open, null,
                Array.Empty<Post>(), Array.Empty<DrawFireTurret>(), 30f, false);

        [Test]
        public void AJetModelReplacesTheStandInDelta()
        {
            var parent = new GameObject("Programs").transform;
            var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(model.GetComponent<Collider>());
            model.name = "Jet model";
            var builder = new ProgramBuilder(null, model);
            try
            {
                Transform program = Build(builder, parent).transform;
                Transform hull = program.Find("Hull");
                Assert.That(hull, Is.Not.Null, "the model stands where the stand-in did");
                Assert.That(hull.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(model.GetComponent<MeshFilter>().sharedMesh));
                Assert.That(program.Find("Edges"), Is.Null, "no stand-in edges round the model");
                Assert.That(program.GetComponentsInChildren<Collider>().Length, Is.EqualTo(1), "only the body's box");
            }
            finally
            {
                builder.Dispose();
                UnityEngine.Object.DestroyImmediate(parent.gameObject);
                UnityEngine.Object.DestroyImmediate(model);
            }
        }

        [Test]
        public void WithoutAModelItFliesTheStandInDelta()
        {
            var parent = new GameObject("Programs").transform;
            var builder = new ProgramBuilder(null);
            try
            {
                Transform program = Build(builder, parent).transform;
                Assert.That(program.Find("Hull").GetComponent<PrototypeMesh>(), Is.Not.Null, "the stand-in delta");
                Assert.That(program.Find("Edges"), Is.Not.Null, "the stand-in's lit edges");
            }
            finally
            {
                builder.Dispose();
                UnityEngine.Object.DestroyImmediate(parent.gameObject);
            }
        }
    }
}
