namespace SkyDeck
{
    // 将挑战状态连接到章节提示、超时检查和胜利反馈。
    internal sealed class ChallengeController
    {
        readonly ChapterModel chapter;
        readonly PlayerModel player;

        public ChallengeController(ChapterModel chapter, PlayerModel player)
        {
            this.chapter = chapter;
            this.player = player;
        }

        public void Enter(int area, float elapsed)
        {
            if (area != Sector.Trial) return;
            chapter.trial.Start(elapsed);
            chapter.Tell("限时清除三波敌人！西侧出口随时可返回维修站。", 4);
        }

        // Expiration precedes enemy updates and clearing, even on the last frame.
        public bool Expired(float elapsed) => chapter.trial.Tick(elapsed);

        public void Complete(CoreRuntime cores)
        {
            chapter.trial.Win();
            cores.EndTrial();
            player.Reward("挑战完成", "全局 BUG · 延迟重演已收录", "西侧门返回");
        }
    }
}
