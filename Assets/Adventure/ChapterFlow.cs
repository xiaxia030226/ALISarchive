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
            BindLoadout();
            arena.started = true;
            scene.StartCoroutine(Travel(State.checkpoint, -1));
        }

        IEnumerator Travel(int target, int from)
        {
            arena.loading = true;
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
                if (from >= 0 && ((s.type == Device.Exit && s.id == from) || (s.type == Device.Lift && s.id == from)))
                    p = s.Point - Flat(s.Point).normalized * 2.25f;
            }

            scene.player.transform.position = p;
            scene.player.transform.rotation = Quaternion.Euler(0, 145, 0);
            combat.look = scene.player.transform.forward;
            scene.player.ResetPose();
            camera.Reset(1.5f);
            devices.RefreshDevices();
            waves.Enter();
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
            if (target == 5 && !State.won)
                Tell("前方是安保中枢。靠近绿色终端按 F 维修存档。", 4);
            if (target == 7 && !State.complete)
                Tell("绕过喷泉，前往东侧通讯台发送信号。", 4);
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
                if (ending && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.F)))
                {
                    arena.finished = ending = false;
                    scene.player.ResetPose();
                }
                else if (Input.GetKeyDown(KeyCode.R))
                    scene.StartCoroutine(Travel(State.checkpoint, -1));
                return true;
            }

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
                if (page == ChapterPage.Chips)
                    for (int i = 0; i < ChipCatalog.Count; i++)
                        if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                            Toggle(i);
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

        void Toggle(int i)
        {
            if (!State.Has(i, State.found))
                return;
            if (!combat.loadout.Toggle(i))
            {
                scene.fx.Sound(2);
                return;
            }

            combat.hp = Min(combat.hp, combat.MaxHealth);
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
                    int previousMax = combat.MaxHealth;
                    bool fit = combat.loadout.Collect(s.id);
                    if (arena.room.Annex)
                        State.secrets |= 1 << Area;
                    if (fit)
                    {
                        combat.hp += combat.MaxHealth - previousMax;
                        combat.RefreshSkills();
                    }

                    scene.fx.OpenCache(s.Point);
                    combat.Reward(arena.Chapter.chips[s.id].title, arena.Chapter.chips.Effect(s.id), (fit ? "已装备" : "已收集") + "   Tab  管理");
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

            encounters.Tick(dt);
            if (arena.finished || !waves.JustCleared(dt))
                return;
            if (Area == 6)
            {
                State.won = true;
                Tell("安保机停止运转。到场地中央领取冲刺核心。", 5);
            }
            else if (Area == 1)
                combat.Reward("蓄力贯穿炮", "黄标贯穿，满蓄闪光时松开可增伤", "按住右键");
            else if (waves.Groups > 0)
                Tell("本区安全  ·  通行限制解除");
            devices.RefreshDevices();
            arena.Chapter.Save();
            if (waves.Groups > 0)
                scene.fx.Sound(4);
        }
    }
}
