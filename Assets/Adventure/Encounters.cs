using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    public sealed partial class DeckBattle
    {
        // Scout, guard, marksman, volatile mine and the campus sentinel.
        static readonly int[][] Patrols={
            new int[0],new[]{0,0,0, 1,0,0},new[]{0,1,0, 3,1,3, 2,0,1},
            new[]{3,0,3, 1,2,3},new[]{2,0,3, 2,1,2, 3,1,1},new int[0],new[]{4},new int[0]
        };
        int Groups=>(Patrols[Area].Length+2)/3;
        void SpawnGroup(){
            wave=Min(3,batch+1);
            int[] list=Patrols[Area];
            if(list.Length==0){State.cleared|=1<<Area;return;}
            for(int i=batch*3;i<Min(batch*3+3,list.Length);i++){
                float x=Pos.x<0?1:-1;
                var p=new Vector3(x*(i%3==1?7:3),.9f,(i%3-1)*3.3f);
                if(list[i]==4)p=new Vector3(4,1.28f,0);
                if(room.Solid(p,.55f))p.z=0;
                SpawnEnemy(list[i],p,i);
            }
        }
        void SpawnEnemy(int kind,Vector3 point,int order){
            GameObject template=kind==4?chapter.sentinel:kind==3?chapter.mine:kind==2?chapter.sniper:kind==1?guard:scout;
            Transform t=Instantiate(template).transform;
            t.gameObject.SetActive(true);
            t.position=point;
            t.rotation=Quaternion.LookRotation(Flat(Pos-point));
            int life=kind==4?2550:kind==3?48:kind==2?95:kind==1?160:72;
            enemies.Add(new Enemy{t=t,flight=t.GetComponent<ScoutFlight>(),rig=t.GetComponent<SecurityRig>(),hp=life,max=life,kind=kind,timer=1.65f+.41f*(order%3),phase=order,aim=t.forward});
            fx.Ring(Flat(point)+Vector3.up*.05f,1.35f,PulseFX.Coral,.56f);
        }
        void Hurt(int damage){
            if(immune>0)return;
            playerLoss+=Min(hp,damage);hp=Max(0,hp-damage);immune=.68f;hurt=.34f;shake=.09f;
            fx.Burst(Pos+Vector3.up,false,PulseFX.Coral);fx.Sound(2);
        }
        void UpdateBeam(Station s){
            var p=s.Point;
            float phase=Repeat(clock+s.id*1.5f,3.1f);
            bool active=phase<1.36f;
            s.model.localScale=new Vector3(1,active?1:.04f,1);
            if(active&&Abs(Pos.x-p.x)<.32f&&Abs(Pos.z)<3.2f){
                // Only a newly energised strip can award a dodge.
                if(phase<.12f)Threat(true,false,10);else Hurt(10);
            }
        }
        void Pellet(Vector3 p,Vector3 direction,float speed){
            var t=Instantiate(bolt,p,Quaternion.identity).transform;t.gameObject.SetActive(true);
            rounds.Add(new Round{t=t,velocity=direction*speed});
        }
        void Laser(Enemy e,float width){
            var start=e.t.position;
            float len=0;
            while(len<30&&!room.Solid(start+len*e.aim,.01f))len+=.1f;
            fx.Ray(start,start+len*e.aim,width*1.6f,PulseFX.Coral,.32f);
            fx.Sound(1);
            BeamThreat(start,e.aim,len,width+.29f,18);
        }
        void Special(Enemy e,float dt){
            var p=e.t.position;
            var delta=Flat(Pos-p);
            var d=delta.normalized;
            e.hit-=dt;Hover(e,dt);
            if(e.kind==3){
                if(e.wind<=0&&delta.magnitude>1.6f){
                    e.t.position=room.Slide(e.t.position,d*3.5f*dt);
                    e.t.rotation=Quaternion.LookRotation(d);
                    e.timer=1;
                }else{
                    if(e.wind==0){e.wind=.78f;fx.Ring(Flat(p)+Vector3.up*.08f,2.28f,PulseFX.Coral,.78f);}
                    e.wind-=dt;e.timer=e.wind;
                    if(e.wind<=0){
                        Threat(delta.magnitude<2.28f,Flat(evadeOrigin-p).magnitude<2.28f,18);
                        fx.Burst(p,true,PulseFX.Coral);enemies.Remove(e);Destroy(e.t.gameObject);
                    }
                }
                return;
            }
            e.timer-=dt;
            if(e.timer>.8f){
                e.aim=d;
                e.t.position=room.Slide(e.t.position,(d*Clamp(delta.magnitude-7,-1,1)+Vector3.Cross(d,Vector3.up)*Sin(clock+e.phase))*dt);
            }
            if(e.aim.sqrMagnitude>.1f)e.t.rotation=Quaternion.LookRotation(e.aim);
            if(e.timer<=0){if(e.rig)e.rig.Fire(clock);Laser(e,.26f);e.timer=3.3f;}
        }
        float sweep;
        bool sweepDodged;
        Vector3 sweepOrigin;
        void Sweep(Enemy e,float dt){
            sweep-=dt;
            var dir=Quaternion.Euler(0,110*(.5f-sweep/1.32f),0)*sweepOrigin;
            var p=e.t.position;
            e.t.rotation=Quaternion.LookRotation(dir);
            float length=0;
            while(length<26 && !room.Solid(p+dir*length,.05f))length+=.2f;
            fx.Ray(p,p+dir*length,.22f,PulseFX.Coral,.07f);
            if(sweepDodged){
                if(InLane(Pos,p,dir,length,.41f))Hurt(14);
            }else{
                bool eligible=evadeWindow>0;
                BeamThreat(p,dir,length,.41f,14);
                if(eligible&&evadeWindow==0)sweepDodged=true;
            }
            if(sweep<=0)e.wind=1.6f;
        }
        void Boss(Enemy e,float dt){
            var p=e.t.position;
            float life=(float)e.hp/e.max;
            // Keep the machinery clear of the player after it lunges.
            if(e.rush<=0){
                var separation=Flat(p-Pos);
                if(separation.magnitude<2.5f){
                    p+=separation.normalized*Min(2.5f-separation.magnitude,dt*7);
                    p.x=Clamp(p.x,-10.25f,10.25f);p.z=Clamp(p.z,-4.5f,4.5f);e.t.position=p;
                }
            }
            int next=life>.70f?1:life>.35f?2:3;
            if(stage!=next){
                stage=next;cycles=0;e.rush=e.wind=0;e.timer=1.65f;
                ClearRounds();fx.Sound(3);fx.Ring(Flat(p)+Vector3.up*.09f,3.4f,PulseFX.Coral);
                if(stage==2){
                    SpawnEnemy(0,new Vector3(-5,.93f,4),1);
                    SpawnEnemy(0,new Vector3(5,.93f,-4),2);
                    Tell("第二阶段   /   增援抵达，避开冲撞！",2);
                }else Tell("第三阶段   /   旋转弹幕结束后瞄准核心！",2);
            }
            e.hit-=dt;
            if(e.rig)e.rig.Animate(clock,e.phase,e.timer,e.Flash,e.wind,stage,e.rush>0,sweep>0,dt);
            if(sweep>0){Sweep(e,dt);return;}
            if(e.wind>0){
                e.wind-=dt;
                e.t.localScale=chapter.sentinel.transform.localScale*(1+.037f*Sin(clock*23));
                return;
            }
            e.t.localScale=chapter.sentinel.transform.localScale;
            if(e.rush>0){
                e.rush-=dt;
                e.t.position=room.Slide(p,e.aim*dt*13);
                Threat(Flat(e.t.position-Pos).magnitude<1.8f,Flat(e.t.position-evadeOrigin).magnitude<1.8f,20);
                if(e.rush<=0)e.wind=1;
                return;
            }
            e.timer-=dt;
            if(e.timer>.82f){
                Vector3 target=Flat(Pos-p);
                if(target.sqrMagnitude>.01f)e.aim=target.normalized;
                e.t.position=room.Slide(p,(e.aim*Clamp(target.magnitude-6,-1.35f,1.52f)-.18f*Flat(p))*dt);
                e.t.rotation=Quaternion.LookRotation(e.aim);
            }
            if(e.timer>0)return;
            cycles++;
            if(e.rig)e.rig.Fire(clock);
            e.timer=2.15f-stage*.19f;
            if(stage==2&&cycles%2==1){e.rush=.55f;fx.Sound(3);return;}
            if(stage==3){
                int count=16;
                for(int i=0;i<count;i++)Pellet(p,Quaternion.Euler(0,360f*i/count+cycles*13,0)*Vector3.forward,3.7f);
                if(cycles%2==0){sweep=1.32f;sweepDodged=false;sweepOrigin=e.aim;fx.Sound(1);}
                return;
            }
            if(cycles%2==0) Laser(e,.36f);
            else for(int i=-1;i<=1;i++)Pellet(p,Quaternion.Euler(0,i*17,0)*e.aim,5);
        }
    }
}
