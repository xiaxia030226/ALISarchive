using UnityEditor;
using UnityEngine;

namespace SkyDeck
{
    public static class ChapterDataEditor
    {
        [MenuItem("Sky Deck/行为核心与全局 BUG")]
        static void Gameplay() => Select(GameplayCatalog.Load());

        [MenuItem("Sky Deck/剧情触发与教学")]
        static void Story() => Select(StoryRoutes.Load());

        static void Select(Object asset)
        {
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem("Sky Deck/校验第一章配置")]
        public static void Validate()
        {
            var gameplay = GameplayCatalog.Load();
            var story = StoryRoutes.Load();
            if (!gameplay || !story) throw new UnityEditor.Build.BuildFailedException("缺少 Gameplay 或 Routes 配置");
            if (!gameplay.Validate(out var error) || !story.Validate(out error))
                throw new UnityEditor.Build.BuildFailedException(error);
            Debug.Log($"第一章校验通过，共 {gameplay.cores.Length} 个行为核心、{gameplay.rules.Length} 条 BUG、{story.entries.Length} 段剧情。");
        }
    }

    [CustomEditor(typeof(StoryRoutes))]
    public sealed class StoryRoutesInspector : Editor
    {
        DialogueScene[] scenes;
        void OnEnable()
        {
            var file = Resources.Load<TextAsset>("ALISGame/Chapter/Dialogue");
            if (file) scenes = JsonUtility.FromJson<DialogueData>(file.text)?.scenes;
        }
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var entries = serializedObject.FindProperty("entries");
            EditorGUILayout.HelpBox("按剧情编号关联台词和存档。Wave 的 Argument 从 1 开始，Before Exit 填目标房间。", MessageType.Info);
            int count = EditorGUILayout.DelayedIntField("段落数", entries.arraySize);
            if (count != entries.arraySize) entries.arraySize = Mathf.Clamp(count, 1, 30);
            for (int i = 0; i < entries.arraySize; i++)
            {
                var item = entries.GetArrayElementAtIndex(i);
                int id = item.FindPropertyRelative("id").intValue;
                string title = scenes != null && id > 0 && id <= scenes.Length ? scenes[id-1].title : "未找到台词";
                var cue = (StoryCue)item.FindPropertyRelative("cue").intValue;
                int area = item.FindPropertyRelative("area").intValue;
                EditorGUILayout.PropertyField(item, new GUIContent($"{id:00}   {title}    /    房间 {area} · {cue}"), true);
            }
            serializedObject.ApplyModifiedProperties();
            if (GUILayout.Button("校验第一章配置")) ChapterDataEditor.Validate();
        }
    }
}
