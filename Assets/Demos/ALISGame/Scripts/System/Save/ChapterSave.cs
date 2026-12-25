using System;
using System.IO;
using UnityEngine;

namespace SkyDeck
{
    // 处理 JSON、检查点有效性、临时写入和备份回退。
    internal sealed class ChapterSave
    {
        readonly string path;
        public ChapterSave(string path) => this.path = path;
        public bool TryLoad(out Progress progress)
        {
            progress = new Progress();
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
                return true;
            // 先验证主文件，损坏或检查点无效时继续尝试备份。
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
                    if (saved != null && (saved.checkpoint == 0 || saved.checkpoint == 5 ||
                        saved.campusVersion==0 && saved.checkpoint>0 && saved.checkpoint<Campus.Centers.Length))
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
                // 内容先完整落到临时文件，再替换主档并保留上一版。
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
