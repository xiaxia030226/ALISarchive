namespace SkyDeck
{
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

        public void Complete()
        {
            chapter.trial.Win();
            player.Reward("挑战完成", chapter.State.Has(ChipCatalog.Heart, chapter.State.found)
                ? "三波敌人已全灭" : "芯片容量 +1", "西侧门返回");
        }
    }
}
