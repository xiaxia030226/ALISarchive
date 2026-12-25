namespace SkyDeck
{
    // 保存区域、页面、最近交互项和提示。同文件中的波次数据也供界面读。
    internal enum ChapterPage
    {
        None,
        Pause,
        Map,
        Archive,
        Cores
    }

    internal enum ReturnPrompt { Closed, Cancel, Confirm, Leaving, Failed }

    internal sealed class ChapterModel
    {
        public Progress State { get; private set; }
        public int Area { get; private set; }
        public bool BridgeOn => State.BridgeOn;
        public readonly WaveModel Waves = new WaveModel();
        public readonly BossModel Boss;
        public readonly CombatBalance Balance;
        public readonly TrialRun trial = new TrialRun();
        public ChapterGuide Guide;
        public bool bugsPage;
        public bool ending;
        public string message;
        public float notice, holdReset, transition;
        public ChapterPage page;
        public ReturnPrompt returnPrompt;
        public DeviceModel near;

        public ChapterModel(CombatBalance balance, BossModel boss)
        {
            Balance = balance;
            Boss = boss;
        }

        public void Visit(int area) => Area = area;
        public void Bind(Progress progress) => State = progress;
        public void Enter(int area)
        {
            Area = area;
            ending = false;
            page = ChapterPage.None;
            returnPrompt = ReturnPrompt.Closed;
            near = null;
            notice = 0;
            transition = .38f;
        }

        public string Lock(DeviceModel station)
        {
            if (station.type == Device.Exit && Area == 0 && State.book != null && !State.book.registered)
                return "先到绿色终端按 F 登记";
            if (station.type == Device.Archive && !State.Clear(3)) return "先清除仓库的演习机";
            return State.LockReason(Area, station.type, station.id);
        }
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
