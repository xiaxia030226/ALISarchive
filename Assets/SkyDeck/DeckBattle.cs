using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    public sealed partial class DeckBattle : MonoBehaviour
    {
        public Gunner player;
        public Camera view;
        public GameObject scout,guard,bolt;
        public Transform orb;
        public PulseFX fx;
        public float moveSpeed=5.6f, dashCooldown=1.6f, pulseCooldown=5;
        class Enemy{
            public Transform t;
            public int hp,max;
            public float timer,phase,hit;
            public Vector3 aim;
            public int kind;
            public float wind, rush;
            public bool Heavy=>max>65;
        }
        class Round{
            public Transform t;
            public Vector3 velocity;
        }
        readonly List<Enemy> enemies=new List<Enemy>();
        readonly List<Round> rounds=new List<Round>();
        const int Waves=3;
        int wave,hp,kills;
        float elapsed,clock,stride,shot,charge,dash,dodge,pulse,immune,hurt,kick,shake,banner,rest,hitMark;
        bool paused,finished,started;
        Vector3 dashDir,focus,cursor,look;
        float zoom=5.15f;
        static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
        static Vector3 Constrain(Vector3 p)=>new Vector3(Clamp(p.x,-14.5f,14.5f),p.y,Clamp(p.z,-5.23f,5.23f));
        Vector3 Pos=>player.transform.position;
        void Start(){
            scout.SetActive(false);guard.SetActive(false);bolt.SetActive(false);
            InitHud();
            chapter=GetComponent<Expedition>();
            if(chapter)BeginChapter();else ResetRun();
        }
        void OnDisable(){Cursor.visible=true;}
        void ResetRun(){
            foreach(var e in enemies)Destroy(e.t.gameObject);
            enemies.Clear();ClearRounds();fx.Clear();
            hp=100;kills=wave=0;
            shot=charge=dash=dodge=pulse=immune=hurt=kick=shake=elapsed=clock=stride=rest=hitMark=0;
            finished=paused=started=false;
            orb.gameObject.SetActive(false);
            player.transform.SetPositionAndRotation(new Vector3(-3.5f,0,0),Quaternion.Euler(0,145,0));
            look=player.transform.forward;
            focus=Pos+Vector3.right*2.6f;
            player.Pose(0,0,Vector3.zero,0,0,0);
            Follow(0);
            NextWave();
        }
        void NextWave(){
            wave++;banner=1.7f;
            int n=2+wave;
            for(int i=0;i<n;i++){
                bool heavy=i==n-1||(wave==3&&i==1);
                var t=Instantiate(heavy?guard:scout).transform;
                t.gameObject.SetActive(true);
                var point=wave==1?new Vector3(2.1f+i*1.88f,.9f,new[]{2.8f,-2.7f,.2f}[i]):
                    Pos+Quaternion.Euler(0,360f*i/n+wave*16,0)*new Vector3(0,.9f,7.8f);
                point=Constrain(point);
                if(Flat(point-Pos).magnitude<3)point=Constrain(Pos+new Vector3(Pos.x>0?-7:7,.9f,1.6f*(i-2)));
                t.position=point;
                t.rotation=Quaternion.LookRotation(Flat(Pos-point));
                int life=heavy?100:48;
                enemies.Add(new Enemy{t=t,hp=life,max=life,timer=2+i*.61f,phase=i*2.4f});
                fx.Ring(Flat(point)+Vector3.up*.04f,1.1f,PulseFX.Coral,.6f);
            }
        }
        void Follow(float dt){
            var goal=Pos+look*1.32f;
            goal.z=chapter?Clamp(goal.z,-4.25f,8.8f):Clamp(goal.z*.7f,-3.45f,3.45f);
            goal.x=Clamp(goal.x,-11.7f,11.7f);
            focus=Vector3.Lerp(focus,goal,1-Exp(-6*dt));
            view.orthographicSize=Max(zoom,5.5f/view.aspect);
            view.transform.position=focus+Vector3.up*1.28f-view.transform.forward*23+
                view.transform.right*(shake*Sin(clock*156))+view.transform.up*(shake*.56f*Cos(clock*198));
        }
        void Update(){TickBattle();DrawHud();}
        void TickBattle()
        {
            if(chapter){if(ChapterInput())return;}
            else if(Input.GetKeyDown(KeyCode.R)){ResetRun();return;}
            if(!chapter&&!finished&&Input.GetKeyDown(KeyCode.Escape))paused=!paused;
            if(Input.GetKeyDown(KeyCode.H))help=!help;
            Cursor.visible=paused||finished||!Application.isFocused;
            if(paused||finished)return;
            float dt=Min(Time.deltaTime,.05f);
            clock+=dt;
            fx.Tick(dt);
            zoom=Clamp(zoom-Input.mouseScrollDelta.y*.42f,3.25f,6.1f);
            if(!started&&!Input.GetMouseButton(0)&&!Input.GetMouseButton(1)&&!Input.GetKey(KeyCode.Space)&&
                !Input.GetKey(KeyCode.LeftShift)&&!Input.GetKey(KeyCode.E)&&!Input.GetKey(KeyCode.W)&&
                !Input.GetKey(KeyCode.S)&&!Input.GetKey(KeyCode.A)&&!Input.GetKey(KeyCode.D)){
                player.Pose(clock,0,Vector3.zero,0,0,0);
                Follow(0);
                foreach(var e in enemies)Hover(e);
                return;
            }
            started=true;
            elapsed+=dt;
            shot-=dt;immune-=dt;banner-=dt;hitMark-=dt;
            dash=Max(0,dash-dt);dodge=Max(0,dodge-dt);pulse=Max(0,pulse-dt);
            hurt=Max(0,hurt-dt);kick=Max(0,kick-dt*7);shake=MoveTowards(shake,0,dt*.85f);
            var move=Vector3.ClampMagnitude(new Vector3((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),0,
                (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0)),1);
            move=Quaternion.Euler(0,view.transform.eulerAngles.y,0)*move;
            Follow(dt);
            var ray=view.ScreenPointToRay(Input.mousePosition);
            cursor=ray.GetPoint((.84f-ray.origin.y)/ray.direction.y);
            if((!chapter||State.dash)&&dash<=0&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.LeftShift))){
                dashDir=move.sqrMagnitude>.1f?move:Flat(cursor-Pos).normalized;
                dodge=.16f;dash=DashLimit;immune=.33f;fx.Sound(3);
                fx.Ring(Pos+Vector3.up*.045f,1.65f,PulseFX.Cyan);
            }
            if(dodge>0){
                move=dashDir;
                fx.Dot(Pos+Vector3.up*.43f,.31f,PulseFX.Cyan,.16f);
            }
            Vector3 step=move*(dodge>0?18:moveSpeed)*(charge>0&&dodge<=0?.63f:1)*dt;
            if(chapter)MoveInRoom(step);
            else player.transform.position=Constrain(Pos+step);
            Vector3 toMouse=Flat(cursor-Pos);
            if(toMouse.sqrMagnitude>.025f)look=toMouse.normalized;
            // Compensate for the weapon being carried beside the body.
            player.transform.rotation=Quaternion.LookRotation(look)*Quaternion.Euler(0,-Asin(.337f/Max(1.4f,toMouse.magnitude))*Rad2Deg,0);
            stride+=dt*move.magnitude*15;
            if(CanCharge&&Input.GetMouseButton(1))charge=Min(1,charge+dt/(Chip(2)?.686f:.98f));
            player.Pose(clock,stride,move,kick,charge,dodge/.16f);
            orb.gameObject.SetActive(charge>0);
            orb.position=player.Muzzle;orb.localScale=Vector3.one*(.09f+charge*.25f+.03f*Sin(clock*28));
            if(charge>0&&!Input.GetMouseButton(1)){
                Fire(charge);charge=0;orb.gameObject.SetActive(false);
            }else if(shot<=0&&charge<=0&&Input.GetMouseButton(0))Fire(0);
            if(CanPulse&&Input.GetKeyDown(KeyCode.E)&&pulse<=0){
                pulse=pulseCooldown;
                if(chapter)PowerNearby();
                shake=.105f;fx.Sound(1);
                fx.Ring(Pos+Vector3.up*.07f,PulseRadius,PulseFX.Cyan);
                fx.Ring(Pos+Vector3.up*.12f,PulseRadius-.15f,Color.white,.4f);
                ClearRounds();
                for(int i=enemies.Count-1;i>=0;i--)
                    if(Flat(enemies[i].t.position-Pos).magnitude<=PulseRadius)Hit(enemies[i],60);
            }
            if(chapter){RunSector(dt);return;}
            foreach(var enemy in enemies)Think(enemy,dt);
            Fly(dt);
            if(hp<=0){finished=true;Cursor.visible=true;return;}
            if(enemies.Count==0){
                if(rest<=0){
                    ClearRounds();
                    if(wave==Waves){finished=true;fx.Sound(4);return;}
                    rest=1.85f;hp=Min(100,hp+20);fx.Sound(4);
                }
                rest-=dt;if(rest<=0)NextWave();
            }
        }

        void Fire(float energy)
        {
            bool strong=energy>=.75f;
            var start=player.Muzzle;
            Vector3 dir=player.transform.forward;
            float distance=chapter?ShotDistance(start,dir,strong):26;
            Enemy nearest=null;
            for(int i=enemies.Count-1;i>=0;i--){
                var e=enemies[i];
                Vector3 off=Flat(e.t.position-start);
                float along=Vector3.Dot(off,dir);
                float radius=e.kind==4?1.68f:(e.Heavy?.85f:.67f)+energy*.36f;
                if(along< -1.23f||along>distance||(off-along*dir).sqrMagnitude>radius*radius)continue;
                if(strong)Hit(e,RoundToInt(energy*120));
                else{nearest=e;distance=Max(.08f,along);}
            }
            if(nearest!=null)Hit(nearest,(Chip(1)?21:16)+RoundToInt(70*energy));
            Vector3 end=start+dir*distance;
            end.y=.87f;
            float width=.095f+.43f*energy;
            fx.Ray(start,end,width,PulseFX.Cyan,.14f+energy*.18f);
            fx.Ray(start+Vector3.up*width*.48f,end+Vector3.up*width*.48f,width*.53f,Color.white,.12f+energy*.14f);
            fx.Dot(start,.23f+.28f*energy,Color.white);
            fx.Sound(strong?1:0);
            shot=.155f+.24f*energy;shake=.026f+.124f*energy;kick=.58f+.42f*energy;
        }
        void Hit(Enemy e,int damage){
            if(e.kind==4 && e.wind>0)damage=Mathf.RoundToInt(damage*1.6f);
            e.hp-=damage;e.hit=.115f;hitMark=.12f;
            fx.Burst(e.t.position,e.hp<=0,e.hp<=0?new Color(1,.65f,.09f):PulseFX.Cyan);
            if(e.hp>0)return;
            fx.Sound(2);kills++;enemies.Remove(e);Destroy(e.t.gameObject);
        }
        void Hover(Enemy e){
            var p=e.t.position;p.y=.88f+.105f*Sin(clock*3+e.phase);e.t.position=p;
        }
        void Think(Enemy e,float dt){
            Vector3 p=e.t.position;
            Vector3 delta=Flat(Pos-p);
            Vector3 d=delta.normalized;
            e.timer-=dt;e.hit-=dt;
            if(e.timer>.55f){
                var velocity=d*Clamp((delta.magnitude-(e.Heavy?5:3.9f))*.85f,-1.7f,2.35f)
                    +Vector3.Cross(Vector3.up,d)*Sin(elapsed*1.5f+e.phase)*1.35f;
                foreach(var other in enemies){
                    if(e==other)continue;
                    var away=Flat(p-other.t.position);
                    if(away.magnitude<1.88f)velocity+=away.normalized*(1.88f-away.magnitude)*2;
                }
                e.t.position=chapter?room.Slide(p,velocity*dt):Constrain(p+velocity*dt);
                e.aim=d;
            }
            Hover(e);
            if(e.aim.sqrMagnitude>.5f)e.t.rotation=Quaternion.LookRotation(e.aim)*Quaternion.Euler(-10,0,e.hit>0?16:5*Sin(clock*3+e.phase));
            if(e.timer>0)return;
            for(int i=e.Heavy?-1:0;i<=(e.Heavy?1:0);i++){
                var t=Instantiate(bolt,e.t.position,Quaternion.identity).transform;
                t.gameObject.SetActive(true);
                rounds.Add(new Round{t=t,velocity=Quaternion.Euler(0,14*i,0)*e.aim*(3.5f+wave*.45f)});
            }
            fx.Dot(e.t.position+e.aim*.51f,.33f,PulseFX.Coral);
            e.timer=(e.Heavy?3.7f:3.1f)-wave*.22f;
        }
        void Fly(float dt){
            for(int i=rounds.Count-1;i>=0;i--){
                var r=rounds[i];var p=r.t.position+r.velocity*dt;r.t.position=p;
                if(chapter?!room.Solid(p,.07f):Abs(p.x)<16&&Abs(p.z)<6.6f){
                    if(Flat(Pos-p).sqrMagnitude>.29f||immune>0)continue;
                    Hurt(12);
                }
                Destroy(r.t.gameObject);rounds.RemoveAt(i);
            }
        }
        void ClearRounds(){foreach(var r in rounds)Destroy(r.t.gameObject);rounds.Clear();}
    }
}