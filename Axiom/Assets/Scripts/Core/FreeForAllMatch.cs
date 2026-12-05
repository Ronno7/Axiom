using System;
using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Player;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GeometricFlight.Core
{
    /// <summary>
    /// FREE FOR ALL: the pilot and six Programs, every ship for itself, for three minutes. Each Program hunts the nearest
    /// other ship (the pilot counts a little nearer than it is, so the fight finds you), and is rebuilt a few seconds
    /// after it falls, far from you. Only the pilot's own kills count: a Program another Program brings down is
    /// nobody's. The pilot is rebuilt too (<see cref="TutorialCourse"/>), and each ship lost is counted.
    /// </summary>
    public sealed class FreeForAllMatch : IDisposable
    {
        public const int Programs = 6;
        public const float MatchSeconds = 180f, RebuildSeconds = 4f, RetargetSeconds = 2f;
        /// <summary>The pilot's distance counts this much of itself when a Program picks whom to hunt.</summary>
        public const float PilotPull = 0.7f;
        /// <summary>A rebuilt Program comes in this far round the arena from the pilot, as a share of its radius.</summary>
        private const float RingShare = 0.6f, SpeedGain = 4f;

        private readonly ShipFlight ship;
        private readonly Transform parent;
        private readonly GameObject programJet;
        private readonly HomingMissile programMissile;
        private readonly ArenaBounds arena;
        private readonly ProgramPilot[] pilots = new ProgramPilot[Programs];
        private readonly float[] rebuildAt = new float[Programs];
        private readonly List<Vector3> others = new List<Vector3>(Programs);
        private readonly List<JetContact> contacts = new List<JetContact>(Programs + 1);
        /// <summary>One Program, and at most this many, hunt the pilot at once (FreeSpace 2's attackers on the player):
        /// the rest fight each other until a place comes free.</summary>
        public const int PilotHunters = 2;
        private ProgramBuilder builder;
        private float startedAt = float.NaN, retargetAt;

        /// <summary>The pilot's own kills, and the ships the pilot has lost.</summary>
        public int Kills { get; private set; }
        public int Losses { get; private set; }
        /// <summary>A kill by the pilot.</summary>
        public event Action Killed;

        public bool Running => !float.IsNaN(startedAt);
        /// <summary>RIBBON BATTLE: the Programs carry no guns and fight with their ribbons.</summary>
        public bool RibbonsOnly { get; set; }
        /// <summary>In a ribbon battle a Program skimming this close to a ribbon has flown into it, metres.</summary>
        public const float RibbonBattleContact = 3f;
        public float Remaining => Running ? Mathf.Max(0f, MatchSeconds - (Time.time - startedAt)) : MatchSeconds;
        public bool Over => Running && Remaining <= 0f;
        public bool Available => arena != null && ship != null;
        public IReadOnlyList<ProgramPilot> Pilots => pilots;

        public FreeForAllMatch(ShipFlight ship, Transform parent, GameObject programJet, HomingMissile programMissile)
        {
            this.ship = ship;
            this.parent = parent;
            this.programJet = programJet;
            this.programMissile = programMissile;
            arena = Object.FindAnyObjectByType<ArenaBounds>();
            for (int i = 0; i < Programs; i++) rebuildAt[i] = -1f;
        }

        /// <summary>The bell: six Programs come in round the arena, and the clock starts.</summary>
        public void Begin()
        {
            if (!Available || Running) return;
            startedAt = Time.time;
            for (int i = 0; i < Programs; i++) Build(i, i / (float)Programs);
            Retarget(false);
        }

        /// <summary>The clock runs out now (a developer's skip, and the tests).</summary>
        public void EndNow() => startedAt = Time.time - MatchSeconds;

        /// <summary>Rebuilds the fallen when their time comes and has every Program pick its quarry again now and then.
        /// <paramref name="pilotDown"/>: the pilot's ship is being rebuilt, so nobody hunts it.</summary>
        public void Tick(bool pilotDown)
        {
            if (!Running) return;
            float now = Time.time;
            for (int i = 0; i < Programs; i++)
                if (pilots[i] == null && rebuildAt[i] >= 0f && now >= rebuildAt[i]) Build(i, AwayFromPilot(i));
            if (now >= retargetAt) Retarget(pilotDown);
            // What every pilot's tactics see this frame: each Program, and the pilot's jet.
            contacts.Clear();
            foreach (ProgramPilot p in pilots)
                if (p != null && !p.Down)
                    contacts.Add(new JetContact(p.transform, p.State.Position, p.State.Forward, p.Velocity, false));
            if (!pilotDown) contacts.Add(new JetContact(ship.transform, ship.transform.position, ship.transform.forward,
                ship.Velocity, true));
        }

        public void PilotLost() => Losses++;

        /// <summary>Which of <paramref name="others"/> (or the pilot, at <paramref name="pilot"/> when there is one) a
        /// hunter at <paramref name="from"/> goes after: the nearest, the pilot counted at <see cref="PilotPull"/> of its
        /// distance. -1 is the pilot; null <paramref name="pilot"/> leaves it out.</summary>
        public static int Quarry(Vector3 from, Vector3? pilot, IReadOnlyList<Vector3> others)
        {
            int best = -2;
            float bestScore = float.PositiveInfinity;
            if (pilot.HasValue)
            {
                bestScore = Vector3.Distance(from, pilot.Value) * PilotPull;
                best = -1;
            }
            for (int i = 0; i < others.Count; i++)
            {
                float score = Vector3.Distance(from, others[i]);
                if (score >= bestScore) continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        /// <summary>Each hunter's quarry: the index of another hunter, -1 for the pilot or -2 for none. The nearest
        /// (the pilot counted at <see cref="PilotPull"/>), but no more than <paramref name="pilotCap"/> on the pilot (the
        /// farthest of any more look again among the others) and never none: with nobody on the pilot, the hunter
        /// nearest it turns to it, so a pilot outside the fight still has someone coming. <paramref name="keep"/> holds
        /// the quarry each hunter is in the middle of attacking, as a pick, or -2: a hunter mid-attack keeps its quarry,
        /// and is the last to give up a place on the pilot.</summary>
        public static int[] Quarries(IReadOnlyList<Vector3> hunters, Vector3? pilot, int pilotCap,
            IReadOnlyList<int> keep = null)
        {
            var picks = new int[hunters.Count];
            var near = new List<Vector3>(hunters.Count);
            var index = new List<int>(hunters.Count);
            for (int i = 0; i < hunters.Count; i++)
            {
                if (Kept(keep, i, hunters.Count, pilot.HasValue))
                {
                    picks[i] = keep[i];
                    continue;
                }
                near.Clear();
                index.Clear();
                for (int j = 0; j < hunters.Count; j++)
                    if (j != i) { near.Add(hunters[j]); index.Add(j); }
                int pick = Quarry(hunters[i], pilot, near);
                picks[i] = pick >= 0 ? index[pick] : pick;
            }
            if (!pilot.HasValue) return picks;
            var onPilot = new List<int>();
            for (int i = 0; i < picks.Length; i++) if (picks[i] == -1) onPilot.Add(i);
            if (onPilot.Count == 0 && pilotCap > 0 && hunters.Count > 0)
            {
                // The nearest free hunter turns to the pilot; if every one is mid-attack, the nearest of all.
                int nearest = -1;
                for (int pass = 0; pass < 2 && nearest < 0; pass++)
                    for (int i = 0; i < hunters.Count; i++)
                    {
                        if (pass == 0 && Kept(keep, i, hunters.Count, true)) continue;
                        if (nearest < 0 || (hunters[i] - pilot.Value).sqrMagnitude < (hunters[nearest] - pilot.Value).sqrMagnitude)
                            nearest = i;
                    }
                picks[nearest] = -1;
                return picks;
            }
            onPilot.Sort((a, b) =>
            {
                int first = (Kept(keep, a, hunters.Count, true) ? 0 : 1).CompareTo(Kept(keep, b, hunters.Count, true) ? 0 : 1);
                return first != 0 ? first
                    : Vector3.Distance(hunters[a], pilot.Value).CompareTo(Vector3.Distance(hunters[b], pilot.Value));
            });
            for (int k = pilotCap; k < onPilot.Count; k++)
            {
                int i = onPilot[k];
                near.Clear();
                index.Clear();
                for (int j = 0; j < hunters.Count; j++)
                    if (j != i) { near.Add(hunters[j]); index.Add(j); }
                int pick = Quarry(hunters[i], null, near);
                picks[i] = pick >= 0 ? index[pick] : -2;
            }
            return picks;
        }

        /// <summary>Hunter <paramref name="i"/> keeps the quarry in <paramref name="keep"/>: the pilot while it flies, or
        /// another hunter.</summary>
        private static bool Kept(IReadOnlyList<int> keep, int i, int count, bool pilotFlies) =>
            keep != null && i < keep.Count && (keep[i] == -1 ? pilotFlies : keep[i] >= 0 && keep[i] < count && keep[i] != i);

        private void Retarget(bool pilotDown)
        {
            retargetAt = Time.time + RetargetSeconds;
            var hunters = new List<Vector3>(Programs);
            var slots = new List<int>(Programs);
            for (int i = 0; i < Programs; i++)
                if (pilots[i] != null) { hunters.Add(pilots[i].transform.position); slots.Add(i); }
            var keep = new List<int>(slots.Count);
            foreach (int slot in slots) keep.Add(Attacking(pilots[slot], slots));
            int[] picks = Quarries(hunters, pilotDown ? (Vector3?)null : ship.transform.position, PilotHunters, keep);
            for (int k = 0; k < picks.Length; k++)
            {
                ProgramPilot hunter = pilots[slots[k]];
                if (picks[k] == -1) hunter.Pursue(ship.transform, true);
                else if (picks[k] >= 0) hunter.Pursue(pilots[slots[picks[k]]].transform); // none: it flies on
            }
        }

        /// <summary>The quarry <paramref name="hunter"/> is in the middle of attacking, its nose on it, as a pick (-1 the
        /// pilot, else its place among <paramref name="slots"/>); -2 when it's free to look again.</summary>
        private int Attacking(ProgramPilot hunter, List<int> slots)
        {
            ProgramTactics tactics = hunter.Tactics;
            if (tactics == null || tactics.Tracking <= 0f) return -2;
            if (tactics.Current != ProgramTactics.Move.Attack && tactics.Current != ProgramTactics.Move.Trail) return -2;
            if (hunter.Quarry == ship.transform) return -1;
            for (int k = 0; k < slots.Count; k++)
                if (pilots[slots[k]].transform == hunter.Quarry) return k;
            return -2;
        }

        /// <summary>Who flies slot <paramref name="slot"/>: one ace, two veterans and three rookies.</summary>
        /// <summary>The ace's slot: it carries missiles as well as its gun.</summary>
        public const int AceSlot = 0;

        public static PilotSkill SkillOf(int slot) =>
            slot == AceSlot ? PilotSkill.Ace : slot <= 2 ? PilotSkill.Veteran : PilotSkill.Rookie;

        /// <summary>Where on the ring (0 to 1 round it) a rebuilt Program comes in: across the arena from the pilot,
        /// spread a little by its slot.</summary>
        private float AwayFromPilot(int slot)
        {
            ArenaLimits limits = arena.PilotLimits;
            Vector3 fromCentre = ship.transform.position - limits.Center;
            float pilotTurn = Mathf.Atan2(fromCentre.x, fromCentre.z) / (Mathf.PI * 2f);
            return pilotTurn + 0.5f + (slot - Programs / 2f) * 0.04f;
        }

        private void Build(int slot, float turn)
        {
            builder ??= new ProgramBuilder(arena.transform, programJet, programMissile);
            ArenaLimits limits = arena.PilotLimits;
            float angle = turn * Mathf.PI * 2f;
            Vector3 spot = limits.Center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * limits.Radius * RingShare;
            spot.y = Mathf.Clamp(ship.transform.position.y, limits.MinAltitude + 40f, limits.Ceiling - 40f);
            Vector3 inward = limits.Center - spot;
            inward.y = 0f;
            ProgramPilot pilot = builder.Build(parent, spot, Quaternion.LookRotation(inward, Vector3.up), ship.Tuning,
                limits, ship.transform, Array.Empty<Post>(), Array.Empty<DrawFireTurret>(), ship.CruiseSpeed + SpeedGain,
                true, guns: !RibbonsOnly, missiles: slot == AceSlot && !RibbonsOnly); // the ace carries missiles too
            pilot.name = "Program " + (slot + 1);
            pilot.Tactics = new ProgramTactics(SkillOf(slot), slot * 7919 + (int)(Time.time * 10f)) { RibbonsOnly = RibbonsOnly };
            pilot.Contacts = () => contacts;
            if (RibbonsOnly) pilot.GetComponent<RibbonContact>().Radius = RibbonBattleContact;
            pilots[slot] = pilot;
            rebuildAt[slot] = -1f;
            pilot.GetComponent<ShootableTarget>().Destroyed += body => Fallen(slot, body);
        }

        private void Fallen(int slot, ShootableTarget body)
        {
            if (body.LastHitByPlayer && !Over)
            {
                Kills++;
                Killed?.Invoke();
            }
            pilots[slot] = null;
            rebuildAt[slot] = Time.time + RebuildSeconds;
            Object.Destroy(body.gameObject, body.ShatterSeconds);
            retargetAt = 0f; // whoever hunted it finds someone else at once
        }

        public void Dispose()
        {
            foreach (ProgramPilot pilot in pilots) if (pilot != null) Object.Destroy(pilot.gameObject);
            builder?.Dispose();
            builder = null;
        }
    }
}
