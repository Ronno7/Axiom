using System;
using System.Collections.Generic;
using GeometricFlight.Combat;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// The stadium's floor machinery. While the stadium is on, every lesson wave arrives on <see cref="FloorLift"/>s in
    /// place of portals: over a wave's warning a lift opens in the floor under each arrival point, and when the wave
    /// arrives each construct rides its lift up to its station. Arrival points close together on the floor share one
    /// lift, their constructs stacked on its deck. Lifts are taken from a pool, since a wave can be placed anywhere.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StadiumLifts : MonoBehaviour
    {
        [SerializeField] private FloorLift liftPrefab;
        [SerializeField] private ArenaEncounter[] waves = new ArenaEncounter[0];
        [Tooltip("The portal arrivals the lifts stand in for, switched off while the stadium is on.")]
        [SerializeField] private Behaviour[] replaces = new Behaviour[0];
        [Tooltip("Arrival points nearer than this on the floor share one lift, metres.")]
        [SerializeField, Min(1f)] private float shareDistance = 24f;
        [Tooltip("World height of the floor.")]
        [SerializeField] private float floorHeight;

        private readonly List<FloorLift> pool = new List<FloorLift>();
        private readonly Dictionary<ArenaEncounter, FloorLift[]> serving = new Dictionary<ArenaEncounter, FloorLift[]>();
        private readonly Dictionary<ArenaEncounter, ArenaWavePhase> seen = new Dictionary<ArenaEncounter, ArenaWavePhase>();
        private readonly Dictionary<ArenaEncounter, Action<int, ShootableTarget>> listeners =
            new Dictionary<ArenaEncounter, Action<int, ShootableTarget>>();

        private void Awake()
        {
            foreach (Behaviour portal in replaces) if (portal != null) portal.enabled = false;
            if (liftPrefab == null) enabled = false;
        }

        private void OnEnable()
        {
            foreach (ArenaEncounter wave in waves)
            {
                if (wave == null || listeners.ContainsKey(wave)) continue;
                Action<int, ShootableTarget> listener = (slot, target) => OnSpawned(wave, slot, target);
                listeners[wave] = listener;
                wave.Spawned += listener;
            }
        }

        private void OnDisable()
        {
            foreach (KeyValuePair<ArenaEncounter, Action<int, ShootableTarget>> pair in listeners)
                if (pair.Key != null) pair.Key.Spawned -= pair.Value;
            listeners.Clear();
        }

        private void Update()
        {
            foreach (ArenaEncounter wave in waves)
            {
                if (wave == null || wave.State == null) continue;
                ArenaWavePhase phase = wave.State.Phase;
                if (seen.TryGetValue(wave, out ArenaWavePhase before) && before == phase) continue;
                seen[wave] = phase;
                if (phase == ArenaWavePhase.Incoming) OpenFor(wave, wave.State.TimeLeft);
                else if (phase != ArenaWavePhase.Combat) CloseFor(wave);
            }
        }

        private void OnSpawned(ArenaEncounter wave, int slot, ShootableTarget target)
        {
            if (!enabled) return;
            if (!serving.TryGetValue(wave, out FloorLift[] lifts) || lifts[slot] == null || lifts[slot].Idle)
            {
                OpenFor(wave, 0.1f); // an arrival without a warning still rises from the floor
                lifts = serving[wave];
            }
            lifts[slot].Carry(target, wave.SpawnPosition(slot));
        }

        /// <summary>Opens a lift under each of the wave's arrival points, shared where they stand close together.</summary>
        private void OpenFor(ArenaEncounter wave, float seconds)
        {
            CloseFor(wave);
            var lifts = new FloorLift[wave.SpawnCount];
            var points = new Vector3[wave.SpawnCount];
            for (int i = 0; i < lifts.Length; i++)
            {
                Vector3 p = wave.SpawnPosition(i);
                points[i] = new Vector3(p.x, floorHeight, p.z);
                for (int j = 0; j < i && lifts[i] == null; j++)
                    if (Vector3.Distance(points[i], points[j]) < shareDistance) lifts[i] = lifts[j];
                if (lifts[i] != null) continue;
                lifts[i] = Take();
                lifts[i].Open(points[i], seconds);
            }
            serving[wave] = lifts;
        }

        private void CloseFor(ArenaEncounter wave)
        {
            if (!serving.TryGetValue(wave, out FloorLift[] lifts)) return;
            foreach (FloorLift lift in lifts) if (lift != null) lift.Close();
            serving.Remove(wave);
        }

        private FloorLift Take()
        {
            foreach (FloorLift lift in pool)
                if (lift.Idle && !IsServing(lift)) return lift;
            FloorLift made = Instantiate(liftPrefab, transform);
            made.name = liftPrefab.name + " " + (pool.Count + 1);
            pool.Add(made);
            return made;
        }

        private bool IsServing(FloorLift lift)
        {
            foreach (FloorLift[] lifts in serving.Values)
                if (Array.IndexOf(lifts, lift) >= 0) return true;
            return false;
        }
    }
}
