using System;
using GeometricFlight.Combat;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// The arena's ribbon lesson, after EMP:
    /// <list type="number">
    /// <item>Lay it: RIBBON is issued; hold it for a few seconds of ribbon.</item>
    /// <item>Skim it: the boost is spent and a long standing ribbon lies alongside, ahead, with a lane of light dashes
    /// beside it at skimming distance, the next dash flagged SKIM. Fly the lane: the speed surges (SURGE) and the boost
    /// charges. Done after a few seconds of close skimming; if it's missed, a new one lies ahead again.</item>
    /// <item>The duel: one Program launches behind and follows you; it doesn't fire, lay a ribbon or steer round yours.
    /// Turn across its nose while laying and it flies into your ribbon. A gun kill sends another; the step lets you
    /// through after a minute regardless.</item>
    /// </list>
    /// <see cref="ArenaLessons"/> runs the steps and their cards; this owns what they place and when each is done.
    /// </summary>
    public sealed class RibbonLesson : IDisposable
    {
        private const float LaySeconds = 2.5f, SkimSeconds = 2.5f, WallMissedSeconds = 30f, DuelSeconds = 60f;
        private const float WallFrom = 60f, WallTo = 700f, WallBeside = 14f, ProgramBehind = 75f, ProgramGain = 6f;
        /// <summary>The lane: this far off the ribbon's face (a strong surge with room to spare), a dash this long every
        /// so many metres. A skim at least this close counts toward the step.</summary>
        private const float LaneOff = 5.5f, DashLength = 6f, DashEvery = 30f, DashWidth = 0.35f, CloseShare = 0.5f;
        private const float LaunchClearance = 12f, LaunchStep = 40f;

        private readonly ShipFlight ship;
        private readonly PlayerRibbon gear;
        private readonly Transform parent;
        private readonly ArenaBounds arena;
        private readonly Material laneMaterial;
        private readonly System.Collections.Generic.List<Transform> lane = new System.Collections.Generic.List<Transform>();
        private ProgramBuilder programs;
        private ProgramPilot program;
        private GameObject wall;
        private float done, placedAt;
        private bool ribbonKill;

        public RibbonLesson(ShipFlight ship, Transform parent, Material laneMaterial = null)
        {
            this.ship = ship;
            this.parent = parent;
            this.laneMaterial = laneMaterial;
            gear = ship != null ? ship.GetComponent<PlayerRibbon>() : null;
            arena = UnityEngine.Object.FindAnyObjectByType<ArenaBounds>();
        }

        /// <summary>The jet carries a ribbon, so the lesson can run.</summary>
        public bool Available => gear != null && arena != null;

        /// <summary>The skim lane's next dash ahead of the ship, for the SKIM flag; null when there's no lane.</summary>
        public Transform LaneMark
        {
            get
            {
                if (wall == null || ship == null) return null;
                Vector3 at = ship.transform.position;
                foreach (Transform dash in lane)
                    if (dash != null && Vector3.Dot(dash.position - at, dash.forward) > 0f) return dash;
                return null;
            }
        }

        /// <summary>The jet is skimming close enough to count toward the skim step.</summary>
        public bool SkimmingClose => gear != null && gear.SkimShare >= CloseShare;

        /// <summary>Said when a gun kill ends the duel instead of the ribbon.</summary>
        public event Action GunKill;

        public void Begin(ArenaLessons.Step step)
        {
            Leave();
            done = 0f;
            switch (step)
            {
                case ArenaLessons.Step.RibbonLay:
                    gear.Issue();
                    break;
                case ArenaLessons.Step.RibbonSkim:
                    ship.EmptyBoost();
                    PlaceWall();
                    break;
                case ArenaLessons.Step.RibbonDuel:
                    LaunchProgram();
                    break;
            }
        }

        /// <summary>One frame of <paramref name="step"/>; true once it's done.</summary>
        public bool Tick(ArenaLessons.Step step, float stepTime)
        {
            float dt = Time.deltaTime;
            switch (step)
            {
                case ArenaLessons.Step.RibbonLay:
                    if (gear.Ribbon.IsDeploying) done += dt;
                    return done >= LaySeconds;
                case ArenaLessons.Step.RibbonSkim:
                    if (gear.SkimShare >= CloseShare) done += dt;
                    if (done <= 0f && Time.time - placedAt > WallMissedSeconds) PlaceWall(); // missed it: another, ahead
                    return done >= SkimSeconds;
                case ArenaLessons.Step.RibbonDuel:
                    if (program != null && program.GetComponent<ShootableTarget>().IsDestroyed)
                    {
                        if (ribbonKill) return true;
                        GunKill?.Invoke();
                        LaunchProgram();
                    }
                    return stepTime >= DuelSeconds;
            }
            return true;
        }

        /// <summary>Takes away what the steps placed (a step ending, a retry, a skip).</summary>
        public void Leave()
        {
            if (wall != null) UnityEngine.Object.Destroy(wall);
            if (program != null) UnityEngine.Object.Destroy(program.gameObject);
            wall = null;
            program = null;
            lane.Clear();
        }

        public void Dispose()
        {
            Leave();
            programs?.Dispose();
        }

        /// <summary>A standing ribbon on the level, alongside and ahead, on your right, and the skim lane beside it: light
        /// dashes at skimming distance on your side. The lane lives under the ribbon, so it goes with it.</summary>
        private void PlaceWall()
        {
            if (wall != null) UnityEngine.Object.Destroy(wall);
            lane.Clear();
            Flat(out Vector3 ahead, out Vector3 right);
            Vector3 start = ship.transform.position + right * WallBeside;
            CourseRibbon standing = CourseRibbon.Place(start + ahead * WallFrom, start + ahead * WallTo, parent);
            wall = standing.gameObject;
            placedAt = Time.time;
            if (laneMaterial == null) return;
            Vector3 lineStart = start - right * LaneOff;
            for (float d = WallFrom; d + DashLength <= WallTo; d += DashEvery)
            {
                var dash = new GameObject("Skim lane dash").transform;
                dash.SetParent(wall.transform, true);
                dash.SetPositionAndRotation(lineStart + ahead * (d + DashLength * 0.5f), Quaternion.LookRotation(ahead, Vector3.up));
                var line = dash.gameObject.AddComponent<LineRenderer>();
                line.sharedMaterial = laneMaterial;
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.SetPosition(0, Vector3.back * DashLength * 0.5f);
                line.SetPosition(1, Vector3.forward * DashLength * 0.5f);
                line.widthMultiplier = DashWidth;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lane.Add(dash);
            }
        }

        private void LaunchProgram()
        {
            if (program != null) UnityEngine.Object.Destroy(program.gameObject);
            programs ??= new ProgramBuilder(arena.transform);
            Flat(out Vector3 ahead, out Vector3 right);
            ribbonKill = false;
            Vector3 behind = ship.transform.position - ahead * ProgramBehind; // at your height, on your line
            program = programs.Build(parent, ClearOfRibbons(behind, right), Quaternion.LookRotation(ahead, Vector3.up),
                ship.Tuning, arena.PilotLimits, ship.transform, Array.Empty<Post>(), Array.Empty<DrawFireTurret>(), ship.CruiseSpeed + ProgramGain, false, // a little faster: it closes
                strike => ribbonKill = strike.Ribbon == gear.Ribbon);
            program.HoldFire = true;
            program.AvoidsRibbons = false;
            program.KeepDistance = 6f; // it closes on your tail...
            program.AimBelow = 4.5f; // ...low, where your ribbon hangs...
            program.GetComponent<RibbonContact>().Radius = 3f; // ...and skimming over the glass counts as flying into it
        }

        /// <summary>The launch point, or the nearest spot beside or above it that no ribbon fills. A ribbon still standing
        /// from the earlier steps would derez the Program the moment it appeared, before the player ever saw it.</summary>
        private static Vector3 ClearOfRibbons(Vector3 point, Vector3 right)
        {
            Vector3[] offsets = { Vector3.zero, right, -right, Vector3.up, right * 2f, -right * 2f };
            foreach (Vector3 offset in offsets)
            {
                Vector3 candidate = point + offset * LaunchStep;
                bool clear = true;
                foreach (Ribbon ribbon in Ribbon.All)
                    if (ribbon.Nearest(candidate, null, out _) < LaunchClearance) clear = false;
                if (clear) return candidate;
            }
            return point;
        }

        private void Flat(out Vector3 ahead, out Vector3 right)
        {
            ahead = ship.transform.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 1e-4f ? ahead.normalized : Vector3.forward;
            right = new Vector3(ahead.z, 0f, -ahead.x);
        }
    }
}
