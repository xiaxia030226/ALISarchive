using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace SkyDeck
{
    internal sealed class ChapterBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => ChapterDataEditor.Validate();
    }
}
