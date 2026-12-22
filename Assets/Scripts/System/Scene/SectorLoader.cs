using System.Collections;
using UnityEngine.SceneManagement;

namespace SkyDeck
{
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
            foreach (var root in SceneManager.GetSceneByPath(Sector.Path(target)).GetRootGameObjects())
                if (root.TryGetComponent<Sector>(out arena.RoomView))
                    break;
            if (!arena.RoomView || arena.RoomView.index != target)
                throw new System.InvalidOperationException("Invalid sector: " + Sector.Path(target));
            arena.room = arena.RoomView.Bind();
        }
    }
}
