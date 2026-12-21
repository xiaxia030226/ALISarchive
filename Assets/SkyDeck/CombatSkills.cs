using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    public sealed partial class DeckBattle
    {
        const float Windup=.68f, SwordRadius=1.28f, PerfectWindow=.2f;
        int power,combo;
        float fullAge,windup=-1,closeUp,slow,evadeWindow,evadeFlash,comboTime,playerLoss,arrival,rewardTime;
        Vector3 lockedTarget,evadeOrigin;
        string rewardName,rewardEffect,rewardKey;
        bool settled;
        bool Casting=>windup>=0;
        bool Perfect=>charge>=1&&fullAge<=PerfectWindow;
        struct DamageLabel{
            public Vector3 point;
            public string text;
            public Color color;
            public float age;
            public int size;
        }
        readonly List<DamageLabel> labels=new List<DamageLabel>(24);

        void ResetCombat(bool resetPower){
            if(resetPower)power=0;
            settled=false;
            windup=-1;
            combo=0;
            closeUp=slow=evadeWindow=evadeFlash=comboTime=playerLoss=arrival=rewardTime=fullAge=0;
            labels.Clear();
        }

        void Settle(){
            ResetCombat(hp<=0);
            settled=true;shake=charge=0;
            orb.gameObject.SetActive(false);
            ClearRounds();fx.Clear();Follow(0);
        }

        // Only combat simulation slows down. The cast, UI and camera run on
        // real time and are frozen by the existing pause/map early returns.
        float AdvanceCombat(float real){
            float dt=real*(Casting?.18f:slow>0?.32f:1);
            if(Casting)windup=Max(0,windup-real);
            closeUp=MoveTowards(closeUp,Casting?1:0,real*(Casting?2.5f:4));
            slow=Max(0,slow-real);
            evadeFlash=Max(0,evadeFlash-real);
            evadeWindow=Max(0,evadeWindow-dt);
            arrival=Max(0,arrival-real);
            rewardTime=Max(0,rewardTime-real);
            comboTime=Max(0,comboTime-dt);
            if(comboTime<=0)combo=0;
            if(hurt<.21f)playerLoss=Max(0,playerLoss-dt*65);
            foreach(var e in enemies)if(e.hit<.05f)e.loss=Max(0,e.loss-dt*Max(135,e.max*.7f));
            for(int i=labels.Count-1;i>=0;i--){
                var label=labels[i];
                label.age+=label.age<0?dt:real;
                if(label.age>.68f)labels.RemoveAt(i);else labels[i]=label;
            }
            return dt;
        }

        void UpdateCharge(float dt,bool holding){
            if(charge>=1){fullAge+=dt;return;}
            if(!holding)return;
            float duration=Chip(2)?.686f:.98f;
            float elapsedCharge=charge*duration+dt;
            charge=Min(1,elapsedCharge/duration);
            if(charge<1)return;
            fullAge=elapsedCharge-duration;
            fx.Sound(5);
            fx.Ring(Pos+Vector3.up*.06f,1.4f,Amber,.22f);
        }
        void Gain(int amount){power=Min(100,power+amount);}
        void StartEvade(){
            evadeOrigin=Pos;
            evadeWindow=immune<=0?.12f:0;
            player.BeginRoll(dashDir);
        }
        static bool InLane(Vector3 point,Vector3 start,Vector3 dir,float length,float width,float behind=0){
            var offset=Flat(point-start);
            float t=Vector3.Dot(offset,dir);
            return t>=-behind&&t<=length&&(offset-t*dir).sqrMagnitude<=width*width;
        }
        void BeamThreat(Vector3 start,Vector3 dir,float length,float width,int damage){
            Threat(InLane(Pos,start,dir,length,width),InLane(evadeOrigin,start,dir,length,width),damage);
        }
        void Threat(bool contact,bool atStart,int damage){
            if(evadeWindow>0&&(contact||atStart)){
                evadeWindow=0;
                Gain(20);
                dash=Max(0,dash-DashLimit*.45f);
                slow=Max(slow,.36f);evadeFlash=.78f;
                fx.Echo(player.model,evadeOrigin-Pos);
                fx.Sound(5);
            }
            if(contact)Hurt(damage);
        }

        void BeginSword(Vector3 target){
            power=0;charge=fullAge=evadeWindow=0;
            lockedTarget=target;
            if(Flat(target-Pos).sqrMagnitude>.025f)look=Flat(target-Pos).normalized;
            windup=Windup;
            immune=Max(immune,.39f);
            player.ResetPose();
            fx.Sound(7);
            fx.Sigil(Pos,Windup*.18f);
        }
        void Sword(){
            windup=-1;
            Vector3 start=player.Muzzle,dir=player.transform.forward;
            float distance=chapter?ShotDistance(start,dir,CanCharge):26;
            for(int i=enemies.Count-1;i>=0;i--){
                var e=enemies[i];
                float width=SwordRadius+(e.kind==4?1.38f:e.Heavy?.66f:.46f);
                if(!InLane(e.t.position,start,dir,distance,width,1.23f))continue;
                float along=Max(0,Vector3.Dot(e.t.position-start,dir));
                Hit(e,420,along,1,sword:true);
            }
            for(int i=rounds.Count-1;i>=0;i--){
                var t=rounds[i].t;
                if(!InLane(t.position,start,dir,distance,SwordRadius,1.23f))continue;
                fx.Burst(t.position,false,Aqua);
                Destroy(t.gameObject);rounds.RemoveAt(i);
            }
            fx.rail.Launch(start,start+dir*distance,1,view.transform,sword:true);
            fx.Shock(start,view.transform);
            fx.Ring(Pos+Vector3.up*.08f,4.3f,Aqua,.42f);
            fx.Ring(Pos+Vector3.up*.05f,3.8f,Snow,.32f);
            fx.Sound(8);
            shake=.18f;kick=1.3f;shot=.42f;
        }

        void Knockout(Enemy e,bool sword){
            if(!sword)Gain(8);
            combo++;comboTime=3.2f;
            if(e.kind==4)slow=Max(slow,.42f);
        }
        void ShowDamage(Enemy e,int damage,float distance,bool core,bool perfect,bool sword){
            labels.Add(new DamageLabel{
                point=e.t.position+Vector3.up*(e.kind==4?1.45f:1)+view.transform.right*((labels.Count%3-1)*.32f),
                text=(core?"核心 ":"")+(perfect?"完美 ":"")+damage,
                color=core?new Color32(255,150,96,255):perfect?Amber:sword?Aqua:Snow,
                age=-RailFX.Flight(distance),size=perfect||sword?32:core?25:20
            });
        }
        void Reward(string title,string effect,string key){
            rewardName=title;rewardEffect=effect;rewardKey=key;rewardTime=3.6f;
        }
    }
}
