using System;
using System.IO;
using UnityEngine;

namespace SkyDeck
{
    internal sealed class ChapterSave
    {
        readonly string path;
        public ChapterSave(string path) => this.path = path;
        public bool TryLoad(out Progress progress)
        {
            progress = new Progress();
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
                return true;
            foreach (string candidate in new[]
            {
                path,
                path + ".bak"
            }

            )
            {
                if (!File.Exists(candidate))
                    continue;
                try
                {
                    var saved = JsonUtility.FromJson<Progress>(File.ReadAllText(candidate));
                    if (saved != null && (saved.checkpoint == 0 || saved.checkpoint == 5))
                    {
                        progress = saved;
                        return true;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning(e.Message);
                }
            }

            return false;
        }

        public bool TrySave(Progress progress)
        {
            try
            {
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(progress, true));
                if (File.Exists(path))
                    File.Replace(path + ".tmp", path, path + ".bak");
                else
                    File.Move(path + ".tmp", path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
                return false;
            }
        }
    }
}
