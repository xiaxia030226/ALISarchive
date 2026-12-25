using UnityEngine;
using System.Collections.Generic;

namespace SkyDeck
{
    // 维护运行状态、位置、计数与活动列表。同文件还定义弹体位置和速度。
    internal enum GamePhase { Loading, Finished, Paused, Ready, Playing }

    internal sealed class BattleModel
    {
        public int wave, kills;
        public bool finished, paused, started, loading;
        public GamePhase Phase => loading ? GamePhase.Loading :
            finished ? GamePhase.Finished : paused ? GamePhase.Paused :
            started ? GamePhase.Playing : GamePhase.Ready;
        public Vector3 Position;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<ProjectileModel> Rounds = new List<ProjectileModel>();

        public void AdvanceDamageBars(float dt)
        {
            foreach (var e in Enemies)
                if (e.hit < .05f)
                    e.loss = Mathf.Max(0, e.loss - dt * Mathf.Max(135, e.max * .7f));
        }
    }

    internal sealed class ProjectileModel
    {
        public Vector3 Position;
        public readonly Vector3 Velocity;

        public ProjectileModel(Vector3 position, Vector3 velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        public Vector3 Advance(float delta) => Position += Velocity * delta;
    }
}
