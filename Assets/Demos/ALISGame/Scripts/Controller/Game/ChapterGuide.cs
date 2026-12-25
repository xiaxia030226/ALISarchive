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
        readonly StoryRoutes routes = StoryRoutes.Load();
        public int SceneCount => script.Length;
        public bool BossCamera => routes.ById(Id)?.bossCamera == true;
        public ChapterGuide(DeckBattle scene, BattleArena arena, ChapterModel chapter, PlayerModel player)
        {
            if (!routes.Validate(out string error)) throw new InvalidOperationException(error);
            this.scene = scene;
            this.arena = arena;
            this.chapter = chapter;
            this.player = player;
            script = JsonUtility.FromJson<DialogueData>(Resources.Load<TextAsset>("ALISGame/Chapter/Dialogue").text).scenes;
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
        public bool ready, practice, pendingMap;
        int wait;
        public Vector3 line, target;
        public Vector3[] marks;
        float feedback;
        StoryRoute Lesson => routes.ById(wait);
        public bool Testing => Lesson?.gate == LessonGate.TestShot && !B.tested;
        public bool Sampling => Lesson?.gate == LessonGate.Sample && !B.sampled;
        public bool NeedsBridge => Lesson?.gate == LessonGate.Bridge && !State.BridgeOn;
        public bool TrialReady => Area == Sector.Trial && !ready && !chapter.trial.Completed;
        public bool BlockFire { get; private set; }
        int LessonArea => routes.ById(B.lesson)?.area ?? -1;
        public int ResumeWave => Area == LessonArea && !State.Clear(Area) ? routes.ById(B.lesson).argument : 0;
        public int ResumeRoom => Playing ? routes.ById(Id).area :
            LessonArea >= 0 && !State.Clear(LessonArea) ? LessonArea : State.checkpoint;

        StoryRoute Find(StoryCue cue, int argument = 0) => routes.Match(cue, Area, State, argument);
        bool StartRoute(StoryRoute route)
        {
            if (route == null || Playing ||
                B.Seen(route.id) || !route.Matches(State)) return false;
            Play(route.id);
            return true;
        }
        public bool BeforeExit(int destination) => StartRoute(Find(StoryCue.BeforeExit, destination));

        void Play(int id)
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
            pendingMap = B.mapFound && Find(StoryCue.Map) != null;
            wait = scroll = 0;
            line = Vector3.zero;
            marks = null;
            feedback = 0;
            Cores.Enter(Area == Sector.Trial, from < 0);
            if (ResumeWave == 0) B.lesson = 0;
            if (routes.ById(B.lesson)?.gate == LessonGate.Sample && !B.sampled) Cores.Drop(1, arena.Pos + Vector3.right);
            if (Playing) B.line = Mathf.Clamp(B.line, 0, Current.lines.Length - 1);
            targetMask = 0;
            demoTime = 0;
            if (Playing)
            {
                if (Area == Sector.Trial && routes.ById(Id).cue == StoryCue.Clear) { ready = true; chapter.trial.Win(); }
                return;
            }
            if (Area == 2 && State.HasPower) chapter.Tell("连廊已通电，向东走。");
            if (Area == 3 && State.Clear(3) && !State.HasPower)
                Cores.Drop(3, new Vector3(5, 0, 0));
            StartRoute(Find(StoryCue.Enter));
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
            if (frame.Help) { history = true; return true; }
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
            var route = routes.ById(done);
            if (!string.IsNullOrEmpty(route.hint))
                chapter.Tell(route.hint.Replace("{sideShot}", Cores.Double ? "开启" : "关闭"), route.duration);
            switch (route.action)
            {
                case StoryAction.Aim:
                    if (arena.enemies.Count > 0)
                        scene.fx.Ray(arena.enemies[0].Position, arena.Pos + Vector3.up * .7f, .065f, PulseFX.Coral, .9f);
                    break;
                case StoryAction.Bullets:
                    for (int i = -2; i <= 2; i++)
                        arena.Shoot(arena.Pos + new Vector3(-3, .85f, i * .6f), Vector3.left * 1.6f);
                    break;
                case StoryAction.End: chapter.ending = arena.State.finished = true; break;
            }
            StartRoute(routes.ById(route.next));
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
            if (s.type == Device.Archive) StartRoute(Find(StoryCue.Archive));
            if (s.type == Device.Console && !StartRoute(Find(StoryCue.Console)))
                chapter.ending = arena.State.finished = true;
            if (s.type == Device.Cache && Find(StoryCue.Map) != null)
            {
                pendingMap = true;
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
                chapter.Tell(Cores.Catalog.Title(B.hand) + "  →  " + CoreBook.Events[B.triggers[i]], 1.2f);
                arena.Chapter.Save();
            }
            var hull = Cores.Nearest(true);
            if (frame.Retry && hull != null)
            {
                Cores.Discharge(hull);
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
                Cores.Take(item);
                scene.fx.Sound(4);
                chapter.Tell("已拆卸 " + Cores.Catalog.Title(item.core) + "   /   1 · 2 · 3 安装到事件");
                if (Sampling)
                {
                    B.sampled = true;
                    StartRoute(routes.ById(Lesson.afterLesson));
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
            if (pendingMap)
            {
                pendingMap = false;
                if (StartRoute(Find(StoryCue.Map))) { arena.ClearRounds(); return true; }
            }
            if (State.Clear(Area)) return false;
            if (practice) return false;
            var route = Lesson ?? Find(StoryCue.Wave, chapter.Waves.Batch + 1);
            if (route == null) return false;
            var follow = routes.ById(route.afterLesson);
            if (wait == 0)
            {
                arena.ClearRounds();
                wait = B.lesson = route.id;
                if (Sampling)
                {
                    // The player may have dismantled the mine before the lesson started.
                    if (B.Knows(1)) B.sampled = true;
                    else Cores.Drop(1, arena.Pos);
                }
                if (Testing) target = Flat(arena.Pos) + Vector3.up + Vector3.forward * 2;
                if (B.Seen(wait) && !Sampling && !Testing && route.gate != LessonGate.Bridge &&
                    (follow == null || B.Seen(follow.id)))
                {
                    practice = true;
                    wait = B.lesson = 0;
                    return false;
                }
                Play(wait);
                return true;
            }
            if (Sampling || Testing || NeedsBridge) return true;
            if (feedback > 0) { feedback -= dt; return true; }
            if (StartRoute(follow)) return true;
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
            if (Lesson?.gate == LessonGate.Sample && B.sampled)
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
            StartRoute(Find(StoryCue.Clear));
        }
    }
}
