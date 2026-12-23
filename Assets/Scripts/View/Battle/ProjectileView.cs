using UnityEngine;

namespace SkyDeck
{
    // 只移动或回收弹体外观，位置计算在弹体模型里。
    internal sealed class ProjectileView
    {
        readonly Transform visual;

        public ProjectileView(GameObject template, Vector3 start)
        {
            visual = Object.Instantiate(template, start, Quaternion.identity).transform;
            visual.gameObject.SetActive(true);
        }

        public void MoveTo(Vector3 position) => visual.position = position;
        public void Remove() => Object.Destroy(visual.gameObject);
    }
}
