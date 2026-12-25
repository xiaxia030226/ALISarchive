using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SkyDeck.Tests
{
    public sealed class ChapterRefitTests
    {
        [Test]
        public void MovingCoreAndSwappingEventsNeverDuplicatesEither()
        {
            var book = new CoreBook();
            book.Initialize(new Progress());
            book.Learn(1, true);
            book.Install(2);
            book.Install(1);
            CollectionAssert.AreEqual(new[] { 0, 1, 0 }, book.slots);
            book.Learn(2, true);
            book.Install(1);
            Assert.IsTrue(book.Knows(1));
            book.SetTrigger(0, 2);
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, book.triggers);
            book.SetTrigger(1, 4);
            Assert.AreEqual(2, book.slots[1]);
            Assert.AreEqual(4, book.triggers[1]);
        }

        [Test]
        public void LegacySavesGrantPassedTutorialsWithoutActivatingOldChipsOrBugs()
        {
            var p = JsonUtility.FromJson<Progress>("{\"cleared\":31,\"gates\":128,\"equipped\":3,\"found\":17}");
            var b = p.book = new CoreBook();
            b.Initialize(p);
            Assert.IsTrue(b.registered && b.sampled && b.tested && b.Seen(13));
            Assert.IsFalse(b.Seen(17));
            Assert.AreEqual(3, p.equipped);
            Assert.AreEqual(17, p.found);
            Assert.AreEqual(0, b.bugs);
            CollectionAssert.AreEqual(new int[3], b.slots);
            b.scene = 17;
            b.line = 3;
            b.Learn(1, true);
            b.Install(2);
            b.bugs = 3;
            var saved = JsonUtility.FromJson<Progress>(JsonUtility.ToJson(p));
            saved.book.Initialize(saved);
            Assert.AreEqual(1, saved.book.bugs);
            Assert.AreEqual(17, saved.book.scene);
            Assert.AreEqual(3, saved.book.line);
            Assert.AreEqual(1, saved.book.slots[2]);
        }

        [Test]
        public void DialogueKeepsBothYuukaSpeakersAndValidExpressionIndices()
        {
            var episode = JsonUtility.FromJson<DialogueData>(Resources.Load<TextAsset>("ALISGame/Chapter/Dialogue").text);
            Assert.AreEqual(27, episode.scenes.Length);
            Assert.IsFalse(episode.scenes.Skip(2).Take(14).SelectMany(s => s.lines).Any(l => l.row == 4));
            var intro = episode.scenes[16].lines;
            Assert.AreEqual("大魔王优香", intro[2].name);
            Assert.AreEqual("优香", intro[3].name);
            Assert.AreEqual(intro[2].text, intro[3].text);
            Assert.IsTrue(episode.scenes.All(s => s.lines.Length > 0 && s.lines.All(l =>
                l.row >= 0 && l.row <= 4 && l.col >= 0 && l.col < 4)));
            Assert.NotNull(Resources.Load<TextAsset>("ALISGame/Chapter/Yuuka"));
            Assert.NotNull(Resources.Load<Shader>("ALISGame/Chapter/Projection"));
        }

        [Test]
        public void PortraitsHaveFourSeparateExpressionsInReadingOrder()
        {
            var portraits = new DialoguePortraits();
            var names = new[] { "Aris", "Momoi", "Midori", "Yuzu", "Yuuka" };
            for (int row = 0; row < names.Length; row++)
            for (int col = 0; col < 4; col++)
            {
                var texture = portraits.Get(row, col, out var crop);
                Assert.AreEqual(names[row], texture.name);
                Assert.AreEqual(texture.width, texture.height);
                Assert.GreaterOrEqual(crop.width * texture.width, 600);
                Assert.AreEqual(crop.width, crop.height);
                float x = col % 2 * .5f, y = (1 - col / 2) * .5f;
                Assert.IsTrue(crop.xMin > x && crop.xMax < x + .5f);
                Assert.IsTrue(crop.yMin > y && crop.yMax < y + .5f);
            }
        }

        [Test]
        public void EachSpecialistHasOnePaintedEquipmentMesh()
        {
            var kits = Resources.LoadAll<Mesh>("ALISGame/Chapter/Specialists");
            var names = System.Enum.GetValues(typeof(EnemyKind)).Cast<EnemyKind>()
                .Where(kind => kind >= EnemyKind.Bulwark).Select(kind => kind.ToString());
            CollectionAssert.AreEquivalent(names.Concat(new[] { "Support" }), kits.Select(m => m.name));
            foreach (var kit in kits)
            {
                Assert.AreEqual(1, kit.subMeshCount, kit.name);
                Assert.IsTrue(kit.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), kit.name);
                Assert.IsTrue(kit.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), kit.name);
            }
            var paint = Resources.Load<Material>("ALISGame/Chapter/SpecialistPaint");
            Assert.AreEqual("SkyDeck/Scout", paint.shader.name);
            Assert.NotNull(paint.GetTexture("_AcademyPaint"));
        }

        [Test]
        public void CompletedLegacyGameCanExploreWithUnchangedGates()
        {
            var progress = new Progress { complete = true, dash = true, won = true, cleared = 511, gates = 255 };
            var book = new CoreBook();
            book.Initialize(progress);
            Assert.IsTrue(book.Seen(24) && book.Knows(3));
            Assert.IsNull(progress.LockReason(1, Device.Exit, 7));
            book.bugs = 3;
            book.Initialize(progress);
            Assert.AreEqual(3, book.bugs);
        }
    }
}
