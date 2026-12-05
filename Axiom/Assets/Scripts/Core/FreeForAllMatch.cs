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
        private ProgramBuilder builder;
        private float startedAt = float.NaN, retargetAt;

        /// <summary>The pilot's own kills, and the ships the pilot has lost.</summary>
        public int Kills { get; private set; }
        public int Losses { get; private set; }
        /// <summary>A kill by the pilot.</summary>
        public event Action Killed;

        public bool Running => !float.IsNaN(startedAt);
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

        private void Retarget(bool pilotDown)
        {
            retargetAt = Time.time + RetargetSeconds;
            for (int i = 0; i < Programs; i++)
            {
                ProgramPilot hunter = pilots[i];
                if (hunter == null) continue;
                others.Clear();
                var targets = new List<Transform>(Programs);
                for (int j = 0; j < Programs; j++)
                    if (j != i && pilots[j] != null)
                    {
                        others.Add(pilots[j].transform.position);
                        targets.Add(pilots[j].transform);
                    }
                int pick = Quarry(hunter.transform.position, pilotDown ? (Vector3?)null : ship.transform.position, others);
                if (pick >= -1) hunter.Pursue(pick == -1 ? ship.transform : targets[pick]); // no one to hunt: it flies on
            }
        }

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
                true, guns: true, missiles: false);
            pilot.name = "Program " + (slot + 1);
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
