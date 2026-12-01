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
    /// <item>Skim it: the boost is spent and a standing ribbon lies alongside, ahead; fly close beside it, without
    /// touching, until skimming has charged the boost. If it's missed, a new one lies ahead again.</item>
    /// <item>The duel: one Program launches behind and follows you; it doesn't fire, lay a ribbon or steer round yours.
    /// Turn across its nose while laying and it flies into your ribbon. A gun kill sends another; the step lets you
    /// through after a minute regardless.</item>
    /// </list>
    /// <see cref="ArenaLessons"/> runs the steps and their cards; this owns what they place and when each is done.
    /// </summary>
    public sealed class RibbonLesson : IDisposable
    {
        private const float LaySeconds = 2.5f, SkimSeconds = 2.5f, WallMissedSeconds = 20f, DuelSeconds = 60f;
        private const float WallFrom = 40f, WallTo = 260f, WallBeside = 14f, ProgramBehind = 75f, ProgramGain = 6f;

        private readonly ShipFlight ship;
        private readonly PlayerRibbon gear;
        private readonly Transform parent;
        private readonly ArenaBounds arena;
        private ProgramBuilder programs;
        private ProgramPilot program;
        private GameObject wall;
        private float done, placedAt;
        private bool ribbonKill;

        public RibbonLesson(ShipFlight ship, Transform parent)
        {
            this.ship = ship;
            this.parent = parent;
            gear = ship != null ? ship.GetComponent<PlayerRibbon>() : null;
            arena = UnityEngine.Object.FindAnyObjectByType<ArenaBounds>();
        }

        /// <summary>The jet carries a ribbon, so the lesson can run.</summary>
        public bool Available => gear != null && arena != null;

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
                    if (gear.SkimRate > 0f) done += dt;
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
        }

        public void Dispose()
        {
            Leave();
            programs?.Dispose();
        }

        /// <summary>A standing ribbon on the level, alongside and ahead, on your right.</summary>
        private void PlaceWall()
        {
            if (wall != null) UnityEngine.Object.Destroy(wall);
            Flat(out Vector3 ahead, out Vector3 right);
            Vector3 start = ship.transform.position + right * WallBeside;
            wall = CourseRibbon.Place(start + ahead * WallFrom, start + ahead * WallTo, parent).gameObject;
            placedAt = Time.time;
        }

        private void LaunchProgram()
        {
            if (program != null) UnityEngine.Object.Destroy(program.gameObject);
            programs ??= new ProgramBuilder(arena.transform);
            Flat(out Vector3 ahead, out _);
            ribbonKill = false;
            program = programs.Build(parent, ship.transform.position - ahead * ProgramBehind, // at your height, on your line
                Quaternion.LookRotation(ahead, Vector3.up), ship.Tuning, arena.Limits, ship.transform,
                Array.Empty<Post>(), Array.Empty<DrawFireTurret>(), ship.CruiseSpeed + ProgramGain, false, // a little faster: it closes
                strike => ribbonKill = strike.Ribbon == gear.Ribbon);
            program.HoldFire = true;
            program.AvoidsRibbons = false;
            program.KeepDistance = 6f; // it closes on your tail...
            program.AimBelow = 4.5f; // ...low, where your ribbon hangs...
            program.GetComponent<RibbonContact>().Radius = 3f; // ...and skimming over the glass counts as flying into it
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
