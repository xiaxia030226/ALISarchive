using static SkyDeck.ChipCatalog;

namespace SkyDeck
{
    // 按历史事实补发奖励，提供来源说明和预设组合。
    // Keep the first five bits reserved for the original cache pickups.
    internal static class ChipProgression
    {
        public static readonly string[] Sources = {
            "晴空训练场宝箱", "物资仓库宝箱", "空中连廊宝箱", "维修站宝箱", "教学楼屋顶宝箱",
            "清理教学楼屋顶", "清理晴空训练场", "清理物资仓库", "清理空中连廊", "打开一个隐藏区宝箱",
            "取得供电模块", "到达维修站", "打开两个隐藏区宝箱", "清理教学楼屋顶", "限时挑战首胜"
        };
        public static readonly string[] Styles = { "狙击", "连射", "召唤", "闪避" };
        public static readonly int[][] Presets = {
            new[]{ Charge, Reload, Overload, Glass },
            new[]{ Rounds, Split, Arc },
            new[]{ Drone, Recycle, Shield },
            new[]{ Dash, Echo, Heart, Shield }
        };

        // Idempotent on load, including v0.2 saves. Never replace the player's equipped set.
        public static int Grant(Progress p)
        {
            // 按进度补发后仅返回新增编号，重复读档不会重复显示已有奖励。
            int old = p.found;
            if (p.Clear(1)) p.found |= (1 << Split) | (1 << Reload);
            if (p.Clear(2)) p.found |= 1 << Arc;
            if (p.Clear(3)) p.found |= 1 << Overload;
            if (p.Clear(4)) p.found |= 1 << Drone;
            if (p.secrets != 0) p.found |= 1 << Echo;
            if (p.HasPower) p.found |= 1 << Recycle;
            if (p.Has(5, p.visited)) p.found |= 1 << Shield;
            if (p.Count(p.secrets) >= 2) p.found |= 1 << Glass;
            if (p.TrialWon) p.found |= 1 << Heart;
            return p.found & ~old;
        }
    }
}
