using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// A lift in the stadium floor. It shows its travel before it moves: over the wave's warning its work lamps blink
    /// and its leaves slide apart. Then its deck carries the wave's constructs up out of the floor, and each climbs to
    /// its station before it acts: a turret only fires, and a drone only flies its patrol, once it is there. A drone's
    /// lift closes once the drone has gone; a turret or a target keeps its lift open beneath it until it is destroyed.
    /// The leaves, deck and lamps are the prefab's own children, to edit there.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FloorLift : MonoBehaviour
    {
        private enum Phase { Closed, Opening, Riding, Holding, Closing }

        private sealed class Cargo
        {
            public ShootableTarget target;
            public Vector3 station;
            public float seat, height;
            public bool flies;
            public readonly List<Behaviour> held = new List<Behaviour>();
            public bool Gone => target == null || target.IsDestroyed || !target.gameObject.activeInHierarchy;
        }

        [SerializeField] private Transform leftLeaf, rightLeaf, deck;
        [SerializeField] private Renderer[] lamps = new Renderer[0];
        [Tooltip("How far each leaf slides aside to open, metres.")]
        [SerializeField, Min(0f)] private float leafTravel = 12f;
        [Tooltip("How far below the floor the deck waits, metres.")]
        [SerializeField, Min(1f)] private float shaftDepth = 16f;
        [Tooltip("Seconds for the deck to rise flush with the floor.")]
        [SerializeField, Min(0.1f)] private float deckSeconds = 1.2f;
        [Tooltip("Seconds for a construct to climb from the deck to its station.")]
        [SerializeField, Min(0.1f)] private float climbSeconds = 2.5f;
        [Tooltip("Seconds for the deck to sink and the leaves to shut.")]
        [SerializeField, Min(0.1f)] private float closeSeconds = 1.5f;
        [Tooltip("Seconds the lift stays open once nothing stands on it.")]
        [SerializeField, Min(0f)] private float lingerSeconds = 1f;
        [Tooltip("Gap between constructs stacked on one deck, metres.")]
        [SerializeField, Min(0f)] private float stackGap = 2f;
        [Tooltip("The ride waits while the jet is this close across the floor to the lift's column, below the top of "
               + "the climb (or will be within Look Ahead seconds), so nothing rises into it; metres.")]
        [SerializeField, Min(0f)] private float clearance = 30f;
        [SerializeField, Min(0f)] private float lookAhead = 1f;
        [Tooltip("Lamp blinks per second while the lift moves.")]
        [SerializeField, Min(0.1f)] private float blinkRate = 2f;

        private readonly List<Cargo> cargo = new List<Cargo>();
        private Phase phase = Phase.Closed;
        private float started, openSeconds = 1f, emptySince = -1f, rideTime;
        private ShipFlight jet;
        private Vector3 leftShut, rightShut, deckUp;
        private float leavesOpen, deckRaised;

        /// <summary>Shut and free to serve another arrival.</summary>
        public bool Idle => phase == Phase.Closed;

        private void Awake()
        {
            if (leftLeaf != null) leftShut = leftLeaf.localPosition;
            if (rightLeaf != null) rightShut = rightLeaf.localPosition;
            if (deck != null) deckUp = deck.localPosition;
            Pose(0f, 0f);
        }

        /// <summary>Opens at a point on the floor over the coming arrival's warning.</summary>
        public void Open(Vector3 floorPoint, float seconds)
        {
            ReleaseAll();
            cargo.Clear();
            transform.position = floorPoint;
            gameObject.SetActive(true);
            openSeconds = Mathf.Max(0.1f, seconds);
            Enter(Phase.Opening);
            Pose(0f, 0f);
        }

        /// <summary>Takes a construct that has just arrived up to its station, holding what it does until it is there.</summary>
        public void Carry(ShootableTarget target, Vector3 station)
        {
            if (target == null) return;
            if (phase != Phase.Riding)
            {
                ReleaseAll();
                cargo.Clear();
                Enter(Phase.Riding);
            }
            var load = new Cargo { target = target, station = station, flies = target.GetComponent<LissajousPatrol>() != null };
            Collider body = target.GetComponent<Collider>();
            float half = body != null ? body.bounds.extents.y : 1f;
            float stacked = 0f; // constructs sharing the deck stand one above another
            foreach (Cargo other in cargo) stacked += other.height + stackGap;
            load.height = 2f * half;
            load.seat = stackGap * 0.5f + stacked + half;
            Hold(load, target.GetComponent<LissajousPatrol>());
            Hold(load, target.GetComponent<EnemyTurret>());
            cargo.Add(load);
            Place(load, 0f);
        }

        /// <summary>Sinks the deck and shuts the leaves; whatever still rides it is let go where it is.</summary>
        public void Close()
        {
            if (phase == Phase.Closed || phase == Phase.Closing) return;
            ReleaseAll();
            Enter(Phase.Closing);
        }

        private void Update()
        {
            float t = Time.time - started;
            switch (phase)
            {
                case Phase.Opening:
                    Pose(Mathf.SmoothStep(0f, 1f, t / openSeconds), 0f);
                    break;
                case Phase.Riding:
                    if (!JetOverhead()) rideTime += Time.deltaTime;
                    Ride(rideTime);
                    break;
                case Phase.Holding:
                    if (cargo.Exists(c => !c.flies && !c.Gone)) emptySince = -1f;
                    else if (emptySince < 0f) emptySince = Time.time;
                    else if (Time.time - emptySince >= lingerSeconds) Enter(Phase.Closing);
                    break;
                case Phase.Closing:
                    float share = 1f - Mathf.SmoothStep(0f, 1f, t / closeSeconds);
                    Pose(Mathf.Min(leavesOpen, share), Mathf.Min(deckRaised, share));
                    if (t >= closeSeconds)
                    {
                        cargo.Clear();
                        phase = Phase.Closed;
                        gameObject.SetActive(false);
                    }
                    break;
            }
            bool lit = phase == Phase.Holding || Mathf.Repeat(Time.time * blinkRate, 1f) < 0.5f;
            foreach (Renderer lamp in lamps) if (lamp != null) lamp.enabled = lit;
        }

        private void Ride(float t)
        {
            float rise = Mathf.SmoothStep(0f, 1f, t / deckSeconds);
            Pose(1f, rise);
            float climb = Mathf.SmoothStep(0f, 1f, (t - deckSeconds) / climbSeconds);
            bool anyLeft = false;
            foreach (Cargo load in cargo)
            {
                if (load.Gone) continue;
                anyLeft = true;
                Place(load, climb);
            }
            if (!anyLeft)
            {
                Enter(Phase.Closing);
                return;
            }
            if (t < deckSeconds + climbSeconds) return;
            ReleaseAll();
            Enter(Phase.Holding);
        }

        /// <summary>Seated on the deck (<paramref name="climb"/> 0), up to the station (1). The deck is flush before
        /// anything climbs, so the climb starts from where the ride left it.</summary>
        private void Place(Cargo load, float climb)
        {
            float deckTop = deck != null ? deck.position.y + deck.lossyScale.y * 0.5f : transform.position.y;
            var seated = new Vector3(transform.position.x, deckTop + load.seat, transform.position.z);
            load.target.transform.position = Vector3.Lerp(seated, load.station, climb);
            load.target.BelowFloor = deckRaised < 1f;
        }

        private void Pose(float leaves, float raised)
        {
            leavesOpen = leaves;
            deckRaised = raised;
            if (leftLeaf != null) leftLeaf.localPosition = leftShut + Vector3.left * leafTravel * leaves;
            if (rightLeaf != null) rightLeaf.localPosition = rightShut + Vector3.right * leafTravel * leaves;
            if (deck != null) deck.localPosition = deckUp + Vector3.down * shaftDepth * (1f - raised);
        }

        private void Enter(Phase next)
        {
            phase = next;
            started = Time.time;
            emptySince = -1f;
            rideTime = 0f;
        }

        /// <summary>The jet is over the lift's column, below the top of the climb plus the clearance, now or within
        /// Look Ahead seconds.</summary>
        private bool JetOverhead()
        {
            if (jet == null) jet = FindAnyObjectByType<ShipFlight>();
            if (jet == null || !jet.isActiveAndEnabled) return false;
            float top = transform.position.y;
            foreach (Cargo load in cargo) if (!load.Gone) top = Mathf.Max(top, load.station.y + load.height);
            Vector3 now = jet.transform.position, soon = now + jet.transform.forward * jet.CurrentSpeed * lookAhead;
            return InColumn(transform.position, now, top, clearance) || InColumn(transform.position, soon, top, clearance);
        }

        /// <summary>Whether <paramref name="point"/> is within <paramref name="clearance"/> of the column standing on
        /// <paramref name="foot"/>, across the floor, and below <paramref name="top"/> plus the clearance.</summary>
        public static bool InColumn(Vector3 foot, Vector3 point, float top, float clearance) =>
            new Vector2(point.x - foot.x, point.z - foot.z).magnitude < clearance && point.y < top + clearance;

        private static void Hold(Cargo load, Behaviour behaviour)
        {
            if (behaviour == null || !behaviour.enabled) return;
            behaviour.enabled = false;
            load.held.Add(behaviour);
        }

        private void ReleaseAll()
        {
            foreach (Cargo load in cargo)
            {
                if (!load.Gone)
                {
                    foreach (Behaviour behaviour in load.held) if (behaviour != null) behaviour.enabled = true;
                    load.target.BelowFloor = false;
                }
                load.held.Clear();
            }
        }
    }
}
