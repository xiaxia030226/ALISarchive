using System;
using System.IO;
using UnityEngine;

namespace SkyDeck
{
    // 保留旧场景的芯片配置引用，冒险模式只使用行为核心和 BUG。
    public sealed class Expedition : MonoBehaviour
    {
        public GameObject sniper, mine, sentinel;
        [NonSerialized]
        public Progress data;
        public ChipCatalog chips;
        public string SaveFile => Path.Combine(Application.persistentDataPath, "Skyline-Chapter1-Refit.json");
        string LegacyFile => Path.Combine(Application.persistentDataPath, "Skyline-Chapter1.json");
        public bool SaveError { get; private set; }

        ChapterSave storage;
        ChapterSave Storage => storage ??= new ChapterSave(SaveFile);

        public void Load()
        {
            // Import once. Keep the original game save and backup intact.
            bool existing = File.Exists(SaveFile) || File.Exists(SaveFile + ".bak");
            SaveError = !(existing ? Storage : new ChapterSave(LegacyFile)).TryLoad(out data);
        }
        internal System.Func<int> Energy;
        public void Save()
        {
            if(Energy!=null)data.energy=Energy();
            SaveError = !Storage.TrySave(data);
        }
    }
}
