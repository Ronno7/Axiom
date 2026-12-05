using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GeometricFlight.Core;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// Music from a folder beside the game, never part of the project or the build: LocalMusic/, next to the exe in a
    /// build and next to Assets in the editor. A subfolder per moment of the run (Title, Rail, Climb, Arena, Results)
    /// holds .ogg tracks, played in name order and looping. The moment follows the run and a change crossfades slowly;
    /// within a moment each song plays through before the next, and the music dips under the game's voices. No folder,
    /// no music.
    /// </summary>
    public sealed class LocalMusic : MonoBehaviour
    {
        public enum Moment { None, Title, Rail, Climb, Arena, Results }

        /// <summary>Seconds a crossfade takes, equal power so the sum never dips.</summary>
        private const float FadeSeconds = 4f, DuckLevel = 0.5f, DuckPerSecond = 3f;

        /// <summary>The folder: next to the exe in a build (its data folder's parent), next to Assets in the editor.</summary>
        public static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "LocalMusic");
        public static bool Available => Directory.Exists(Folder);

        private readonly Dictionary<Moment, string[]> tracks = new Dictionary<Moment, string[]>();
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource playing, fading;
        private float playingLevel, fadingLevel, duck = 1f;
        private Moment moment;
        private int trackIndex;
        private string wanted;
        private bool loading;
        private LevelFlow flow;
        private ArenaLessons lessons;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Available) return;
            var host = new GameObject("Local music");
            DontDestroyOnLoad(host);
            host.AddComponent<LocalMusic>();
        }

        /// <summary>Which music the run calls for now.</summary>
        public static Moment MomentOf(RunState state, bool onTitle, ArenaLessons.Step step, int arenaRound)
        {
            if (state == RunState.Completed || state == RunState.Failed) return Moment.Results;
            if (onTitle) return Moment.Title;
            if (step == ArenaLessons.Step.FreeFlight
                || (step == ArenaLessons.Step.Endless || step == ArenaLessons.Step.FreeForAll) && arenaRound == 0)
                return Moment.Climb;
            return step >= ArenaLessons.Step.LockSingle ? Moment.Arena : Moment.Rail;
        }

        private void Awake()
        {
            foreach (Moment each in Enum.GetValues(typeof(Moment)))
            {
                string folder = Path.Combine(Folder, each.ToString());
                tracks[each] = each != Moment.None && Directory.Exists(folder)
                    ? Directory.GetFiles(folder, "*.ogg").OrderBy(file => file, StringComparer.OrdinalIgnoreCase).ToArray()
                    : new string[0];
            }
            playing = MakeSource();
            fading = MakeSource();
            SceneManager.sceneLoaded += OnSceneLoaded;
            FindRun();
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindRun();

        private void FindRun()
        {
            flow = FindAnyObjectByType<LevelFlow>();
            lessons = FindAnyObjectByType<ArenaLessons>();
        }

        private AudioSource MakeSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.ignoreListenerPause = true; // the music carries on under the pause menu
            source.volume = 0f;
            return source;
        }

        private void Update()
        {
            Moment now = flow == null ? Moment.None : MomentOf(flow.State, flow.EntryHeld && !flow.EntryStarted,
                lessons != null ? lessons.Current : ArenaLessons.Step.Waiting, RunMode.ArenaRound);
            if (now != moment)
            {
                moment = now;
                trackIndex = 0;
                Play(Track());
            }
            else if (!loading && wanted != null && !playing.isPlaying)
            {
                trackIndex++; // the track ended: the moment's next, round to the first
                Play(Track());
            }
            Mix(Time.unscaledDeltaTime);
        }

        private string Track()
        {
            string[] list = tracks[moment];
            return list.Length == 0 ? null : list[trackIndex % list.Length];
        }

        private void Play(string path)
        {
            wanted = path;
            if (path == null)
            {
                Swap(null);
                return;
            }
            if (clips.TryGetValue(path, out AudioClip clip)) Swap(clip);
            else StartCoroutine(Load(path));
        }

        private IEnumerator Load(string path)
        {
            loading = true;
            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,
                       AudioType.OGGVORBIS))
            {
                ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
                yield return request.SendWebRequest();
                loading = false;
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"Local music: couldn't load {Path.GetFileName(path)}: {request.error}");
                    if (wanted == path) wanted = null;
                    yield break;
                }
                AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
                clip.name = Path.GetFileNameWithoutExtension(path);
                clips[path] = clip;
                if (wanted == path) Swap(clip); // still the one called for
            }
        }

        /// <summary>The new track fades in on the free source while the old one fades out.</summary>
        private void Swap(AudioClip clip)
        {
            (playing, fading) = (fading, playing);
            (playingLevel, fadingLevel) = (0f, Mathf.Max(playingLevel, fadingLevel));
            playing.Stop();
            playing.clip = clip;
            if (clip != null) playing.Play();
        }

        private void Mix(float dt)
        {
            float step = dt / FadeSeconds;
            playingLevel = Mathf.MoveTowards(playingLevel, playing.clip != null ? 1f : 0f, step);
            fadingLevel = Mathf.MoveTowards(fadingLevel, 0f, step);
            if (fadingLevel <= 0f && fading.isPlaying) fading.Stop();
            duck = Mathf.MoveTowards(duck, Voices.Speaking ? DuckLevel : 1f, DuckPerSecond * dt);
            float volume = GameSettings.MusicVolume * duck;
            playing.volume = EqualPower(playingLevel) * volume;
            fading.volume = EqualPower(fadingLevel) * volume;
        }

        /// <summary>A fade's 0 to 1 as a level whose power, beside its partner's, stays whole through a crossfade.</summary>
        public static float EqualPower(float share) => Mathf.Sin(Mathf.Clamp01(share) * Mathf.PI * 0.5f);
    }
}
