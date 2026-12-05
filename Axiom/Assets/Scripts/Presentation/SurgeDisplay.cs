using GeometricFlight.Core;
using GeometricFlight.Player;
using GeometricFlight.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// A ribbon surge, heard and seen beyond the speed itself: a rising rush as it takes hold, wind that swells with
    /// its level, a streak running up the cockpit's light bar while it lasts, and the shader global <c>_Surge</c>
    /// (0 to 1) for the art's speed streaks. The view widens in <see cref="ChaseCamera"/> and the rumble's body in
    /// <see cref="CockpitFeel"/>. Silent while paused. Installs itself, in every build.
    /// </summary>
    public sealed class SurgeDisplay : MonoBehaviour
    {
        /// <summary>The level a surge must pass to count as taking hold (the rush and the light streak start).</summary>
        public const float TakesHold = 0.35f;

        private static readonly int SurgeId = Shader.PropertyToID("_Surge");

        private LevelFlow flow;
        private ShipFlight flight;
        private AudioSource rush, wind;
        private bool holding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(SurgeDisplay));
            DontDestroyOnLoad(go);
            go.AddComponent<SurgeDisplay>();
        }

        private void Awake()
        {
            rush = gameObject.AddComponent<AudioSource>();
            rush.playOnAwake = false;
            rush.spatialBlend = 0f;
            wind = gameObject.AddComponent<AudioSource>();
            wind.playOnAwake = false;
            wind.spatialBlend = 0f;
            wind.loop = true;
            wind.volume = 0f;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Find();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Shader.SetGlobalFloat(SurgeId, 0f);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Find();

        private void Find()
        {
            flow = FindAnyObjectByType<LevelFlow>();
            flight = FindAnyObjectByType<ShipFlight>();
            holding = false;
        }

        private void Update()
        {
            bool playing = flow != null && flight != null && flow.State == RunState.Playing && Time.timeScale > 0f;
            float surge = playing ? flight.SurgeLevel : 0f;
            Shader.SetGlobalFloat(SurgeId, surge);

            bool nowHolding = surge >= TakesHold;
            if (nowHolding && !holding) rush.PlayOneShot(PlaceholderSounds.SurgeRise, 0.55f);
            holding = nowHolding;
            if (holding && !CockpitLights.Running) CockpitLights.Play(CockpitLights.Flourish.Surge);

            if (surge > 0.01f && !wind.isPlaying)
            {
                wind.clip = PlaceholderSounds.SurgeWind;
                wind.Play();
            }
            wind.volume = 0.45f * surge;
            wind.pitch = Mathf.Lerp(0.85f, 1.4f, surge);
            if (surge <= 0.01f && wind.isPlaying) wind.Stop();
        }
    }
}
