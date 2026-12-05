using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace MergingBlocks.Editor
{
    // A Time.timeScale slider in the main toolbar, for watching chain reactions in slow motion. Zero
    // is in range on purpose: a frozen board stepped frame by frame is how a cascade gets read.
    // Right-click it to reset to 1x.
    public static class TimeScaleToolbar
    {
        private const string Path = "Merging Blocks/Time Scale";
        private const float MinTimeScale = 0f;
        private const float MaxTimeScale = 4f;

        [InitializeOnLoadMethod]
        private static void Register()
        {
            // Time scale survives leaving play mode, so the slider is resynced rather than reset:
            // entering play must not silently undo the speed that was dialled in.
            EditorApplication.playModeStateChanged += _ => MainToolbar.Refresh(Path);
        }

        [MainToolbarElement(Path, defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement Create()
        {
            MainToolbarContent content = new MainToolbarContent("Time", "Time.timeScale for the whole game");

            return new MainToolbarSlider(content, Time.timeScale, MinTimeScale, MaxTimeScale, value => Time.timeScale = value)
            {
                populateContextMenu = menu => menu.AppendAction("Reset To 1x", _ =>
                {
                    Time.timeScale = 1f;
                    MainToolbar.Refresh(Path);
                })
            };
        }
    }
}
