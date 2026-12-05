using System;
using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Player;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GeometricFlight.Core
{
    /// <summary>
    /// WAVES' Program jets: every other round from the third, a few dogfighting Programs come in across the arena from
    /// the pilot and hunt it with FREE FOR ALL's tactics until they fall. They aren't rebuilt, and the round isn't clear
    /// until they're down.
    /// </summary>
    public sealed class ProgramWing : IDisposable
    {
        /// <summary>The most Programs a round brings.</summary>
        public const int Most = 3;
        /// <summary>They come in this far round the arena from the pilot, as a share of its radius, this much faster.</summary>
        private const float RingShare = 0.6f, SpeedGain = 4f;

        private readonly ShipFlight ship;
        private readonly Transform parent;
        private readonly GameObject programJet;
        private readonly HomingMissile programMissile;
        private readonly List<ProgramPilot> pilots = new List<ProgramPilot>(Most);
        private readonly List<JetContact> contacts = new List<JetContact>(Most + 1);
        private ArenaBounds arena;
        private ProgramBuilder builder;

        /// <summary>The Programs this round brought, and how many still fly.</summary>
        public int Total { get; private set; }
        public int Remaining => pilots.Count;

        public ProgramWing(ShipFlight ship, Transform parent, GameObject programJet, HomingMissile programMissile)
        {
            this.ship = ship;
            this.parent = parent;
            this.programJet = programJet;
            this.programMissile = programMissile;
        }

        /// <summary>How many Programs round <paramref name="round"/> brings: none before the third and none on even rounds,
        /// then one, two, and three from the seventh.</summary>
        public static int For(int round) => round < 3 || round % 2 == 0 ? 0 : Mathf.Min(Most, (round - 1) / 2);

        /// <summary>Who flies: rookies at first, veterans from the fifth round, an ace leading from the seventh.</summary>
        public static PilotSkill SkillFor(int round, int index) =>
            round >= 7 && index == 0 ? PilotSkill.Ace : round >= 5 ? PilotSkill.Veteran : PilotSkill.Rookie;

        /// <summary>Round <paramref name="round"/>'s Programs come in, if it brings any.</summary>
        public void Launch(int round)
        {
            Total = 0;
            int count = For(round);
            if (count == 0 || ship == null) return;
            if (arena == null) arena = Object.FindAnyObjectByType<ArenaBounds>();
            if (arena == null) return;
            builder ??= new ProgramBuilder(arena.transform, programJet, programMissile);
            ArenaLimits limits = arena.PilotLimits;
            Vector3 fromCentre = ship.transform.position - limits.Center;
            float across = Mathf.Atan2(fromCentre.x, fromCentre.z) + Mathf.PI;
            for (int i = 0; i < count; i++)
            {
                float angle = across + (i - (count - 1) * 0.5f) * 0.25f;
                Vector3 spot = limits.Center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * limits.Radius * RingShare;
                spot.y = Mathf.Clamp(ship.transform.position.y, limits.MinAltitude + 40f, limits.Ceiling - 40f);
                Vector3 inward = limits.Center - spot;
                inward.y = 0f;
                ProgramPilot pilot = builder.Build(parent, spot, Quaternion.LookRotation(inward, Vector3.up), ship.Tuning,
                    limits, ship.transform, Array.Empty<Post>(), Array.Empty<DrawFireTurret>(), ship.CruiseSpeed + SpeedGain,
                    true, guns: true, missiles: SkillFor(round, i).Name == PilotSkill.Ace.Name); // an ace carries missiles
                pilot.name = "Wing Program " + (i + 1);
                pilot.Tactics = new ProgramTactics(SkillFor(round, i), round * 31 + i * 7919);
                pilot.Contacts = () => contacts;
                pilot.Pursue(ship.transform, true);
                pilot.GetComponent<ShootableTarget>().Destroyed += Fallen;
                pilots.Add(pilot);
                Total++;
            }
        }

        /// <summary>What every Program's tactics see this frame: each other, and the pilot's jet.</summary>
        public void Tick()
        {
            contacts.Clear();
            foreach (ProgramPilot p in pilots)
                if (p != null && !p.Down)
                    contacts.Add(new JetContact(p.transform, p.State.Position, p.State.Forward, p.Velocity, false));
            if (ship != null)
                contacts.Add(new JetContact(ship.transform, ship.transform.position, ship.transform.forward, ship.Velocity, true));
        }

        private void Fallen(ShootableTarget body)
        {
            pilots.RemoveAll(p => p == null || p.gameObject == body.gameObject);
            Object.Destroy(body.gameObject, body.ShatterSeconds);
        }

        /// <summary>Any still flying go (the run ended or was left).</summary>
        public void Clear()
        {
            foreach (ProgramPilot pilot in pilots) if (pilot != null) Object.Destroy(pilot.gameObject);
            pilots.Clear();
            Total = 0;
        }

        public void Dispose()
        {
            Clear();
            builder?.Dispose();
            builder = null;
        }
    }
}
