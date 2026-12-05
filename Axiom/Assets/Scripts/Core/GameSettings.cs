using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>Player options persisted with PlayerPrefs. Values apply immediately; call Save when
    /// the options screen closes (Unity also saves PlayerPrefs on quit).</summary>
    public static class GameSettings
    {
        public const float MinSteeringSensitivity = 0.5f;
        public const float MaxSteeringSensitivity = 1.5f;

        private const string SensitivityKey = "axiom.steeringSensitivity";
        private const string InvertVerticalKey = "axiom.invertVertical";
        private const string BuzzerKey = "axiom.buzzerEnabled";
        private const string BuzzerVolumeKey = "axiom.buzzerVolume";
        /// <summary>The buzzer's default volume, the firmware's own tuned voice.</summary>
        public const float DefaultBuzzerVolume = 0.6f;
        // A new key, so the CRT display starts on for everyone, whatever the old setting said.
        private const string ArcadeKey = "axiom.crtDisplay";
        private const string ScreenShakeKey = "axiom.screenShake";
        private const string ScreenFlashesKey = "axiom.screenFlashes";
        private const string ReducedEntryKey = "axiom.reducedEntryAnimation";
        private const string CockpitKey = "axiom.cockpitEnabled";
        private const string MusicVolumeKey = "axiom.musicVolume";
        /// <summary>The port of the last cockpit that connected, saved by ControllerService.</summary>
        public const string ControllerPortKey = "axiom.controllerPort";

        private static bool loaded;
        private static float steeringSensitivity = 1f;
        private static bool invertVertical;
        private static float buzzerVolume = DefaultBuzzerVolume;
        private static bool arcadeMode = true;
        private static bool screenShake = true, screenFlashes = true;
        private static bool reducedEntryAnimation;
        private static bool cockpitEnabled;
        private static float musicVolume = 0.7f;

        /// <summary>Multiplies steering speed. 1 is the tuned default.</summary>
        public static float SteeringSensitivity
        {
            get { Load(); return steeringSensitivity; }
            set
            {
                Load();
                steeringSensitivity = Mathf.Clamp(value, MinSteeringSensitivity, MaxSteeringSensitivity);
                PlayerPrefs.SetFloat(SensitivityKey, steeringSensitivity);
            }
        }

        public static bool InvertVertical
        {
            get { Load(); return invertVertical; }
            set
            {
                Load();
                invertVertical = value;
                PlayerPrefs.SetInt(InvertVerticalKey, value ? 1 : 0);
            }
        }

        /// <summary>Controller buzzer cues sound (the volume isn't 0). Every cue also has an on-screen equivalent.</summary>
        public static bool BuzzerEnabled => BuzzerVolume > 0f;

        /// <summary>The cockpit buzzer's volume, 0 (off) to 1; 0.6 is the firmware's tuned voice.</summary>
        public static float BuzzerVolume
        {
            get { Load(); return buzzerVolume; }
            set
            {
                Load();
                buzzerVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(BuzzerVolumeKey, buzzerVolume);
            }
        }

        /// <summary>The view jolts on hits, kills and the EMP. On by default.</summary>
        public static bool ScreenShake
        {
            get { Load(); return screenShake; }
            set
            {
                Load();
                screenShake = value;
                PlayerPrefs.SetInt(ScreenShakeKey, value ? 1 : 0);
            }
        }

        /// <summary>The screen's edge flashes on a hit and tears when one shield cell is left. On by default.</summary>
        public static bool ScreenFlashes
        {
            get { Load(); return screenFlashes; }
            set
            {
                Load();
                screenFlashes = value;
                PlayerPrefs.SetInt(ScreenFlashesKey, value ? 1 : 0);
            }
        }

        /// <summary>Vintage arcade-monitor look: phosphor glow, CRT, red fringing and the like. On by default.</summary>
        public static bool ArcadeMode
        {
            get { Load(); return arcadeMode; }
            set
            {
                Load();
                arcadeMode = value;
                PlayerPrefs.SetInt(ArcadeKey, value ? 1 : 0);
            }
        }

        /// <summary>Quiet entry preference shared by first and returning players.</summary>
        public static bool ReducedEntryAnimation
        {
            get { Load(); return reducedEntryAnimation; }
            set
            {
                Load();
                reducedEntryAnimation = value;
                PlayerPrefs.SetInt(ReducedEntryKey, value ? 1 : 0);
            }
        }

        /// <summary>Search the serial ports for a cockpit. Off by default, because opening a port can
        /// reset whatever else is plugged in. A PC whose cockpit has connected before starts on.</summary>
        public static bool CockpitEnabled
        {
            get { Load(); return cockpitEnabled; }
            set
            {
                Load();
                cockpitEnabled = value;
                PlayerPrefs.SetInt(CockpitKey, value ? 1 : 0);
            }
        }

        /// <summary>The music's level, 0 to 1 (only heard where the local music folder is).</summary>
        public static float MusicVolume
        {
            get { Load(); return musicVolume; }
            set
            {
                Load();
                musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
            }
        }

        public static void Save() => PlayerPrefs.Save();

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            steeringSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f),
                MinSteeringSensitivity, MaxSteeringSensitivity);
            invertVertical = PlayerPrefs.GetInt(InvertVerticalKey, 0) == 1;
            // The old on/off setting carries over: off stays silent.
            buzzerVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BuzzerVolumeKey,
                PlayerPrefs.GetInt(BuzzerKey, 1) == 1 ? DefaultBuzzerVolume : 0f));
            arcadeMode = PlayerPrefs.GetInt(ArcadeKey, 1) == 1;
            screenShake = PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;
            screenFlashes = PlayerPrefs.GetInt(ScreenFlashesKey, 1) == 1;
            reducedEntryAnimation = PlayerPrefs.GetInt(ReducedEntryKey, 0) == 1;
            cockpitEnabled = PlayerPrefs.GetInt(CockpitKey, PlayerPrefs.HasKey(ControllerPortKey) ? 1 : 0) == 1;
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f));
        }
    }
}
