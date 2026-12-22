namespace SkyDeck
{
    internal enum ChapterPage
    {
        None,
        Pause,
        Map,
        Chips
    }

    internal sealed class ChapterModel
    {
        public Progress State { get; private set; }
        public int Area { get; private set; }
        public bool BridgeOn => State.BridgeOn;
        public readonly WaveModel Waves = new WaveModel();
        public readonly BossModel Boss;
        public readonly CombatBalance Balance;
        public readonly TrialRun trial = new TrialRun();
        public int chipPage;
        public string chipHint;
        public bool ending;
        public string message;
        public float notice, holdReset, transition;
        public ChapterPage page;
        public DeviceModel near;

        public ChapterModel(CombatBalance balance, BossModel boss)
        {
            Balance = balance;
            Boss = boss;
        }

        public void Bind(Progress progress) => State = progress;
        public void Enter(int area)
        {
            Area = area;
            ending = false;
            page = ChapterPage.None;
            near = null;
            notice = 0;
            transition = .38f;
        }

        public string Lock(DeviceModel station) => State.LockReason(Area, station.type, station.id);
        public void Tell(string s, float duration = 2.7f)
        {
            message = s;
            notice = duration;
        }
    }

    internal sealed class WaveModel
    {
        public int Batch, Groups;
        public float Delay;
    }
}
