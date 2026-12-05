using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>The weapons panel (WeaponsPanel.uxml), laid out like a stores page. MASTER ARM leads as a bar: hatched SAFE or
    /// solid ARMED. Below it each weapon is marked x while it can't fire and framed in angle brackets while it can. A row
    /// appears once its weapon is issued (missiles and EMP with their lessons); the RIBBON row once its lesson issues it; MASTER ARM doesn't hold it, so it's never crossed. A row
    /// rests at half brightness while its weapon is idle, and shows full while it's in use and for a second after
    /// anything on it changes, so the eye goes to the weapon that just did something.</summary>
    public sealed class WeaponsPanel
    {
        private static readonly Color Cyan = AxiomPalette.Cyan;
        private static readonly Color Ready = AxiomPalette.Light;

        private readonly LockOnWeapon weapon;
        private readonly PlayerWeapon gun;
        private readonly EmpWeapon emp;
        private readonly PlayerRibbon ribbon;
        private readonly VisualElement panel, edge;
        private readonly ArmBar armBar;
        private readonly Label armLabel, count, empState, ribbonState, status;
        private readonly StoreRow gunRow, missileRow, empRow, ribbonRow;
        private readonly VisualElement[] pips;
        private float shownAmmo;

        public WeaponsPanel(VisualElement root, LockOnWeapon weapon)
        {
            this.weapon = weapon;
            gun = weapon.GetComponent<PlayerWeapon>();
            emp = weapon.GetComponent<EmpWeapon>();
            ribbon = weapon.GetComponent<PlayerRibbon>();
            panel = root.Q("weapons-panel");
            edge = panel.Q("weapons-panel-edge");
            armBar = panel.Q<ArmBar>("arm-bar");
            armLabel = panel.Q<Label>("arm-label");
            gunRow = new StoreRow(panel.Q("store-gun"));
            missileRow = new StoreRow(panel.Q("store-msl"));
            empRow = new StoreRow(panel.Q("store-emp"));
            ribbonRow = new StoreRow(panel.Q("store-ribbon"));
            count = panel.Q<Label>("store-count");
            empState = panel.Q<Label>("store-emp-state");
            ribbonState = panel.Q<Label>("store-ribbon-state");
            status = panel.Q<Label>("weapons-status");
            pips = panel.Query(className: "store-pip").ToList().ToArray();
        }

        public bool IsAttached => panel.panel != null;

        public void Hide() => panel.style.display = DisplayStyle.None;

        /// <param name="safeColour">The SAFE bar's colour, which pulses when a lesson calls for arming.</param>
        /// <param name="assembly">0–1 while an entry draws the panel in.</param>
        public void Show(MissileLockState state, bool armed, Color safeColour, float assembly, bool standsDown)
        {
            panel.style.display = standsDown ? DisplayStyle.None : DisplayStyle.Flex;
            ShowArmBar(armed, safeColour);
            ShowStores(state, armed);
            ApplyAssembly(state, assembly);
        }

        private void ShowArmBar(bool armed, Color safeColour)
        {
            if (RunMode.RibbonsOnly) armed = true; // the ribbon needs no arming
            armBar.Set(armed, armed ? Cyan : safeColour);
            armLabel.text = RunMode.RibbonsOnly ? "RIBBONS ONLY" : armed ? "ARMED" : "SAFE";
            armLabel.style.color = armed ? AxiomPalette.Void : safeColour;
            armLabel.style.backgroundColor = armed ? AxiomPalette.Clear : AxiomPalette.WithAlpha(AxiomPalette.Void, 0.85f);
        }

        private void ShowStores(MissileLockState state, bool armed)
        {
            bool safe = !armed;
            gunRow.Root.style.display = RunMode.RibbonsOnly ? DisplayStyle.None : DisplayStyle.Flex;
            gunRow.Show(safe, armed);
            gunRow.Rest(false, gun != null ? gun.ShotsFired : 0, armed);
            missileRow.Root.style.display = state.Unloaded ? DisplayStyle.None : DisplayStyle.Flex;
            missileRow.Show(safe, armed && state.Ammo > 0);
            missileRow.Rest(state.IsPainting, state.Ammo * 100 + state.Locks.Count, armed);
            shownAmmo = state.Ammo < shownAmmo ? state.Ammo : Mathf.MoveTowards(shownAmmo, state.Ammo, UiClock.Delta * 6f);
            count.text = state.Ammo + "/" + state.Capacity;
            count.style.color = state.Ammo > 0 && armed ? Ready : AxiomPalette.Muted;
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].style.display = i < state.Capacity ? DisplayStyle.Flex : DisplayStyle.None;
                Color frame = armed ? Cyan : AxiomPalette.Muted;
                pips[i].style.borderLeftColor = pips[i].style.borderRightColor = frame;
                pips[i].style.borderTopColor = pips[i].style.borderBottomColor = frame;
                pips[i].style.backgroundColor = i < state.Locks.Count ? Ready
                    : i < Mathf.FloorToInt(shownAmmo) ? armed ? Cyan : AxiomPalette.Muted
                    : AxiomPalette.WithAlpha(Cyan, i == state.Ammo && !state.Unloaded ? state.RefillProgress * 0.4f : 0f);
            }
            bool charged = emp.State.Ready;
            empRow.Root.style.display = emp.State.Offline ? DisplayStyle.None : DisplayStyle.Flex;
            empRow.Show(safe, armed && charged);
            empState.text = emp.Pulsing ? "DISCHARGED" : emp.State.Offline ? "OFFLINE" : charged ? "READY" : "SPENT";
            empState.style.color = charged && armed ? Ready : AxiomPalette.Muted;
            empRow.Rest(emp.Pulsing, emp.Pulsing ? 3 : emp.State.Offline ? 2 : charged ? 1 : 0, armed);
            bool issued = ribbon != null && ribbon.Issued, deploying = issued && ribbon.Ribbon.IsDeploying;
            ribbonRow.Root.style.display = issued ? DisplayStyle.Flex : DisplayStyle.None;
            ribbonRow.Show(false, issued);
            ribbonState.text = deploying ? "DEPLOYING" : "STANDBY";
            ribbonState.style.color = deploying ? Cyan : Ready;
            ribbonRow.Rest(deploying, issued ? 1 : 0, true);
            status.text = !weapon.Available ? string.Empty : Status(state);
        }

        private string Status(MissileLockState state)
        {
            if (state.Unloaded) return state.IsPainting ? "NO MISSILES ISSUED" : string.Empty;
            if (state.IsPainting)
                return state.Locks.Count > 0 ? state.Locks.Count + " LOCKED  /  RELEASE TO FIRE"
                    : state.Ammo == 0 ? "RELOADING" : weapon.CloseTargetInCone ? "TOO CLOSE TO LOCK" : "TRACKING";
            if (weapon.CloseTargetInCone) return "TOO CLOSE TO LOCK";
            return $"LOCK RANGE {weapon.MinimumRange:0}–{weapon.MaximumRange:0} m";
        }

        /// <summary>The edge draws up, the bar types in, the stores appear in turn. Inline styles only while partial, so
        /// the USS look holds once it's done.</summary>
        private void ApplyAssembly(MissileLockState state, float assembly)
        {
            float a = Mathf.Clamp01(assembly);
            bool done = a >= 1f;
            edge.style.display = done ? DisplayStyle.None : DisplayStyle.Flex;
            panel.style.borderLeftWidth = done ? new StyleFloat(StyleKeyword.Null) : 0f;
            panel.style.backgroundColor = done ? new StyleColor(StyleKeyword.Null)
                : AxiomPalette.WithAlpha(AxiomPalette.Void, 0.85f * Mathf.InverseLerp(0.1f, 0.4f, a));
            if (!done) edge.style.scale = new Scale(new Vector3(1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.25f, a)), 1f));
            StyleEnum<Visibility> Stage(float from) => done ? new StyleEnum<Visibility>(StyleKeyword.Null)
                : a >= from ? Visibility.Visible : Visibility.Hidden;
            armBar.style.visibility = Stage(0.12f);
            gunRow.Root.style.visibility = Stage(0.35f);
            missileRow.Root.style.visibility = Stage(0.5f);
            empRow.Root.style.visibility = Stage(0.8f);
            ribbonRow.Root.style.visibility = Stage(0.9f);
            status.style.visibility = Stage(1f);
            if (done)
            {
                foreach (VisualElement pip in pips) pip.style.visibility = StyleKeyword.Null;
                return;
            }
            armLabel.text = InstrumentBuild.Reveal(armLabel.text, Mathf.InverseLerp(0.12f, 0.35f, a));
            count.text = InstrumentBuild.Reveal(count.text, Mathf.InverseLerp(0.7f, 0.85f, a));
            empState.text = InstrumentBuild.Reveal(empState.text, Mathf.InverseLerp(0.82f, 0.98f, a));
            for (int i = 0; i < pips.Length && i < state.Capacity; i++)
                pips[i].style.visibility = a >= 0.5f + i * 0.05f ? Visibility.Visible : Visibility.Hidden;
        }

        /// <summary>One weapon's row: marked x while it can't fire, framed in angle brackets while it can.</summary>
        private sealed class StoreRow
        {
            /// <summary>An idle row's brightness, and how long a change keeps it bright, seconds.</summary>
            private const float IdleOpacity = 0.5f, ChangeSeconds = 1f;

            public readonly VisualElement Root;
            private readonly Label open, name, close;
            private int shown = int.MinValue;
            private bool wasArmed;
            private float brightUntil = float.NegativeInfinity;

            public StoreRow(VisualElement root)
            {
                Root = root;
                open = root.Q<Label>(className: "store-open");
                name = root.Q<Label>(className: "store-name");
                close = root.Q<Label>(className: "store-close");
            }

            /// <summary>Full while <paramref name="inUse"/> and for a second after <paramref name="what"/> (what the row
            /// shows) or the arming changes; half otherwise.</summary>
            public void Rest(bool inUse, int what, bool armed)
            {
                float now = UiClock.Now;
                if (what != shown || armed != wasArmed) brightUntil = now + ChangeSeconds;
                shown = what;
                wasArmed = armed;
                Root.style.opacity = inUse || now < brightUntil ? 1f : IdleOpacity;
            }

            public void Show(bool crossed, bool ready)
            {
                open.text = crossed ? "x" : "<";
                open.style.color = crossed ? AxiomPalette.Text : Ready;
                open.style.visibility = ready || crossed ? Visibility.Visible : Visibility.Hidden;
                close.style.visibility = ready ? Visibility.Visible : Visibility.Hidden;
                name.style.color = ready ? Ready : AxiomPalette.Muted;
            }
        }
    }
}
