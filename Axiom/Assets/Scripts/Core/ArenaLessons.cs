using System;
using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Input;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using GeometricFlight.UI;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// The tutorial's arena steps after the rail releases the ship (first arena room):
    /// <list type="number">
    /// <item>Free flight: an optional arc of rings around a tower; ends when its last ring is passed or after a while.</item>
    /// <item>LOCK: one far target, then a pair. A step completes on an actual missile launch at a painted lesson
    /// target, and the volley's result plays out first. A target destroyed before that (guns, a crash) comes back
    /// through its portal.</item>
    /// <item>EMP: the guided encounter opens with a small drone group. The prompt appears only once several drones
    /// are surely inside the pulse; pressing EMP while it is spent restarts the group with a fresh charge.</item>
    /// <item>A breather (shield and missiles restored), then the existing encounter wave.</item>
    /// <item>Its clear cancels the next round, restores the ship and ends the tutorial: "TRAINING COMPLETE". In the
    /// stadium its Gate of Life opens and flying out through it ends the match; without one, the results follow.</item>
    /// </list>
    /// Every step with targets is an <see cref="ArenaEncounter"/> (Start On Play off) that these steps start and stop,
    /// so targets arrive through portals. The LOCK and EMP steps arrive at the station that suits where the ship is and
    /// where it is heading (<see cref="ArenaStations"/>), so the lessons lap the arena with room to act. A completed step
    /// adds its targets to the run's results, and the HUD's target count starts over for the arena. The
    /// <see cref="GuidanceDisplay"/> panel and flag carry every instruction, each line from the weapons' and the lesson's
    /// actual state. Each step issues the weapon it teaches.
    /// <see cref="TutorialCourse"/> owns retry and calls <see cref="ShipDestroyed"/> and <see cref="RestartStep"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaLessons : MonoBehaviour
    {
        public enum Step { Waiting, FreeFlight, LockSingle, LockPair, EmpGroup, RibbonLay, RibbonSkim, RibbonDuel, RibbonMissile, Breather, Encounter, Ending, Done,
            Endless, FreeForAll }

        [SerializeField] private LockOnWeapon missiles;
        [SerializeField] private OpeningEntry entry;
        [SerializeField] private LevelFlow flow;
        [SerializeField] private ShipShield shield;
        [Tooltip("Where an arena retry rebuilds the ship (just inside the sealed mouth, facing +Z).")]
        [SerializeField] private Transform retryPose;
        [Tooltip("Where a retry rebuilds the ship from the EMP group on (nearer the fight).")]
        [SerializeField] private Transform encounterRetryPose;
        [Tooltip("The optional free-flight arc, in order.")]
        [SerializeField] private RingGate[] arc = new RingGate[0];
        [SerializeField, Min(5f)] private float freeFlightSeconds = 30f;
        [Tooltip("The single far LOCK target (Start On Play off).")]
        [SerializeField] private ArenaEncounter lockSingleWave;
        [Tooltip("The close LOCK pair (Start On Play off).")]
        [SerializeField] private ArenaEncounter lockPairWave;
        [Tooltip("After a valid launch, seconds the volley gets to play out before the next step.")]
        [SerializeField, Min(0.5f)] private float volleySeconds = 4f;
        [Tooltip("The EMP lesson's drone group (Start On Play off).")]
        [SerializeField] private ArenaEncounter empGroup;
        [Tooltip("How many drones must be surely inside the pulse before the EMP prompt appears.")]
        [SerializeField, Min(1)] private int empPromptCount = 3;
        [Tooltip("Metres kept clear of the pulse's edge, for the ship's travel before the press.")]
        [SerializeField, Min(0f)] private float empPromptMargin = 30f;
        [SerializeField, Min(1f)] private float breatherSeconds = 8f;
        [Tooltip("The final wave (Start On Play off).")]
        [SerializeField] private ArenaEncounter encounter;
        [Tooltip("Seconds of \"TRAINING COMPLETE\" in flight before the results, when there is no gate to fly out of.")]
        [SerializeField, Min(0.5f)] private float endingSeconds = 4f;
        [Tooltip("The stadium's exit: opened when the match is won; flying out through it ends the match. Empty, or "
               + "switched off with the stadium, and the results follow TRAINING COMPLETE.")]
        [SerializeField] private GateOfLife gate;
        [Tooltip("Seconds the open gate waits for the ship before the match ends anyway, so a live demo can't stall.")]
        [SerializeField, Min(1f)] private float gateWaitSeconds = 120f;
        [Tooltip("Guidance panel and flag on the HUD.")]
        [SerializeField] private GuidanceDisplay guidance;
        [Tooltip("The ribbon lesson's skim lane: a light line material for its dashes.")]
        [SerializeField] private Material skimLaneMaterial;
        [Tooltip("The Programs' jet: a visual only (+Z forward, wing tips near (±2, 0, −1.4), no colliders). Empty: the "
                 + "Orange stand-in delta.")]
        [SerializeField] private GameObject programJet;
        [Tooltip("The Programs' missile (a HomingMissile prefab in its own materials). Empty: the player's, in Orange.")]
        [SerializeField] private HomingMissile programMissile;
        [Tooltip("Lights the next ring of the arc.")]
        [SerializeField] private RingPassFlash rings;
        [Tooltip("Where the LOCK and EMP steps can arrive, spread around the arena clear of its towers.")]
        [SerializeField] private Transform[] stations = new Transform[0];
        [Tooltip("Optional: where the final wave's middle stands. Empty keeps the wave where it was authored.")]
        [SerializeField] private Transform finalWave;
        [Tooltip("The distance a step prefers to arrive at, in metres.")]
        [SerializeField, Min(1f)] private float stationDistance = 520f;
        [Tooltip("A LOCK step never arrives closer than this while a farther station exists, in metres: painting needs "
               + "time before the minimum range.")]
        [SerializeField, Min(1f)] private float stationNearest = 480f;
        [Tooltip("The same for the EMP step, in metres. It is taught up close, so it can start nearer.")]
        [SerializeField, Min(1f)] private float empStationNearest = 300f;
        [Tooltip("The first LOCK target prefers this distance and never arrives nearer than its nearest while a farther "
                 + "station exists, in metres: a first-timer learns the paint with room to spare.")]
        [SerializeField] private Vector2 firstLockDistance = new Vector2(680f, 600f);
        [Tooltip("An arrival waits until a station lies within this many degrees of the nose...")]
        [SerializeField, Range(10f, 180f)] private float stationAngle = 110f;
        [Tooltip("...or for this many seconds, then takes the best there is.")]
        [SerializeField, Min(0f)] private float stationWaitSeconds = 4f;
        [Tooltip("Seconds the final wave's opening call holds once it has arrived.")]
        [SerializeField, Min(0f)] private float clearCallSeconds = 3f;

        private readonly HashSet<ShootableTarget> lockedLastFrame = new HashSet<ShootableTarget>();
        private MasterArmInput authority;
        private ShipFlight ship;
        private EmpWeapon emp;
        private LevelUi levelUi;
        private int arenaDestroyed, arenaTotal;
        private float stepStarted, launchedAt = -1f, waveArrivedAt = -1f;
        private int firedSeen;
        private bool empOffered, empUsed, empHeldBefore, gunKilled, awaitingStation;
        private ShootableTarget waveFlag;
        private int lastStation = -1;
        /// <summary>The ribbon lesson's steps (<see cref="RibbonLesson"/>): what they place and when each is done.</summary>
        private RibbonLesson ribbon;
        /// <summary>The arena mode (<see cref="Step.Endless"/>): this round's waves, those cleared, the round, and when the
        /// next begins (negative while a round is on).</summary>
        private readonly List<ArenaEncounter> roundWaves = new List<ArenaEncounter>();
        private readonly HashSet<ArenaEncounter> roundCleared = new HashSet<ArenaEncounter>();
        private int endlessRound;
        private float nextRoundAt = -1f;
        /// <summary>Seconds before the first round, and between rounds.</summary>
        private const float FirstRoundDelay = 3f, RoundBreak = 4f;

        /// <summary>The arena's light, as globals its shaders read (as they read <c>_StormFlash</c>): the reveal rises
        /// from 0 to 1 over <see cref="RevealSeconds"/> once the ship is released into the arena; the beat is 1 as a wave
        /// or round is cleared and fades over <see cref="BeatSeconds"/>.</summary>
        public const float RevealSeconds = 6f, BeatSeconds = 1.5f;
        private static readonly int RevealId = Shader.PropertyToID("_ArenaReveal"), BeatId = Shader.PropertyToID("_ArenaBeat");
        private float revealedAt = -1f, beatAt = -1f;

        /// <summary>The reveal <paramref name="since"/> seconds after release (negative: not yet released).</summary>
        public static float Reveal(float since) => since < 0f ? 0f : Mathf.SmoothStep(0f, 1f, since / RevealSeconds);

        /// <summary>The beat <paramref name="since"/> seconds after a clear (negative: none yet).</summary>
        public static float Beat(float since) => since < 0f || since >= BeatSeconds ? 0f : 1f - since / BeatSeconds;

        public Step Current { get; private set; } = Step.Waiting;
        /// <summary>A step has begun, or begun again on a retry.</summary>
        public event Action<Step> StepBegan;
        /// <summary>A step's wave has just been cleared.</summary>
        public event Action WaveCleared;
        public bool Active => Current != Step.Waiting;
        public Vector3 RetryPosition => Current >= Step.EmpGroup && encounterRetryPose != null ? encounterRetryPose.position
            : retryPose != null ? retryPose.position : transform.position;
        /// <summary>The wave the current step runs, if any.</summary>
        public ArenaEncounter CurrentWave => WaveFor(Current);

        private void Awake()
        {
            authority = missiles != null ? missiles.GetComponent<MasterArmInput>() : null;
            ship = missiles != null ? missiles.GetComponent<ShipFlight>() : null;
            emp = missiles != null ? missiles.GetComponent<EmpWeapon>() : null;
            levelUi = guidance != null ? guidance.GetComponent<LevelUi>() : null;
            foreach (ArenaEncounter wave in new[] { lockSingleWave, lockPairWave, empGroup, encounter })
                if (wave != null) arenaTotal += wave.SpawnCount;
            ribbon = new RibbonLesson(ship, transform, skimLaneMaterial, programJet, programMissile);
            match = new FreeForAllMatch(ship, transform, programJet, programMissile);
            wing = new ProgramWing(ship, transform, programJet, programMissile);
            match.Killed += () => flow?.CountTargets(1, 1);
            Shader.SetGlobalFloat(RevealId, 0f);
            Shader.SetGlobalFloat(BeatId, 0f);
            WaveCleared += () => beatAt = Time.time;
            ribbon.GunKill += () => Say("USE YOUR RIBBON", 2.5f);
            ribbon.MissileLaunched += () => Card("MISSILE · HOLD {ribbon}", emphasis: true);
            ribbon.MissileHit += () => Say("HOLD {ribbon} AS IT CLOSES", 3f);
            ribbon.MissileBeaten += byRibbon =>
            {
                Say(byRibbon ? "MISSILE DEREZZED" : "MISSILE LOST", 2.5f);
                Card("SHOOT IT DOWN · TURN AND HOLD {lock}");
            };
            ribbon.LauncherLost += () => Say("LET IT FIRE", 2.5f);
        }

        private void OnDestroy()
        {
            ribbon?.Dispose();
            match?.Dispose();
            wing?.Dispose();
        }

        /// <summary>WAVES' Program jets, every other round from the third.</summary>
        private ProgramWing wing;

        /// <summary>WAVES' turrets: a shot every 1.4 s at 55 m/s, led 80%, out to 260 m (the tutorial's: 2.2 s, 40 m/s,
        /// half, 180 m).</summary>
        private const float WaveTurretInterval = 1.4f, WaveTurretShotSpeed = 55f, WaveTurretLead = 0.8f, WaveTurretReach = 260f;

        /// <summary>The arena modes' climb: two of the tutorial's rings, the second and the fourth, so the nearest stands
        /// about 200 m from the start rather than 44 m. The others stand down for the run.</summary>
        private void TrimTheClimb()
        {
            if (arc.Length < 4) return;
            var kept = new[] { arc[1], arc[3] };
            foreach (RingGate ring in arc)
                if (ring != null && Array.IndexOf(kept, ring) < 0) ring.gameObject.SetActive(false);
            arc = kept;
        }

        /// <summary>WAVES' machinery: the LOCK waves come as orange turrets that fire back, and every turret presses
        /// harder than the tutorial's.</summary>
        private void ArmTheWaves()
        {
            ShootableTarget turret = encounter != null ? encounter.TemplateWith<EnemyTurret>() : null;
            if (turret == null) return;
            turret.GetComponent<EnemyTurret>().SetThreat(WaveTurretInterval, WaveTurretShotSpeed, WaveTurretLead,
                WaveTurretReach);
            lockSingleWave?.UseTemplate(turret);
            lockPairWave?.UseTemplate(turret);
        }

        /// <summary>FREE FOR ALL (<see cref="Step.FreeForAll"/>), run after the climb.</summary>
        private FreeForAllMatch match;
        private int matchCalled;

        private static bool IsWaveStep(Step step) =>
            step == Step.LockSingle || step == Step.LockPair || step == Step.EmpGroup || step == Step.Encounter;

        private static bool IsRibbonStep(Step step) => step >= Step.RibbonLay && step <= Step.RibbonMissile;

        private void Update()
        {
            if (ship == null || entry == null) return;
            if (Current == Step.Waiting)
            {
                if (ship.RailReleased)
                {
                    revealedAt = Time.time;
                    Begin(!RunMode.Arena ? Step.FreeFlight : RunMode.Match ? Step.FreeForAll : Step.Endless);
                }
                ShowLight();
                return;
            }
            if (awaitingStation) TryPlaceWave();
            switch (Current)
            {
                case Step.FreeFlight:
                    if (RouteDone()) Begin(Step.LockSingle);
                    else GuideArc();
                    break;
                case Step.LockSingle:
                case Step.LockPair:
                    WatchLock(CurrentWave);
                    if (Current == Step.LockSingle || Current == Step.LockPair) GuideLock(CurrentWave);
                    break;
                case Step.EmpGroup:
                    WatchEmp();
                    break;
                case Step.RibbonLay:
                case Step.RibbonSkim:
                case Step.RibbonDuel:
                case Step.RibbonMissile:
                    if (Current == Step.RibbonSkim)
                    {
                        // The flag leads onto the lane, then stays out of the way while the jet skims along it.
                        Transform mark = ribbon.SkimmingClose ? null : ribbon.LaneMark;
                        if (mark != null) guidance.ShowObjective(mark, "SKIM");
                        else guidance.ClearObjective();
                    }
                    if (ribbon.Tick(Current, Time.time - stepStarted)) Begin(Current + 1);
                    break;
                case Step.Breather:
                    if (Time.time - stepStarted >= breatherSeconds) Begin(Step.Encounter);
                    break;
                case Step.Encounter:
                    if (Cleared(encounter)) Begin(Step.Ending);
                    else GuideWave();
                    break;
                case Step.Endless:
                    TickEndless();
                    break;
                case Step.FreeForAll:
                    TickFreeForAll();
                    break;
                case Step.Ending:
                    if (ExitGate != null)
                    {
                        ExitGate.Watch(ship.transform.position);
                        // In the opening the flag would point back at the gate behind the ship.
                        if (ExitGate.InOpening) guidance.ClearObjective();
                        else guidance.ShowObjective(ExitGate.transform, "GATE");
                    }
                    bool over = ExitGate != null
                        ? ExitGate.Passed || Time.time - stepStarted >= gateWaitSeconds
                        : Time.time - stepStarted >= endingSeconds;
                    if (over && flow != null && flow.State == RunState.Playing)
                    {
                        Current = Step.Done;
                        ClearGuidance(); // the gate is behind you, its card and mark with it; the results say so
                        flow.Complete();
                    }
                    break;
            }
            ShowTargets();
            ShowLight();
        }

        private void ShowLight()
        {
            Shader.SetGlobalFloat(RevealId, Reveal(revealedAt < 0f ? -1f : Time.time - revealedAt));
            Shader.SetGlobalFloat(BeatId, Beat(beatAt < 0f ? -1f : Time.time - beatAt));
        }

        /// <summary>The count starts over for the arena: every target its lessons hold, finished ones plus this wave's.</summary>
        private void ShowTargets()
        {
            if (levelUi == null) return;
            if (Current == Step.FreeForAll)
            {
                levelUi.SetCounterText($"KILLS {match.Kills}");
                return;
            }
            if (Current == Step.Endless)
            {
                int killed = 0, total = 0;
                foreach (ArenaEncounter wave in roundWaves)
                {
                    if (roundCleared.Contains(wave) || wave.State == null) continue;
                    killed += wave.State.Total - wave.State.Remaining;
                    total += wave.State.Total;
                }
                killed += wing.Total - wing.Remaining;
                total += wing.Total;
                levelUi.SetTargetCount(arenaDestroyed + killed, arenaDestroyed + total);
                return;
            }
            ArenaWaveState state = !awaitingStation && CurrentWave != null ? CurrentWave.State : null;
            levelUi.SetTargetCount(arenaDestroyed + (state != null ? state.Total - state.Remaining : 0), arenaTotal);
        }

        /// <summary>Restocks whatever has been issued so far (a retry after the ship was rebuilt).</summary>
        public void Restock()
        {
            if (!missiles.State.Unloaded) missiles.ResetBank();
            if (emp != null && !emp.State.Offline) emp.ResetCharge();
        }

        /// <summary>The ship was just destroyed: a live wave stands down (its retry starts it again).</summary>
        public void ShipDestroyed()
        {
            if (Current == Step.FreeForAll)
            {
                match.PilotLost(); // the match goes on while the ship is rebuilt
                RunMode.ArenaLosses = match.Losses;
                return;
            }
            CurrentWave?.Defeat();
            ribbon?.ShipDown();
        }

        /// <summary>Starts the current step again from its beginning (a retry after the ship was rebuilt).</summary>
        public void RestartStep()
        {
            if (Current == Step.Waiting || Current == Step.Done || Current == Step.FreeForAll) return;
            Begin(Current);
        }

        /// <summary>Developer skip: ends the current step and starts the next, issuing its weapons as usual. Steps from
        /// the encounter on run out by themselves, so the last one this skips to is the ending.</summary>
        public bool SkipStep()
        {
            if (Current == Step.FreeForAll)
            {
                if (match.Running) match.EndNow();
                else stepStarted = float.NegativeInfinity; // the climb's time is up
                return true;
            }
            if (Current == Step.Waiting || Current >= Step.Ending) return false;
            Begin(Current + 1);
            return true;
        }

        /// <summary>Lays the lessons out for another venue (the stadium): where the LOCK and EMP steps can arrive, where
        /// the final wave stands, and where a retry from the EMP on rebuilds the ship. Null keeps what's there.</summary>
        public void Relocate(Transform[] arrivals, Transform finalWaveAt, Transform encounterRetry)
        {
            if (arrivals != null && arrivals.Length > 0) stations = arrivals;
            if (finalWaveAt != null) finalWave = finalWaveAt;
            if (encounterRetry != null) encounterRetryPose = encounterRetry;
            lastStation = -1;
        }

        private ArenaEncounter WaveFor(Step step) => step == Step.LockSingle ? lockSingleWave
            : step == Step.LockPair ? lockPairWave : step == Step.EmpGroup ? empGroup
            : step == Step.Encounter ? encounter : null;

        private void Begin(Step step)
        {
            // A step without its wave is skipped.
            while ((IsWaveStep(step) && WaveFor(step) == null) || (IsRibbonStep(step) && !ribbon.Available))
                step++;
            ribbon.Leave(); // what a ribbon step placed goes with it (its retry places it again)
            ArenaEncounter previous = CurrentWave, next = WaveFor(step);
            if (previous != null && previous != next) previous.Stop(); // Leftovers go; no next round is scheduled.
            Current = step;
            stepStarted = Time.time;
            launchedAt = waveArrivedAt = -1f;
            gunKilled = false;
            waveFlag = null;
            ClearGuidance();
            firedSeen = missiles.MissilesFired;
            lockedLastFrame.Clear();
            IssueWeapons(step);
            awaitingStation = step == Step.LockSingle || step == Step.LockPair || step == Step.EmpGroup;
            if (awaitingStation)
            {
                next?.Stop(); // A retry of this step: nothing stays while its new arrival is chosen.
                TryPlaceWave();
            }
            else
            {
                if (step == Step.Encounter && finalWave != null) next?.PlaceAt(finalWave.position);
                next?.Restart();
            }
            switch (step)
            {
                case Step.FreeFlight:
                    foreach (RingGate ring in arc) if (ring != null) ring.ResetPass();
                    Say("WELCOME TO THE ARENA", 4f);
                    break;
                case Step.EmpGroup:
                    empOffered = empUsed = false;
                    break;
                case Step.RibbonLay:
                    ribbon.Begin(step);
                    Say("RIBBON ONLINE", 2.5f);
                    Card("RIBBON · HOLD {ribbon}");
                    break;
                case Step.RibbonSkim:
                    ribbon.Begin(step);
                    Card("SKIM A RIBBON");
                    break;
                case Step.RibbonDuel:
                    ribbon.Begin(step);
                    Card("PROGRAM ON YOUR TAIL · HOLD {ribbon} AND TURN");
                    break;
                case Step.RibbonMissile:
                    ribbon.Begin(step);
                    Card("MISSILE LOCK · READY {ribbon}");
                    break;
                case Step.FreeForAll:
                    TrimTheClimb();
                    ribbon.Issue();
                    // RIBBON BATTLE: the ribbon is the only weapon; the gun, LOCK and the EMP hold.
                    if (RunMode.RibbonsOnly && authority != null) authority.WeaponsAvailable = false;
                    RunMode.ArenaRound = 0;
                    RunMode.ArenaLosses = 0;
                    matchCalled = 0;
                    foreach (RingGate ring in arc) if (ring != null) ring.ResetPass();
                    Say(RunMode.Name(RunMode.Mode), FirstRoundDelay);
                    break;
                case Step.Endless:
                    TrimTheClimb();
                    ribbon.Issue();
                    ArmTheWaves();
                    endlessRound = 0;
                    RunMode.ArenaRound = 0;
                    roundWaves.Clear();
                    roundCleared.Clear();
                    nextRoundAt = -1f; // the entrance's route first
                    foreach (RingGate ring in arc) if (ring != null) ring.ResetPass();
                    Say("ARENA", FirstRoundDelay);
                    break;
                case Step.Ending:
                    Say("TRAINING COMPLETE", endingSeconds);
                    if (ExitGate != null)
                    {
                        ExitGate.Open();
                        Card("FLY OUT THROUGH THE GATE");
                        guidance.ShowObjective(ExitGate.transform, "GATE");
                    }
                    break;
            }
            StepBegan?.Invoke(step);
        }

        /// <summary>The stadium's exit, while the stadium is on.</summary>
        private GateOfLife ExitGate => gate != null && gate.isActiveAndEnabled ? gate : null;

        /// <summary>Each step issues the weapon it teaches and says so; the instrument's empty stores load as it does.</summary>
        private void IssueWeapons(Step step)
        {
            if (RunMode.RibbonsOnly) return; // no missiles or EMP in a ribbon battle
            if (step >= Step.LockSingle && missiles.State.Unloaded)
            {
                missiles.ResetBank();
                Say("MISSILES ONLINE", 2.5f);
            }
            if (step >= Step.EmpGroup && emp != null && emp.State.Offline)
            {
                emp.ResetCharge();
                Say("EMP ONLINE", 2.5f);
            }
        }

        /// <summary>Brings the step's wave in at the station that suits the ship, keeping the wave's shape. If every
        /// station is behind the ship it waits a moment for the turn. Once the portals show, the wave is committed.</summary>
        private void TryPlaceWave()
        {
            ArenaEncounter wave = CurrentWave;
            if (wave != null && stations.Length > 0)
            {
                var points = new Vector3[stations.Length];
                for (int i = 0; i < points.Length; i++) points[i] = stations[i].position;
                Vector3 from = missiles.transform.position, nose = missiles.transform.forward;
                LayerMask scenery = missiles.GetComponent<PlayerWeapon>().HitLayers;
                bool first = Current == Step.LockSingle;
                int pick = ArenaStations.Pick(from, nose, points, first ? firstLockDistance.x : stationDistance,
                    first ? firstLockDistance.y : Current == Step.EmpGroup ? empStationNearest : stationNearest,
                    i => Physics.Linecast(from, points[i], scenery, QueryTriggerInteraction.Ignore), lastStation);
                if (ArenaStations.AngleOff(from, nose, points[pick]) > stationAngle
                    && Time.time - stepStarted < stationWaitSeconds) return;
                wave.PlaceAt(points[pick]);
                lastStation = pick;
            }
            awaitingStation = false;
            wave?.Restart();
        }

        /// <summary>FREE FOR ALL: the climb as in WAVES, then three minutes of every ship for itself, then the results.
        /// The clock is called at a minute and at ten seconds.</summary>
        private void TickFreeForAll()
        {
            if (!match.Running)
            {
                if (!RouteDone())
                {
                    GuideArc();
                    return;
                }
                ClearGuidance();
                match.RibbonsOnly = RunMode.RibbonsOnly;
                match.Begin();
                RunMode.ArenaRound = 1; // the fight is on (the music's arena moment)
                Say("FIGHT", 2f);
                return;
            }
            bool down = flow != null && flow.Recovery != null && flow.Recovery.Active;
            match.Tick(down);
            float left = match.Remaining;
            if (matchCalled == 0 && left <= 60f) { matchCalled = 1; Say("ONE MINUTE", 2f); }
            if (matchCalled == 1 && left <= 10f) { matchCalled = 2; Say("TEN SECONDS", 2f); }
            if (!match.Over || flow == null || flow.State != RunState.Playing) return;
            Current = Step.Done;
            ClearGuidance();
            flow.Complete();
        }

        /// <summary>FREE FOR ALL's running match, if any (its Programs, kills and clock).</summary>
        public FreeForAllMatch Match => match;

        /// <summary>The entrance's route is flown: its last hoop passed (missed ones don't hold the pilot back), or the
        /// free flight's time is up, or there is no route.</summary>
        private bool RouteDone()
        {
            bool lastPassed = arc.Length > 0 && arc[arc.Length - 1] != null && arc[arc.Length - 1].WasPassed;
            return arc.Length == 0 || lastPassed || Time.time - stepStarted >= freeFlightSeconds;
        }

        /// <summary>The waves of arena round <paramref name="round"/>: targets, then drones, then the Programs, then the
        /// Programs with company, until every wave comes at once.</summary>
        public static Step[] EndlessRound(int round)
        {
            switch (round)
            {
                case 1: return new[] { Step.LockSingle, Step.LockPair };
                case 2: return new[] { Step.EmpGroup };
                case 3: return new[] { Step.Encounter };
                case 4: return new[] { Step.Encounter, Step.LockPair };
                case 5: return new[] { Step.Encounter, Step.EmpGroup };
                default: return new[] { Step.Encounter, Step.EmpGroup, Step.LockPair, Step.LockSingle };
            }
        }

        /// <summary>One frame of the arena mode: a break, then a round's waves come in; each that's cleared stands down and
        /// counts; when all are, the ship regains a shield cell and the next round follows the break.</summary>
        private void TickEndless()
        {
            if (endlessRound == 0 && nextRoundAt < 0f)
            {
                // The arena mode flies the entrance's climb as the tutorial does; the rounds begin at the top.
                if (!RouteDone())
                {
                    GuideArc();
                    return;
                }
                ClearGuidance();
                nextRoundAt = Time.time + FirstRoundDelay;
            }
            if (nextRoundAt >= 0f)
            {
                if (Time.time >= nextRoundAt) StartRound();
                return;
            }
            foreach (ArenaEncounter wave in roundWaves)
            {
                if (roundCleared.Contains(wave) || wave.State == null || wave.State.Phase != ArenaWavePhase.Cleared) continue;
                roundCleared.Add(wave);
                wave.Stop();
                flow?.CountTargets(wave.SpawnCount, wave.SpawnCount);
                arenaDestroyed += wave.SpawnCount;
            }
            wing.Tick();
            if (roundWaves.Count == 0 || roundCleared.Count < roundWaves.Count || wing.Remaining > 0)
            {
                GuideEndless();
                return;
            }
            if (wing.Total > 0)
            {
                flow?.CountTargets(wing.Total, wing.Total);
                arenaDestroyed += wing.Total;
                wing.Clear();
            }
            if (shield != null) shield.Refill(Mathf.Min(shield.State.Max, shield.State.Current + 1));
            Say("ROUND " + endlessRound + " CLEAR", RoundBreak);
            WaveCleared?.Invoke();
            ClearGuidance();
            nextRoundAt = Time.time + RoundBreak;
        }

        private void StartRound()
        {
            endlessRound++;
            RunMode.ArenaRound = endlessRound;
            nextRoundAt = -1f;
            roundWaves.Clear();
            roundCleared.Clear();
            foreach (Step step in EndlessRound(endlessRound))
            {
                ArenaEncounter wave = WaveFor(step);
                if (wave != null && !roundWaves.Contains(wave)) roundWaves.Add(wave);
            }
            PlaceRound();
            foreach (ArenaEncounter wave in roundWaves) wave.Restart();
            wing.Launch(endlessRound);
            Say("ROUND " + endlessRound, 3f);
        }

        /// <summary>Spreads the round's waves over the stations: the first where a lesson step would arrive, the rest
        /// evenly round the arena from it.</summary>
        private void PlaceRound()
        {
            if (stations.Length == 0 || roundWaves.Count == 0) return;
            var points = new Vector3[stations.Length];
            for (int i = 0; i < points.Length; i++) points[i] = stations[i].position;
            Vector3 from = missiles.transform.position, nose = missiles.transform.forward;
            LayerMask scenery = missiles.GetComponent<PlayerWeapon>().HitLayers;
            int spacing = Mathf.Max(1, points.Length / roundWaves.Count);
            // Only where the whole round can be fought, when it can be anywhere: every construct within reach, its
            // lift and its climb clear of the court.
            int first = ArenaStations.PickFitting(from, nose, points, stationDistance, stationNearest,
                i => RoundFits(points, i, spacing, scenery),
                i => Physics.Linecast(from, points[i], scenery, QueryTriggerInteraction.Ignore), lastStation);
            for (int k = 0; k < roundWaves.Count; k++) roundWaves[k].PlaceAt(points[(first + k * spacing) % points.Length]);
            lastStation = first;
        }

        /// <summary>Metres a construct keeps inside the edge of the pilot's reach, and the room its climb from the deck
        /// to its station needs.</summary>
        private const float WallMargin = 40f, ClimbRoom = 4f;
        /// <summary>Half the room a lift takes in the floor: its 23 m deck, from 1 m to 5 m up.</summary>
        private static readonly Vector3 LiftDeck = new Vector3(12f, 2f, 12f);
        private readonly List<Vector3> arrivals = new List<Vector3>();
        private ArenaBounds bounds;

        /// <summary>Whether the round, its first wave at station <paramref name="first"/> and the rest spaced on round
        /// from it, arrives where it can be fought: every construct within the pilot's reach, the lift under it and its
        /// climb clear of the court.</summary>
        private bool RoundFits(Vector3[] points, int first, int spacing, LayerMask scenery)
        {
            if (bounds == null) bounds = FindAnyObjectByType<ArenaBounds>();
            if (bounds == null) return true;
            ArenaLimits limits = bounds.PilotLimits;
            for (int k = 0; k < roundWaves.Count; k++)
            {
                roundWaves[k].ArrivalsAt(points[(first + k * spacing) % points.Length], arrivals);
                if (!ArenaStations.Inside(arrivals, limits, WallMargin)) return false;
                foreach (Vector3 arrival in arrivals)
                {
                    var deck = new Vector3(arrival.x, limits.Center.y + 3f, arrival.z);
                    if (Physics.CheckBox(deck, LiftDeck, Quaternion.identity, scenery, QueryTriggerInteraction.Ignore))
                        return false;
                    var foot = new Vector3(arrival.x, limits.Center.y + 9f, arrival.z);
                    if (arrival.y > foot.y
                        && Physics.CheckCapsule(foot, arrival, ClimbRoom, scenery, QueryTriggerInteraction.Ignore))
                        return false;
                }
            }
            return true;
        }

        /// <summary>The arena mode's line and flag: arm first; while a wave arrives, INCOMING and its arrival point;
        /// then the flag on the nearest enemy that's up.</summary>
        private void GuideEndless()
        {
            if (!Guiding)
            {
                ClearGuidance();
                return;
            }
            ArenaEncounter arriving = null;
            ShootableTarget nearest = null;
            float best = float.MaxValue;
            foreach (ArenaEncounter wave in roundWaves)
            {
                if (roundCleared.Contains(wave)) continue;
                if (Arriving(wave))
                {
                    if (arriving == null) arriving = wave;
                    continue;
                }
                ShootableTarget target = NearestLive(wave);
                if (target == null) continue;
                float distance = (target.transform.position - missiles.transform.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = target;
                }
            }
            if (Safe) Card(ArmLine);
            else Card(nearest == null && arriving != null ? "INCOMING" : null, arrival: nearest == null && arriving != null);
            if (nearest != null) guidance.ShowObjective(nearest.transform, "SHOOT");
            else if (arriving != null) FlagArrival(arriving, "INBOUND");
            else guidance.ClearObjective();
        }

        /// <summary>Whether the wave has just been cleared. If so it is stopped (no next round), the ship recovers
        /// and its targets join the results.</summary>
        private bool Cleared(ArenaEncounter wave)
        {
            if (wave.State == null || wave.State.Phase != ArenaWavePhase.Cleared) return false;
            wave.Stop();
            Recover();
            flow?.CountTargets(wave.SpawnCount, wave.SpawnCount);
            arenaDestroyed += wave.SpawnCount;
            Say("SECTOR CLEAR", 2.5f);
            WaveCleared?.Invoke();
            return true;
        }

        private void WatchLock(ArenaEncounter wave)
        {
            // A launch counts when missiles leave while a live lesson target was painted on the frame before.
            if (missiles.MissilesFired > firedSeen)
            {
                if (launchedAt < 0f && lockedLastFrame.Count > 0) launchedAt = Time.time;
                firedSeen = missiles.MissilesFired;
            }
            lockedLastFrame.Clear();
            int alive = 0, destroyed = 0;
            foreach (ShootableTarget t in wave.Live)
            {
                if (t == null) continue;
                if (t.IsDestroyed) destroyed++;
                else alive++;
            }
            if (missiles.State != null)
                foreach (int id in missiles.State.Locks)
                {
                    ShootableTarget t = missiles.Target(id);
                    if (t != null && !t.IsDestroyed && InWave(wave, t)) lockedLastFrame.Add(t);
                }

            if (launchedAt >= 0f)
            {
                if (alive == 0 || Time.time - launchedAt >= volleySeconds)
                {
                    flow?.CountTargets(destroyed, wave.SpawnCount);
                    arenaDestroyed += destroyed;
                    Begin(Current == Step.LockSingle ? Step.LockPair : Step.EmpGroup);
                }
                return;
            }
            // Destroyed without a launch (guns, a collision): the lesson's targets come back through their portals.
            if (destroyed > 0)
            {
                gunKilled = true;
                wave.Restart();
            }
        }

        private bool Guiding => guidance != null && ship != null && ship.isActiveAndEnabled && !ship.InputLocked;
        private bool Safe => authority != null && !authority.Armed && !RunMode.RibbonsOnly; // the ribbon needs no arming

        private void ClearGuidance()
        {
            guidance?.ClearCard();
            guidance?.ClearObjective();
            rings?.MarkNext(null);
        }

        /// <summary>The panel's standing line; null leaves it empty.</summary>
        private void Card(string line, bool held = false, bool emphasis = false, bool arrival = false)
        {
            if (line == null)
            {
                guidance.ClearCard();
                return;
            }
            guidance.SetCard(line, emphasis, arrival);
            guidance.ChipsLit = held;
        }

        private const string ArmLine = "ARM WITH {arm} TO FIRE";

        /// <summary>Free flight asks for nothing but armed weapons: the arena's welcome has been said, and the arc's next
        /// ring is lit for anyone who wants it.</summary>
        private void GuideArc()
        {
            if (!Guiding)
            {
                ClearGuidance();
                return;
            }
            Card(Safe ? ArmLine : null);
            RingGate next = null;
            for (int i = arc.Length - 1; i >= 0; i--)
            {
                if (arc[i] == null) continue;
                if (arc[i].WasPassed) break;
                next = arc[i];
            }
            rings?.MarkNext(next != null ? next.transform : null);
            if (next != null) guidance.ShowObjective(next.transform);
            else guidance.ClearObjective();
        }

        /// <summary>The LOCK lessons' line and flag (guidance room): hold, then release. Brackets show the painting
        /// itself, so the line changes only when the action does. A held key only fills its chip. The flag gives way while
        /// the missile system shows that target (candidate or lock) and comes back if that feedback goes.</summary>
        private void GuideLock(ArenaEncounter wave)
        {
            if (!Guiding)
            {
                ClearGuidance();
                return;
            }
            ShootableTarget target = null;
            int alive = 0, painted = 0;
            foreach (ShootableTarget t in wave.Live)
            {
                if (t == null || t.IsDestroyed) continue;
                alive++;
                if (IsLocked(t)) painted++;
                else if (t.BelowFloor) continue;
                else if (target == null || missiles.State.CandidateId == t.GetInstanceID()) target = t;
            }
            bool arriving = Arriving(wave);
            if (alive > 0) gunKilled = false;
            bool held = authority != null ? authority.RawInput.LockHeld : ship.CurrentInput.LockHeld;
            bool acquiring = target != null && missiles.State.CandidateId == target.GetInstanceID();
            string line = null;
            if (launchedAt >= 0f) line = null;
            else if (gunKilled) line = "USE MISSILES";
            else if (Safe) line = ArmLine;
            else if (arriving) line = null;
            else if (painted == alive) line = "RELEASE {lock} TO FIRE";
            else if (missiles.State.Ammo == 0) line = "RELOADING";
            else
            {
                string track = alive > 1 ? "TRACK BOTH · HOLD {lock}" : "HOLD {lock} TO TRACK";
                float distance = target != null && held
                    ? Vector3.Distance(missiles.transform.position, target.transform.position) : 0f;
                if (target == null || !held) line = track;
                else if (distance > missiles.MaximumRange) line = "CLOSE TO " + Mathf.RoundToInt(missiles.MaximumRange) + " m";
                else if (distance < missiles.MinimumRange) line = "TOO CLOSE";
                else line = track;
            }
            Card(line, held);
            if (launchedAt >= 0f) guidance.ClearObjective();
            else if (arriving) FlagArrival(wave, "LOCK");
            else if (target != null && !acquiring) guidance.ShowObjective(target.transform, "LOCK");
            else guidance.ClearObjective();
        }

        private bool IsLocked(ShootableTarget target)
        {
            int id = target.GetInstanceID();
            foreach (int lockId in missiles.State.Locks) if (lockId == id) return true;
            return false;
        }

        /// <summary>The EMP lesson's line: the approach first, then the press once it would surely reach them.</summary>
        private void GuideEmp(int remaining, bool enough)
        {
            if (!Guiding)
            {
                ClearGuidance();
                return;
            }
            bool arriving = Arriving(empGroup);
            bool held = authority != null ? authority.RawInput.EmpHeld : ship.CurrentInput.EmpHeld;
            string line = arriving ? null
                : Safe ? ArmLine
                : emp.Pulsing ? null
                : !emp.State.Ready ? remaining > 0 && empOffered ? "PRESS {emp} TO RETRY" : null
                : enough ? "PRESS {emp}"
                : "CLOSE ON THE DRONES";
            Card(line, held, emphasis: enough);
            if (arriving) FlagArrival(empGroup, "INBOUND");
            else if (emp.Pulsing || enough && emp.State.Ready) guidance.ClearObjective();
            else
            {
                ShootableTarget drone = NearestLive(empGroup);
                if (drone != null) guidance.ShowObjective(drone.transform, "CLOSE IN");
                else guidance.ClearObjective();
            }
        }

        /// <summary>The final wave's arrival and opening call, then nothing but the flag: it shows where the next fight
        /// is, and stays on one enemy until it is destroyed so the pointer never jumps between directions.</summary>
        private void GuideWave()
        {
            if (!Guiding)
            {
                ClearGuidance();
                return;
            }
            bool arriving = Arriving(encounter);
            if (!arriving && waveArrivedAt < 0f) waveArrivedAt = Time.time;
            if (arriving) Card("PROGRAMS INCOMING", arrival: true);
            else if (Safe) Card(ArmLine);
            else Card(Time.time - waveArrivedAt < clearCallSeconds ? "CLEAR THE SECTOR" : null);
            if (arriving)
            {
                FlagArrival(encounter, "INBOUND");
                return;
            }
            if (waveFlag == null || waveFlag.IsDestroyed) waveFlag = NearestLive(encounter);
            if (waveFlag != null) guidance.ShowObjective(waveFlag.transform, "SHOOT");
            else guidance.ClearObjective();
        }

        /// <summary>The wave is on its way: its warning is running, or all it sent is still rising out of the floor.</summary>
        private static bool Arriving(ArenaEncounter wave)
        {
            if (wave.State == null || wave.State.Phase != ArenaWavePhase.Combat) return true;
            foreach (ShootableTarget t in wave.Live)
                if (t != null && !t.IsDestroyed && !t.BelowFloor) return false;
            return true;
        }

        /// <summary>Flags the wave's nearest portal, once it has one.</summary>
        private void FlagArrival(ArenaEncounter wave, string action)
        {
            if (awaitingStation)
            {
                guidance.ClearObjective();
                return;
            }
            Vector3 from = missiles.transform.position;
            Transform best = wave.SpawnPoint(0);
            for (int i = 1; i < wave.SpawnCount; i++)
                if ((wave.SpawnPosition(i) - from).sqrMagnitude < (best.position - from).sqrMagnitude) best = wave.SpawnPoint(i);
            guidance.ShowObjective(best, action);
        }

        private ShootableTarget NearestLive(ArenaEncounter wave)
        {
            Vector3 from = missiles.transform.position;
            ShootableTarget best = null;
            foreach (ShootableTarget t in wave.Live)
            {
                if (t == null || t.IsDestroyed || t.BelowFloor) continue;
                if (best == null || (t.transform.position - from).sqrMagnitude < (best.transform.position - from).sqrMagnitude) best = t;
            }
            return best;
        }

        private static bool InWave(ArenaEncounter wave, ShootableTarget target)
        {
            foreach (ShootableTarget t in wave.Live) if (t == target) return true;
            return false;
        }

        /// <summary>The EMP lesson: the press is asked for once enough drones are surely inside the pulse, a retry is
        /// offered once the charge is spent, and the step ends when the group is cleared by any means.</summary>
        private void WatchEmp()
        {
            if (Cleared(empGroup))
            {
                Begin(Step.RibbonLay);
                return;
            }
            bool held = ship != null && ship.CurrentInput.EmpHeld;
            bool pressed = held && !empHeldBefore;
            empHeldBefore = held;
            if (emp == null) return;
            int remaining = 0, inside = 0;
            foreach (ShootableTarget drone in empGroup.Live)
            {
                if (drone == null || drone.IsDestroyed) continue;
                remaining++;
                if (SurelyInsidePulse(drone)) inside++;
            }
            bool enough = remaining > 0 && inside >= Mathf.Min(empPromptCount, remaining);
            if (empGroup.State != null && empGroup.State.Phase == ArenaWavePhase.Combat)
            {
                if (emp.Pulsing) empUsed = true;
                if (!emp.State.Ready && !emp.Pulsing && remaining > 0 && (empUsed || enough)) empOffered = true;
                if (empOffered && pressed && !emp.State.Ready && !emp.Pulsing)
                {
                    // An optional retry: the group again, with a fresh charge. The press itself never fires the pulse.
                    emp.ResetCharge();
                    Begin(Step.EmpGroup);
                    return;
                }
            }
            GuideEmp(remaining, enough);
        }

        /// <summary>Whether a pulse fired from the ship now would reach the drone wherever it is on its patrol.</summary>
        private bool SurelyInsidePulse(ShootableTarget drone)
        {
            var patrol = drone.GetComponent<LissajousPatrol>();
            Vector3 centre = patrol != null ? patrol.Anchor : drone.transform.position;
            float reach = patrol != null ? patrol.Reach : 0f;
            return Vector3.Distance(centre, missiles.transform.position) + reach <= emp.Radius - empPromptMargin;
        }

        private void Recover()
        {
            shield?.Restore();
            missiles.ResetBank();
        }

        private void Say(string line, float seconds) =>
            entry.Announce(TutorialCaptions.Resolve(line), seconds);
    }
}
