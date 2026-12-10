using System;
using System.Diagnostics;
using MergingBlocks.Core.Levels;
using MergingBlocks.Core.Model;
using MergingBlocks.Services.Files;
using MergingBlocks.Services.Levels;
using MergingBlocks.Services.Scenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MergingBlocks.Editor
{
    // Window > Merging Blocks > Level Generator: set the five params, see the board they make, save it
    // as JSON, open a saved one, or play it straight away in the game scene.
    public sealed class LevelGeneratorWindow : EditorWindow
    {
        private const string GameScenePath = "Assets/Scenes/GameScene.unity";
        private const float CellGap = 4f;

        // Preview only; the game's own palette comes with the board view.
        private static readonly Color[] PreviewColors =
        {
            new Color(0.93f, 0.33f, 0.36f), // 1 red
            new Color(0.29f, 0.56f, 0.95f), // 2 blue
            new Color(0.36f, 0.80f, 0.45f), // 3 green
            new Color(0.98f, 0.80f, 0.27f), // 4 yellow
            new Color(0.66f, 0.42f, 0.90f), // 5 purple
            new Color(0.98f, 0.56f, 0.24f), // 6 orange
            new Color(0.30f, 0.82f, 0.84f), // 7 teal
            new Color(0.95f, 0.50f, 0.78f)  // 8 pink
        };

        [SerializeField] private LevelParams _params = new LevelParams(1001, 4, 5, 7, 0.4f);
        [SerializeField] private string _name = "my-level";

        private LevelData _level;
        private Board _board;
        private string _status;
        private MessageType _statusType;
        private LevelStore _store;

        [MenuItem("Window/Merging Blocks/Level Generator")]
        private static void Open() => GetWindow<LevelGeneratorWindow>("Level Generator");

        private void OnEnable()
        {
            _store = new LevelStore(new FileManager(), StoragePaths.GetWritablePath(StoragePaths.LevelsFolderName));
            minSize = new Vector2(320f, 480f);
        }

        private void OnGUI()
        {
            DrawParams();
            EditorGUILayout.Space();
            DrawActions();

            if (!string.IsNullOrEmpty(_status))
            {
                EditorGUILayout.HelpBox(_status, _statusType);
            }

            if (_board != null)
            {
                DrawBoard();
            }
        }

        private void DrawParams()
        {
            EditorGUILayout.LabelField("Params", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                _params.Seed = EditorGUILayout.IntField("Seed", _params.Seed);
                if (GUILayout.Button("Random", GUILayout.Width(64f)))
                {
                    _params.Seed = UnityEngine.Random.Range(0, int.MaxValue);
                    Generate();
                }
            }

            _params.Colors = EditorGUILayout.IntSlider("Colors", _params.Colors, LevelParams.MinColors, LevelParams.MaxColors);
            _params.GridColumns = EditorGUILayout.IntSlider("Columns", _params.GridColumns, LevelParams.MinGridSize, 10);
            _params.GridRows = EditorGUILayout.IntSlider("Rows", _params.GridRows, LevelParams.MinGridSize, 12);
            _params.GridFillRate = EditorGUILayout.Slider("Fill Rate", _params.GridFillRate, 0f, 1f);
            _params.FrozenJellies = EditorGUILayout.IntSlider("Frozen Jellies", _params.FrozenJellies, 0,
                LevelGenerator.JellyCountFor(_params));
            _params.IceLayers = EditorGUILayout.IntSlider("Ice Layers", _params.IceLayersOrDefault, 1, Board.MaxIce);
            _params.HiddenRate = EditorGUILayout.Slider("Hidden Rate", _params.HiddenRate, 0f, 1f);
            _name = EditorGUILayout.TextField("Name", _name);
        }

        private void DrawActions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Generate"))
                {
                    Generate();
                }

                using (new EditorGUI.DisabledScope(_level == null))
                {
                    if (GUILayout.Button("Save"))
                    {
                        Save();
                    }

                    if (GUILayout.Button("Play"))
                    {
                        Play();
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Load..."))
                {
                    Load();
                }

                if (GUILayout.Button("Open Folder"))
                {
                    System.IO.Directory.CreateDirectory(_store.Folder);
                    EditorUtility.RevealInFinder(_store.Folder);
                }
            }
        }

        private void Generate()
        {
            if (!_params.IsValid())
            {
                SetStatus($"Invalid params: {_params}", MessageType.Error);
                return;
            }

            try
            {
                Stopwatch timer = Stopwatch.StartNew();
                _level = LevelData.Generate(_name, _params);
                timer.Stop();
                _level.TryCreateBoard(out _board, out _);
                SetStatus($"{_board.JellyCount} jellies on {_board.CellCount} cells, generated in {timer.ElapsedMilliseconds} ms.",
                    MessageType.Info);
            }
            catch (InvalidOperationException e)
            {
                _level = null;
                _board = null;
                SetStatus(e.Message, MessageType.Error);
            }
        }

        private void Save()
        {
            _level.Name = _name;
            if (_store.TrySave(_level))
            {
                SetStatus($"Saved to {_store.PathFor(_name)}", MessageType.Info);
            }
            else
            {
                SetStatus("Save failed, see the console.", MessageType.Error);
            }
        }

        private void Load()
        {
            System.IO.Directory.CreateDirectory(_store.Folder);
            string path = EditorUtility.OpenFilePanel("Load level", _store.Folder, "json");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (!_store.TryLoadPath(path, out LevelData level))
            {
                SetStatus($"Could not load {path}, see the console.", MessageType.Error);
                return;
            }

            _level = level;
            _level.TryCreateBoard(out _board, out _);
            _params = level.Params.Clone();
            _name = level.Name;
            SetStatus($"Loaded {path}", MessageType.Info);
        }

        // Saves the level, then opens the game scene and enters play mode; the scene loader picks the
        // file up from SessionState.
        private void Play()
        {
            if (EditorApplication.isPlaying)
            {
                SetStatus("Stop play mode first.", MessageType.Warning);
                return;
            }

            Save();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SessionState.SetString(SceneLoader.EditorPlayLevelKey, _store.PathFor(_name));
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        private void DrawBoard()
        {
            Rect area = GUILayoutUtility.GetRect(position.width - 8f, position.width - 8f,
                GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            float cell = Mathf.Min((area.width - CellGap) / _board.Columns, (area.height - CellGap) / _board.Rows);
            float width = cell * _board.Columns;
            float height = cell * _board.Rows;
            Rect grid = new Rect(area.x + (area.width - width) * 0.5f, area.y, width, height);

            EditorGUI.DrawRect(grid, new Color(0.12f, 0.12f, 0.14f));

            float half = (cell - CellGap) * 0.5f;
            for (int y = 0; y < _board.Rows; y++)
            {
                for (int x = 0; x < _board.Columns; x++)
                {
                    // Row 0 is the bottom of the board, so it is drawn last.
                    Rect slot = new Rect(grid.x + x * cell + CellGap * 0.5f,
                        grid.y + (_board.Rows - 1 - y) * cell + CellGap * 0.5f, cell - CellGap, cell - CellGap);
                    Jelly jelly = _board.Get(new Cell(x, y));
                    if (jelly.IsEmpty)
                    {
                        EditorGUI.DrawRect(slot, new Color(0.2f, 0.2f, 0.23f));
                        continue;
                    }

                    DrawQuarter(new Rect(slot.x, slot.y, half, half), jelly[Quarter.TopLeft]);
                    DrawQuarter(new Rect(slot.x + half, slot.y, half, half), jelly[Quarter.TopRight]);
                    DrawQuarter(new Rect(slot.x, slot.y + half, half, half), jelly[Quarter.BottomLeft]);
                    DrawQuarter(new Rect(slot.x + half, slot.y + half, half, half), jelly[Quarter.BottomRight]);
                }
            }
        }

        private static void DrawQuarter(Rect rect, JellyColor color)
        {
            EditorGUI.DrawRect(rect, color.IsNone ? Color.black : PreviewColors[color.Index - 1]);
        }

        private void SetStatus(string message, MessageType type)
        {
            _status = message;
            _statusType = type;
            Repaint();
        }
    }
}
