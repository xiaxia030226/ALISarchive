using System.Collections;
using UnityEngine.SceneManagement;

namespace SkyDeck
{
    // 在入口场景之外卸载和加载区域场景，确认编号，生成房间模型。
    internal static class SectorLoader
    {
        public static IEnumerator Load(BattleArena arena, int target)
        {
            if (arena.RoomView)
                yield return SceneManager.UnloadSceneAsync(arena.RoomView.gameObject.scene);
#if UNITY_EDITOR
            if (SceneUtility.GetBuildIndexByScenePath(Sector.Path(target)) < 0)
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Sector.Path(target), new LoadSceneParameters(LoadSceneMode.Additive));
            else
#endif
                yield return SceneManager.LoadSceneAsync(Sector.Path(target), LoadSceneMode.Additive);
            // 必须等叠加加载完成后再绑定新区域，避免读取上个房间的机关。
            foreach (var root in SceneManager.GetSceneByPath(Sector.Path(target)).GetRootGameObjects())
                if (root.TryGetComponent<Sector>(out arena.RoomView))
                    break;
            if (!arena.RoomView || arena.RoomView.index != target)
                throw new System.InvalidOperationException("Invalid sector: " + Sector.Path(target));
            arena.room = arena.RoomView.Bind();
        }
    }
}
