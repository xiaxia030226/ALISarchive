using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;

namespace SkyDeck
{
    internal sealed class PatrolAI
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly CombatSkills combat;
        readonly EnemyAttacks attacks;
        readonly System.Action<EnemyKind,Vector3,int> spawn;

        public PatrolAI(DeckBattle scene, BattleArena arena, CombatSkills combat, EnemyAttacks attacks,
            System.Action<EnemyKind,Vector3,int> spawn)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.attacks = attacks;
            this.spawn = spawn;
        }

        public void Tick(Enemy e, float dt)
        {
            e.timer -= dt;
            e.hit -= dt;
            Vector3 p = e.t.position;
            Vector3 delta = Flat(arena.Pos - p);
            Vector3 d = delta.normalized;
            var kind = e.kind;
            if (kind == EnemyKind.Phantom)
            {
                e.revealed -= dt;
                e.Cloak(e.revealed <= 0 && e.timer > .75f);
            }
            if (kind == EnemyKind.Mortar && e.timer <= 1.12f && e.wind <= 0)
            {
                e.target = arena.Pos;
                e.wind = 1;
                scene.fx.Ring(e.target + Vector3.up*.05f, 2.4f, PulseFX.Coral, 1.12f);
            }
            if (kind == EnemyKind.Mortar && e.wind > 0)
            {
                float t = Clamp01(1 - e.timer / 1.12f);
                var shell = Vector3.Lerp(p,e.target,t) + Vector3.up * (12*t*(1-t));
                scene.fx.Dot(shell,.21f,Color.yellow,.08f);
                scene.fx.Dot(e.target+Vector3.up*.06f,.18f,PulseFX.Coral,.08f);
            }
            if (e.timer > (e.Beam ? .82f : .55f))
            {
                if (d.sqrMagnitude > .01f)
                {
                    e.aim = Vector3.RotateTowards(e.aim,d,dt*(kind==EnemyKind.Bulwark?1.25f:4.5f),0);
                    e.t.rotation = Quaternion.LookRotation(e.aim);
                }
                if (kind != EnemyKind.Turret && kind != EnemyKind.Mortar)
                {
                    float range = kind==EnemyKind.Bulwark ? 2.8f : kind==EnemyKind.Phantom ? 4 : 6.2f;
                    float speed = kind==EnemyKind.Phantom ? 3.6f : 1.7f;
                    var motion = d*Clamp(delta.magnitude-range,-1,1)
                        + Vector3.Cross(d,Vector3.up)*Sin(arena.clock+e.phase)*.55f;
                    e.t.position = arena.room.Slide(p,motion*speed*dt);
                }
            }
            if (e.timer > 0) return;
            if (e.rig) e.rig.Fire(arena.clock);
            if (e.flight) e.flight.Shoot(arena.clock);
            switch(kind)
            {
                case EnemyKind.Medic:
                    var patient = Patient(e);
                    if (patient == null) attacks.Pellet(p,e.aim,4);
                    else
                    {
                        patient.hp = Min(patient.max,patient.hp + scene.balance.healAmount);
                        scene.fx.Ray(p,patient.t.position,.13f,Color.green,.42f);
                        scene.fx.Ring(Flat(patient.t.position),1.2f,Color.green);
                    }
                    e.timer = 1.5f;
                    break;
                case EnemyKind.Mortar:
                    scene.fx.Burst(e.target,true,PulseFX.Coral);
                    combat.Threat(Flat(arena.Pos-e.target).magnitude < 2.4f,
                        Flat(combat.evadeOrigin-e.target).magnitude < 2.4f,scene.balance.mortarDamage);
                    e.wind = 0;
                    e.timer = 3.1f;
                    break;
                case EnemyKind.Turret:
                    attacks.Laser(e,.32f);
                    e.timer = 2.55f;
                    break;
                case EnemyKind.Carrier:
                    if (e.cycles < 3 && arena.enemies.Count < 6)
                    {
                        var offset = Vector3.Cross(e.aim,Vector3.up) * (e.cycles%2==0 ? 2 : -2);
                        var landing = arena.room.Slide(p,offset);
                        spawn(EnemyKind.Scout,landing,e.cycles);
                        scene.fx.Ray(p,landing,.08f,PulseFX.Cyan,.28f);
                    }
                    else attacks.Pellet(p,e.aim,4);
                    e.timer = 4;
                    break;
                case EnemyKind.Elite:
                    if (e.Beam) attacks.Laser(e,.38f);
                    else if (e.cycles%3==0)
                        for(int i=-2;i<=2;i++) attacks.Pellet(p,Quaternion.Euler(0,i*15,0)*e.aim,5);
                    else
                        for(int i=0;i<12;i++) attacks.Pellet(p,Quaternion.Euler(0,30*i,0)*e.aim,3.8f);
                    e.timer = 1.88f;
                    break;
                default:
                    attacks.Pellet(p,e.aim,kind==EnemyKind.Phantom ? 6 : 4);
                    e.timer = kind==EnemyKind.Phantom ? 3 : 2.3f;
                    break;
            }
            e.cycles++;
        }

        Enemy Patient(Enemy medic)
        {
            Enemy best = null;
            foreach (var e in arena.enemies)
            {
                if (e == medic || e.hp >= e.max || !arena.Visible(medic.t.position,e.t.position,9)) continue;
                if (best == null || e.hp*best.max < best.hp*e.max) best = e;
            }
            return best;
        }
    }
}
