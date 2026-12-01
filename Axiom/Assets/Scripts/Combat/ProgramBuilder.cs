using System;
using System.Collections.Generic;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeometricFlight.Combat
{
    /// <summary>
    /// Builds Programs for the arena's lessons and the mastery test: an Orange delta the size of the player's jet with lit
    /// edges and wingtip vapour, the tells of its emitter and gun, a pilot on the player's own flight law, a body that
    /// breaks on hits or on touching any ribbon, and its own ribbon if asked. Its materials are tinted from the scene's own
    /// (a turret's and the arena edge's), so it looks like the arena around it. Dispose of the builder to release them.
    /// </summary>
    public sealed class ProgramBuilder : IDisposable
    {
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Material hull, edges, vapour, ribbon;

        /// <summary>The shot a Program fires (the scene's turret shot), or null.</summary>
        public Projectile Shot { get; }

        /// <param name="arena">The arena, whose <c>ArenaEdge</c> line material lights the Program's edges.</param>
        public ProgramBuilder(Transform arena)
        {
            EnemyTurret template = UnityEngine.Object.FindAnyObjectByType<EnemyTurret>(FindObjectsInactive.Include);
            Shot = template != null ? template.ProjectilePrefab : null;
            Renderer[] parts = template != null ? template.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            Transform edge = arena != null ? arena.Find("ArenaEdge") : null;
            Material line = edge != null ? edge.GetComponent<MeshRenderer>().sharedMaterial : null;
            hull = Tint(parts.Length > 0 ? parts[0].sharedMaterial : null, AxiomPalette.Orange, 1f);
            edges = Tint(line, AxiomPalette.Orange, 3f);
            vapour = Tint(line, AxiomPalette.Light, 1.6f);
            ribbon = RibbonLooks.Create(AxiomPalette.Orange, AxiomPalette.Hot, "Light Ribbon (Program)");
            if (ribbon != null) owned.Add(ribbon);
        }

        /// <summary>A Program launched at <paramref name="position"/> after <paramref name="quarry"/>, under
        /// <paramref name="parent"/>. <paramref name="onStruck"/> hears a ribbon strike before the body breaks for it.</summary>
        public ProgramPilot Build(Transform parent, Vector3 position, Quaternion attitude, ArenaFlightTuning tuning,
            ArenaLimits limits, Transform quarry, IReadOnlyList<Post> posts, IReadOnlyList<DrawFireTurret> turrets,
            float speed, bool laysRibbon, Action<RibbonStrike> onStruck = null)
        {
            var root = new GameObject("Program");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, attitude);
            root.AddComponent<BoxCollider>().size = new Vector3(3f, 1.2f, 3f);
            var shape = new GameObject("Hull");
            shape.transform.SetParent(root.transform, false);
            shape.AddComponent<PrototypeMesh>();
            shape.GetComponent<MeshRenderer>().sharedMaterial = hull;
            Vector3 nose = new Vector3(0f, 0f, 2.5f), left = new Vector3(-2f, 0f, -1.4f), right = new Vector3(2f, 0f, -1.4f);
            Vector3 ridge = new Vector3(0f, 0.5f, -0.5f);
            Lines(root.transform, new List<Vector3> { nose, left, left, right, right, nose, ridge, nose, ridge, left, ridge, right });
            var trails = root.AddComponent<TurnVapour>();
            trails.Build(left, right, vapour);

            ShootableTarget body = root.AddComponent<ShootableTarget>(); // after the visuals, which it hides when it breaks
            ProgramPilot pilot = root.AddComponent<ProgramPilot>();
            int layers = LayerMask.GetMask("Default", "Player");
            pilot.Configure(tuning, limits, quarry, posts, turrets, Shot, layers, layers);
            pilot.Launch(position, attitude, speed);
            trails.PullFraction = () => TurnVapour.Pull(pilot.State.Spin, pilot.LoopRate);
            root.AddComponent<ProgramTells>().Configure(pilot); // its emitter readies a ribbon, its gun flashes
            if (laysRibbon && ribbon != null)
            {
                Ribbon own = new GameObject("Program ribbon").AddComponent<Ribbon>(); // outlives a derez until it fades
                own.transform.SetParent(parent, false);
                own.Configure(root.transform, ribbon);
                pilot.OwnRibbon = own;
            }
            root.AddComponent<RibbonContact>().Struck += strike =>
            {
                onStruck?.Invoke(strike);
                if (!body.IsDestroyed) body.ApplyHit(body.RemainingHitPoints);
            };
            return pilot;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object o in owned) if (o != null) UnityEngine.Object.Destroy(o);
            owned.Clear();
        }

        private Material Tint(Material source, Color color, float intensity)
        {
            if (source == null) return null;
            var m = new Material(source) { name = source.name + " (Program)", hideFlags = HideFlags.HideAndDontSave };
            m.SetColor("_BaseColor", AxiomPalette.MaterialColor(m, "_BaseColor", color, intensity));
            owned.Add(m);
            return m;
        }

        private void Lines(Transform parent, List<Vector3> points)
        {
            var mesh = new Mesh { name = "Program edges", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            var indices = new int[points.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
            owned.Add(mesh);
            var go = new GameObject("Edges");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = edges;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
