using UnityEngine;

namespace SkyDeck
{
    internal sealed class DeviceInteractionController
    {
        readonly PulseFX fx;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly ChapterModel chapter;
        Progress State => chapter.State;
        int Area => chapter.Area;
        readonly ChapterDevices devices;
        readonly ChipPanelController chips;
        readonly RoomController rooms;

        public DeviceInteractionController(PulseFX fx, BattleArena arena, PlayerModel combat,
            ChapterModel chapter, ChapterDevices devices, RoomController rooms, ChipPanelController chips)
        {
            this.fx = fx;
            this.arena = arena;
            this.combat = combat;
            this.chapter = chapter;
            this.devices = devices;
            this.chips = chips;
            this.rooms = rooms;
        }

        public void Use(DeviceModel s)
        {
            string reason = chapter.Lock(s);
            if (reason != null)
            {
                chapter.Tell(reason);
                return;
            }

            switch (s.type)
            {
                case Device.Exit:
                case Device.Lift:
                    if (s.type == Device.Lift)
                        State.lift = true;
                    rooms.Travel(s.id, Area);
                    return;
                case Device.Clinic:
                    combat.Health.hp = combat.MaxHealth;
                    State.checkpoint = Area;
                    chapter.Tell("维修完成，进度已保存。可以在暂停菜单返回这里。");
                    break;
                case Device.Archive:
                    combat.Reward("电磁脉冲", "清除弹幕并打击周围敌人", "E  释放");
                    State.gates |= 1 << 7;
                    chapter.Tell("获得供电模块，解锁 E 电磁脉冲！返回训练场，向东走。", 4);
                    break;
                case Device.Cache:
                    int previousCapacity = combat.loadout.Capacity;
                    int previousMax = combat.MaxHealth;
                    bool fit = combat.loadout.Collect(s.id);
                    if (arena.room.Annex)
                        State.secrets |= 1 << Area;
                    if (fit)
                    {
                        combat.Health.hp += combat.MaxHealth - previousMax;
                        combat.RefreshSkills();
                    }

                    if (combat.loadout.Capacity > previousCapacity)
                        chapter.Tell("芯片容量提升至 " + combat.loadout.Capacity, 4);
                    fx.OpenCache(s.Point);
                    combat.Reward(arena.Chapter.chips[s.id].title, arena.Chapter.chips.Effect(s.id) + (combat.loadout.Capacity > previousCapacity ? "   容量 +1" : ""), (fit ? "已装备" : "已收集") + "   Tab  管理");
                    break;
                case Device.Core:
                    State.dash = true;
                    combat.dash = 0;
                    combat.Health.hp = combat.MaxHealth;
                    combat.Reward("电磁冲刺", "冲刺可穿越屋顶电网", "空格  冲刺");
                    chapter.Tell("冲刺已强化！走南侧升降梯返回开发部，再去屋顶。", 5);
                    break;
                case Device.Console:
                    State.complete = true;
                    chapter.ending = arena.State.finished = true;
                    break;
                case Device.Barrier:
                    chapter.Tell(Area == 1 ? "需要安保中枢的冲刺核心" : Area == 3 ? "右键蓄满后射击裂纹隔板" : "靠近屏障使用 E 电磁脉冲");
                    return;
                default:
                    return;
            }

            fx.Sound(4);
            fx.Ring(s.Point + Vector3.up * .1f, 1.8f, PulseFX.Cyan);
            devices.RefreshDevices();
            chips.GrantRewards();
            arena.Chapter.Save();
            chapter.near = null;
        }
    }
}
