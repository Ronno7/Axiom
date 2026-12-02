using GeometricFlight.Player;
using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// The great stadium around the arena's lessons. While this root is on, its walls are the arena's edge: they kill,
    /// as every solid wall does, so the arena's own soft edge moves out past them and its lines go, and the pieces of
    /// the old arena the stadium replaces (its edge columns, the skyline standing inside the walls) are put away. The
    /// lessons take the stadium's own layout: its arrival stations, the final wave toward the gate and a retry point.
    /// Once the ship leaves the rail, the haze eases out and the view reaches further, so the far walls read across
    /// the floor. Switch the root off and today's arena returns untouched.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Before the arena draws its edge.
    [DisallowMultipleComponent]
    public sealed class Stadium : MonoBehaviour
    {
        [SerializeField] private ArenaBounds arena;
        [Tooltip("Radius from the arena's centre that clears every wall and corner, metres.")]
        [SerializeField, Min(10f)] private float edgeRadius = 1700f;
        [Tooltip("The walls that kill. Computer pilots keep inside the largest circle clear of them, less the margin.")]
        [SerializeField] private Transform walls;
        [SerializeField, Min(0f)] private float pilotMargin = 80f;
        [Tooltip("Old arena pieces the stadium stands in for, hidden while it's on.")]
        [SerializeField] private GameObject[] replaces = new GameObject[0];
        [Header("The lessons' layout inside the stadium")]
        [SerializeField] private ArenaLessons lessons;
        [Tooltip("Where the LOCK and EMP steps can arrive.")]
        [SerializeField] private Transform[] stations = new Transform[0];
        [Tooltip("Where the final wave's middle stands, toward the Gate of Life.")]
        [SerializeField] private Transform finalWave;
        [Tooltip("Where a retry from the EMP on rebuilds the ship.")]
        [SerializeField] private Transform encounterRetry;
        [Header("The view inside the stadium")]
        [Tooltip("The haze's distance scale inside the stadium; the passage flies at about 1.3.")]
        [SerializeField, Min(0.1f)] private float hazeScale = 5f;
        [Tooltip("Seconds for the haze to ease out once the ship leaves the rail.")]
        [SerializeField, Min(0.1f)] private float hazeSeconds = 4f;
        [Tooltip("How far the pilot's view reaches inside the stadium, metres: across it and up to the crown.")]
        [SerializeField, Min(100f)] private float viewDistance = 3200f;

        private MenuLook look;
        private ShipFlight ship;
        private float hazeFrom, releasedAt = -1f;

        private void Awake()
        {
            foreach (GameObject piece in replaces)
                if (piece != null) piece.SetActive(false);
            if (arena != null)
            {
                arena.Widen(edgeRadius);
                if (walls != null && PilotCircle(walls, arena.Ceiling, out Vector3 centre, out float clear))
                    arena.KeepPilotsWithin(centre, clear - pilotMargin);
            }
            if (lessons != null) lessons.Relocate(stations, finalWave, encounterRetry);
            look = FindAnyObjectByType<MenuLook>();
            ship = FindAnyObjectByType<ShipFlight>();
        }

        /// <summary>The walls' middle on the floor and the distance from it to the nearest lethal surface below
        /// <paramref name="ceiling"/>: the circle computer pilots can keep inside.</summary>
        public static bool PilotCircle(Transform walls, float ceiling, out Vector3 centre, out float clear)
        {
            centre = Vector3.zero;
            clear = 0f;
            var lethal = new System.Collections.Generic.List<Collider>();
            foreach (Collider wall in walls.GetComponentsInChildren<Collider>(true))
                if (wall.GetComponentInParent<LethalSurface>() != null) lethal.Add(wall);
            if (lethal.Count == 0) return false;
            Bounds all = lethal[0].bounds;
            foreach (Collider wall in lethal) all.Encapsulate(wall.bounds);
            centre = new Vector3(all.center.x, 0f, all.center.z);
            clear = float.PositiveInfinity;
            foreach (Collider wall in lethal)
                for (float h = 10f; h <= ceiling; h += 50f)
                {
                    Vector3 p = wall.ClosestPoint(new Vector3(centre.x, h, centre.z));
                    clear = Mathf.Min(clear, new Vector2(p.x - centre.x, p.z - centre.z).magnitude);
                }
            return clear < float.PositiveInfinity;
        }

        private void Update()
        {
            if (look == null || ship == null || !ship.RailReleased) return;
            if (releasedAt < 0f)
            {
                releasedAt = Time.time;
                hazeFrom = look.FogDistanceScale;
                Camera view = Camera.main;
                if (view != null) view.farClipPlane = Mathf.Max(view.farClipPlane, viewDistance);
            }
            float share = Mathf.SmoothStep(0f, 1f, (Time.time - releasedAt) / hazeSeconds);
            look.FogDistanceScale = Mathf.Lerp(hazeFrom, hazeScale, share);
        }
    }
}
