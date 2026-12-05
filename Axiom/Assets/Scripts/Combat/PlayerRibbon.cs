using System;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>
    /// The player's light ribbon in the game: once issued, RIBBON (F, X on the pad, the cockpit's RIBBON) lays a Cyan wall
    /// from the keel seam while held. Any ribbon derezzes the jet that touches it, yours included (bar its newest half
    /// second), and flying close beside one without touching charges boost, twice as fast beside one that isn't yours
    /// (<see cref="RibbonRules.SkimRate"/>). Until the tutorial issues it in a lesson, it's issued as the arena begins.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ShipFlight))]
    public sealed class PlayerRibbon : MonoBehaviour
    {
        [Tooltip("Seconds a laid stretch lasts before it fades.")]
        [SerializeField, Min(0.5f)] private float lifetime = 8f;

        private ShipFlight flight;
        private ShipShield shield;
        private Material look;

        public Ribbon Ribbon { get; private set; }
        public RibbonContact Contact { get; private set; }
        /// <summary>RIBBON lays it once issued, by its lesson (or the mastery test).</summary>
        public bool Issued { get; private set; }
        /// <summary>Boost charge per second from skimming right now; 0 when not beside a ribbon.</summary>
        public float SkimRate { get; private set; }
        /// <summary>How close the skim is right now, 0–1 (<see cref="RibbonRules.SkimShare"/>); it sets the surge.</summary>
        public float SkimShare { get; private set; }
        /// <summary>The jet touched a ribbon (it is destroyed for it, as any jet is).</summary>
        public event Action<RibbonStrike> Struck;

        public float Lifetime
        {
            get => lifetime;
            set
            {
                lifetime = Mathf.Max(0.5f, value);
                if (Ribbon != null) Ribbon.Lifetime = lifetime;
            }
        }

        public void Issue() => Issued = true;

        private void Awake()
        {
            flight = GetComponent<ShipFlight>();
            shield = GetComponent<ShipShield>();
            look = RibbonLooks.Create(AxiomPalette.Cyan, AxiomPalette.Light, "Light Ribbon (yours)");
            Ribbon = new GameObject("Your ribbon").AddComponent<Ribbon>(); // lives in the world, not on the jet
            Ribbon.Pilots = true;
            Ribbon.Configure(transform, look);
            Ribbon.Lifetime = lifetime;
            Contact = TryGetComponent(out RibbonContact contact) ? contact : gameObject.AddComponent<RibbonContact>();
            Contact.Struck += OnStruck;
        }

        private void OnDestroy()
        {
            if (Contact != null) Contact.Struck -= OnStruck;
            if (Ribbon != null) Destroy(Ribbon.gameObject);
            if (look != null) Destroy(look);
        }

        private void Update()
        {
            bool flying = flight.enabled;
            Ribbon.Laying = Issued && flying && flight.CurrentInput.RibbonHeld;
            Contact.Armed = flying;
            bool beside = flying && Contact.NearestRibbon != null;
            SkimShare = beside ? RibbonRules.SkimShare(Contact.NearestDistance) : 0f;
            SkimRate = beside ? RibbonRules.SkimRate(Contact.NearestDistance, Contact.NearestRibbon != Ribbon) : 0f;
            if (SkimRate > 0f) flight.AddBoostCharge(SkimRate * Time.deltaTime);
            // The danger pays at once: speed surges toward the boost speed, as hard as the skim is close.
            if (SkimShare > 0f) flight.Surge(SkimShare);
        }

        private void OnStruck(RibbonStrike strike)
        {
            Struck?.Invoke(strike);
            if (shield != null) shield.Destroy();
        }
    }
}
