using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal enum ChapterPage
    {
        None,
        Pause,
        Map,
        Chips
    }

    internal sealed class ChapterFlow : IBattleMode
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly Encounters encounters;
        readonly BattleCamera camera;
        public ChapterFlow(DeckBattle scene, BattleArena arena, CombatSkills combat, Encounters encounters, BattleCamera camera)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.encounters = encounters;
            this.camera = camera;
            devices = new ChapterDevices(scene, arena, combat, text => Tell(text));
            waves = new ChapterWaves(arena, encounters);
            encounters.boss.StageChanged += stage => Tell(stage == 2 ? "第二阶段   /   增援抵达，避开冲撞！" : "第三阶段   /   旋转弹幕结束后瞄准核心！", 2);
        }

        readonly ChapterDevices devices;
        public readonly ChapterWaves waves;
        public Progress State => arena.Chapter.data;
        public int Area => arena.room.index;
        public SentinelBoss Boss => encounters.boss;
        public CombatBalance Balance => scene.balance;

        public readonly TrialRun trial = new TrialRun();
        public int chipPage;
        public string chipHint;
        public bool ending;
        public string message;
        public float notice, holdReset, transition;
        public ChapterPage page;
        public Station near;
        public bool BridgeOn => State.BridgeOn;

        public string Lock(Station station) => devices.Lock(station);
        public bool AllowSword => true;

        public void Move(Vector3 step) => devices.MoveInRoom(step);
        public void Pulse() => devices.PowerNearby();
        public float ShotDistance(Vector3 origin, Vector3 direction, bool strong) => devices.ShotDistance(origin, direction, strong);
        void Tell(string s, float duration = 2.7f)
        {
            message = s;
            notice = duration;
        }

        public void Begin()
        {
            arena.Chapter.Load();
            if (!arena.Chapter.chips)
                arena.Chapter.chips = ScriptableObject.CreateInstance<ChipCatalog>();
            ChipProgression.Grant(State);
            BindLoadout();
            arena.started = true;
            scene.StartCoroutine(Travel(State.checkpoint, -1));
        }

        IEnumerator Travel(int target, int from)
        {
            arena.loading = true;
            trial.Stop();
            arena.EmptyArena();
            combat.ResetCombat(from < 0);
            yield return SectorLoader.Load(arena, target);
            if (!State.Has(target, State.visited))
                combat.arrival = 2.6f;
            State.visited |= 1 << target;
            arena.finished = arena.paused = ending = false;
            page = ChapterPage.None;
            near = null;
            notice = 0;
            combat.ResetTimers(from < 0);
            combat.immune = 1.3f;
            transition = .38f;
            Vector3 p = new Vector3(-4, 0, 0);
            foreach (var s in arena.room.stations)
            {
                if (from == -1 && s.type == Device.Clinic)
                    p = s.Point + Vector3.right * 1.9f;
                if ((s.type == Device.Exit || s.type == Device.Lift) &&
                    (s.id == from || target == Sector.Trial && from < 0))
                    p = s.Point - Flat(s.Point).normalized * 2.25f;
            }

            scene.player.transform.position = p;
            scene.player.transform.rotation = Quaternion.Euler(0, 145, 0);
            combat.look = scene.player.transform.forward;
            scene.player.ResetPose();
            camera.Reset(1.5f);
            devices.RefreshDevices();
            waves.Enter();
            if (target == Sector.Trial)
            {
                trial.Start(arena.elapsed);
                Tell("限时清除三波敌人！西侧出口随时可返回维修站。", 4);
            }
            if (target == 0 && !State.dash)
                Tell("通讯中断了……勇者出发！先去东侧的屋顶。", 4);
            if (target == 1 && State.dash && !State.GridOpen)
                Tell("向北冲刺，穿越青色电网。", 4);
            if (target == 6 && !State.won)
                Tell("安保系统失控！红线出现时向侧面移动。", 3);
            if (target == 2 && !State.Clear(2))
                Tell("警报来自南侧仓库。要先清除失控的训练机。", 4);
            if (target == 3 && !combat.CanPulse)
                Tell("供电模块就在东边！发光的隔板也许能用蓄力炮击碎。", 4);
            if (target == 4 && !BridgeOn)
                Tell("射击两枚金色开关恢复通行。电磁脉冲能打开北侧屏障。", 4);
            if (target == 7 && !State.complete)
                Tell("绕过喷泉，前往东侧通讯台发送信号。", 4);
            GrantRewards();
            if (target == 5)
                Tell((State.TrialWon ? "南侧橙色门可重复挑战。" : "南侧橙色门限时挑战，首胜扩容并获得勇者之心。")
                    + (notice > 0 ? "  " + message : "  绿色终端可维修存档。"), 5);
            arena.Chapter.Save();
            arena.loading = false;
        }

        public bool HandleInput()
        {
            if (arena.loading)
                return true;
            if (arena.finished)
            {
                Cursor.visible = true;
                if (Area == Sector.Trial)
                {
                    if (Input.GetKeyDown(KeyCode.R)) scene.StartCoroutine(Travel(Sector.Trial, -1));
                    else if (Input.GetKeyDown(KeyCode.F)) scene.StartCoroutine(Travel(5, -1));
                    return true;
                }
                if (ending && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.F)))
                {
                    arena.finished = ending = false;
                    scene.player.ResetPose();
                }
                else if (Input.GetKeyDown(KeyCode.R))
                    scene.StartCoroutine(Travel(State.checkpoint, -1));
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Tab)) chipHint = null;
            if (Input.GetKeyDown(KeyCode.Escape))
                page = page == ChapterPage.None ? ChapterPage.Pause : ChapterPage.None;
            else if (Input.GetKeyDown(KeyCode.M))
                page = page == ChapterPage.Map ? ChapterPage.None : ChapterPage.Map;
            else if (Input.GetKeyDown(KeyCode.Tab))
                page = page == ChapterPage.Chips ? ChapterPage.None : ChapterPage.Chips;
            arena.paused = page != ChapterPage.None;
            if (arena.paused)
            {
                Cursor.visible = true;
                if (page == ChapterPage.Chips) ChipInput();
                if (page == ChapterPage.Pause && Input.GetKeyDown(KeyCode.R))
                    scene.StartCoroutine(Travel(State.checkpoint, -1));
                if (page == ChapterPage.Pause && Input.GetKey(KeyCode.N))
                {
                    holdReset += Time.unscaledDeltaTime;
                    if (holdReset >= 2)
                    {
                        arena.Chapter.data = new Progress();
                        BindLoadout();
                        arena.kills = 0;
                        arena.elapsed = 0;
                        holdReset = 0;
                        scene.StartCoroutine(Travel(0, -1));
                    }
                }
                else
                    holdReset = 0;
                return true;
            }

            holdReset = 0;
            if (!combat.CanCharge && Input.GetMouseButton(1))
                Tell("在教学楼屋顶完成战斗，解锁蓄力贯穿炮。", 1.5f);
            if (!combat.CanPulse && Input.GetKeyDown(KeyCode.E))
                Tell("在物资仓库找回供电模块，解锁电磁脉冲。");
            if (combat.Casting)
                return false;
            if (Input.GetKeyDown(KeyCode.F) && near != null && near.model.gameObject.activeSelf)
            {
                Use(near);
                return true;
            }

            return false;
        }

        void BindLoadout()
        {
            combat.BindLoadout(new ChipLoadout(State, arena.Chapter.chips));
        }

        void GrantRewards()
        {
            int added = ChipProgression.Grant(State);
            if (added == 0) return;
            string names = "";
            for (int i = 5; i < ChipCatalog.Count; i++)
                if (State.Has(i, added)) names += (names.Length > 0 ? "、" : "") + arena.Chapter.chips[i].title;
            Tell("获得 " + names + "   ·   Tab 装备", 4);
        }

        void ChipInput()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                chipPage = (chipPage + 2) % 3;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                chipPage = (chipPage + 1) % 3;
            for (int i = 0; i < 5; i++)
            {
                if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) continue;
                int id = chipPage * 5 + i;
                if (!combat.loadout.Toggle(id))
                {
                    chipHint = State.Has(id, State.found) ? "容量不足，请先卸下其他芯片" : "获取条件  ·  " + ChipProgression.Sources[id];
                    scene.fx.Sound(2);
                    return;
                }
                CommitEquipment(arena.Chapter.chips[id].title + (State.Using(id) ? " 已装备" : " 已卸下"));
            }
            for (int i = 0; i < ChipProgression.Presets.Length; i++)
            {
                if (!Input.GetKeyDown((KeyCode)((int)KeyCode.F1 + i))) continue;
                if (!combat.loadout.TryPreset(ChipProgression.Presets[i]))
                {
                    chipHint = "需要完整芯片与足够容量，原搭配已保留";
                    scene.fx.Sound(2);
                    return;
                }
                CommitEquipment("已切换至 " + ChipProgression.Styles[i] + " 搭配");
            }
        }

        void CommitEquipment(string hint)
        {
            combat.hp = Min(combat.hp, combat.MaxHealth);
            chipHint = hint;
            combat.RefreshSkills();
            scene.fx.Sound(3);
            arena.Chapter.Save();
        }

        void Use(Station s)
        {
            string reason = Lock(s);
            if (reason != null)
            {
                Tell(reason);
                return;
            }

            switch (s.type)
            {
                case Device.Exit:
                case Device.Lift:
                    if (s.type == Device.Lift)
                        State.lift = true;
                    scene.StartCoroutine(Travel(s.id, Area));
                    return;
                case Device.Clinic:
                    combat.hp = combat.MaxHealth;
                    State.checkpoint = Area;
                    Tell("维修完成，进度已保存。可以在暂停菜单返回这里。");
                    break;
                case Device.Archive:
                    combat.Reward("电磁脉冲", "清除弹幕并打击周围敌人", "E  释放");
                    State.gates |= 1 << 7;
                    Tell("获得供电模块，解锁 E 电磁脉冲！返回训练场，向东走。", 4);
                    break;
                case Device.Cache:
                    int previousCapacity = combat.loadout.Capacity;
                    int previousMax = combat.MaxHealth;
                    bool fit = combat.loadout.Collect(s.id);
                    if (arena.room.Annex)
                        State.secrets |= 1 << Area;
                    if (fit)
                    {
                        combat.hp += combat.MaxHealth - previousMax;
                        combat.RefreshSkills();
                    }

                    if (combat.loadout.Capacity > previousCapacity)
                        Tell("芯片容量提升至 " + combat.loadout.Capacity, 4);
                    scene.fx.OpenCache(s.Point);
                    combat.Reward(arena.Chapter.chips[s.id].title, arena.Chapter.chips.Effect(s.id) + (combat.loadout.Capacity > previousCapacity ? "   容量 +1" : ""), (fit ? "已装备" : "已收集") + "   Tab  管理");
                    break;
                case Device.Core:
                    State.dash = true;
                    combat.dash = 0;
                    combat.hp = combat.MaxHealth;
                    combat.Reward("电磁冲刺", "冲刺可穿越屋顶电网", "空格  冲刺");
                    Tell("冲刺已强化！走南侧升降梯返回开发部，再去屋顶。", 5);
                    break;
                case Device.Console:
                    State.complete = true;
                    ending = arena.finished = true;
                    break;
                case Device.Barrier:
                    Tell(Area == 1 ? "需要安保中枢的冲刺核心" : Area == 3 ? "右键蓄满后射击裂纹隔板" : "靠近屏障使用 E 电磁脉冲");
                    return;
                default:
                    return;
            }

            scene.fx.Sound(4);
            scene.fx.Ring(s.Point + Vector3.up * .1f, 1.8f, PulseFX.Cyan);
            devices.RefreshDevices();
            GrantRewards();
            arena.Chapter.Save();
            near = null;
        }

        public void Tick(float dt)
        {
            notice -= dt;
            transition -= dt;
            near = null;
            float best = 1.92f;
            foreach (var s in arena.room.stations)
            {
                if (!s.model.gameObject.activeSelf)
                    continue;
                float d = Vector3.Distance(arena.Pos, s.Point);
                if (s.type == Device.Beam)
                {
                    encounters.UpdateBeam(s);
                    continue;
                }

                if (s.type == Device.Switch)
                    continue;
                if (d < best)
                {
                    near = s;
                    best = d;
                }
            }

            if (trial.Tick(arena.elapsed))
            {
                arena.finished = true;
                return;
            }
            encounters.Tick(dt);
            if (arena.finished || trial.Completed || !waves.JustCleared(dt))
                return;
            if (Area == Sector.Trial)
            {
                trial.Win();
                combat.Reward("挑战完成", State.Has(ChipCatalog.Heart, State.found)
                    ? "三波敌人已全灭" : "芯片容量 +1", "西侧门返回");
            }
            else if (Area == 6)
            {
                State.won = true;
                Tell("安保机停止运转。到场地中央领取冲刺核心。", 5);
            }
            else if (Area == 1)
                combat.Reward("蓄力贯穿炮", "黄标贯穿，满蓄闪光时松开可增伤", "按住右键");
            else if (waves.Groups > 0)
                Tell("本区安全  ·  通行限制解除");
            GrantRewards();
            devices.RefreshDevices();
            arena.Chapter.Save();
            if (waves.Groups > 0)
                scene.fx.Sound(4);
        }
    }
}
