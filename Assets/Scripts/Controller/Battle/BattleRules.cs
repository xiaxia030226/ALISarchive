using System;
using UnityEngine;

namespace SkyDeck
{
    // Only original attacks query this dispatcher. Echoes and side shots are terminal effects.
    internal sealed class BattleRules
    {
        readonly GameplayCatalog catalog;
        readonly Progress state;
        int trialMask = -1;
        public int Active => trialMask >= 0 ? trialMask : state.book.bugs;
        int lastMask = -1;
        string titles;
        public string ActiveTitles
        {
            get
            {
                if (lastMask == Active) return titles;
                lastMask = Active;
                titles = "";
                foreach (var rule in catalog.rules)
                    if ((lastMask & rule.bit) != 0) titles += (titles.Length == 0 ? "" : "  ") + rule.title;
                return titles;
            }
        }
        public bool Borrowing => trialMask >= 0;
        public BattleRules(GameplayCatalog catalog, Progress state)
        {
            this.catalog = catalog;
            this.state = state;
        }
        public void Enter(bool trial)
        {
            trialMask = -1;
            if (!trial) return;
            trialMask = state.book.bugs;
            foreach (var rule in catalog.rules)
                if (rule.borrow) trialMask |= rule.bit;
        }
        public bool Toggle(int bit)
        {
            foreach (var rule in catalog.rules)
            {
                if (rule.bit != bit || !rule.Available(state, Borrowing)) continue;
                if (Borrowing) trialMask ^= bit;
                else state.book.bugs ^= bit;
                return true;
            }
            return false;
        }
        public int Capture(RuleEffect effect, Faction side)
        {
            int snapshot = 0;
            foreach (var rule in catalog.rules)
                if (rule.effect == effect && (rule.sides & side) != 0 && (Active & rule.bit) != 0)
                    snapshot |= rule.bit;
            return snapshot;
        }
        public void WarnEcho(PulseFX fx, int snapshot, Vector3 point, float radius, float delay)
        {
            foreach (var rule in catalog.rules)
                if ((snapshot & rule.bit) != 0)
                    fx.Ring(point + Vector3.up * .11f, radius, Color.yellow, delay + rule.delay);
        }

        public void ScheduleEcho(SkillFields fields, int snapshot, Vector3 point, float radius,
            int amount, float initialDelay, bool hostile, Color color)
        {
            foreach (var rule in catalog.rules)
                if ((snapshot & rule.bit) != 0)
                    fields.Schedule(point, radius, amount, initialDelay + rule.delay, hostile, true, color);
        }

        public void Shots(Faction side, Vector3 origin, Vector3 direction, float speed,
            Action<Vector3, Vector3, float> emit)
        {
            int snapshot = Capture(RuleEffect.SideShot, side);
            if (snapshot == 0) return;
            foreach (var rule in catalog.rules)
                if ((snapshot & rule.bit) != 0)
                {
                    float angle = side == Faction.Player ? rule.playerAngle : rule.enemyAngle;
                    emit(origin, Quaternion.Euler(0, angle, 0) * direction, speed);
                }
        }
    }
}
