using System;
using System.IO;
using UnityEngine;

namespace MergingBlocks.Services.Files
{
    public sealed class JsonFileWriter : IFileWriter
    {
        public bool TrySaveFile<T>(string path, T data)
        {
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Written to a temp file and swapped in, so a crash mid-write leaves the previous save
                // intact instead of a truncated one.
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));

                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(temp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[{nameof(JsonFileWriter)}] Save failed: {path}\n{e}");
                return false;
            }
        }
    }
}
