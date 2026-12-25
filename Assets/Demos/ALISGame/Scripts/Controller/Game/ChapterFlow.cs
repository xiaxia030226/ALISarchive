using UnityEngine;

namespace SkyDeck
{
    // 读档后启动冒险，分派菜单、换区、交互、挑战及清场。
    internal sealed class ChapterFlow : IBattleMode
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly Encounters encounters;
        readonly BattleCamera camera;
        Campus campus;
        bool boss;
        int active=-1, wave;
        float delay;
        readonly int[] waves=new int[9];
        readonly System.Collections.Generic.List<Enemy> sleeping=new System.Collections.Generic.List<Enemy>();
        CoreBook Book=>State.book;
        public readonly ChapterModel Chapter;
        int Area => Chapter.Area;
        Progress State => Chapter.State;

        public ChapterFlow(DeckBattle scene, BattleArena arena, PlayerModel combat, Encounters encounters, BattleCamera camera)
        {
            this.scene = scene;
            this.camera = camera;
            this.arena = arena;
            this.combat = combat;
            this.encounters = encounters;
            Chapter = new ChapterModel(scene.balance, encounters.boss.State);
            Chapter.Guide = new ChapterGuide(scene, arena, Chapter, combat);
        }

        public bool AllowSword => true;

        public void Move(Vector3 step)=>arena.SetPosition(arena.room.Slide(arena.Pos,step));
        public void Pulse(){}
        public float ShotDistance(Vector3 origin,Vector3 direction,bool strong)=>LineOfSight.ShotLimit(arena.room,origin,direction);
        internal void CheckRelays(Vector3 from, Vector3 direction, float distance)
        {
            if(Area!=4 || State.BridgeOn)return;
            for(int i=0;i<2;i++)
            {
                if(State.Has(i+5,State.gates) || !BattleMath.InLane(Campus.Relay(i),from,direction,distance,.64f))continue;
                State.gates|=1<<(i+5);
                campus.SyncRelays(State);
                scene.fx.Sound(4);
                arena.Chapter.Save();
            }
        }

        public void Begin()
        {
            arena.Chapter.Load();
            campus=scene.GetComponent<Campus>() ?? scene.gameObject.AddComponent<Campus>();
            arena.room=campus.Build();
            arena.RoomView=campus.gameObject.AddComponent<Sector>();
            BindLoadout();
            arena.Chapter.Energy=()=>combat.power;
            Restart();
        }

        void Restart()
        {
            sleeping.Clear();
            System.Array.Clear(waves,0,waves.Length);
            Chapter.trial.Stop();
            arena.EmptyArena();
            arena.State.started=true;
            arena.State.paused=arena.State.finished=boss=false;
            active=-1;
            combat.ResetCombat(true);
            combat.ResetTimers(true);
            combat.power=Mathf.Clamp(State.energy,0,100);
            arena.Cores.Enter(false,true);
            encounters.boss.Reset();
            Chapter.Enter(State.checkpoint);
            arena.room.index=State.checkpoint;
            Chapter.transition=0;
            arena.SetPosition(Campus.Centers[State.checkpoint]+Vector3.back*2);
            combat.look=Vector3.right;
            scene.player.ResetPose();
            campus.Switch(State.HasPower,false);
            campus.SyncRelays(State);
            camera.Reset(0);
            Chapter.Guide.Play(1);
            if(Chapter.Guide.Playing)camera.FrameCampus();
            campus.Occlusion(arena.Pos);
        }

        void OpenPanel()
        {
            Chapter.bugsPage=State.pendingPage==2 || State.pendingPage==0 && Book.tested && Chapter.bugsPage;
            State.pendingPage=0;
            Chapter.notice=0;
            arena.Chapter.Save();
        }

        bool HandleReturn(in GameInput input)
        {
            if (Chapter.returnPrompt == ReturnPrompt.Closed)
            {
                if (input.Menu != MenuCommand.AskReturn ||
                    (Chapter.page != ChapterPage.Pause && !Chapter.ending)) return false;
                Chapter.holdReset = 0;
                Chapter.returnPrompt = ReturnPrompt.Cancel;
                return true;
            }

            if (Chapter.returnPrompt == ReturnPrompt.Leaving) return true;
            if (input.Pause || (input.Confirm && Chapter.returnPrompt != ReturnPrompt.Confirm))
                Chapter.returnPrompt = ReturnPrompt.Closed;
            else if (input.Menu == MenuCommand.AcceptReturn || input.Confirm)
            {
                // Keep the last checkpoint intact. Only normal game events write progress.
                Chapter.returnPrompt = DemoCollection.DemoList.ReturnFrom(scene.gameObject.scene)
                    ? ReturnPrompt.Leaving : ReturnPrompt.Failed;
            }
            else if (input.Previous || input.Next)
                Chapter.returnPrompt = Chapter.returnPrompt == ReturnPrompt.Confirm
                    ? ReturnPrompt.Cancel : ReturnPrompt.Confirm;
            return true;
        }

        public bool HandleInput(in GameInput input)
        {
            if (arena.State.loading || HandleReturn(input))
                return true;
            // 剧情和结算独占输入，避免跳过时同时操作机关。
            if (Chapter.Guide.HandleDialogue(input))
            {
                if (!Chapter.Guide.Playing) camera.EndIntro();
                return true;
            }
            if (arena.State.finished)
            {
                Cursor.visible=true;
                if(!Chapter.ending && input.Retry) Restart();
                return true;
            }

            // 覆盖页面共用暂停状态；切页期间仍允许管理装备。
            var previous = Chapter.page;
            if (input.Pause)
                Chapter.page = Chapter.page == ChapterPage.None ? ChapterPage.Pause :
                    Chapter.page == ChapterPage.Archive ? ChapterPage.Pause : ChapterPage.None;
            else if (input.Help && Chapter.page == ChapterPage.Pause)
                Chapter.page = ChapterPage.Archive;
            else if (input.Map)
                Chapter.page = Chapter.page == ChapterPage.Map ? ChapterPage.None : ChapterPage.Map;
            else if (input.DebugMenu && Book.sampled)
            {
                Chapter.page=Chapter.page==ChapterPage.Cores ? ChapterPage.None:ChapterPage.Cores;
                if(Chapter.page==ChapterPage.Cores) OpenPanel();
            }
            arena.State.paused = Chapter.page != ChapterPage.None;
            if (arena.State.paused)
            {
                Cursor.visible = true;
                if (Chapter.page == ChapterPage.Cores && Book.tested && (input.Previous || input.Next))
                    Chapter.bugsPage = !Chapter.bugsPage;
                if (Chapter.page == ChapterPage.Pause && input.Retry)
                {
                    Restart();
                    return true;
                }
                if (Chapter.page == ChapterPage.Pause && input.ResetHeld)
                {
                    // 这段逻辑在暂停分支内运行，松开或离开暂停页后必须重新计时。
                    Chapter.holdReset += input.RealDelta;
                    if (Chapter.holdReset >= 2)
                    {
                        arena.Chapter.data = new Progress();
                        BindLoadout();
                        arena.State.kills = 0;
                        arena.Time.ResetElapsed();
                        Chapter.holdReset = 0;
                        Restart();
                    }
                }
                else
                    Chapter.holdReset = 0;
                return true;
            }

            if (previous != ChapterPage.None)
            {
                Chapter.Guide.CloseInputs();
                return true;
            }
            Chapter.holdReset = 0;
            if(!input.Battle.fire) Chapter.Guide.CloseFire();
            if(input.Retry && arena.Cores.Nearest(true) is CoreRuntime.Scrap hull)
                arena.Cores.Discharge(hull);
            if(input.Use && !combat.Casting)
            {
                if(!State.HasPower && Near(Campus.Power,2.3f))
                {
                    State.gates |= 128;
                    campus.Switch(true,false);
                    UnlockCore();
                    arena.Chapter.Save();
                }
                else if(arena.Cores.Nearest(false) is CoreRuntime.Scrap part)
                {
                    arena.Cores.Take(part);
                    arena.Chapter.Save();
                }
                else if(arena.Cores.CanHack)arena.Cores.escort=true;
            }
            return false;
        }

        bool Near(Vector3 point,float r)=>BattleMath.Flat(point-arena.Pos).sqrMagnitude<r*r;
        void UnlockCore()
        {
            Book.sampled=true;
            if(!Book.Knows(1)) Book.Learn(1,true);
        }

        void BindLoadout()
        {
            Chapter.Bind(arena.Chapter.data);
            Chapter.bugsPage = false;
            combat.SetProgress(State);
            State.book ??= new CoreBook();
            Migrate(State);
            combat.BindLoadout(null);
        }
        internal static void Migrate(Progress State)
        {
            var Book=State.book ??= new CoreBook();
            bool legacy=State.campusVersion==0 && (State.visited!=0 || State.checkpoint!=0 || Book.version!=0 || State.cleared!=0 || State.complete || State.won || State.HasPower);
            bool sawBoss=Book.Seen(18)||State.won||State.complete;
            State.book.Initialize(State);
            if(State.campusVersion==0)
            {
                if(legacy)
                {
                    Book.read=2|(sawBoss?4:0);
                    if(State.Clear(2)||State.HasPower||Book.Knows(1)){Book.sampled=true;if(!Book.Knows(1))Book.Learn(1,true);}
                    if(Book.sampled)State.tips|=1;
                    if(Book.tested)State.tips|=2;
                    bool nearBoss=State.checkpoint==5 || State.checkpoint==6 || State.checkpoint==8 || State.Has(5,State.visited);
                    State.checkpoint=nearBoss && (State.HasPower || State.won || State.complete) ? 5 : 0;
                }
                State.campusVersion=1;
            }
            Book.scene=Book.line=Book.lesson=0;
        }

        void Tutorials()
        {
            if(State.HasPower && !Book.tested && Near(Campus.Centers[4]+Vector3.left*5,9))
            {
                Book.tested=true;
                arena.Chapter.Save();
            }
            if(Chapter.notice>0)return;
            int tip=Book.sampled && (State.tips&1)==0 ? 1 : Book.tested && (State.tips&2)==0 ? 2:0;
            if(tip==0)return;
            State.tips|=tip;
            State.pendingPage=tip;
            Chapter.Tell(tip==1?"按 Tab 管理核心，将「爆破」装到一个动作上。":"按 Tab 管理全局 BUG，开启后敌我双方都会受影响。",5);
            arena.Chapter.Save();
        }

        void Spawn()
        {
            var list=ChapterWaves.Patrols[active];
            var center=Campus.Centers[active];
            Chapter.Waves.Batch=wave;
            Chapter.Waves.Groups=ChapterWaves.GroupsIn(active);
            for(int n=wave*3;n<Mathf.Min(list.Length,wave*3+3);n++)
            {
                var pos=center+Campus.P(active==3?-6:4,(n%3-1)*3)+Vector3.up*.9f;
                if(active==4)pos.x+=4;
                if(active==6)pos=new Vector3(4,1.28f,0);
                if(active==3)pos.x-=.6f;
                encounters.SpawnEnemy(list[n],pos,n);
                var e=arena.enemies[arena.enemies.Count-1];
                e.site=active;
                e.home=pos;
            }
        }

        void Sites(float dt)
        {
            if(Area!=Sector.Trial && Chapter.trial.Completed)Chapter.trial.Stop();
            if(active>=0 && active!=6 && Area!=active)
            {
                if(active==Sector.Trial)
                {
                    Chapter.trial.Stop();
                    arena.Cores.EndTrial();
                    while(arena.enemies.Count>0)
                        arena.Retire(arena.enemies[arena.enemies.Count-1]);
                    wave=0;
                }
                if(active!=Sector.Trial && arena.enemies.Count==0)
                {
                    if(++wave>=ChapterWaves.GroupsIn(active))CompleteSite();
                }
                waves[active]=wave;
                foreach(var e in arena.enemies)
                {
                    e.site=active;
                    e.alert=false;
                    arena.View(e).t.gameObject.SetActive(false);
                    sleeping.Add(e);
                }
                arena.enemies.Clear();
                arena.ClearRounds();

                active=-1;
            }
            if(active<0)
            {
                if(ChapterWaves.Patrols[Area].Length==0 || (Area==Sector.Trial ? Chapter.trial.Completed : Area!=6 && State.Clear(Area)))return;
                if(Area==6 && !Near(Vector3.zero,10))return;
                if(Area==4 && (arena.Pos.x< -55 || Chapter.notice>0))return;
                active=Area;wave=waves[Area];delay=0;
                if(active==Sector.Trial){Chapter.trial.Start(arena.elapsed);arena.Cores.Rules.Enter(true);}
                for(int i=sleeping.Count-1;i>=0;i--)
                {
                    var e=sleeping[i];
                    if(e.site!=active)continue;
                    arena.View(e).t.gameObject.SetActive(true);
                    arena.enemies.Add(e);
                    sleeping.RemoveAt(i);
                }
                if(arena.enemies.Count!=0)return;
                if(active==6)
                {
                    boss=true;
                    State.checkpoint=5;
                    campus.Switch(true,true);
                    encounters.boss.Reset();
                    Chapter.Guide.Play(2);
                    if(Chapter.Guide.Playing)camera.FrameBoss();
                    arena.Chapter.Save();
                }
                Spawn();
                return;
            }
            if(boss && !arena.enemies.Exists(e=>e.kind==EnemyKind.Sentinel))
            {
                arena.EmptyArena();
                campus.Switch(true,false);
                State.won=State.complete=Chapter.ending=arena.State.finished=true;
                State.cleared|=1<<6;
                arena.Chapter.Save();
                return;
            }
            if(arena.enemies.Count>0 || (wave+1<ChapterWaves.GroupsIn(active) && (delay+=dt)<1.25f))return;
            delay=0;
            if(++wave<ChapterWaves.GroupsIn(active)){Spawn();return;}
            CompleteSite();
            active=-1;
        }

        void CompleteSite()
        {
            State.cleared|=1<<active;
            if(active==Sector.Trial){Chapter.trial.Win();arena.Cores.EndTrial();}
            if(active==2){UnlockCore();Tutorials();}
            arena.Cores.CollectMissed();
            arena.ClearRounds();
            arena.Chapter.Save();
        }

        public void Tick(float dt)
        {
            Chapter.notice-=Time.unscaledDeltaTime;
            int area=campus.Area(arena.Pos);
            Chapter.Visit(area);
            if(active==Sector.Trial && area!=active)Sites(dt);
            arena.room.index=area;
            State.visited|=1<<area;
            campus.Occlusion(arena.Pos);
            if(area==5 && State.checkpoint!=5)
            {
                State.checkpoint=5;
                arena.Chapter.Save();
            }
            Tutorials();
            arena.Cores.Tick(dt);
            if(Chapter.trial.Tick(arena.elapsed)){arena.State.finished=true;return;}
            encounters.Tick(dt);
            if(!arena.State.finished)Sites(dt);
        }
    }
}
