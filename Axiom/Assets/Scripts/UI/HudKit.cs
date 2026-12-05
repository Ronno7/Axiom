using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>
    /// The HUD's flight layer: awareness through the camera, the world, the screen edge and
    /// sound, nothing to read off a panel mid-fight. Whenever you have control: the hexagon sight on the firing line
    /// (<see cref="HexSight"/>), which flies onto a target and closes when the auto aim has it, with a click and a cockpit
    /// tick; the SAFE mark sits where it would; the old aim diamonds and the gun's own bracket stand down. In the arena:
    /// the tracked Program's hexagon, distance and hit bars, or one Orange edge mark with the distance while it's off
    /// screen (held above the radar when it's dead astern); the radar under the jet (<see cref="HudRadar"/>, folded away
    /// on the rail); holding V, R3 or the cockpit's MENU holds the target view. Any kill: a light derez mark where it
    /// happened, Cyan for your ribbon, Light for your weapons; a ribbon kill also sounds and rumbles. A short tear across
    /// the screen when the shield drops to its last segment. Reads the scene and owns no gameplay.
    /// </summary>
    [DefaultExecutionOrder(200)] // after the ships and the camera have moved
    [DisallowMultipleComponent]
    public sealed class HudKit : MonoBehaviour
    {
        /// <summary>A kill mark's life, its one expand (100 to 120%), and the least time between two bright ones, seconds;
        /// a kill sooner than that marks at half brightness, so chained kills never strobe.</summary>
        private const float Rescan = 0.5f, TrackRange = 1500f, KillSeconds = 0.6f, KillGrow = 0.15f, KillGap = 0.35f;
        /// <summary>A kill mark's radius before its expand, pixels: about half again the target's hexagon.</summary>
        private const float KillRadius = 32f;
        /// <summary>The last-segment tear: short, and changing its pattern only a few times (photosensitivity: no more than
        /// three flashes a second).</summary>
        private const float GlitchSeconds = 0.22f, GlitchStep = 0.075f;
        /// <summary>The off-screen edge mark's smoothing time as it follows its Program round the edge, and its fade
        /// in, seconds.</summary>
        private const float EdgeGlide = 0.08f, EdgeFadeIn = 0.15f;
        /// <summary>Seconds for the sight to fly onto a target and close, and for an arming pop to settle.</summary>
        private const float LockTime = 0.12f, ArmPop = 0.3f;

        private static readonly Color Orange = AxiomPalette.Orange, Cyan = AxiomPalette.Cyan;
        private static readonly Color Light = AxiomPalette.Light, Ember = AxiomPalette.Ember;

        private struct KillMark
        {
            public Vector3 Point;
            public float Time;
            public Color Colour;
        }

        private ShipFlight flight;
        private ShipShield shield;
        private PlayerWeapon gun;
        private LockOnWeapon missiles;
        private PlayerRibbon ribbonGear;
        private MasterArmInput arm;
        private WeaponsDisplay weapons;
        private ChaseCamera chase;
        private AudioSource sound;
        private VisualElement root;
        private HudStrokes marks, meta;
        private readonly List<ProgramPilot> programs = new List<ProgramPilot>();
        private readonly HashSet<ShootableTarget> watched = new HashSet<ShootableTarget>();
        private readonly List<KillMark> kills = new List<KillMark>();
        private ProgramPilot tracked;
        private Transform ribbonStruck;
        private float ribbonStruckAt, nextScan, glitchUntil, lastBrightKill = float.NegativeInfinity;
        private int glitchSeed;
        /// <summary>The edge mark as drawn: it glides toward where it belongs rather than jumping, and fades in.</summary>
        private Vector2 edgeAt, edgeOut;
        private float edgeAlpha;
        private bool edgeLive, targetAft;
        /// <summary>Each lining-up Program's edge mark: dead astern or not, held so it doesn't flicker between.</summary>
        private readonly Dictionary<ProgramPilot, bool> threatAft = new Dictionary<ProgramPilot, bool>();
        private readonly List<ProgramPilot> staleThreats = new List<ProgramPilot>();
        /// <summary>What the auto aim has taken, and how far the cross has slid onto it (0 on the firing line, 1 on it); kept
        /// while the cross slides back off.</summary>
        private ShootableTarget lockTarget;
        private float lockShare, armedAt;
        private bool wasArmed;
        private readonly HexSight sight = new HexSight();
        private readonly HudRadar radar = new HudRadar();
        private readonly List<(Vector3 Point, float Age)> radarKills = new List<(Vector3 Point, float Age)>();
        /// <summary>The target whose hits flash the sight, its hits at last look, and when it last lost one.</summary>
        private ShootableTarget flashTarget;
        private int flashHits;
        private float flashAt = -1f;
        private int shotsHeard, hitsHeard;
        private float hitHeardAt = float.NegativeInfinity;
        /// <summary>The fewest seconds between two hit ticks, so a stream of hits stays a rattle, not a drone.</summary>
        private const float HitTickGap = 0.07f;

        [Tooltip("The player's jet the HUD flies with.")]
        [SerializeField] private ShipFlight player;

        private void Start()
        {
            if (flight == null && player != null) Configure(player);
        }

        /// <summary>Joins the level HUD and flies with <paramref name="jet"/>'s ship.</summary>
        public void Configure(ShipFlight jet)
        {
            if (flight != null) return;
            flight = jet;
            shield = jet.GetComponent<ShipShield>();
            if (shield != null) shield.Hit += OnHit;
            gun = jet.GetComponent<PlayerWeapon>();
            missiles = jet.GetComponent<LockOnWeapon>();
            ribbonGear = jet.GetComponent<PlayerRibbon>();
            arm = jet.GetComponent<MasterArmInput>();
            wasArmed = arm == null || arm.Armed;
            weapons = FindAnyObjectByType<WeaponsDisplay>(FindObjectsInactive.Include);
            if (weapons != null && gun != null && gun.AimPoint != null) weapons.KitAimPoint = gun.AimPoint.position;
            chase = FindAnyObjectByType<ChaseCamera>();
            if (chase != null) chase.TargetViewEnabled = true;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            CombatEvents.RibbonStruck += OnRibbonStruck;
            var levelUi = FindAnyObjectByType<LevelUi>(FindObjectsInactive.Include);
            root = levelUi != null ? levelUi.GetComponent<UIDocument>().rootVisualElement : null;
            if (root == null) return;
            marks = new HudStrokes();
            (root.Q("hud") ?? root).Add(marks);
            meta = new HudStrokes();
            root.Add(meta);
        }

        private void OnDestroy()
        {
            if (shield != null) shield.Hit -= OnHit;
            CombatEvents.RibbonStruck -= OnRibbonStruck;
            if (weapons != null) weapons.KitAimPoint = null;
            foreach (ShootableTarget target in watched) if (target != null) target.Destroyed -= OnTargetDestroyed;
            if (chase != null)
            {
                chase.Tracked = null;
                chase.TargetViewEnabled = false;
            }
            marks?.RemoveFromHierarchy();
            meta?.RemoveFromHierarchy();
        }

        /// <summary>The gun heard as it fires, and every shot that lands heard and felt as a tick.</summary>
        private void SoundTheGun()
        {
            if (gun == null) return;
            if (gun.ShotsFired < shotsHeard || gun.Hits < hitsHeard) shotsHeard = hitsHeard = 0; // a new run
            if (gun.ShotsFired > shotsHeard && Time.timeScale > 0f) sound.PlayOneShot(PlaceholderSounds.GunShot, 0.22f);
            shotsHeard = gun.ShotsFired;
            if (gun.Hits > hitsHeard && Time.unscaledTime - hitHeardAt >= HitTickGap && Time.timeScale > 0f)
            {
                hitHeardAt = Time.unscaledTime;
                sound.PlayOneShot(PlaceholderSounds.ShotHit, 0.5f);
                Rumble.Play(Rumble.Event.ShotHit);
            }
            hitsHeard = gun.Hits;
        }

        /// <summary>A hit on the ship jolts the view; the shield down to its last segment also tears the screen once.</summary>
        private void OnHit(int remaining)
        {
            chase?.Kick(remaining == 0 ? 1f : 0.6f);
            CockpitLights.Play(CockpitLights.Flourish.Hit);
            if (remaining != 1 || !GameSettings.ScreenFlashes) return;
            glitchUntil = Time.unscaledTime + GlitchSeconds;
            glitchSeed = Time.frameCount;
        }

        /// <summary>A jet touched a ribbon: unless it's ours (the death sequence shows that), a derez mark where it
        /// happened, Cyan when it was our ribbon, and the ribbon's derez sound.</summary>
        private void OnRibbonStruck(RibbonStrike strike)
        {
            if (strike.Struck == null || strike.Struck == flight.transform) return;
            bool yours = strike.Ribbon != null && strike.Ribbon.Jet == flight.transform;
            AddKill(strike.Point, yours ? Cyan : Orange);
            ribbonStruck = strike.Struck;
            ribbonStruckAt = Time.time;
            sound.PlayOneShot(PlaceholderSounds.RibbonDerez, 0.8f);
            if (yours) Rumble.Play(Rumble.Event.Kill);
        }

        /// <summary>Anything else destroyed: a light derez mark where it was (a ribbon kill is already marked).</summary>
        private void OnTargetDestroyed(ShootableTarget target)
        {
            if (target.transform == ribbonStruck && Time.time - ribbonStruckAt < 0.2f) return;
            AddKill(target.transform.position, Light);
            Rumble.Play(Rumble.Event.Kill);
            sound.PlayOneShot(PlaceholderSounds.TargetKill, 0.8f);
            ControllerService.Current?.PlayNotes(CockpitSounds.Kill);
            CockpitLights.Play(CockpitLights.Flourish.Kill);
            chase?.Kick(0.35f);
        }

        private void AddKill(Vector3 point, Color colour)
        {
            if (Time.time - lastBrightKill >= KillGap) lastBrightKill = Time.time;
            else colour.a *= 0.5f;
            kills.Add(new KillMark { Point = point, Time = Time.time, Colour = colour });
        }

        private void LateUpdate()
        {
            if (root == null || flight == null) return;
            SoundTheGun();
            Camera view = Camera.main;
            // The sight and SAFE mark whenever you fly (the rail has targets too); Programs, the target view and the radar
            // in the arena.
            bool controlled = flight.enabled && view != null && (weapons == null || weapons.Assembly >= 1f);
            bool flying = controlled && flight.RailReleased;
            if (Time.unscaledTime >= nextScan) Scan();
            tracked = flying ? Nearest() : null;
            if (chase != null) chase.Tracked = tracked != null ? tracked.transform : null;
            marks.Begin();
            radarKills.Clear();
            foreach (KillMark kill in kills) radarKills.Add((kill.Point, Time.time - kill.Time));
            radar.Draw(marks, flight.transform, flight.RailReleased && view != null, programs, tracked, radarKills);
            if (controlled)
            {
                bool armed = Aiming(out Vector3 boresight);
                if (tracked != null) MarkTarget(view, tracked);
                else { edgeLive = false; edgeAlpha = 0f; } // the next target's mark starts fresh and fades in
                if (flying) MarkThreats(view);
                if (armed) DrawSight(view, boresight);
                DrawSkim(view);
                if (chase != null && chase.InTargetView && tracked != null)
                    marks.Label(new Vector2(marks.layout.width * 0.5f, 205f), "TGT", Orange, 26f, true);
            }
            if (view != null) MarkKills(view);
            marks.End();
            Glitch();
        }

        private void Scan()
        {
            nextScan = Time.unscaledTime + Rescan;
            programs.Clear();
            programs.AddRange(FindObjectsByType<ProgramPilot>(FindObjectsSortMode.None));
            // A warning's astern memory goes with the Program it was for.
            staleThreats.Clear();
            foreach (ProgramPilot program in threatAft.Keys) if (program == null) staleThreats.Add(program);
            foreach (ProgramPilot program in staleThreats) threatAft.Remove(program);
            foreach (ShootableTarget target in FindObjectsByType<ShootableTarget>(FindObjectsSortMode.None))
                if (watched.Add(target)) target.Destroyed += OnTargetDestroyed;
        }

        private ProgramPilot Nearest()
        {
            ProgramPilot best = null;
            float bestSq = TrackRange * TrackRange;
            foreach (ProgramPilot program in programs)
            {
                if (program == null || !program.gameObject.activeInHierarchy) continue;
                float sq = (program.transform.position - flight.transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = program; }
            }
            return best;
        }

        /// <summary>On screen: its hexagon, distance and hit bars, the sight closing round it while the gun has it. Off screen: one mark on the edge toward it, the
        /// distance beside it.</summary>
        private void MarkTarget(Camera view, ProgramPilot program)
        {
            Vector3 position = program.transform.position, toTarget = position - flight.transform.position;
            string distance = Mathf.RoundToInt(toTarget.magnitude) + " m";
            if (OnScreen(view, position, out Vector2 at))
            {
                edgeLive = false;
                edgeAlpha = 0f;
                ShootableTarget body = program.GetComponent<ShootableTarget>();
                sight.DrawTarget(marks, at, LockedOn(program.transform) ? lockShare : 0f, distance,
                    InLockRange(toTarget.magnitude), body != null ? body.RemainingHitPoints : 0,
                    body != null ? body.HitPoints : 0, body != null ? Flash(body) : 0f);
                return;
            }
            if (!EdgePlace(view, position, ref targetAft, out Vector2 edge, out Vector2 outward)) return;
            float dt = Time.unscaledDeltaTime;
            if (!edgeLive)
            {
                edgeAt = edge;
                edgeOut = outward;
                edgeLive = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-dt / EdgeGlide);
                edgeAt = Vector2.Lerp(edgeAt, edge, k);
                edgeOut = Vector2.Lerp(edgeOut, outward, k).normalized;
            }
            edgeAlpha = Mathf.MoveTowards(edgeAlpha, 1f, dt / EdgeFadeIn);
            float threat = program.Threat;
            Color colour = threat > 0f ? Ember : Orange; // lining up on you, it warns in Ember
            colour.a = edgeAlpha;
            DrawEdgeMark(edgeAt, edgeOut, colour, threat >= 1f ? ThreatGrow : 1f);
            Vector2 across = new Vector2(-edgeOut.y, edgeOut.x);
            if (Mathf.Abs(across.x) < 0.5f) across = Vector2.right; // beside the mark, on the side the text isn't
            marks.Label(edgeAt - edgeOut * 34f + across * 30f, distance, colour, 20f);
        }

        /// <summary>Where the edge mark toward <paramref name="position"/> belongs: dead astern, still at the bottom centre;
        /// otherwise on the edge in its direction.</summary>
        private bool EdgePlace(Camera view, Vector3 position, ref bool aft, out Vector2 edge, out Vector2 outward)
        {
            float width = marks.layout.width, height = marks.layout.height;
            edge = outward = Vector2.zero;
            if (float.IsNaN(width) || width <= 0f) return false;
            aft = HudRules.Aft(flight.transform.forward, position - flight.transform.position, aft);
            if (aft)
            {
                edge = new Vector2(width * 0.5f, radar.Top.HasValue ? radar.Top.Value - 44f : height * 0.86f); // above the radar
                outward = Vector2.up; // screen y runs down
                return true;
            }
            Vector3 local = view.transform.InverseTransformPoint(position);
            outward = new Vector2(local.x, -local.y);
            outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : Vector2.up;
            edge = HudRules.EdgePoint(new Rect(90f, 110f, width - 180f, height - 220f), outward);
            return true;
        }

        private void DrawEdgeMark(Vector2 edge, Vector2 outward, Color colour, float size = 1f)
        {
            Vector2 across = new Vector2(-outward.y, outward.x) * size;
            outward *= size;
            marks.Fill(colour, true, edge + outward * 14f, edge - outward * 6f + across * 13f, edge - outward * 6f - across * 13f);
        }

        /// <summary>How much larger a warning grows while its Program's gun glows and fires.</summary>
        private const float ThreatGrow = 1.35f;

        /// <summary>A Program lining up on you from off screen (<see cref="ProgramPilot.Threat"/>): an Ember mark on the
        /// edge toward it, larger once its gun glows, so you can turn to it or break before it fires. The tracked
        /// Program's own mark turns Ember instead; on screen, its gun's glow is the warning.</summary>
        private void MarkThreats(Camera view)
        {
            foreach (ProgramPilot program in programs)
            {
                if (program == null || program == tracked || !program.gameObject.activeInHierarchy) continue;
                float threat = program.Threat;
                if (threat <= 0f || OnScreen(view, program.transform.position, out _)) continue;
                threatAft.TryGetValue(program, out bool aft);
                bool placed = EdgePlace(view, program.transform.position, ref aft, out Vector2 edge, out Vector2 outward);
                threatAft[program] = aft;
                if (!placed) continue;
                Color colour = Ember;
                colour.a = threat >= 1f ? 1f : 0.75f;
                DrawEdgeMark(edge, outward, colour, threat >= 1f ? ThreatGrow : 1f);
            }
        }

        /// <summary>A kill, of anything: a hexagon of light where it happened, with a few shards, expanding once from 100 to
        /// 120% and then fading; off screen, the edge mark toward it flashes once.</summary>
        private void MarkKills(Camera view)
        {
            for (int i = kills.Count - 1; i >= 0; i--)
            {
                KillMark kill = kills[i];
                float age = Time.time - kill.Time;
                if (age > KillSeconds || age < 0f) { kills.RemoveAt(i); continue; }
                float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / KillGrow), 2f); // ease out
                float share = Mathf.Clamp01((age - KillGrow) / (KillSeconds - KillGrow)), fade = 1f - share * share;
                Color colour = kill.Colour;
                colour.a *= fade;
                if (!OnScreen(view, kill.Point, out Vector2 at))
                {
                    bool aft = false;
                    if (EdgePlace(view, kill.Point, ref aft, out Vector2 edge, out Vector2 outward)) DrawEdgeMark(edge, outward, colour);
                    continue;
                }
                float radius = KillRadius * Mathf.Lerp(1f, 1.2f, grow);
                for (int k = 0; k < 6; k++)
                {
                    float a0 = k * Mathf.PI / 3f + Mathf.PI / 6f, a1 = a0 + Mathf.PI / 3f;
                    marks.Line(at + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius,
                        at + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius, colour, 2.5f);
                    Vector2 shard = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                    marks.Line(at + shard * (radius + 6f), at + shard * (radius + 6f + 10f * (1f - share)), colour, 2f);
                }
            }
        }

        private bool OnScreen(Camera view, Vector3 position, out Vector2 at)
        {
            Vector3 screen = view.WorldToScreenPoint(position);
            bool on = screen.z > 0f && screen.x >= 0f && screen.x <= Screen.width && screen.y >= 0f && screen.y <= Screen.height;
            at = on ? UiScreens.ScreenToPanel(screen, root) : Vector2.zero;
            return on;
        }

        /// <summary>Where the gun cross belongs this frame, and what the auto aim has taken: the cross sits on the firing line
        /// at the tracked Program's distance (<see cref="HudRules.CrossDepth"/>), which the SAFE mark also uses. False while
        /// SAFE, when no cross is drawn.</summary>
        private bool Aiming(out Vector3 boresight)
        {
            boresight = Vector3.zero;
            if (gun == null || gun.AimPoint == null) return false;
            Vector3 ship = flight.transform.position, line = (gun.AimPoint.position - ship).normalized;
            float ahead = tracked != null ? Vector3.Dot(tracked.transform.position - ship, line) : 0f;
            boresight = ship + line * HudRules.CrossDepth(ahead);
            if (weapons != null) weapons.KitAimPoint = boresight;

            // Once the weapons are handed over (not during the entry), and never in a ribbon battle.
            bool armed = (arm == null || arm.Armed && arm.WeaponsAvailable) && !RunMode.RibbonsOnly;
            if (armed && !wasArmed) armedAt = Time.unscaledTime;
            wasArmed = armed;
            ShootableTarget assist = armed ? gun.AssistTarget : null;
            if (lockTarget != null && (lockTarget.IsDestroyed || !lockTarget.isActiveAndEnabled)) lockShare = 0f;
            if (assist != null && assist != lockTarget)
            {
                lockTarget = assist;
                lockShare = 0f;
                sound.PlayOneShot(PlaceholderSounds.SightClose, 0.45f); // the close, heard and felt as it's seen
                Rumble.Play(Rumble.Event.SightClose);
            }
            lockShare = Mathf.MoveTowards(lockShare, assist != null ? 1f : 0f, Time.unscaledDeltaTime / LockTime);
            if (lockShare <= 0f) lockTarget = null;
            return armed;
        }

        private bool LockedOn(Transform target) => lockTarget != null && lockTarget.transform == target;

        /// <summary>Whether missiles are issued and a target this far away could be locked.</summary>
        private bool InLockRange(float metres) => missiles != null && !missiles.State.Unloaded
            && metres >= missiles.MinimumRange && metres <= missiles.MaximumRange;

        /// <summary>The hexagon sight on the firing line, popping briefly on arming. With the auto aim on a target it flies
        /// onto it and closes; a target the kit doesn't mark gets its own hexagon and hit bars. While nothing is taken, the
        /// corner nearest the tracked Program points to it.</summary>
        private void DrawSight(Camera view, Vector3 boresight)
        {
            if (!OnScreen(view, boresight, out Vector2 bore)) return;
            Vector2 at = bore;
            if (lockTarget != null && OnScreen(view, lockTarget.transform.position, out Vector2 on))
            {
                at = Vector2.Lerp(bore, on, Mathf.SmoothStep(0f, 1f, lockShare));
                if (tracked == null || !LockedOn(tracked.transform))
                {
                    float metres = (lockTarget.transform.position - flight.transform.position).magnitude;
                    sight.DrawTarget(marks, on, lockShare, Mathf.RoundToInt(metres) + " m", InLockRange(metres),
                        lockTarget.RemainingHitPoints, lockTarget.HitPoints, Flash(lockTarget));
                }
            }
            float? steer = null;
            if (tracked != null && lockShare <= 0f && OnScreen(view, tracked.transform.position, out Vector2 there)
                && (there - bore).sqrMagnitude > 60f * 60f)
                steer = Mathf.Atan2(there.y - bore.y, there.x - bore.x) * Mathf.Rad2Deg;
            float pop = 1f + 0.8f * Mathf.Clamp01(1f - (Time.unscaledTime - armedAt) / ArmPop);
            sight.DrawSight(marks, at, lockShare, pop, steer, HorizonRoll(view, boresight));
        }

        /// <summary>The horizon's tilt on screen at <paramref name="at"/>, degrees (panel y down). The sight's wings lie along
        /// it, like an aircraft's attitude indicator: they stay level with the world however the jet rolls, and turn over
        /// when it's inverted.</summary>
        private float HorizonRoll(Camera view, Vector3 at)
        {
            Vector3 level = Vector3.Cross(Vector3.up, view.transform.forward);
            if (level.sqrMagnitude < 1e-4f) return 0f; // looking straight up or down: no horizon to follow
            level.Normalize();
            Vector3 a = view.WorldToScreenPoint(at), b = view.WorldToScreenPoint(at + level * 5f);
            if (a.z <= 0f || b.z <= 0f || (b - a).sqrMagnitude < 1f) return 0f;
            return Mathf.Atan2(-(b.y - a.y), b.x - a.x) * Mathf.Rad2Deg;
        }

        /// <summary>Skimming a ribbon: the gap from the nearer wingtip across to the glass, dashed, with its metres; Cyan while
        /// it charges boost, Ember inside 2 m where a touch derezzes you.</summary>
        private void DrawSkim(Camera view)
        {
            if (ribbonGear == null || ribbonGear.SkimRate <= 0f || ribbonGear.Contact.NearestRibbon == null) return;
            Transform ship = flight.transform;
            ribbonGear.Contact.NearestRibbon.Nearest(ship.position, ship, out Vector3 glass);
            Vector3 side = Vector3.Dot(glass - ship.position, ship.right) >= 0f ? ship.right : -ship.right;
            Vector3 tip = ship.position + side * 2f;
            if (!OnScreen(view, tip, out Vector2 a) || !OnScreen(view, glass, out Vector2 b)) return;
            float gap = Mathf.Max(0f, ribbonGear.Contact.NearestDistance - 2f);
            Color colour = gap < 2f ? Ember : Cyan;
            for (int i = 0; i < 8; i += 2) marks.Line(Vector2.Lerp(a, b, i / 8f), Vector2.Lerp(a, b, (i + 1) / 8f), colour, 2f);
            marks.Line(b + new Vector2(0f, -8f), b + new Vector2(0f, 8f), colour, 2f);
            marks.Label((a + b) * 0.5f + new Vector2(-14f, -30f), Mathf.RoundToInt(gap) + " m", colour, 20f, backed: true);
        }

        /// <summary>How brightly a hit on <paramref name="target"/> still shows: 1 as it loses a hit and for
        /// <see cref="HexSight.FlashHold"/>, then fading until <see cref="HexSight.FlashSeconds"/>.</summary>
        private float Flash(ShootableTarget target)
        {
            if (target != flashTarget)
            {
                flashTarget = target;
                flashAt = -1f;
            }
            else if (target.RemainingHitPoints < flashHits) flashAt = Time.unscaledTime;
            flashHits = target.RemainingHitPoints;
            float age = Time.unscaledTime - flashAt;
            return flashAt < 0f ? 0f
                : Mathf.Clamp01(1f - (age - HexSight.FlashHold) / (HexSight.FlashSeconds - HexSight.FlashHold));
        }

        private void Glitch()
        {
            meta.Begin();
            float left = glitchUntil - Time.unscaledTime;
            float width = meta.layout.width, height = meta.layout.height;
            if (left > 0f && width > 0f)
            {
                float k = left / GlitchSeconds;
                var random = new System.Random(glitchSeed + Mathf.FloorToInt((GlitchSeconds - left) / GlitchStep));
                for (int i = 0; i < 7; i++)
                {
                    float y = (float)random.NextDouble() * height, band = 2f + (float)random.NextDouble() * 7f;
                    Color c = i % 3 == 0 ? Ember : Light;
                    c.a = 0.35f * k;
                    float x = (float)random.NextDouble() * width * 0.2f;
                    while (x < width) // a torn band: pieces with gaps, each shifted a little sideways
                    {
                        float piece = width * (0.05f + 0.2f * (float)random.NextDouble());
                        float shift = ((float)random.NextDouble() - 0.5f) * 24f;
                        meta.Fill(c, false, new Vector2(x + shift, y), new Vector2(x + piece + shift, y),
                            new Vector2(x + piece + shift, y + band), new Vector2(x + shift, y + band));
                        if (i % 3 == 0) // danger keeps a Hot core, so it doesn't read as an enemy's Orange
                        {
                            Color core = AxiomPalette.Hot;
                            core.a = 0.6f * k;
                            meta.Line(new Vector2(x + shift, y + band * 0.5f), new Vector2(x + piece + shift, y + band * 0.5f), core, 1f);
                        }
                        x += piece + width * (0.02f + 0.12f * (float)random.NextDouble());
                    }
                }
            }
            meta.End();
        }
    }
}
