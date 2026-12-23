using System;
using UnityEngine;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    [Serializable] internal sealed class DialogueLine
    {
        public string name, text;
        public int row, col;
    }
    [Serializable] internal sealed class DialogueScene
    {
        public string id, title, area;
        public DialogueLine[] lines;
    }
    [Serializable] internal sealed class DialogueData { public DialogueScene[] scenes; }

    // Numbered scenes match the review script. A/B/C occupy 25/26/27.
    internal sealed class ChapterGuide
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly ChapterModel chapter;
        readonly PlayerModel player;
        readonly DialogueScene[] script;
        public ChapterGuide(DeckBattle scene, BattleArena arena, ChapterModel chapter, PlayerModel player)
        {
            this.scene = scene;
            this.arena = arena;
            this.chapter = chapter;
            this.player = player;
            script = JsonUtility.FromJson<DialogueData>(Resources.Load<TextAsset>("Chapter/Dialogue").text).scenes;
        }
        int Area => chapter.Area;
        Progress State => chapter.State;
        CoreRuntime Cores => arena.Cores;
        CoreBook B => State.book;
        int reviewId, reviewLine;
        public int Id => reviewId > 0 ? reviewId : B.scene;
        public DialogueScene Scene(int n) => script[n - 1];
        public void Review(int n)
        {
            if (!B.Seen(n)) return;
            reviewId = n;
            reviewLine = scroll = 0;
            history = false;
        }
        public bool Playing => Id != 0;
        public DialogueScene Current => script[Id - 1];
        public int Index => reviewId > 0 ? reviewLine : B.line;
        public bool history;
        public int scroll;
        public bool ready, practice, pendingA;
        public int wait;
        public Vector3 line, target;
        public Vector3[] marks;
        float feedback;
        public bool Testing => wait == 11 && !B.tested;
        public bool Sampling => wait == 6 && !B.sampled;
        public bool TrialReady => Area == Sector.Trial && !ready && !chapter.trial.Completed;
        public bool BlockFire { get; private set; }
        int LessonArea => B.lesson == 6 ? 2 : B.lesson == 8 ? 3 : B.lesson > 0 ? 4 : -1;
        public int RestoreLesson => Area == LessonArea && !State.Clear(Area) ? B.lesson : 0;
        public int ResumeRoom => Playing ? (Id >= 26 ? Sector.Trial : Mathf.Max(0, Array.IndexOf(Sector.Titles, Current.area))) :
            LessonArea >= 0 && !State.Clear(LessonArea) ? LessonArea : State.checkpoint;

        public void Play(int id)
        {
            if (Playing || B.Seen(id)) return;
            B.scene = id;
            B.line = 0;
            history = false;
            scroll = 0;
            arena.Chapter.Save();
        }
        public void Enter(int from)
        {
            ready = practice = history = false;
            pendingA = Area == 3 && B.mapFound && !B.Seen(25);
            wait = scroll = 0;
            line = Vector3.zero;
            marks = null;
            feedback = 0;
            Cores.Enter(Area == Sector.Trial, from < 0);
            B.lesson = RestoreLesson;
            if (B.lesson == 6 && !B.sampled) Cores.Drop(1, arena.Pos + Vector3.right);
            if (Playing) B.line = Mathf.Clamp(B.line, 0, Current.lines.Length - 1);
            targetMask = 0;
            demoTime = 0;
            if (Playing)
            {
                if (Id == 27) { ready = true; chapter.trial.Win(); }
                return;
            }
            switch (Area)
            {
                case 0: Play(State.dash ? 20 : 1); break;
                case 1: Play(State.dash ? 21 : 4); break;
                case 2: if (State.HasPower) chapter.Tell("连廊已通电，向东走。"); break;
                case 3:
                    if (State.Clear(3) && !State.HasPower)
                        Cores.Drop(3, new Vector3(5, 0, 0));
                    break;
                case 5: Play(14); break;
                case 6: if (!State.won) Play(17); break;
                case 7: Play(22); break;
                case Sector.Trial: Play(26); break;
            }
        }

        public void CloseInputs()
        {
            BlockFire = Input.GetMouseButton(0);
            if (!Input.GetMouseButton(1))
            {
                player.Weapon.charge = player.Weapon.fullAge = 0;
                scene.orb.gameObject.SetActive(false);
            }
        }
        public bool HandleDialogue(in GameInput frame)
        {
            if (!Playing) return false;
            Cursor.visible = true;
            if (history)
            {
                scroll = Mathf.Clamp(scroll - Math.Sign(frame.Scroll), 0, Mathf.Max(0, Index - 5));
                if (frame.Pause || frame.Confirm || Input.GetKeyDown(KeyCode.H) || Input.GetMouseButtonDown(0))
                    history = false;
                return true;
            }
            if (Input.GetKeyDown(KeyCode.H)) { history = true; return true; }
            if (!frame.Pause && !frame.Confirm && !Input.GetKeyDown(KeyCode.Space) && !Input.GetMouseButtonDown(0)) return true;
            if (reviewId > 0)
            {
                if (frame.Pause || ++reviewLine >= Current.lines.Length)
                {
                    reviewId = 0;
                    CloseInputs();
                }
                return true;
            }
            if (!frame.Pause && ++B.line < Current.lines.Length)
            {
                arena.Chapter.Save();
                return true;
            }
            int done = Id;
            B.read |= 1 << done;
            B.scene = B.line = 0;
            CloseInputs();
            switch (done)
            {
                case 1: case 2: case 14: case 17: case 23: Play(done + 1); break;
                case 3: chapter.Tell("靠近绿色终端按 F 登记，再从东门出发。", 6); break;
                case 4:
                    if (arena.enemies.Count > 0)
                        scene.fx.Ray(arena.enemies[0].Position, arena.Pos + Vector3.up * .7f, .065f, PulseFX.Coral, .9f);
                    chapter.Tell("WASD 移动  ·  左键射击  ·  空格翻滚  ·  满能量按 Q", 6); break;
                case 5: chapter.Tell("右键蓄至黄标后松开，试试贯穿两块金靶。", 5); break;
                case 7: chapter.Tell("3 装到翻滚，2 移至蓄力。Tab 自由调整，穿过黄线继续。", 6); break;
                case 9: chapter.Tell("残骸旁 R 撑盾，或等电弧消失后通过。", 5); break;
                case 10:
                    for (int i = -2; i <= 2; i++)
                        arena.Shoot(arena.Pos + new Vector3(-3, .85f, i * .6f), Vector3.left * 1.6f);
                    chapter.Tell("按 E 清弹，向西返回训练场。", 5);
                    break;
                case 12: chapter.Tell("Tab → 全局 BUG，默认关闭。黄线外进入下一波。", 5); break;
                case 13: chapter.Tell("点亮两枚黄开关。中央 F 借用炮塔，越线继续。", 5); break;
                case 16: chapter.Tell("F  进入中枢   ·   重复指令 " + (Cores.Double ? "开启" : "关闭"), 6); break;
                case 24: chapter.ending = arena.State.finished = true; break;
            }
            arena.Chapter.Save();
            return true;
        }

        void BeforeInput()
        {
            if (!Input.GetMouseButton(0)) BlockFire = false;
        }

        public void AfterDevice(DeviceModel s)
        {
            if (s.type == Device.Clinic && Area == 0) B.registered = true;
            if (s.type == Device.Archive) Play(10);
            if (s.type == Device.Console) Play(23);
            if (s.type == Device.Cache && Area == 3)
            {
                pendingA = true;
                B.mapFound = true;
            }
        }

        public bool CanPick => Cores.Nearest(false) != null &&
            (Sampling || arena.enemies.Count > 0 || chapter.near == null || chapter.near.type == Device.Barrier);
        public bool Priority => Sampling || Testing || TrialReady || CanPick || Cores.CanHack || Arcade >= 0;
        public int Arcade
        {
            get
            {
                if (Area != 0 || chapter.near != null || arena.Pos.z < 2.6f) return -1;
                int index = Mathf.RoundToInt((arena.Pos.x + 6) / 1.45f);
                return index >= 0 && index < 3 ? index : -1;
            }
        }

        public bool Actions(in GameInput frame)
        {
            BeforeInput();
            if (TrialReady)
            {
                if (!frame.Use) return false;
                ready = true;
                return true;
            }
            for (int i = 0; i < 3; i++)
            {
                if (!frame.Slot(i) || !B.sampled || B.hand == 0) continue;
                B.Install(i);
                chapter.Tell(CoreBook.Names[B.hand] + "  →  " + CoreBook.Events[B.triggers[i]], 1.2f);
                arena.Chapter.Save();
            }
            var hull = Cores.Nearest(true);
            if (frame.Retry && hull != null)
            {
                hull.charged = false;
                Cores.shield = 8;
                scene.fx.Ring(hull.point, 3, PulseFX.Cyan);
                chapter.Tell("残余屏障已启动  ·  8 秒内通过电弧");
            }
            if (Testing && (frame.Use || !BlockFire && Input.GetMouseButtonDown(0)))
            {
                B.tested = true;
                feedback = 1.1f;
                CloseInputs();
                marks = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    marks[i] = target + Vector3.right * ((i - 1.5f) * .4f);
                    scene.fx.Ray(i < 2 ? scene.player.Muzzle : target + Vector3.right * 3, marks[i], .08f,
                        i < 2 ? PulseFX.Cyan : PulseFX.Coral, .45f);
                }
                scene.fx.Sound(0);
                arena.Chapter.Save();
                return true;
            }
            if (!frame.Use) return false;
            if (CanPick)
            {
                var item = Cores.Nearest(false);
                item.taken = true;
                B.Learn(item.core, true);
                scene.fx.Sound(4);
                chapter.Tell("已拆卸 " + CoreBook.Names[item.core] + "   /   1 · 2 · 3 安装到事件");
                if (Sampling)
                {
                    B.sampled = true;
                    Play(7);
                }
                arena.Chapter.Save();
                return Playing;
            }
            if (Arcade >= 0)
            {
                chapter.Tell(Arcade == 0 ? "标题画面启动成功。  ·  暂无开始按钮" :
                    Arcade == 1 ? "感谢游玩！  ·  本作仅含片尾" : "已成功退出游戏。  ·  爱丽丝修复版");
                return true;
            }
            if (Cores.CanHack)
            {
                Cores.escort = true;
                chapter.Tell("本桥炮塔已加入护送，离开连廊后归还。");
                return true;
            }
            if (Sampling) return true;
            return false;
        }

        public bool UsingScrap(in GameInput frame) => frame.Use && CanPick;
        public bool BetweenWaves(float dt)
        {
            if (arena.enemies.Count > 0) return false;
            if (Cores.Unsafe || player.Casting || player.dodge > 0 || player.Weapon.charge > 0) return true;
            if (pendingA)
            {
                pendingA = false;
                if (!B.Seen(25)) { arena.ClearRounds(); Play(25); return true; }
            }
            if (State.Clear(Area)) return false;
            int batch = chapter.Waves.Batch;
            int id = Area == 2 && batch == 1 ? 6 : Area == 3 && batch == 0 ? 8 :
                Area == 4 ? (batch == 0 ? 11 : batch == 1 ? 13 : 0) : 0;
            if (id == 0 || practice) return false;
            if (wait == 0)
            {
                arena.ClearRounds();
                wait = B.lesson = id;
                if (id == 6 && B.sampled && !B.Seen(7)) Play(7);
                if (id == 6 && !B.sampled && Cores.scraps.Count == 0) Cores.Drop(1, arena.Pos);
                if (id == 11) target = Flat(arena.Pos) + Vector3.up + Vector3.forward * 2;
                if (B.Seen(id) && (id != 6 || B.sampled) && (id != 11 || B.tested && B.Seen(12)) && id != 13)
                {
                    practice = true;
                    wait = B.lesson = 0;
                    return false;
                }
                Play(id);
                return true;
            }
            if (Sampling || Testing || id == 13 && !State.BridgeOn) return true;
            if (feedback > 0) { feedback -= dt; return true; }
            if (id == 11 && !B.Seen(12)) { Play(12); return true; }
            if (line == Vector3.zero)
            {
                float sign = arena.Pos.x > 0 ? -1 : 1;
                line = new Vector3(arena.Pos.x + sign * 1.8f, .1f, sign);
            }
            if ((arena.Pos.x - line.x) * line.z < 0) return true;
            wait = B.lesson = 0;
            arena.Chapter.Save();
            line = Vector3.zero;
            practice = true;
            marks = null;
            return false;
        }

        float demoTime;
        int targetMask;
        static readonly Vector3[] targets = { new Vector3(4, .9f, 0), new Vector3(7, .9f, 0) };
        public void Demonstrate(float dt)
        {
            if ((demoTime -= dt) > 0) return;
            if (wait == 6 && B.sampled)
            {
                demoTime = .55f;
                scene.fx.Ring(arena.Pos + Vector3.up * .06f, 1.2f, Color.white, .8f);
            }
            else if (TrialReady)
            {
                scene.fx.Ring(new Vector3(0,.1f,0), 2, PulseFX.Coral, 1);
                scene.fx.Ring(new Vector3(0,.1f,0), 2, Color.yellow, 1.8f);
                demoTime = 2.5f;
            }
            else if (Area == 1 && State.Clear(1) && !State.dash)
            {
                demoTime = .15f;
                for (int i = 0; i < targets.Length; i++)
                    if ((targetMask & 1 << i) == 0)
                    {
                        scene.fx.Dot(targets[i], .65f, Color.yellow, .27f);
                        scene.fx.Ring(Flat(targets[i]) + Vector3.up * .07f, .84f, Color.yellow, .3f);
                    }
            }
        }
        public void CheckTargets(Vector3 origin, Vector3 dir, float range)
        {
            if (Area != 1 || !State.Clear(1) || State.dash) return;
            int count = 0;
            for (int i = 0; i < targets.Length; i++)
            {
                if ((targetMask & 1 << i) != 0 || !InLane(targets[i], origin, dir, range, .85f)) continue;
                targetMask |= 1 << i;
                scene.fx.Burst(targets[i], true, Color.yellow);
                count++;
            }
            if (count == 2) chapter.Tell("一炮两靶！  ·  蓄力贯穿");
        }

        public void Cleared()
        {
            Cores.CollectMissed();
            switch (Area)
            {
                case 1: Play(5); break;
                case 3: Play(9); break;
                case 6: Play(19); break;
                case Sector.Trial: Play(27); break;
            }
        }
    }
}
