using UnityEngine;
using System.Collections.Generic;

namespace SkyDeck
{
    internal sealed class BattleArena
    {
        readonly DeckBattle scene;
        readonly Expedition chapter;
        public BattleArena(DeckBattle scene, Expedition chapter)
        {
            this.scene = scene;
            this.chapter = chapter;
        }

        public Expedition Chapter => chapter;
        public Vector3 Pos => scene.player.transform.position;

        public Sector room;
        public int wave, kills;
        public float clock, elapsed;
        public bool finished, paused, started, loading;
        public sealed class Round
        {
            public Transform t;
            public Vector3 velocity;
        }

        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly List<Round> rounds = new List<Round>();
        public bool Visible(Vector3 from, Vector3 to, float radius)
        {
            var line = BattleMath.Flat(to - from);
            if (line.sqrMagnitude > radius * radius) return false;
            if (!room) return true;
            float length = line.magnitude;
            if (length < .001f) return true;
            var dir = line / length;
            for (float t = .1f; t < length; t += .1f)
                if (room.Solid(from + t * dir, 0)) return false;
            return true;
        }

        public void ClearRounds()
        {
            foreach (var r in rounds)
                Object.Destroy(r.t.gameObject);
            rounds.Clear();
        }

        public void EmptyArena()
        {
            foreach (var e in enemies)
                Object.Destroy(e.t.gameObject);
            enemies.Clear();
            ClearRounds();
            scene.fx.Clear();
            scene.orb.gameObject.SetActive(false);
        }
    }
}
