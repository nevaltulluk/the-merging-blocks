#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using MergingBlocks.Services.Progress;
using MergingBlocks.Services.Scenes;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace MergingBlocks.Game.Cheats
{
    // A developer-only overlay for jumping the player's progress to any level. Compiled into the editor
    // and development builds only, so release builds carry none of it. It is drawn with IMGUI on its own
    // persistent object, which keeps it out of every scene and prefab.
    public sealed class CheatMenu : IStartable, IDisposable
    {
        private readonly IUserDataStore _progress;
        private readonly SceneLoader _scenes;

        private CheatMenuView _view;

        public CheatMenu(IUserDataStore progress, SceneLoader scenes)
        {
            _progress = progress;
            _scenes = scenes;
        }

        public void Start()
        {
            GameObject host = new GameObject(nameof(CheatMenu));
            Object.DontDestroyOnLoad(host);
            _view = host.AddComponent<CheatMenuView>();
            _view.Init(this);
        }

        public void Dispose()
        {
            if (_view != null)
            {
                Object.Destroy(_view.gameObject);
            }
        }

        public int CurrentLevel => _progress.CurrentLevel;

        // Saves the new level. The menu reads the level only when it is built, so it is reloaded to
        // show the change; anywhere else the change shows on the next visit to the menu.
        public void SetLevel(int number)
        {
            _progress.SetCurrentLevel(number);
            if (SceneManager.GetActiveScene().name == SceneNames.Menu)
            {
                _scenes.LoadMenu();
            }
        }

        public void SetLevelAndPlay(int number)
        {
            _progress.SetCurrentLevel(number);
            _scenes.LoadCurrentLevel();
        }
    }

    public sealed class CheatMenuView : MonoBehaviour
    {
        // Sizes are authored for an 800 px tall screen and scaled to the real one, so the menu stays
        // usable on a phone.
        private const float ReferenceHeight = 800f;
        private const float WindowWidth = 300f;

        private CheatMenu _menu;
        private bool _open;
        private string _levelText = "1";
        private Rect _windowRect = new Rect(10f, 60f, WindowWidth, 10f);

        public void Init(CheatMenu menu) => _menu = menu;

        private void OnGUI()
        {
            if (_menu == null)
            {
                return;
            }

            // Back quote toggles the menu from a keyboard; the corner button does it on a device.
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.BackQuote)
            {
                Toggle();
                e.Use();
            }

            float scale = Mathf.Max(1f, Screen.height / ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float height = Screen.height / scale;

            if (GUI.Button(new Rect(10f, height - 40f, 70f, 30f), _open ? "Close" : "Cheats"))
            {
                Toggle();
            }

            if (_open)
            {
                _windowRect = GUILayout.Window(GetInstanceID(), _windowRect, DrawWindow, "Cheats",
                    GUILayout.Width(WindowWidth));
            }
        }

        private void Toggle()
        {
            _open = !_open;
            if (_open)
            {
                _levelText = _menu.CurrentLevel.ToString();
            }
        }

        private void DrawWindow(int id)
        {
            GUILayout.Label($"Current level: {_menu.CurrentLevel}");

            GUILayout.BeginHorizontal();
            GUILayout.Label("Level", GUILayout.ExpandWidth(false));
            _levelText = GUILayout.TextField(_levelText, 6);
            GUILayout.EndHorizontal();

            bool valid = TryReadLevel(out int level);
            GUI.enabled = valid;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Set level"))
            {
                _menu.SetLevel(level);
            }

            if (GUILayout.Button("Set & play"))
            {
                _open = false;
                _menu.SetLevelAndPlay(level);
            }

            GUILayout.EndHorizontal();
            GUI.enabled = true;

            GUI.DragWindow();
        }

        private bool TryReadLevel(out int level) => int.TryParse(_levelText, out level) && level >= 1;
    }
}
#endif
