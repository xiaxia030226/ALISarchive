using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkyDeck
{
    // 重建前备份，按资源路径恢复配置和常驻技能。
    // Only project assets and values survive a rebuild. Never retain scene objects.
    internal sealed class SceneRebuild
    {
        // Scene changes can unload assets even while managed references still exist.
        string balance, chips;
        string[] permanent;
        float moveSpeed, dashCooldown, pulseCooldown;
        bool hasSettings;

        // 重建会替换场景，先备份场景及其标识、生成资源和构建列表。
        public static SceneRebuild Prepare(string entry, string[] scenes, string generated)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先退出运行模式。");

            string folder = Path.Combine("LocalBackups", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")
                + "-" + Path.GetFileNameWithoutExtension(entry));
            void Copy(string file)
            {
                if (!File.Exists(file)) return;
                string target = Path.Combine(folder, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target);
            }
            foreach (var scene in scenes)
            {
                Copy(scene);
                Copy(scene + ".meta");
            }
            if (Directory.Exists(generated))
                foreach (var file in Directory.EnumerateFiles(generated, "*", SearchOption.AllDirectories))
                    Copy(file);
            Copy("ProjectSettings/EditorBuildSettings.asset");
            Debug.Log("重建前备份已保存至 " + Path.GetFullPath(folder));

            var settings = new SceneRebuild();
            if (!File.Exists(entry)) return settings;
            var current = EditorSceneManager.OpenScene(entry);
            var battle = current.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<DeckBattle>(true)).Single();
            settings.balance = AssetDatabase.GetAssetPath(battle.balance);
            settings.permanent = battle.skillGraphs?.Select(graph => AssetDatabase.GetAssetPath(graph)).ToArray();
            settings.moveSpeed = battle.moveSpeed;
            settings.dashCooldown = battle.dashCooldown;
            settings.pulseCooldown = battle.pulseCooldown;
            if (battle.TryGetComponent<Expedition>(out var mode)) settings.chips = AssetDatabase.GetAssetPath(mode.chips);
            settings.hasSettings = true;
            return settings;
        }

        public void Apply(DeckBattle battle)
        {
            if (hasSettings)
            {
                battle.moveSpeed = moveSpeed;
                battle.dashCooldown = dashCooldown;
                battle.pulseCooldown = pulseCooldown;
            }
            // ChapterBuilder starts from a copy of the training scene. Don't inherit its skills.
            battle.skillGraphs = permanent?.Select(path => string.IsNullOrEmpty(path) ? null :
                AssetDatabase.LoadAssetAtPath<SkillGraph>(path)).ToArray() ?? Array.Empty<SkillGraph>();
            battle.balance = AssetDatabase.LoadAssetAtPath<CombatBalance>(
                string.IsNullOrEmpty(balance) ? "Assets/Demos/ALISGame/SkyDeck/DefaultBalance.asset" : balance);
            if (battle.TryGetComponent<Expedition>(out var mode))
                mode.chips = AssetDatabase.LoadAssetAtPath<ChipCatalog>(
                    string.IsNullOrEmpty(chips) ? "Assets/Demos/ALISGame/Adventure/DefaultChips.asset" : chips);
        }
    }
}
