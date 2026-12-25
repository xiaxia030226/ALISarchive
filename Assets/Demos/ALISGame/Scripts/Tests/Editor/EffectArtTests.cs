using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace SkyDeck.Tests
{
    public sealed class EffectArtTests
    {
        [TestCase(EnemyKind.Mine, "Blast")]
        [TestCase(EnemyKind.Medic, "Repair")]
        [TestCase(EnemyKind.Bulwark, "Guard")]
        public void DropsUseInventoryEmblemsAndLandAtGroundLevel(EnemyKind kind, string emblem)
        {
            var root = new GameObject();
            try
            {
                var id = GameplayCatalog.Load().DropFor(kind).id;
                Assert.AreEqual(emblem, CoreDropView.Icon(id).ToString());
                var view = new CoreDropView(root.transform, id, Vector3.up, 0, .1f);
                Assert.IsFalse(view.Visible);
                view.Tick(.1f);
                Assert.IsTrue(view.Visible);
                Assert.Greater(view.Elevation, .4f);
                view.Tick(1.5f);
                var mesh = root.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.AreEqual(emblem, mesh.name);
                Assert.IsNotNull(root.GetComponentInChildren<MeshRenderer>().sharedMaterial);
                Assert.AreEqual(0, mesh.bounds.min.y + view.Elevation, .05f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(EnemyKind.Mine)]
        [TestCase(EnemyKind.Medic)]
        [TestCase(EnemyKind.Bulwark)]
        public void OnlyFirstKillDropsAnUncollectedCoreAndInventorySurvivesRoomReset(EnemyKind kind)
        {
            var root = new GameObject();
            try
            {
                var scene = root.AddComponent<DeckBattle>();
                scene.player = root.AddComponent<Gunner>();
                scene.fx = root.AddComponent<PulseFX>();
                var chapter = root.AddComponent<Expedition>();
                chapter.data = new Progress();
                var book = new CoreBook();
                book.Initialize(chapter.data);
                book.sampled = true;
                var arena = new BattleArena(scene, chapter)
                {
                    room = new RoomModel(1, Vector2.one, null, null)
                };
                var player = new PlayerModel(null, 1.6f);
                var cores = new CoreRuntime(scene, arena, player, null, null);
                var def = cores.Catalog.DropFor(kind);
                var first = new Enemy(kind, Vector3.right, Vector3.forward, 1, 0, 0);
                var second = new Enemy(kind, Vector3.zero, Vector3.forward, 1, 0, 0);
                cores.Salvage(first, .3f);
                cores.Salvage(second, 0);
                if(def.id==1)
                {
                    Assert.IsEmpty(cores.scraps,"Blast is granted at training clear or power-on.");
                    return;
                }
                Assert.IsNull(cores.Nearest(false), "The first core is still in flight");
                Assert.AreEqual(1, cores.scraps.FindAll(s => !s.taken).Count);
                Assert.AreEqual(first.Position, cores.scraps[0].point);
                cores.CollectMissed();
                Assert.IsTrue(book.Knows(def.id));
                Assert.AreEqual(0, book.hand);
                Assert.IsFalse(cores.scraps.Exists(s => !s.taken));
                player.ResetCombat(true);
                cores.Salvage(second, 0);
                Assert.IsNull(cores.Nearest(false));
                if (def.hardware)
                {
                    Assert.IsNotNull(cores.Nearest(true));
                    Assert.AreEqual("Chassis", root.transform.Find("Core | Chassis").GetComponent<MeshFilter>().sharedMesh.name);
                }
                else Assert.IsEmpty(cores.scraps);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ShieldPartsCanBeConsumedInEitherOrder(bool takeFirst)
        {
            var root = new GameObject();
            PrismFX effects = null;
            try
            {
                var scene = root.AddComponent<DeckBattle>();
                scene.player = root.AddComponent<Gunner>();
                scene.fx = root.AddComponent<PulseFX>();
                var chapter = root.AddComponent<Expedition>();
                chapter.data = new Progress();
                new CoreBook().Initialize(chapter.data);
                var arena = new BattleArena(scene, chapter);
                var orb = new GameObject();
                orb.transform.SetParent(root.transform);
                orb.AddComponent<MeshRenderer>();
                effects = scene.fx.prism = new PrismFX(root.transform, root.transform, orb.transform, arena);
                var player = new PlayerModel(null, 1.6f);
                var cores = new CoreRuntime(scene, arena, player, null, null);
                cores.Drop(3, Vector3.up);
                var part = cores.Nearest(false);
                Assert.AreSame(part, cores.Nearest(true));
                if (takeFirst) cores.Take(part);
                else cores.Discharge(part);
                Assert.IsTrue(part.view.Visible);
                Assert.AreSame(part, cores.Nearest(takeFirst));
                Assert.IsNull(cores.Nearest(!takeFirst));
                var filter = root.transform.Find("Core | Guard").GetComponent<MeshFilter>();
                Assert.AreEqual(takeFirst ? "Chassis" : "Guard", filter.sharedMesh.name);
                if (takeFirst) cores.Discharge(part);
                else cores.Take(part);
                Assert.IsFalse(part.view.Visible);
                Assert.IsNull(cores.Nearest(true));
                Assert.IsNull(cores.Nearest(false));
                cores.Drop(1, Vector3.zero, .3f);
                Assert.IsNull(cores.Nearest(false));
                player.ResetCombat(true);
                Assert.IsEmpty(cores.scraps);
                Assert.IsNull(root.transform.Find("Core | Blast"));
            }
            finally
            {
                effects?.Dispose();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ResolvedFieldsAndCancelledWarningsVanishBeforeTheNextTick()
        {
            var root = new GameObject();
            PrismFX effects = null;
            try
            {
                var scene = root.AddComponent<DeckBattle>();
                scene.player = root.AddComponent<Gunner>();
                var arena = new BattleArena(scene, null);
                var orb = new GameObject();
                orb.transform.SetParent(root.transform);
                orb.AddComponent<MeshRenderer>();
                orb.SetActive(false);
                effects = new PrismFX(root.transform, root.transform, orb.transform, arena);
                var enemy = new Enemy(EnemyKind.Mine, Vector3.zero, Vector3.forward, 1, .7f, 0) { wind=.7f };
                arena.enemies.Add(enemy);
                var heal = new SkillFields.Field { radius=2, remaining=3, heal=true };
                effects.Warning(enemy, Vector3.zero, 2.28f, .78f);
                effects.Repair(heal);
                effects.Tick(.1f);
                effects.Draw();
                var batch = root.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.AreEqual(8, batch.vertexCount);
                arena.enemies.Remove(enemy);
                effects.Draw();
                Assert.AreEqual(4, batch.vertexCount);
                heal.remaining = 0;
                effects.Draw();
                Assert.AreEqual(0, batch.vertexCount);
            }
            finally
            {
                effects?.Dispose();
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("Prism")]
        [TestCase("EvadeEcho")]
        [TestCase("RailLight")]
        public void CombatShaderCompiles(string key)
        {
            var shader = Resources.Load<Shader>("ALISGame/" + key);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
        }
    }
}
