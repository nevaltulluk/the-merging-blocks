using System.IO;
using UnityEngine;

namespace MergingBlocks.Services.Files
{
    // Where save data lives. In a player that is persistentDataPath; in the editor it is a folder at
    // the project root (outside Assets, so Unity does not import it, and git-ignored), which keeps the
    // files one click away while tuning.
    public static class StoragePaths
    {
        public const string UserDataFileName = "userdata.json";
        public const string LevelsFolderName = "Levels";

        private const string EditorDataFolder = "UserData";

        public static string Root
        {
            get
            {
#if UNITY_EDITOR
                return Path.GetFullPath(EditorDataFolder);
#else
                return Application.persistentDataPath;
#endif
            }
        }

        public static string GetWritablePath(string fileName) => Path.Combine(Root, fileName);
    }
}
