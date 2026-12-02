#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Text;
using GeometricFlight.Core;
using GeometricFlight.Player;
using GeometricFlight.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GeometricFlight.Dev
{
    /// <summary>
    /// Playtest notes: F7 freezes the game and opens a line to type in; F8 does the same with a screenshot of the
    /// moment. Enter adds the note to the inbox of DevNotes/THOUGHTS.md with when, where in the run and where in the
    /// world it was written (and the screenshot); Esc drops it. The keyboard is taken from the game while the line is open, so
    /// typing never flies, fires or presses a menu. Installs itself in the Editor and in Development builds; a build
    /// outside the repository writes to its own THOUGHTS.md in the persistent data folder.
    /// </summary>
    public sealed class PlaytestNotes : MonoBehaviour
    {
        private const string Field = "PlaytestNote";
        private const float SavedSeconds = 2f;

        private string text = string.Empty, place, shot, savedTo;
        private bool open, focus;
        private int openOnFrame = -1;
        private float frozenFrom = 1f, savedUntil;
        private KeyCode closing = KeyCode.None;
        private GUIStyle box, field, hint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(PlaytestNotes));
            DontDestroyOnLoad(go);
            go.AddComponent<PlaytestNotes>();
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            bool note = keys != null && keys.f7Key.wasPressedThisFrame, withShot = keys != null && keys.f8Key.wasPressedThisFrame;
            if (!open && openOnFrame < 0 && (note || withShot))
            {
                place = Place();
                shot = withShot ? Shoot() : null;
                openOnFrame = Time.frameCount + 1; // a screenshot is taken this frame, before the line shows
            }
            if (!open && openOnFrame >= 0 && Time.frameCount >= openOnFrame) Open();
        }

        private void Open()
        {
            openOnFrame = -1;
            open = true;
            focus = true;
            text = string.Empty;
            frozenFrom = Time.timeScale;
            Time.timeScale = 0f;
            if (Keyboard.current != null) InputSystem.DisableDevice(Keyboard.current);
        }

        private void Close(bool keep)
        {
            open = false;
            closing = KeyCode.None;
            if (Keyboard.current != null) InputSystem.EnableDevice(Keyboard.current);
            if (Time.timeScale == 0f) Time.timeScale = frozenFrom;
            if (keep && text.Trim().Length > 0)
            {
                savedTo = Save(text.Trim());
                savedUntil = Time.unscaledTime + SavedSeconds;
            }
            else if (shot != null && File.Exists(shot)) File.Delete(shot);
        }

        private void OnGUI()
        {
            Styles();
            float scale = Screen.height / 1080f; // laid out for 1080p, scaled to the screen
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale, top = 1080f * 0.6f;
            if (!open)
            {
                if (Time.unscaledTime < savedUntil)
                    GUI.Label(new Rect(width * 0.5f - 300f, top + 40f, 600f, 30f), "Note saved to " + savedTo, hint);
                return;
            }
            Event e = Event.current;
            bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;
            if (e.type == EventType.KeyDown && (enter || e.keyCode == KeyCode.Escape))
            {
                closing = e.keyCode; // acted on when the key comes up, so the game never sees it pressed
                e.Use();
            }
            else if (e.type == EventType.KeyUp && closing != KeyCode.None && e.keyCode == closing)
            {
                e.Use();
                Close(closing != KeyCode.Escape);
                return;
            }

            var area = new Rect(width * 0.5f - 480f, top, 960f, 110f);
            GUI.Box(area, GUIContent.none, box);
            GUI.Label(new Rect(area.x + 18f, area.y + 10f, area.width - 36f, 26f),
                "NOTE  " + place + (shot != null ? "   + screenshot" : string.Empty) + "   Enter saves, Esc drops", hint);
            GUI.SetNextControlName(Field);
            text = GUI.TextField(new Rect(area.x + 18f, area.y + 44f, area.width - 36f, 48f), text, field);
            if (focus)
            {
                GUI.FocusControl(Field);
                focus = false;
            }
        }

        private void Styles()
        {
            if (box != null) return;
            box = new GUIStyle(GUI.skin.box);
            box.normal.background = Solid(new Color(0.02f, 0.04f, 0.06f, 0.92f));
            field = new GUIStyle(GUI.skin.textField) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            hint = new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = new Color(0.55f, 0.85f, 0.95f) } };
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        /// <summary>Where the note was written: the part of the run, the ship's position and the run's clock.</summary>
        private static string Place()
        {
            var flow = FindAnyObjectByType<LevelFlow>();
            var flight = FindAnyObjectByType<ShipFlight>();
            if (flow == null || flight == null) return SceneManager.GetActiveScene().name;
            var course = FindAnyObjectByType<TutorialCourse>();
            var lessons = FindAnyObjectByType<ArenaLessons>();
            string part = flow.EntryHeld ? (flow.EntryStarted ? "entry" : "menu")
                : !flight.RailReleased ? $"rail, checkpoint {course?.CheckpointsReached ?? 0}"
                : lessons != null && lessons.Active ? $"arena, {lessons.Current}" : "arena";
            Vector3 p = flight.transform.position;
            return $"{part}, at {p.x:0} {p.y:0} {p.z:0}, {UiScreens.FormatTime(flow.ElapsedTime)} in";
        }

        private static string Shoot()
        {
            string notes = NotesFolder();
            if (notes == null) return null;
            string folder = Path.Combine(notes, "Captures", "playtest");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(path);
            return path;
        }

        /// <returns>The file the note went into, for the confirmation.</returns>
        private string Save(string note)
        {
            string notes = NotesFolder();
            string file = notes != null ? Path.Combine(notes, "THOUGHTS.md") : Path.Combine(Application.persistentDataPath, "THOUGHTS.md");
            var line = new StringBuilder("- ");
            line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm")).Append(", playing (").Append(place).Append("): ").Append(note);
            if (notes != null && shot != null) line.Append(" [shot](Captures/playtest/").Append(Path.GetFileName(shot)).Append(')');
            string existing = File.Exists(file) ? File.ReadAllText(file) : string.Empty;
            string lead = existing.Length == 0 || existing.EndsWith("\n") ? string.Empty : "\n";
            File.AppendAllText(file, lead + line + "\n", new UTF8Encoding(false));
            return notes != null ? "THOUGHTS.md" : file;
        }

        /// <summary>The repository's DevNotes folder, found by walking up from the game's data folder; null outside it.</summary>
        private static string NotesFolder()
        {
            var dir = new DirectoryInfo(Application.dataPath);
            for (int i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "DevNotes");
                if (File.Exists(Path.Combine(candidate, "THOUGHTS.md"))) return candidate;
            }
            return null;
        }
    }
}
#endif
