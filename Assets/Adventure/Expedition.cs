using System;
using System.IO;
using UnityEngine;

namespace SkyDeck
{
    public sealed class Expedition : MonoBehaviour
    {
        public GameObject sniper, mine, sentinel;
        [NonSerialized]
        public Progress data;
        public ChipCatalog chips;
        public string SaveFile => Path.Combine(Application.persistentDataPath, "Skyline-Chapter1.json");
        public bool SaveError { get; private set; }

        ChapterSave storage;
        ChapterSave Storage => storage ??= new ChapterSave(SaveFile);

        public void Load() => SaveError = !Storage.TryLoad(out data);
        public void Save() => SaveError = !Storage.TrySave(data);
    }
}
