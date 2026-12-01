#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace GeometricFlight.Dev
{
    /// <summary>
    /// The mastery test: one post, one pursuing Program and one draw-fire turret in today's
    /// arena, flown on the base jet with wingtip vapour, to find out whether flight mastery pays off before the stadium is
    /// built. The F4 panel starts it while the ship is on the rail: the arena's lessons are held back, the ship skips to
    /// the arena, and the test is built round the arena's middle. Every pass starts from the same state (ship, Program,
    /// turret, shield, LOCK, EMP and boost); F5 repeats it and F6 mirrors the side the Program comes from. A derezzed
    /// Program relaunches from a bay on the east wall after a warning, so a tail that was won stays won. The course only
    /// rebuilds a crashed ship on the rail or during the lessons, so the test answers the run's retry hook itself: the ship
    /// comes back a moment later at the pass's start. Retry ends the test. Everything is built at runtime and nothing is
    /// saved.
    /// </summary>
    public sealed class MasteryTest : MonoBehaviour
    {
        private const float PostRadius = 6f, PostHeight = 180f, FootRadius = 60f;
        private const float RelaunchDelay = 2f, WarningTime = 3f, RebuildDelay = 1.5f;

        private enum Source { Contact, You, Program, Turret, Ribbon }
        private static readonly float[] RibbonLengths = { 4f, 8f, 14f };

        public static MasteryTest Current { get; private set; }

        private LevelFlow flow;
        private ShipFlight flight;
        private ShipShield shield;
        private PlayerWeapon gun;
        private LockOnWeapon missiles;
        private EmpWeapon emp;
        private ChaseCamera chase;
        private ArenaBounds arena;
        private GuidanceDisplay guidance;
        private UI.LevelUi levelUi;
        private int launched, derezzed;

        private readonly List<Object> owned = new List<Object>();
        private readonly List<Post> posts = new List<Post>();
        private readonly List<DrawFireTurret> turrets = new List<DrawFireTurret>();
        private Projectile shot;
        private Material line, dark, white, gray, orange, orangeLine, emberLine, vapour;
        private Material cyanRibbon, orangeRibbon;
        private readonly List<Ribbon> programRibbons = new List<Ribbon>();
        private Ribbon playerRibbon;
        private RibbonContact playerContact;
        /// <summary>The jet's own ribbon gear, shared with the game.</summary>
        private PlayerRibbon shipRibbon;
        private ProgramBuilder programs;
        private float ribbonLifetime = 8f;
        private int programOnYourRibbon, programOnOwnRibbon, youOnProgramRibbon, youOnOwnRibbon;
        private float skimSeconds;
        private Vector3 heading, start, postFoot, turretFoot, bay;
        private bool built;
        private System.Func<bool> recover, previousRecovery;
        private float rebuildAt = -1f;
        private int side = -1;
        private DrawFireTurret turret;
        private ProgramPilot program;
        private GameObject warning;
        private float relaunchAt = -1f;
        private DrawFirePhase lastPhase;

        private int pass, laps;
        private float lapAngle, lastAngle;
        private bool angleKnown;
        private int derezByYou, derezByTurret, derezByContact;
        private int hitByProgram, hitByTurret, hitByContact;
        private int commitsOnYou, commitsOnProgram, aimedAtYouHitProgram, aimedAtProgramHitYou;
        private Source programCause, shipCause;
        private int programCauseFrame = -1, shipCauseFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Current = null;

        /// <summary>The test can start: a run in play, the ship on the rail, the arena's lessons not yet begun.</summary>
        public static bool CanBegin(LevelFlow flow, ShipFlight flight, TutorialCourse course, ArenaLessons lessons) =>
            Current == null && flow != null && flight != null && course != null && lessons != null
            && flow.State == RunState.Playing && !flow.EntryHeld && flight.enabled && !flight.RailReleased
            && !lessons.Active;

        /// <summary>Holds the lessons back, skips the ship to the arena and starts the test.</summary>
        public static MasteryTest Begin(LevelFlow flow, ShipFlight flight, TutorialCourse course, ArenaLessons lessons)
        {
            if (!CanBegin(flow, flight, course, lessons)) return null;
            lessons.enabled = false;
            if (!course.SkipToArena())
            {
                lessons.enabled = true;
                return null;
            }
            var test = new GameObject(nameof(MasteryTest)).AddComponent<MasteryTest>();
            test.flow = flow;
            test.flight = flight;
            Vector3 forward = flight.State.Forward;
            test.heading = new Vector3(forward.x, 0f, forward.z).normalized;
            Current = test;
            return test;
        }

        /// <summary>Ready for a pass: built, and the ship flying.</summary>
        public bool Ready => built && flight != null && flight.enabled && flight.RailReleased;

        /// <summary>Seconds a ribbon lasts before it fades: the lengths to try are 4, 8 and 14.</summary>
        public float RibbonLifetime
        {
            get => ribbonLifetime;
            set
            {
                ribbonLifetime = value;
                if (shipRibbon != null) shipRibbon.Lifetime = value;
                foreach (Ribbon ribbon in programRibbons) if (ribbon != null) ribbon.Lifetime = value;
            }
        }

        public static IReadOnlyList<float> RibbonLengthChoices => RibbonLengths;

        private void Start()
        {
            shield = flight.GetComponent<ShipShield>();
            gun = flight.GetComponent<PlayerWeapon>();
            missiles = flight.GetComponent<LockOnWeapon>();
            emp = flight.GetComponent<EmpWeapon>();
            chase = FindAnyObjectByType<ChaseCamera>();
            arena = FindAnyObjectByType<ArenaBounds>();
            guidance = FindAnyObjectByType<GuidanceDisplay>();
            levelUi = FindAnyObjectByType<UI.LevelUi>();
            if (shield != null) shield.Hit += OnShipHit;
            // With the lessons held back the course won't rebuild a crashed ship in the arena, so the test does.
            recover = Recover;
            previousRecovery = flow.CheckpointRecovery;
            flow.CheckpointRecovery = recover;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (shipRibbon != null) shipRibbon.Struck -= OnShipTouchedRibbon;
            if (shield != null) shield.Hit -= OnShipHit;
            if (flow != null && flow.CheckpointRecovery == recover) flow.CheckpointRecovery = previousRecovery;
            foreach (Object o in owned) if (o != null) Destroy(o);
            programs?.Dispose();
        }

        /// <summary>The run asks whether a crash is a retry: in the test it is, rebuilt a moment later at the pass's start.</summary>
        private bool Recover()
        {
            if (!built) return previousRecovery != null && previousRecovery();
            rebuildAt = Time.time + RebuildDelay;
            return true;
        }

        private void Update()
        {
            if (flight == null || arena == null) return;
            if (!built)
            {
                if (flight.RailReleased && flight.enabled) Build();
                return;
            }
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.f5Key.wasPressedThisFrame) Repeat();
            if (keys != null && keys.f6Key.wasPressedThisFrame) Mirror();

            if (program != null) program.HoldFire = !flight.enabled;
            FlyRibbon();
            if (rebuildAt > 0f && Time.time >= rebuildAt)
            {
                rebuildAt = -1f;
                flow.SetShipDestroyed(false);
                Repeat(); // the pass starts over
            }

            CountCommits();
            CountLaps();
            Relaunch();
        }

        /// <summary>Starts the pass again from its first moment.</summary>
        public void Repeat()
        {
            if (!Ready) return;
            pass++;
            laps = 0;
            lapAngle = 0f;
            angleKnown = false;
            gun?.ClearProjectiles();
            flight.Respawn(start);
            chase?.ResetToTarget();
            shield?.Restore(true);
            missiles?.ResetBank();
            emp?.ResetCharge();
            flight.RefillBoost();
            if (turret == null || !turret.enabled || !turret.gameObject.activeSelf)
            {
                if (turret != null) Destroy(turret.gameObject);
                turret = BuildTurret();
            }
            else turret.ResetClock();
            if (program != null) Destroy(program.gameObject);
            if (playerRibbon != null) playerRibbon.Clear();
            foreach (Ribbon ribbon in programRibbons) if (ribbon != null) Destroy(ribbon.gameObject);
            programRibbons.Clear();
            relaunchAt = -1f;
            warning.SetActive(false);
            Vector3 right = Right;
            program = BuildProgram(start - heading * 300f + right * (side * 70f) + Vector3.up * 10f, flight.State.Attitude);
        }

        /// <summary>The Program comes from the other side; the pass starts over.</summary>
        public void Mirror()
        {
            if (!Ready) return;
            side = -side;
            Repeat();
        }

        public string Readout()
        {
            string waiting = program == null && relaunchAt > 0f ? "\nThe Program relaunches from the east bay" : "";
            return $"Pass {pass}   Program from the {(side < 0 ? "left" : "right")}   F5 repeat · F6 mirror\n" +
                   $"Laps round the post {laps}\n" +
                   $"Program derezzed: you {derezByYou} · turret {derezByTurret} · contact {derezByContact}\n" +
                   $"You were hit: Program {hitByProgram} · turret {hitByTurret} · contact {hitByContact}\n" +
                   $"Turret commits: on you {commitsOnYou} · on the Program {commitsOnProgram}\n" +
                   $"Aimed at you, hit the Program {aimedAtYouHitProgram}\n" +
                   $"Aimed at the Program, hit you {aimedAtProgramHitYou}\n" +
                   $"Ribbon (F, or X on the pad), {ribbonLifetime:0} s: the Program on yours {programOnYourRibbon} · " +
                   $"on its own {programOnOwnRibbon}\n" +
                   $"You on its ribbon {youOnProgramRibbon} · on your own {youOnOwnRibbon} · skim boost {skimSeconds:0.0} s" +
                   waiting;
        }

        private Vector3 Right => new Vector3(heading.z, 0f, -heading.x);

        // ---------- building ----------

        private void Build()
        {
            FindLook();
            Vector3 centre = arena.transform.position;
            Vector3 right = Right;
            start = centre - heading * 320f + right * 25f + Vector3.up * 60f;
            postFoot = centre - heading * 20f;
            turretFoot = centre - right * 140f - heading * 80f;
            bay = centre + right * (arena.Radius - 25f) + Vector3.up * 45f;
            BuildPost();
            BuildBay();
            AddShipVapour();
            AddShipRibbon();
            // The rail's last caption and its target count would otherwise stay up over the test.
            guidance?.ClearCard();
            guidance?.ClearObjective();
            levelUi?.SetBanner(null);
            built = true;
            Repeat();
        }

        /// <summary>Borrows the game's own materials from the scene, so the test looks like the arena around it.</summary>
        private void FindLook()
        {
            Transform edge = arena.transform.Find("ArenaEdge");
            line = edge != null ? edge.GetComponent<MeshRenderer>().sharedMaterial : null;
            EnemyTurret template = FindAnyObjectByType<EnemyTurret>(FindObjectsInactive.Include);
            shot = template != null ? template.ProjectilePrefab : null;
            Renderer[] parts = template != null ? template.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            white = parts.Length > 0 ? parts[0].sharedMaterial : null;
            gray = parts.Length > 1 ? parts[1].sharedMaterial : white;
            dark = Tint(white, AxiomPalette.Structure, 1f);
            orange = Tint(white, AxiomPalette.Orange, 1f);
            orangeLine = Tint(line, AxiomPalette.Orange, 3f);
            emberLine = Tint(line, AxiomPalette.Ember, 5f);
            vapour = Tint(line, AxiomPalette.Light, 1.6f);
            cyanRibbon = RibbonLook(AxiomPalette.Cyan, AxiomPalette.Light);
            orangeRibbon = RibbonLook(AxiomPalette.Orange, AxiomPalette.Hot);
            if (shot == null) Debug.LogWarning("Mastery test: no enemy turret in the scene to borrow a shot from.", this);
        }

        /// <summary>A ribbon's glass in <paramref name="color"/>, its edge running hot toward <paramref name="hot"/>. A build
        /// without the ribbon shader falls back to a plain tinted sheet.</summary>
        private Material RibbonLook(Color color, Color hot)
        {
            Material m = RibbonLooks.Create(color, hot, "Light Ribbon (mastery test)");
            return m != null ? Owned(m) : Tint(line, color, 1.4f);
        }

        private Material Owned(Material material)
        {
            material.hideFlags = HideFlags.HideAndDontSave;
            owned.Add(material);
            return material;
        }

        private Material Tint(Material source, Color color, float intensity)
        {
            if (source == null) return null;
            var m = new Material(source) { name = source.name + " (mastery test)", hideFlags = HideFlags.HideAndDontSave };
            m.SetColor("_BaseColor", AxiomPalette.MaterialColor(m, "_BaseColor", color, intensity));
            owned.Add(m);
            return m;
        }

        /// <summary>A dark pylon with light rings, and a broad foot of rings every 10 m and seams, so a pilot can see how
        /// close each line passes.</summary>
        private void BuildPost()
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "MasteryPost";
            post.transform.SetParent(transform, false);
            post.transform.position = postFoot + Vector3.up * (PostHeight * 0.5f);
            post.transform.localScale = new Vector3(PostRadius * 2f, PostHeight * 0.5f, PostRadius * 2f);
            post.GetComponent<Renderer>().sharedMaterial = dark;
            posts.Add(new Post(postFoot, PostRadius, PostHeight));

            var points = new List<Vector3>();
            for (float h = 0f; h <= PostHeight + 0.01f; h += 30f)
                Circle(points, postFoot + Vector3.up * h, PostRadius + 0.15f, 24);
            for (int i = 0; i < 6; i++)
            {
                Vector3 d = Direction(i * 60f) * (PostRadius + 0.15f);
                points.Add(postFoot + d);
                points.Add(postFoot + d + Vector3.up * PostHeight);
            }
            Vector3 floor = postFoot + Vector3.up * 0.05f;
            for (float r = 10f; r <= FootRadius + 0.01f; r += 10f) Circle(points, floor, r, 72);
            for (int i = 0; i < 12; i++)
            {
                Vector3 d = Direction(i * 30f);
                points.Add(floor + d * PostRadius);
                points.Add(floor + d * FootRadius);
            }
            Lines("MasteryPostLines", transform, points, line);
        }

        /// <summary>A hexagonal mouth on the east wall the Program relaunches from, with an orange frame that blinks
        /// through the warning.</summary>
        private void BuildBay()
        {
            Vector3 inward = -Right;
            var frame = new List<Vector3>();
            var flash = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                frame.Add(HexCorner(i, inward, 12f));
                frame.Add(HexCorner(i + 1, inward, 12f));
                flash.Add(HexCorner(i, inward, 14f));
                flash.Add(HexCorner(i + 1, inward, 14f));
            }
            Lines("MasteryBay", transform, frame, line);
            warning = Lines("MasteryBayWarning", transform, flash, orangeLine);
            warning.SetActive(false);
        }

        private Vector3 HexCorner(int i, Vector3 facing, float radius)
        {
            Vector3 across = Vector3.Cross(Vector3.up, facing).normalized;
            float a = i * 60f * Mathf.Deg2Rad;
            return bay + (across * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * radius;
        }

        private DrawFireTurret BuildTurret()
        {
            var root = new GameObject("MasteryTurret");
            root.transform.SetParent(transform, false);
            root.transform.position = turretFoot + Vector3.up * 4f;
            root.AddComponent<SphereCollider>().radius = 3.5f;
            var core = new GameObject("Core");
            core.transform.SetParent(root.transform, false);
            Mesh coreMesh = GeometryMeshes.Octahedron(3f, "Mastery turret core");
            owned.Add(coreMesh);
            core.AddComponent<MeshFilter>().sharedMesh = coreMesh;
            core.AddComponent<MeshRenderer>().sharedMaterial = white;
            var barrel = new GameObject("Barrel").transform;
            barrel.SetParent(root.transform, false);
            barrel.localPosition = Vector3.up * 1.5f;
            barrel.rotation = Quaternion.LookRotation(heading);
            GameObject bore = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bore.name = "Bore";
            Destroy(bore.GetComponent<Collider>());
            bore.transform.SetParent(barrel, false);
            bore.transform.localScale = new Vector3(0.7f, 0.7f, 6f);
            bore.transform.localPosition = new Vector3(0f, 0f, 3f);
            bore.GetComponent<Renderer>().sharedMaterial = gray;
            var lineObject = new GameObject("CommitLine");
            lineObject.transform.SetParent(root.transform, false);
            var commit = lineObject.AddComponent<LineRenderer>();
            commit.useWorldSpace = true;
            commit.positionCount = 2;
            commit.widthMultiplier = 0.5f;
            commit.sharedMaterial = emberLine;
            commit.shadowCastingMode = ShadowCastingMode.Off;

            root.AddComponent<ShootableTarget>(); // after the visuals, which it hides when it breaks
            DrawFireTurret drawFire = root.AddComponent<DrawFireTurret>();
            drawFire.Configure(barrel, commit, shot, LayerMask.GetMask("Default", "Player"));
            drawFire.Track(flight.transform, program != null ? program.transform : null);
            drawFire.ShotLanded += OnTurretShot;
            turrets.Clear();
            turrets.Add(drawFire);
            lastPhase = DrawFirePhase.Searching;
            return drawFire;
        }

        /// <summary>A Program from the shared builder (as the arena's ribbon lesson makes them), counted for the readout:
        /// its shots, its touches, its derez and whose ribbon it met.</summary>
        private ProgramPilot BuildProgram(Vector3 position, Quaternion attitude)
        {
            programs ??= new ProgramBuilder(arena.transform);
            Ribbon own = null;
            ProgramPilot pilot = programs.Build(transform, position, attitude, flight.Tuning, arena.Limits, flight.transform,
                posts, turrets, flight.CruiseSpeed, true, strike =>
                {
                    if (strike.Ribbon == own) programOnOwnRibbon++;
                    else programOnYourRibbon++;
                    Mark(ref programCause, ref programCauseFrame, Source.Ribbon);
                });
            own = pilot.OwnRibbon;
            if (own != null)
            {
                own.Lifetime = ribbonLifetime;
                programRibbons.Add(own);
            }
            pilot.ShotLanded += OnProgramShot;
            pilot.Touched += _ => Mark(ref programCause, ref programCauseFrame, Source.Contact);
            pilot.GetComponent<ShootableTarget>().Destroyed += OnProgramDerezzed;
            if (turret != null) turret.Track(flight.transform, pilot.transform);
            launched++;
            levelUi?.SetTargetCount(derezzed, launched); // the HUD's count: Programs derezzed of those launched
            return pilot;
        }

        /// <summary>Vapour at the player's wingtips, placed from the hull's own size.</summary>
        private void AddShipVapour()
        {
            Transform ship = flight.transform;
            var hullBounds = new Bounds();
            bool found = false;
            foreach (MeshFilter filter in ship.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.name.StartsWith("Hull")) continue;
                Bounds b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one;
                    Vector3 p = ship.InverseTransformPoint(filter.transform.TransformPoint(b.center + Vector3.Scale(b.extents, corner)));
                    if (found) hullBounds.Encapsulate(p);
                    else hullBounds = new Bounds(p, Vector3.zero);
                    found = true;
                }
            }
            if (!found) hullBounds = new Bounds(Vector3.zero, new Vector3(4f, 0.6f, 3f));
            float x = hullBounds.extents.x - 0.05f;
            float z = hullBounds.min.z + hullBounds.size.z * 0.2f;
            var go = new GameObject("MasteryVapour");
            go.transform.SetParent(ship, false);
            var trails = go.AddComponent<TurnVapour>();
            trails.Build(new Vector3(hullBounds.center.x - x, hullBounds.center.y, z),
                new Vector3(hullBounds.center.x + x, hullBounds.center.y, z), vapour);
            trails.PullFraction = () => flight.enabled ? TurnVapour.Pull(flight.State.Spin, flight.Tuning.loopRate) : 0f;
            owned.Add(go);
        }

        /// <summary>A ribbon on its own object at the origin (its mesh is in world space), following <paramref name="jet"/>.</summary>
        private Ribbon NewRibbon(string label, Transform jet, Material material)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            Ribbon ribbon = go.AddComponent<Ribbon>();
            ribbon.Configure(jet, material);
            ribbon.Lifetime = ribbonLifetime;
            return ribbon;
        }

        /// <summary>Your ribbon: the jet's own (<see cref="PlayerRibbon"/>, as in the game), issued now, with the test's
        /// length; the test only counts what it does.</summary>
        private void AddShipRibbon()
        {
            if (!flight.TryGetComponent(out shipRibbon)) shipRibbon = flight.gameObject.AddComponent<PlayerRibbon>();
            shipRibbon.Issue();
            shipRibbon.Lifetime = ribbonLifetime;
            playerRibbon = shipRibbon.Ribbon;
            playerContact = shipRibbon.Contact;
            shipRibbon.Struck += OnShipTouchedRibbon;
        }

        /// <summary>Counts the seconds spent skimming (the jet's ribbon gear lays it and charges the boost).</summary>
        private void FlyRibbon()
        {
            if (shipRibbon != null && shipRibbon.SkimRate > 0f) skimSeconds += Time.deltaTime;
        }

        private void OnShipTouchedRibbon(RibbonStrike strike)
        {
            if (strike.Ribbon == playerRibbon) youOnOwnRibbon++;
            else youOnProgramRibbon++;
            Mark(ref shipCause, ref shipCauseFrame, Source.Ribbon); // the ribbon gear destroys the jet, as in the game
        }

        private GameObject Lines(string label, Transform parent, List<Vector3> points, Material material)
        {
            var mesh = new Mesh { name = label, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            var indices = new int[points.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mesh.RecalculateBounds();
            owned.Add(mesh);
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void Circle(List<Vector3> points, Vector3 centre, float radius, int segments)
        {
            for (int i = 0; i < segments; i++)
            {
                points.Add(centre + Direction(i * 360f / segments) * radius);
                points.Add(centre + Direction((i + 1) * 360f / segments) * radius);
            }
        }

        private static Vector3 Direction(float degrees) =>
            new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad));

        // ---------- the readout ----------

        private static void Mark(ref Source cause, ref int frame, Source source)
        {
            cause = source;
            frame = Time.frameCount;
        }

        private void OnShipHit(int remaining)
        {
            Source cause = shipCauseFrame == Time.frameCount ? shipCause : Source.Contact;
            if (cause == Source.Ribbon) return; // counted where the ribbon touched
            if (cause == Source.Program) hitByProgram++;
            else if (cause == Source.Turret) hitByTurret++;
            else hitByContact++;
        }

        private void OnProgramShot(Collider struck)
        {
            if (struck.transform.IsChildOf(flight.transform)) Mark(ref shipCause, ref shipCauseFrame, Source.Program);
        }

        private void OnTurretShot(Transform aimedAt, Collider struck)
        {
            bool hitShip = struck.transform.IsChildOf(flight.transform);
            bool hitProgram = program != null && struck.transform.IsChildOf(program.transform);
            if (hitShip)
            {
                Mark(ref shipCause, ref shipCauseFrame, Source.Turret);
                if (program != null && aimedAt == program.transform) aimedAtProgramHitYou++;
            }
            else if (hitProgram)
            {
                Mark(ref programCause, ref programCauseFrame, Source.Turret);
                if (aimedAt == flight.transform) aimedAtYouHitProgram++;
            }
        }

        private void OnProgramDerezzed(ShootableTarget target)
        {
            Source cause = programCauseFrame == Time.frameCount ? programCause : Source.You;
            if (cause == Source.Turret) derezByTurret++;
            else if (cause == Source.Contact) derezByContact++;
            else if (cause != Source.Ribbon) derezByYou++; // a ribbon's derez is counted where it touched
            derezzed++;
            levelUi?.SetTargetCount(derezzed, launched);
            if (program != null) Destroy(program.gameObject, 1f);
            program = null;
            relaunchAt = Time.time + RelaunchDelay;
        }

        private void CountCommits()
        {
            if (turret == null) return;
            DrawFirePhase phase = turret.Phase;
            if (phase == DrawFirePhase.Committed && lastPhase != DrawFirePhase.Committed)
            {
                if (turret.Target == flight.transform) commitsOnYou++;
                else if (program != null && turret.Target == program.transform) commitsOnProgram++;
            }
            lastPhase = phase;
        }

        /// <summary>Whole circles flown round the post's axis while within 400 m of it.</summary>
        private void CountLaps()
        {
            Vector3 offset = flight.transform.position - postFoot;
            offset.y = 0f;
            if (!flight.enabled || offset.magnitude > 400f)
            {
                angleKnown = false;
                return;
            }
            float angle = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
            if (angleKnown) lapAngle += Mathf.DeltaAngle(lastAngle, angle);
            lastAngle = angle;
            angleKnown = true;
            laps = Mathf.FloorToInt(Mathf.Abs(lapAngle) / 360f);
        }

        /// <summary>After a derez the bay's frame blinks through the warning, then the Program flies out of it toward
        /// the middle.</summary>
        private void Relaunch()
        {
            if (program != null || relaunchAt < 0f) return;
            float t = Time.time - relaunchAt;
            warning.SetActive(t >= 0f && Mathf.Repeat(t, 0.3f) < 0.15f);
            if (t < WarningTime) return;
            warning.SetActive(false);
            relaunchAt = -1f;
            program = BuildProgram(bay, Quaternion.LookRotation(-Right));
        }
    }
}
#endif
