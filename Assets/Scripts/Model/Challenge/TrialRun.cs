using UnityEngine;

namespace SkyDeck
{
    // 记录本轮截止时刻、剩余时间、超时和已完成状态。
    // elapsed advances only on active frames. Slow motion does not extend the trial.
    internal sealed class TrialRun
    {
        public const int Limit = 90;
        float deadline;
        public float Remaining { get; private set; }
        public bool Running { get; private set; }
        public bool Expired { get; private set; }
        public bool Completed { get; private set; }

        public void Start(float elapsed)
        {
            Stop();
            Running = true;
            Remaining = Limit;
            // 以累计玩法用时为基准，战斗减速不会延长挑战，菜单暂停则冻结。
            deadline = elapsed + Limit;
        }

        public void Stop() => Running = Expired = Completed = false;

        public bool Tick(float elapsed)
        {
            if (!Running) return false;
            Remaining = Mathf.Max(0, deadline - elapsed);
            if (Remaining > 0) return false;
            Expired = true;
            Running = false;
            return true;
        }

        public void Win()
        {
            Running = false;
            Completed = true;
        }
    }
}
