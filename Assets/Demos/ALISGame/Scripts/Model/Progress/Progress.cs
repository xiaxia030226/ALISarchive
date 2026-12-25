using System;

namespace SkyDeck
{
    // 长期记录和门锁规则。位编号关联区域、芯片和电源。
    [Serializable]
    public sealed class Progress
    {
        public CoreBook book;
        public int campusVersion, energy, tips, pendingPage;
        public int visited, cleared, found, equipped, gates, checkpoint, secrets;
        public bool won, dash, lift, complete;
        public bool Has(int bit, int mask) => (mask & (1 << bit)) != 0;
        public bool Clear(int area) => Has(area, cleared);
        public bool Using(int chip) => Has(chip, equipped);
        public int Count(int mask)
        {
            int n = 0;
            for (int i = 0; i < ChipCatalog.Count; i++)
                if (Has(i, mask))
                    n++;
            return n;
        }

        public bool TrialWon => Clear(Sector.Trial);
        public int Expansions => Math.Min(2, Count(secrets)) + (TrialWon ? 1 : 0);
        public bool HasPower => Has(7, gates);
        public bool GridOpen => Has(1, gates);
        public bool BridgeOn => Has(5, gates) && Has(6, gates);

        // 只返回首个未满足条件，特殊路线优先于通用的清场要求。
        public string LockReason(int area, Device type, int destination)
        {
            if (type == Device.Lift && !dash)
                return "先领取冲刺核心";
            if (type != Device.Exit)
                return null;
            if (area == Sector.Trial && destination == 5) return null;
            if (area == 6 && !won)
                return "安保封锁中";
            if (area == 2 && destination == 4 && !HasPower)
                return "先去南侧仓库取供电模块";
            if (area == 4 && destination == 5 && !BridgeOn)
                return "射击两枚黄色开关";
            if (destination == 7 && (!dash || !GridOpen))
                return "需要穿越电网";
            if ((destination > area || area == 3) && !Clear(area))
                return "清除本区敌人";
            return null;
        }
    }
}
