using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    public sealed partial class DeckBattle
    {
        Expedition chapter;
        Progress State=>chapter.data;
        Sector room;
        int Area=>room.index;
        bool Chip(int id)=>chapter && State.Using(id);
        bool CanCharge=>!chapter||State.Clear(1);
        bool CanPulse=>!chapter||State.Has(7,State.gates);
        float DashLimit=>dashCooldown*(Chip(4)?.65f:1);
        float PulseRadius=>Chip(3)?6.41f:4.75f;
        bool loading,ending;
        string message;
        float notice,holdReset,transition;
        enum Page { None, Pause, Map, Chips }
        Page page;
        Station near;
        int batch,stage,cycles;
        float encounter;
        void Tell(string s,float duration=2.7f){message=s;notice=duration;}
        void BeginChapter(){
            chapter.Load();
            started=true;
            StartCoroutine(Travel(State.checkpoint,-1));
        }
        void EmptyArena(){
            foreach(var e in enemies)Destroy(e.t.gameObject);
            enemies.Clear();ClearRounds();fx.Clear();orb.gameObject.SetActive(false);
        }
        IEnumerator Travel(int target,int from){
            loading=true;
            EmptyArena();ResetCombat(from<0);
            if(room)yield return SceneManager.UnloadSceneAsync(room.gameObject.scene);
            #if UNITY_EDITOR
            if(SceneUtility.GetBuildIndexByScenePath(Sector.Path(target))<0)
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    Sector.Path(target),new LoadSceneParameters(LoadSceneMode.Additive));
            else
#endif
                yield return SceneManager.LoadSceneAsync(Sector.Path(target),LoadSceneMode.Additive);
            foreach(var root in SceneManager.GetSceneByPath(Sector.Path(target)).GetRootGameObjects())
                if(root.TryGetComponent<Sector>(out room))break;
            if(!State.Has(target,State.visited))arrival=2.6f;
            State.visited|=1<<target;
            finished=paused=ending=false;page=Page.None;near=null;
            charge=shot=kick=shake=hurt=hitMark=dodge=rest=notice=0;
            stage=1;batch=cycles=0;encounter=sweep=0;
            if(from<0){hp=State.MaxHealth;pulse=dash=0;}
            immune=1.3f;transition=.38f;
            Vector3 p=new Vector3(-4,0,0);
            foreach(var s in room.stations){
                if(from==-1 && s.type==Device.Clinic)p=s.Point+Vector3.right*1.9f;
                if(from>=0 && ((s.type==Device.Exit&&s.id==from)||(s.type==Device.Lift&&s.id==from)))
                    p=s.Point-Flat(s.Point).normalized*2.25f;
            }
            player.transform.position=p;
            player.transform.rotation=Quaternion.Euler(0,145,0);
            look=player.transform.forward;focus=p+Vector3.right*1.5f;
            player.ResetPose();
            Follow(0);
            RefreshDevices();
            if(!State.Clear(target))SpawnGroup();
            if(target==0 && !State.dash)Tell("通讯中断了……勇者出发！先去东侧的屋顶。",4);
            if(target==1 && State.dash && !State.Has(1,State.gates))Tell("向北冲刺，穿越青色电网。",4);
            if(target==6 && !State.won)Tell("安保系统失控！红线出现时向侧面移动。",3);
            if(target==2 && !State.Clear(2))Tell("警报来自南侧仓库。要先清除失控的训练机。",4);
            if(target==3 && !CanPulse)Tell("供电模块就在东边！发光的隔板也许能用蓄力炮击碎。",4);
            if(target==4 && !BridgeOn)Tell("射击两枚金色开关恢复通行。电磁脉冲能打开北侧屏障。",4);
            if(target==5 && !State.won)Tell("前方是安保中枢。靠近绿色终端按 F 维修存档。",4);
            if(target==7 && !State.complete)Tell("绕过喷泉，前往东侧通讯台发送信号。",4);
            chapter.Save();loading=false;
        }
        void RefreshDevices(){
            foreach(var s in room.stations){
                bool show=true;
                switch(s.type){
                    case Device.Cache:show=!State.Has(s.id,State.found);break;
                    case Device.Switch:show=!State.Has(s.id,State.gates);break;
                    case Device.Barrier:show=!State.Has(Area,State.gates);break;
                    case Device.Core:show=State.won&&!State.dash;break;
                    case Device.Lift:show=State.won;break;
                    case Device.Archive:show=!State.Has(7,State.gates);break;
                }
                s.model.gameObject.SetActive(show);
            }
        }
        bool ChapterInput(){
            if(loading)return true;
            if(finished){
                Cursor.visible=true;
                if(ending && (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.F))){
                    finished=ending=false;
                    player.ResetPose();
                }
                else if(Input.GetKeyDown(KeyCode.R))StartCoroutine(Travel(State.checkpoint,-1));
                return true;
            }
            if(Input.GetKeyDown(KeyCode.Escape))page=page==Page.None?Page.Pause:Page.None;
            else if(Input.GetKeyDown(KeyCode.M))page=page==Page.Map?Page.None:Page.Map;
            else if(Input.GetKeyDown(KeyCode.Tab))page=page==Page.Chips?Page.None:Page.Chips;
            paused=page!=Page.None;
            if(paused){
                Cursor.visible=true;
                if(page==Page.Chips)for(int i=0;i<5;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Toggle(i);
                if(page==Page.Pause&&Input.GetKeyDown(KeyCode.R))StartCoroutine(Travel(State.checkpoint,-1));
                if(page==Page.Pause&&Input.GetKey(KeyCode.N)){
                    holdReset+=Time.unscaledDeltaTime;
                    if(holdReset>=2){
                        chapter.data=new Progress();kills=0;elapsed=0;holdReset=0;
                        StartCoroutine(Travel(0,-1));
                    }
                }else holdReset=0;
                return true;
            }
            holdReset=0;
            if(!CanCharge&&Input.GetMouseButton(1))Tell("在教学楼屋顶完成战斗，解锁蓄力贯穿炮。",1.5f);
            if(!CanPulse&&Input.GetKeyDown(KeyCode.E))Tell("在物资仓库找回供电模块，解锁电磁脉冲。");
            if(Casting)return false;
            if(Input.GetKeyDown(KeyCode.F)&&near!=null&&near.model.gameObject.activeSelf){
                Use(near);return true;
            }
            return false;
        }
        int Loadout{
            get{
                int sum=0;
                for(int i=0;i<5;i++)if(Chip(i))sum+=Expedition.Costs[i];
                return sum;
            }
        }
        void Toggle(int i){
            if(!State.Has(i,State.found))return;
            if(!Chip(i)&&Loadout+Expedition.Costs[i]>3){fx.Sound(2);return;}
            State.equipped^=1<<i;hp=Min(hp,State.MaxHealth);
            fx.Sound(3);chapter.Save();
        }
        string Lock(Station s){
            if(s.type==Device.Lift&&!State.dash)return "先领取冲刺核心";
            if(s.type!=Device.Exit)return null;
            if(Area==6&&!State.won)return "安保封锁中";
            if(Area==2&&s.id==4&&!State.Has(7,State.gates))return "先去南侧仓库取供电模块";
            if(Area==4&&s.id==5&&!BridgeOn)return "射击两枚黄色开关";
            if(s.id==7&&(!State.dash||!State.Has(1,State.gates)))return "需要穿越电网";
            if((s.id>Area||Area==3)&&!State.Clear(Area))return "清除本区敌人";
            return null;
        }
        bool BridgeOn=>State.Has(5,State.gates)&&State.Has(6,State.gates);
        void Use(Station s){
            string reason=Lock(s);
            if(reason!=null){Tell(reason);return;}
            switch(s.type){
                case Device.Exit:case Device.Lift:
                    if(s.type==Device.Lift)State.lift=true;
                    StartCoroutine(Travel(s.id,Area));return;
                case Device.Clinic:
                    hp=State.MaxHealth;State.checkpoint=Area;
                    Tell("维修完成，进度已保存。可以在暂停菜单返回这里。");break;
                case Device.Archive:
                    Reward("电磁脉冲","清除弹幕并打击周围敌人","E  释放");
                    State.gates|=1<<7;Tell("获得供电模块，解锁 E 电磁脉冲！返回训练场，向东走。",4);break;
                case Device.Cache:
                    State.found|=1<<s.id;
                    if(room.Annex)State.secrets|=1<<Area;
                    bool fit=Loadout+Expedition.Costs[s.id]<=3;
                    if(fit){State.equipped|=1<<s.id;if(s.id==0)hp+=30;}
                    fx.OpenCache(s.Point);
                    Reward(Expedition.Names[s.id],Expedition.Effects[s.id],(fit?"已装备":"已收集")+"   Tab  管理");
                    break;
                case Device.Core:
                    State.dash=true;dash=0;hp=State.MaxHealth;
                    Reward("电磁冲刺","冲刺可穿越屋顶电网","空格  冲刺");
                    Tell("冲刺已强化！走南侧升降梯返回开发部，再去屋顶。",5);break;
                case Device.Console:
                    State.complete=true;ending=finished=true;break;
                case Device.Barrier:
                    Tell(Area==1?"需要安保中枢的冲刺核心":Area==3?"右键蓄满后射击裂纹隔板":"靠近屏障使用 E 电磁脉冲");return;
                default:return;
            }
            fx.Sound(4);fx.Ring(s.Point+Vector3.up*.1f,1.8f,PulseFX.Cyan);
            RefreshDevices();chapter.Save();near=null;
        }
        void Unlock(int bit){
            State.gates|=1<<bit;
            fx.Sound(4);RefreshDevices();chapter.Save();
            Tell(bit>=5?(BridgeOn?"连廊电源已接通":"电源已接通  1 / 2"):"通道开启，发现隐藏区域！");
        }
        void PowerNearby(){
            if(Area==4&&!State.Has(4,State.gates)&&Vector3.Distance(Pos,new Vector3(0,0,room.limits.y))<PulseRadius)Unlock(4);
        }
        void MoveInRoom(Vector3 step){
            if(Area==1&&State.dash&&dodge>0&&step.z>0&&Abs(Pos.x)<2.15f&&Pos.z+step.z>room.limits.y-1.2f&&!State.Has(1,State.gates))Unlock(1);
            player.transform.position=room.Slide(Pos,step);
        }
        float ShotDistance(Vector3 start,Vector3 dir,bool strong){
            // Begin just behind the muzzle so close targets and thin barriers still block a shot.
            float length=26;
            for(float t=-1.1f;t<26;t+=.09f)
                if(room.Solid(start+dir*t,0)){length=Max(.08f,t);break;}
            foreach(var s in room.stations){
                if(!s.model.gameObject.activeSelf)continue;
                if(s.type!=Device.Switch && !(Area==3&&s.type==Device.Barrier))continue;
                var delta=Flat(s.Point-start);
                float t=Vector3.Dot(delta,dir);
                if(t< -1.15f||t>length+.52f)continue;
                if((delta-dir*t).magnitude>(s.type==Device.Switch?.65f:2.1f))continue;
                if(s.type==Device.Switch)Unlock(s.id);
                else if(strong)Unlock(3);
                else Tell("按住右键直到准星变黄，再松开击碎隔板。");
                length=Max(.08f,t);
            }
            return length;
        }
        void RunSector(float dt){
            notice-=dt;transition-=dt;
            near=null;float best=1.92f;
            foreach(var s in room.stations){
                if(!s.model.gameObject.activeSelf)continue;
                float d=Vector3.Distance(Pos,s.Point);
                if(s.type==Device.Beam){
                    UpdateBeam(s);continue;
                }
                if(s.type==Device.Switch)continue;
                if(d<best){near=s;best=d;}
            }
            for(int i=enemies.Count-1;i>=0;i--){
                Enemy e=enemies[i];
                if(e.kind==4)Boss(e,dt);
                else if(e.kind>=2)Special(e,dt);
                else Think(e,dt);
            }
            Fly(dt);
            if(hp<=0){finished=true;Cursor.visible=true;return;}
            if(enemies.Count==0&&!State.Clear(Area)){
                if(encounter<=0){encounter=1.25f;ClearRounds();}
                encounter-=dt;
                if(encounter<=0){
                    batch++;
                    if(batch<Groups)SpawnGroup();
                    else{
                        State.cleared|=1<<Area;
                        if(Area==6){State.won=true;Tell("安保机停止运转。到场地中央领取冲刺核心。",5);}
                        else if(Area==1)Reward("蓄力贯穿炮","黄标贯穿，满蓄闪光时松开可增伤","按住右键");
                        else if(Groups>0)Tell("本区安全  ·  通行限制解除");
                        RefreshDevices();chapter.Save();if(Groups>0)fx.Sound(4);
                    }
                }
            }
        }
    }
}
