using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DemoCollection.Editor
{
    public class DemoListTests
    {
        [Test]
        public void LauncherOpensFirstAndAllEntriesAreLoadable()
        {
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.AreEqual(DemoBuild.Launcher, paths.First());
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(DemoBuild.Launcher);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(DemoBuild.Launcher, OpenSceneMode.Additive);
            try
            {
                var list = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<DemoList>()).Single();
                Assert.IsNotEmpty(list.entries);
                Assert.AreEqual(1, list.entries[0].number);
                Assert.AreEqual("ALISGame", list.entries[0].title);
                Assert.AreEqual("Assets/Demos/ALISGame/Scenes/Adventure.unity", list.entries[0].scenePath);
                Assert.AreEqual("Assets/Demos/ALISGame/Art/ArisIcon.png", AssetDatabase.GetAssetPath(list.entries[0].portrait));
                foreach (var entry in list.entries)
                {
                    Assert.Contains(entry.scenePath, paths);
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(entry.scenePath));
                    Assert.AreNotEqual(DemoBuild.Launcher, entry.scenePath);
                }
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void ReturnRestoresFocusBySceneEvenAfterReordering()
        {
            var go = new GameObject("Return test", typeof(RectTransform));
            try
            {
                var list = go.AddComponent<DemoList>();
                list.entries = new[] {
                    new DemoList.Entry { number = 2, title = "Second", scenePath = "B.unity" },
                    new DemoList.Entry { number = 1, title = "First", scenePath = "A.unity" }
                };
                list.Initialize("A.unity");
                var card = go.transform.Find("Card").GetComponent<RawImage>();
                Color focused = card.color;
                list.Handle(Vector2.zero, false, false, 0, false);
                Assert.AreEqual("First", go.transform.Find("Title").GetComponent<Text>().text);
                Assert.AreEqual(focused, card.color);
                list.Handle(Vector2.zero, true, false, 0, false);
                Assert.AreNotEqual(focused, card.color);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void SecondEntryCanBeSelectedWithoutAPortrait()
        {
            var go = new GameObject("Launcher test", typeof(RectTransform));
            try
            {
                var list = go.AddComponent<DemoList>();
                list.entries = new[] {
                    new DemoList.Entry { number = 1, title = "First" },
                    new DemoList.Entry { number = 2, title = "Second" }
                };
                list.Initialize();
                var title = go.transform.Find("Title").GetComponent<Text>();
                Assert.AreEqual("First", title.text);
                list.Handle(Vector2.zero, false, false, 1, false);
                Assert.AreEqual("Second", title.text);
                list.Handle(new Vector2(40,218), true, false, 0, false);
                Assert.AreEqual("First", title.text);
                list.Handle(Vector2.zero, false, false, -1, false);
                Assert.AreEqual("Second", title.text);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
