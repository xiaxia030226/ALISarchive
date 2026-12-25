using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed partial class PlayerWeapons
    {
        sealed class Shot
        {
            public Vector3 origin, dir;
            public float limit, travelled;
            public bool secondary;
            public GameObject body;
        }
        sealed class Flash
        {
            public GameObject body;
            public float age, duration;
        }
        readonly List<Shot> shots=new List<Shot>();
        readonly List<Flash> flashes=new List<Flash>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        GameObject gun, preview, charge;
        float recoil;
        void ClearRail()
        {
            foreach(var shot in shots) Object.Destroy(shot.body);
            foreach(var flash in flashes) Object.Destroy(flash.body);
            shots.Clear();
            flashes.Clear();
            Object.Destroy(gun);
            Object.Destroy(preview);
            Object.Destroy(charge);
            gun=preview=charge=null;
            recoil=0;
        }
        GameObject Make(string key,Vector3 at,Vector3 dir,float width,float length)
        {
            var obj=Campus.Art(key,scene.fx.transform,at);
            if(obj) Align(obj,at,dir,width,length);
            return obj;
        }
        static void Align(GameObject obj,Vector3 at,Vector3 dir,float width,float length)
        {
            obj.transform.SetPositionAndRotation(at,Quaternion.LookRotation(dir));
            obj.transform.localScale=new Vector3(width,width,length);
        }
        void Phase(GameObject obj,float t)
        {
            foreach(var r in obj.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                block.SetFloat("_Phase",Clamp01(t));
                r.SetPropertyBlock(block);
            }
        }
        public void Pose()
        {
            if(!arena.Chapter)return;
            var at=scene.player.Muzzle;
            var dir=scene.player.transform.forward;
            float t=combat.Casting ? 1-combat.Weapon.windup/combat.Weapon.Windup : 0;
            if(!gun)gun=Make("RailGun",at,dir,1,1);
            if(gun)
            {
                Align(gun,at-dir*.13f*recoil,dir,1,1);
                float spread=combat.Casting ? Lerp(.19f,.30f,t) : combat.power>=100 ? .19f : .10f+.20f*recoil;
                foreach(Transform part in gun.transform)
                {
                    if(part.name=="Bore")part.gameObject.SetActive(spread>.101f);
                    if(part.name!="LeftRail" && part.name!="RightRail")continue;
                    var p=part.localPosition;
                    p.x=part.name=="LeftRail" ? -spread:spread;
                    part.localPosition=p;
                }
            }
            if(preview)preview.SetActive(combat.Casting);
            if(charge)charge.SetActive(combat.Casting);
            if(!combat.Casting)return;
            float distance=mode.ShotDistance(at,dir,true);
            if(!preview)preview=Make("AimLine",at,dir,1,1);
            if(!charge)charge=Make("Charge",at,dir,1,1);
            if(preview)
            {
                at.y=.035f;
                Align(preview,at,dir,combat.SwordRadius*2,distance);
                Phase(preview,t);
            }
            if(charge)
            {
                Align(charge,scene.player.Muzzle,dir,1,1);
                Phase(charge,t);
                scene.orb.gameObject.SetActive(false);
            }
        }
        void Beam(Vector3 at,Vector3 dir,float distance)
        {
            recoil=1;
            if(preview)preview.SetActive(false);
            if(charge)charge.SetActive(false);
            FlashAt("Laser",at,dir,combat.SwordRadius*2,distance,.35f);
        }
        void FlashAt(string key,Vector3 at,Vector3 dir,float width,float length,float duration)
        {
            var body=Make(key,at,dir,width,length);
            if(body)flashes.Add(new Flash{body=body,duration=duration});
        }
        void Launch(Vector3 at,Vector3 dir,float limit,bool secondary)
        {
            shots.Add(new Shot{origin=at,dir=dir,limit=limit,secondary=secondary,
                body=Make("Bolt",at,dir,.128f,.72f)});
        }
        internal static Enemy Sweep(List<Enemy> enemies,Vector3 start,Vector3 dir,float from,ref float end,float wall)
        {
            Enemy target=null;
            foreach(var e in enemies)
            {
                var offset=Flat(e.Position-start);
                float t=Vector3.Dot(offset,dir);
                float radius=e.kind==EnemyKind.Sentinel ? 1.68f:e.Large ? .85f:.67f;
                float square=radius*radius-(offset-t*dir).sqrMagnitude;
                if(square<0 || t>wall || t< -1.23f)continue;
                float chord=Sqrt(square);
                if(t+chord<from && from>0 || t-chord>end)continue;
                end=Max(from,t-chord);
                target=e;
            }
            return target;
        }
        public void Advance(float dt)
        {
            recoil=Max(0,recoil-dt/.35f);
            for(int i=flashes.Count-1;i>=0;i--)
            {
                var f=flashes[i];
                if(f.body && (f.age+=dt)<f.duration){Phase(f.body,f.age/f.duration);continue;}
                Object.Destroy(f.body);
                flashes.RemoveAt(i);
            }
            for(int i=shots.Count-1;i>=0;i--)
            {
                var s=shots[i];
                float end=Min(s.limit,s.travelled+30*dt);
                var hit=Sweep(arena.enemies,s.origin,s.dir,s.travelled,ref end,s.limit);
                if(!s.secondary && mode is ChapterFlow flow)
                    flow.CheckRelays(s.origin+s.dir*s.travelled,s.dir,end-s.travelled);
                s.travelled=end;
                var at=s.origin+s.dir*end;
                if(hit==null && end<s.limit)
                {
                    if(s.body) s.body.transform.position=at-s.dir*Min(.72f,end);
                    continue;
                }
                Object.Destroy(s.body);
                shots.RemoveAt(i);
                if(hit!=null || end<26)FlashAt("Spark",at,-s.dir,.65f,.65f,.14f);
                if(hit==null)continue;
                if(!s.secondary)
                {
                    arena.Cores?.TriggerAt(Trigger.Shot,at,hit);
                    combat.Gain(scene.balance.normalEnergy);
                    skills.Signal(SkillEvent.NormalHit,hit.Position,hit);
                }
                damage.Hit(hit,scene.balance.ShotDamage(0,false,0),0,secondary:s.secondary,origin:s.origin);
            }
        }
    }
}
