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
    /// <item>Skim it: the boost is spent and a long grey ribbon stands across the arena's middle, its near end just
    /// ahead, with a lane of light dashes beside it at skimming distance, the next dash flagged SKIM. Fly the lane: the
    /// speed surges (SURGE) and the boost charges. Done after a few seconds of close skimming; if it's missed, a new one
    /// stands ahead again. Only then does the duel's Program arrive.</item>
    /// <item>The duel: one Program launches behind and follows you; it doesn't fire, lay a ribbon or steer round yours.
    /// Turn across its nose while laying and it flies into your ribbon. A gun kill sends another; the step lets you
    /// through after a minute regardless.</item>
    /// <item>The missile: a Program launches well behind, without a gun, and locks on (the MISSILE warning, steady) then
    /// fires (flashing). Hold the ribbon as it closes and the missile derezzes in it; a hard break close in beats it too.
    /// A hit and it fires again. Once one is beaten it stops firing and hangs back: turn and shoot it down. The step
    /// lets you through after its time regardless.</item>
    /// </list>
    /// <see cref="ArenaLessons"/> runs the steps and their cards; this owns what they place and when each is done.
    /// </summary>
    public sealed class RibbonLesson : IDisposable
    {
        private const float LaySeconds = 2.5f, SkimSeconds = 2.5f, WallMissedSeconds = 30f, DuelSeconds = 60f;
        private const float WallFrom = 60f, WallTo = 700f, WallBeside = 14f, ProgramBehind = 75f, ProgramGain = 6f;
        /// <summary>The skim ribbon's height band (it stands where a pilot flies, whatever height you're at) and the room
        /// it keeps from the arena's far wall.</summary>
        private const float SkimLow = 25f, SkimHigh = 60f, FarWallRoom = 150f;
        /// <summary>The missile step: where its Program launches behind you, the gap it keeps, how long the step runs.</summary>
        private const float LauncherBehind = 300f, LauncherKeep = 220f, MissileSeconds = 80f, RelaunchDelay = 3f;
        /// <summary>How far inside the computer pilots' circle the missile step's Program must start, metres.</summary>
        private const float LaunchInside = 120f;
        /// <summary>The lane: this far off the ribbon's face (a strong surge with room to spare), a dash this long every
        /// so many metres. A skim at least this close counts toward the step.</summary>
        private const float LaneOff = 5.5f, DashLength = 6f, DashEvery = 30f, DashWidth = 0.35f, CloseShare = 0.5f;
        private const float LaunchClearance = 12f, LaunchStep = 40f;

        private readonly ShipFlight ship;
        private readonly PlayerRibbon gear;
        private readonly Transform parent;
        private readonly ArenaBounds arena;
        private readonly Material laneMaterial;
        private readonly GameObject programJet;
        private readonly HomingMissile programMissile;
        private readonly System.Collections.Generic.List<Transform> lane = new System.Collections.Generic.List<Transform>();
        private ProgramBuilder programs;
        private ProgramPilot program;
        private GameObject wall;
        private float done, placedAt;
        private bool ribbonKill;
        private ProgramMissiles launcher;
        private HomingMissile tracked;
        private bool missileBeaten;
        private float relaunchAt = -1f;

        /// <param name="programJet">The Program's jet model, or null for the stand-in.</param>
        /// <param name="programMissile">The Program's missile, or null for the player's in Orange.</param>
        public RibbonLesson(ShipFlight ship, Transform parent, Material laneMaterial = null, GameObject programJet = null,
            HomingMissile programMissile = null)
        {
            this.ship = ship;
            this.parent = parent;
            this.laneMaterial = laneMaterial;
            this.programJet = programJet;
            this.programMissile = programMissile;
            gear = ship != null ? ship.GetComponent<PlayerRibbon>() : null;
            arena = UnityEngine.Object.FindAnyObjectByType<ArenaBounds>();
        }

        /// <summary>Gives the jet its ribbon without the lesson (the arena mode).</summary>
        public void Issue() => gear?.Issue();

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
        /// <summary>The missile step's Program fired.</summary>
        public event Action MissileLaunched;
        /// <summary>Its missile struck the jet.</summary>
        public event Action MissileHit;
        /// <summary>Its missile is beaten: true when a ribbon took it, false when it missed.</summary>
        public event Action<bool> MissileBeaten;
        /// <summary>The missile step's Program was destroyed before a missile was beaten, so another comes.</summary>
        public event Action LauncherLost;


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
                case ArenaLessons.Step.RibbonMissile:
                    missileBeaten = false;
                    LaunchLauncher();
                    break;
            }
        }

        /// <summary>The ship is down: the missile step's Program stops locking (its retry launches a fresh one).</summary>
        public void ShipDown()
        {
            if (launcher != null) launcher.Hold = true;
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
                case ArenaLessons.Step.RibbonMissile:
                    return WatchMissile() || stepTime >= MissileSeconds;
            }
            return true;
        }

        /// <summary>Follows the missile step: each launch, how each missile ends, then the Program's fate. True when done.</summary>
        private bool WatchMissile()
        {
            if (relaunchAt >= 0f)
            {
                if (Time.time >= relaunchAt) LaunchLauncher();
                return false;
            }
            if (launcher == null) return true;
            bool down = launcher.GetComponent<ShootableTarget>().IsDestroyed;
            if (missileBeaten) return down;
            HomingMissile flying = launcher.InFlight;
            if (flying != null && tracked == null) MissileLaunched?.Invoke();
            if (tracked != null && flying == null)
            {
                bool struckYou = tracked.Ended == MissileEnd.Struck && tracked.StruckWhat != null
                    && tracked.StruckWhat.IsChildOf(ship.transform);
                if (struckYou) MissileHit?.Invoke();
                else
                {
                    missileBeaten = true;
                    launcher.Hold = true; // one beaten is the lesson: now it's the target
                    MissileBeaten?.Invoke(tracked.Ended == MissileEnd.Ribbon);
                }
            }
            tracked = flying;
            if (down && !missileBeaten)
            {
                LauncherLost?.Invoke();
                relaunchAt = Time.time + RelaunchDelay; // a moment, then another
            }
            return false;
        }

        /// <summary>Takes away what the steps placed (a step ending, a retry, a skip).</summary>
        public void Leave()
        {
            if (wall != null) UnityEngine.Object.Destroy(wall);
            if (program != null) UnityEngine.Object.Destroy(program.gameObject);
            if (launcher != null) UnityEngine.Object.Destroy(launcher.gameObject);
            wall = null;
            program = null;
            launcher = null;
            tracked = null;
            relaunchAt = -1f;
            lane.Clear();
        }

        public void Dispose()
        {
            Leave();
            programs?.Dispose();
        }

        /// <summary>A standing ribbon on the level across the arena's middle: it runs from just ahead of you toward and past
        /// the centre, a little to your right, at a comfortable height, and the skim lane lies beside it, light dashes at
        /// skimming distance on your side. The lane lives under the ribbon, so it goes with it.</summary>
        private void PlaceWall()
        {
            if (wall != null) UnityEngine.Object.Destroy(wall);
            lane.Clear();
            SkimLine(ship.transform.position, arena.transform.position, arena.Radius, out Vector3 near, out Vector3 straight,
                out float length);
            ClearSkim(near, straight, length, LayerMask.GetMask("Default"), out Vector3 ahead, out Vector3 right);
            Vector3 start = near + right * WallBeside - ahead * WallFrom;
            CourseRibbon standing = CourseRibbon.Place(start + ahead * WallFrom, start + ahead * (WallFrom + length), parent);
            wall = standing.gameObject;
            placedAt = Time.time;
            if (laneMaterial == null) return;
            Vector3 lineStart = start - right * LaneOff;
            for (float d = WallFrom; d + DashLength <= WallFrom + length; d += DashEvery)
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
            programs ??= new ProgramBuilder(arena.transform, programJet, programMissile);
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

        /// <summary>The missile step's Program: well behind you on your line, no gun, missiles armed; it hangs back at lock
        /// range rather than closing.</summary>
        private void LaunchLauncher()
        {
            if (launcher != null) UnityEngine.Object.Destroy(launcher.gameObject);
            programs ??= new ProgramBuilder(arena.transform, programJet, programMissile);
            Flat(out Vector3 ahead, out Vector3 right);
            tracked = null;
            relaunchAt = -1f;
            Vector3 start = LauncherStart(ship.transform.position, ahead, arena.PilotLimits);
            ProgramPilot pilot = programs.Build(parent, ClearOfRibbons(start, right), Quaternion.LookRotation(ahead, Vector3.up),
                ship.Tuning, arena.PilotLimits, ship.transform, Array.Empty<Post>(), Array.Empty<DrawFireTurret>(),
                ship.CruiseSpeed + ProgramGain, false, guns: false, missiles: true);
            pilot.KeepDistance = LauncherKeep;
            launcher = pilot.GetComponent<ProgramMissiles>();
            if (launcher == null) UnityEngine.Object.Destroy(pilot.gameObject); // no missile to fire: the step lets you through
        }

        /// <summary>Where the missile step's Program starts: <see cref="LauncherBehind"/> behind the jet, or failing that
        /// behind to one side or beside it, whichever first lies well inside the computer pilots' circle (never in a wall
        /// or out over the city).</summary>
        public static Vector3 LauncherStart(Vector3 jet, Vector3 ahead, ArenaLimits pilots)
        {
            float[] bearings = { 180f, 135f, -135f, 90f, -90f };
            foreach (float bearing in bearings)
            {
                Vector3 point = jet + Quaternion.AngleAxis(bearing, Vector3.up) * ahead * LauncherBehind;
                Vector3 fromCentre = point - pilots.Center;
                fromCentre.y = 0f;
                if (fromCentre.magnitude <= pilots.Radius - LaunchInside) return point;
            }
            Vector3 home = pilots.Center;
            home.y = jet.y;
            return home; // the jet is out at the wall: the middle of the floor, ahead of it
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

        /// <summary>Where the skim ribbon stands for a ship at <paramref name="ship"/> in an arena centred on
        /// <paramref name="centre"/>: its near end <see cref="WallFrom"/> ahead on the way to the centre, at a flying
        /// height, running on past the centre as far as the far wall allows (at most the full length).</summary>
        public static void SkimLine(Vector3 ship, Vector3 centre, float radius, out Vector3 near, out Vector3 ahead,
            out float length)
        {
            ahead = centre - ship;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 1f ? ahead.normalized : Vector3.forward;
            near = ship + ahead * WallFrom;
            near.y = Mathf.Clamp(ship.y, SkimLow, SkimHigh);
            Vector3 flatNear = new Vector3(near.x, centre.y, near.z);
            float toFarWall = Vector3.Dot(centre - flatNear, ahead) + radius - FarWallRoom;
            length = Mathf.Clamp(toFarWall, 120f, WallTo - WallFrom);
        }

        /// <summary>Bearings off the straight way to the centre the skim line may take, in the order tried, and the room
        /// the pilot's lane and the ribbon each need from the court.</summary>
        private static readonly float[] SkimTurns = { 0f, 10f, -10f, 20f, -20f };
        private const float LaneRoom = 8f, RibbonRoom = 2f;

        /// <summary>The skim line's way and the side its ribbon stands on (<paramref name="right"/>, the lane on the
        /// other): the straight way, ribbon on the right, unless the court stands in the lane or the ribbon; then the
        /// first of the turns and sides where both run clear for <paramref name="length"/> from <paramref name="near"/>.
        /// False, and the straight way, when none does.</summary>
        public static bool ClearSkim(Vector3 near, Vector3 straight, float length, int scenery, out Vector3 ahead,
            out Vector3 right)
        {
            foreach (float turn in SkimTurns)
                for (int side = 1; side >= -1; side -= 2)
                {
                    Vector3 way = Quaternion.AngleAxis(turn, Vector3.up) * straight;
                    Vector3 across = new Vector3(way.z, 0f, -way.x) * side;
                    Vector3 ribbon = near + across * WallBeside, pilot = near + across * (WallBeside - LaneOff);
                    if (Physics.CheckCapsule(pilot, pilot + way * length, LaneRoom, scenery, QueryTriggerInteraction.Ignore)
                        || Physics.CheckCapsule(ribbon, ribbon + way * length, RibbonRoom, scenery,
                            QueryTriggerInteraction.Ignore))
                        continue;
                    ahead = way;
                    right = across;
                    return true;
                }
            ahead = straight;
            right = new Vector3(straight.z, 0f, -straight.x);
            return false;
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
