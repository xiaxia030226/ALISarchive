using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace DemoCollection.Editor
{
    public static class DemoBuild
    {
        public const string Launcher = DemoList.ScenePath;

        [MenuItem("Demo Collection/Build Windows")]
        public static void Build()
        {
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (paths.FirstOrDefault() != Launcher)
                throw new BuildFailedException("Demo 列表必须为首个启用的场景");
            var report = BuildPipeline.BuildPlayer(paths, "Build/DemoCollection/DemoCollection.exe",
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Demo 合集构建失败");
        }
    }
}
