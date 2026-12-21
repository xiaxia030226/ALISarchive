using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleMath;
using static SkyDeck.BattleColors;
using System.Collections.Generic;

namespace SkyDeck
{
    internal sealed class CombatSkills
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly SkillRuntime skills;
        public CombatSkills(DeckBattle scene, BattleArena arena, SkillRuntime skills)
        {
            this.scene = scene;
            this.arena = arena;
            this.skills = skills;
        }

        public int hp;
        public int Shield { get; private set; }
        public float ShieldTime { get; private set; }
        bool shieldUsed;
        public bool Equipped(int id) => loadout != null && loadout.Equipped(id);
        public event System.Action Resetting;
        public float shot, charge, dash, dodge, pulse, immune, hurt, kick, shake, hitMark;
        public Vector3 look;
        public ChipLoadout loadout { get; private set; }
        public int MaxHealth => loadout?.MaxHealth ?? 100;
        public bool CanCharge => !arena.Chapter || arena.Chapter.data.Clear(1);
        public bool CanPulse => !arena.Chapter || arena.Chapter.data.HasPower;
        public float DashLimit => loadout?.DashTime(scene.dashCooldown) ?? scene.dashCooldown;
        public float PulseRadius => loadout?.PulseRadius(scene.balance.pulseRadius) ?? scene.balance.pulseRadius;

        public void BindLoadout(ChipLoadout equipment)
        {
            loadout = equipment;
            RefreshSkills();
        }

        public void RefreshSkills() => skills.Configure(scene.skillGraphs, loadout);
        public void TickCooldowns(float dt)
        {
            ShieldTime = Max(0, ShieldTime - dt);
            if (ShieldTime <= 0 || !Equipped(ChipCatalog.Shield)) Shield = 0;
            shot -= dt;
            immune -= dt;
            hitMark -= dt;
            dash = Max(0, dash - dt);
            dodge = Max(0, dodge - dt);
            pulse = Max(0, pulse - dt);
            hurt = Max(0, hurt - dt);
            kick = Max(0, kick - dt * 7);
            shake = MoveTowards(shake, 0, dt * .85f);
        }

        public void ResetTimers(bool full)
        {
            shot = charge = kick = shake = hurt = hitMark = dodge = 0;
            if (full)
            {
                hp = MaxHealth;
                dash = pulse = immune = 0;
            }
        }

        public float Windup => scene.balance.swordWindup;
        public float SwordRadius => scene.balance.swordRadius;

        public int power, combo;
        public float fullAge, windup = -1, closeUp, slow, evadeWindow, evadeFlash, comboTime, playerLoss, arrival, rewardTime;
        public Vector3 lockedTarget, evadeOrigin;
        public string rewardName, rewardEffect, rewardKey;
        public bool Casting => windup >= 0;
        public bool Perfect => charge >= 1 && fullAge <= scene.balance.perfectWindow + (loadout?.ExtraWindow ?? 0);

        public struct DamageLabel
        {
            public Vector3 point;
            public string text;
            public Color color;
            public float age;
            public int size;
        }

        public readonly List<DamageLabel> labels = new List<DamageLabel>(24);
        public void ResetCombat(bool resetPower)
        {
            Resetting?.Invoke();
            Shield = 0;
            ShieldTime = 0;
            shieldUsed = false;
            skills.Reset();
            if (resetPower)
                power = 0;
            windup = -1;
            combo = 0;
            closeUp = slow = evadeWindow = evadeFlash = comboTime = playerLoss = arrival = rewardTime = fullAge = 0;
            labels.Clear();
        }

        // Only combat simulation slows down. The cast, UI and camera run on
        // real time and are frozen by the existing pause/map early returns.
        public float AdvanceCombat(float real)
        {
            float dt = real * (Casting ? .18f : slow > 0 ? .32f : 1);
            if (Casting)
                windup = Max(0, windup - real);
            closeUp = MoveTowards(closeUp, Casting ? 1 : 0, real * (Casting ? 2.5f : 4));
            slow = Max(0, slow - real);
            evadeFlash = Max(0, evadeFlash - real);
            evadeWindow = Max(0, evadeWindow - dt);
            arrival = Max(0, arrival - real);
            rewardTime = Max(0, rewardTime - real);
            comboTime = Max(0, comboTime - dt);
            if (comboTime <= 0)
                combo = 0;
            if (hurt < .21f)
                playerLoss = Max(0, playerLoss - dt * 65);
            foreach (var e in arena.enemies)
                if (e.hit < .05f)
                    e.loss = Max(0, e.loss - dt * Max(135, e.max * .7f));
            for (int i = labels.Count - 1; i >= 0; i--)
            {
                var label = labels[i];
                label.age += label.age < 0 ? dt : real;
                if (label.age > .68f)
                    labels.RemoveAt(i);
                else
                    labels[i] = label;
            }

            return dt;
        }

        public void UpdateCharge(float dt, bool holding)
        {
            if (charge >= 1)
            {
                fullAge += dt;
                return;
            }

            if (!holding)
                return;
            float duration = loadout?.ChargeTime(scene.balance.chargeTime) ?? scene.balance.chargeTime;
            float elapsedCharge = charge * duration + dt;
            charge = Min(1, elapsedCharge / duration);
            if (charge < 1)
                return;
            fullAge = elapsedCharge - duration;
            scene.fx.Sound(5);
            scene.fx.Ring(arena.Pos + Vector3.up * .06f, 1.4f, Amber, .22f);
        }

        public void Gain(int amount)
        {
            power = Min(100, power + amount);
        }

        public void StartEvade(Vector3 dashDir)
        {
            evadeOrigin = arena.Pos;
            evadeWindow = immune <= 0 ? scene.balance.evadeWindow : 0;
            scene.player.BeginRoll(dashDir);
        }

        public void BeamThreat(Vector3 start, Vector3 dir, float length, float width, int damage)
        {
            Threat(InLane(arena.Pos, start, dir, length, width), InLane(evadeOrigin, start, dir, length, width), damage);
        }

        public void Threat(bool contact, bool atStart, int damage)
        {
            if (evadeWindow > 0 && (contact || atStart))
            {
                evadeWindow = 0;
                Gain(scene.balance.evadeEnergy);
                skills.Signal(SkillEvent.PerfectDodge, arena.Pos + Vector3.up * .84f);
                dash = Max(0, dash - DashLimit * scene.balance.evadeRefund);
                slow = Max(slow, .36f);
                evadeFlash = .78f;
                scene.fx.Echo(scene.player.model, evadeOrigin - arena.Pos);
                scene.fx.Sound(5);
            }

            if (contact)
                Hurt(damage);
        }

        public void Hurt(int damage)
        {
            if (immune > 0)
                return;
            if (Shield > 0)
            {
                int absorbed = Min(Shield, damage);
                Shield -= absorbed;
                damage -= absorbed;
                scene.fx.Ring(arena.Pos, 1.4f, Aqua);
                if (damage == 0) { immune = .35f; return; }
            }
            playerLoss += Min(hp, damage);
            hp = Max(0, hp - damage);
            if (!shieldUsed && hp > 0 && hp * 100 <= MaxHealth * 35 && Equipped(ChipCatalog.Shield))
            {
                shieldUsed = true;
                Shield = loadout.Catalog.shieldPoints;
                ShieldTime = loadout.Catalog.shieldDuration;
                scene.fx.Ring(arena.Pos, 2.3f, Aqua);
                scene.fx.Sound(4);
            }
            immune = .68f;
            hurt = .34f;
            shake = .09f;
            scene.fx.Burst(arena.Pos + Vector3.up, false, PulseFX.Coral);
            scene.fx.Sound(2);
        }

        public void Knockout(Enemy e, bool sword)
        {
            if (!sword)
                Gain(scene.balance.killEnergy);
            combo++;
            comboTime = 3.2f;
            if (e.kind == EnemyKind.Sentinel || e.kind == EnemyKind.Elite)
                slow = Max(slow, .42f);
        }

        public void ShowDamage(Enemy e, int damage, float distance, bool core, bool perfect, bool sword)
        {
            labels.Add(new DamageLabel
            {
                point = e.t.position + Vector3.up * (e.kind == EnemyKind.Sentinel ? 1.45f : 1)
                    + scene.view.transform.right * ((labels.Count % 3 - 1) * .32f),
                text = (core ? "核心 " : "") + (perfect ? "完美 " : "") + damage,
                color = core ? new Color32(255, 150, 96, 255) : perfect ? Amber : Snow,
                age = -RailFX.Flight(distance),
                size = perfect || sword ? 32 : core ? 25 : 20
            });
        }

        public void Reward(string title, string effect, string key)
        {
            rewardName = title;
            rewardEffect = effect;
            rewardKey = key;
            rewardTime = 3.6f;
        }
    }
}
