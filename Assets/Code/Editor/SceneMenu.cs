using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MergingBlocks.Editor
{
    // Quick access to the project's scenes from the menu bar.
    public static class SceneMenu
    {
        // Priorities around 1100 place the menu between Window (1000) and Help (2000).
        private const string MenuRoot = "Scenes/";
        private const string SceneFolder = "Assets/Scenes/";

        [MenuItem(MenuRoot + "Boot Scene %#1", priority = 1100)]
        private static void OpenBootScene() => OpenScene(SceneFolder + "BootScene.unity");

        [MenuItem(MenuRoot + "Menu Scene %#2", priority = 1101)]
        private static void OpenMenuScene() => OpenScene(SceneFolder + "MenuScene.unity");

        [MenuItem(MenuRoot + "Game Scene %#3", priority = 1102)]
        private static void OpenGameScene() => OpenScene(SceneFolder + "GameScene.unity");

        [MenuItem(MenuRoot + "Open Scene... %#o", priority = 1120)]
        private static void ShowSceneDropdown()
        {
            List<string> paths = FindScenePaths();
            if (paths.Count == 0)
            {
                Debug.LogWarning($"[{nameof(SceneMenu)}] No scenes found in the project.");
                return;
            }

            GUIContent[] options = new GUIContent[paths.Count];
            for (int i = 0; i < paths.Count; i++)
            {
                string folder = Path.GetFileName(Path.GetDirectoryName(paths[i]));
                options[i] = new GUIContent($"{Path.GetFileNameWithoutExtension(paths[i])} ({folder})");
            }

            EditorUtility.DisplayCustomMenu(DropdownAnchor(), options, -1,
                (userData, _, selected) => OpenScene(((List<string>)userData)[selected]), paths);
        }

        // Menu commands run without a GUI event, so fall back to the focused window when the mouse
        // position is unknown.
        private static Rect DropdownAnchor()
        {
            if (Event.current != null)
            {
                return new Rect(Event.current.mousePosition, Vector2.zero);
            }

            EditorWindow window = EditorWindow.focusedWindow;
            Vector2 anchor = window != null ? new Vector2(window.position.width * 0.5f, 0f) : Vector2.zero;
            return new Rect(anchor, Vector2.zero);
        }

        private static List<string> FindScenePaths()
        {
            string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
            List<string> paths = new List<string>(guids.Length);
            foreach (string guid in guids)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            paths.Sort();
            return paths;
        }

        private static void OpenScene(string path)
        {
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[{nameof(SceneMenu)}] Scene not found at {path}.");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }
    }
}
