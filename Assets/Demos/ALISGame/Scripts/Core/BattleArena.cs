using UnityEngine;
using System.Collections.Generic;

namespace SkyDeck
{
    // 把活动敌人、子弹和各自画面配对，管理清理和延迟回收。
    internal sealed class BattleArena
    {
        readonly DeckBattle scene;
        readonly Expedition chapter;
        public BattleArena(DeckBattle scene, Expedition chapter)
        {
            this.scene = scene;
            State.Position = scene.player.transform.position;
            this.chapter = chapter;
        }

        public Expedition Chapter => chapter;
        public CoreRuntime Cores;
        public readonly BattleModel State = new BattleModel();
        public readonly GameTimeSystem Time = new GameTimeSystem();
        public Vector3 Pos => State.Position;

        public void SetPosition(Vector3 position)
        {
            State.Position = position;
            scene.player.transform.position = position;
        }

        public CombatFeedbackView Feedback;
        public Sector RoomView;
        public RoomModel room;
        public float clock => Time.Clock;
        public float elapsed => Time.Elapsed;
        public List<Enemy> enemies => State.Enemies;
        readonly Dictionary<Enemy, EnemyView> views = new Dictionary<Enemy, EnemyView>();
        public EnemyView View(Enemy enemy) => views[enemy];

        public void Spawn(GameObject template, Enemy enemy)
        {
            var view = new EnemyView(template, enemy);
            if (enemy.Specialist) RobotTrim.Equip(view, scene.fx);
            views.Add(enemy, view);
            enemies.Add(enemy);
        }

        // A lethal rail hit transfers ownership of the shell to the delayed impact effect.
        // 轨道炮命中会延迟显示，先移出战斗列表，把外壳交给命中特效回收。
        public void Retire(Enemy enemy, float impactDistance = -1)
        {
            Cores?.Salvage(enemy,RailFX.Flight(impactDistance));
            if (impactDistance < 0) Object.Destroy(views[enemy].t.gameObject);
            views.Remove(enemy);
            enemies.Remove(enemy);
        }

        public List<ProjectileModel> rounds => State.Rounds;
        readonly Dictionary<ProjectileModel, ProjectileView> bolts = new Dictionary<ProjectileModel, ProjectileView>();

        public void Shoot(Vector3 start, Vector3 velocity)
        {
            var round = new ProjectileModel(start, velocity);
            bolts.Add(round, new ProjectileView(scene.bolt, start));
            rounds.Add(round);
        }

        public void Sync(ProjectileModel round) => bolts[round].MoveTo(round.Position);

        // 模型、显示和索引要同步清掉，否则下一帧仍可能判伤或留下残影。
        public void RemoveRound(int index)
        {
            var round = rounds[index];
            bolts[round].Remove();
            bolts.Remove(round);
            rounds.RemoveAt(index);
        }

        public bool Visible(Vector3 from, Vector3 to, float radius) =>
            LineOfSight.Visible(room, from, to, radius);

        public void ClearRounds()
        {
            foreach (var bolt in bolts.Values)
                bolt.Remove();
            bolts.Clear();
            rounds.Clear();
        }

        public void EmptyArena()
        {
            foreach (var view in views.Values)
                Object.Destroy(view.t.gameObject);
            views.Clear();
            enemies.Clear();
            ClearRounds();
            scene.fx.Clear();
            scene.orb.gameObject.SetActive(false);
        }
    }
}
