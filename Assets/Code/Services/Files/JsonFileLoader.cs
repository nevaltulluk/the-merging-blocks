using System;
using System.IO;
using UnityEngine;

namespace MergingBlocks.Services.Files
{
    public sealed class JsonFileLoader : IFileLoader
    {
        public bool TryLoadFile<T>(string path, out T data)
        {
            data = default;

            try
            {
                if (!File.Exists(path))
                {
                    return false;
                }

                data = JsonUtility.FromJson<T>(File.ReadAllText(path));
                return data != null;
            }
            catch (Exception e)
            {
                Debug.LogError($"[{nameof(JsonFileLoader)}] Load failed: {path}\n{e}");
                data = default;
                return false;
            }
        }
    }
}
