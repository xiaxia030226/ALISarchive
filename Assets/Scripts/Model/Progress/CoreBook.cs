using System;

namespace SkyDeck
{
    internal enum Trigger { Shot, Charge, Roll, Evade, Kill, Pulse }

    [Serializable]
    public sealed class CoreBook
    {
        public int version, known, hand, bugs, read, scene, line;
        public int[] triggers, slots;
        public bool registered, sampled, tested, mapFound;
        public int lesson;
        public static readonly string[] Names = { "空位", "爆破", "维修", "拦截" };
        public static readonly string[] Events = { "普攻命中", "蓄力命中", "翻滚起步", "极限闪避", "直接击破", "释放 E" };
        public static readonly string[] Locations = { "命中点", "首个目标", "起步点", "起步点", "击破位置", "自身位置" };
        public static readonly float[] Cooldown = { 0, 1.2f, 6, 2 };
        public bool Knows(int n) => n >= 1 && n <= 3 && (known & 1 << n) != 0;
        public bool Seen(int id) => (read & 1 << id) != 0;
        public void Learn(int core, bool select)
        {
            known |= 1 << core;
            if (select) hand = core;
        }

        public void Initialize(Progress p)
        {
            if (version == 0)
            {
                version = 1;
                // Legacy progress only unlocks systems that the player has already passed.
                int through = p.complete ? 24 : p.dash ? 20 : p.won ? 19 : p.Clear(4) ? 13 :
                    p.HasPower ? 10 : p.Clear(3) ? 9 : p.Clear(2) ? 7 : p.Clear(1) ? 5 :
                    p.Has(1, p.visited) ? 3 : 0;
                read |= (1 << (through + 1)) - 2;
                if (p.TrialWon) read |= (1 << 26) | (1 << 27);
                if (p.Has(1, p.found)) read |= 1 << 25;
                registered = through >= 3;
                sampled = through >= 7;
                tested = through >= 12;
                if (sampled) { Learn(1, true); Learn(2, false); }
                if (through >= 9) Learn(3, false);
            }
            if (scene < 0 || scene > 27) scene = line = 0;
            if (lesson != 6 && lesson != 8 && lesson != 11 && lesson != 13) lesson = 0;
            if (triggers == null || triggers.Length != 3 || Array.Exists(triggers, t => t < 0 || t > 5)
                || triggers[0] == triggers[1] || triggers[1] == triggers[2] || triggers[0] == triggers[2])
                triggers = new[] { 0, 1, 2 };
            if (slots == null || slots.Length != 3) slots = new int[3];
            for (int i = 0; i < 3; i++)
                if (!Knows(slots[i]) || Array.IndexOf(slots, slots[i]) < i) slots[i] = 0;
            if (!Knows(hand)) hand = 0;
            bugs &= (tested ? 1 : 0) | (p.TrialWon ? 2 : 0);
        }

        public void Install(int i)
        {
            if (!Knows(hand)) return;
            int old = Array.IndexOf(slots, hand);
            if (old >= 0) slots[old] = 0;
            slots[i] = hand;
        }

        public void SetTrigger(int i, int next)
        {
            int other = Array.IndexOf(triggers, next);
            if (other >= 0) triggers[other] = triggers[i];
            triggers[i] = next;
        }
    }
}
