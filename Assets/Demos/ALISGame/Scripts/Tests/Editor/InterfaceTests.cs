using NUnit.Framework;
using UnityEngine;

namespace SkyDeck.Tests
{
    public sealed class InterfaceTests
    {
        [Test]
        public void DialogueActionsOverrideAdvanceAndConsumeTheWholePress()
        {
            var bindings = new MenuBindings();
            bindings.Add(new Rect(0,0,1440,810), MenuCommand.Confirm);
            bindings.Add(new Rect(1109,24,132,48), MenuCommand.History);
            var point = new Vector2(1150,42);
            Assert.AreEqual(MenuCommand.History, bindings.Read(point,true,true));
            bindings.BeginLayout();
            Assert.AreEqual(MenuCommand.Held, bindings.Read(Vector2.zero,false,true));
            Assert.AreEqual(MenuCommand.None, bindings.Read(point,false,false));
            Assert.AreEqual(MenuCommand.None, bindings.Read(point,true,true));
        }

        [Test]
        public void DraggingAcrossPauseDoesNotStealAnExistingShot()
        {
            var bindings = new MenuBindings();
            bindings.Add(new Rect(1352,19,59,56), MenuCommand.Back);
            Assert.AreEqual(MenuCommand.None, bindings.Read(new Vector2(720,405),true,true));
            Assert.AreEqual(MenuCommand.None, bindings.Read(new Vector2(1370,45),false,true));
            Assert.IsFalse(bindings.Captured);
            Assert.AreEqual(MenuCommand.Back, bindings.Read(new Vector2(1370,45),true,true));
        }

        [Test]
        public void DraggingAcrossRowsOnlyInstallsOnReleaseAndMovesExistingBinding()
        {
            var panel = new CorePanel();
            var book = new CoreBook();
            book.Initialize(new Progress());
            book.Learn(1, true);
            book.Install(2);
            book.Learn(2, true);
            book.Install(0);
            var cores = GameplayCatalog.Load().cores;
            Assert.IsFalse(panel.Handle(book, cores, new Vector2(240,730), true,true,false));
            Assert.IsFalse(panel.Handle(book, cores, new Vector2(930,330), false,true,false));
            CollectionAssert.AreEqual(new[] {2,0,1}, book.slots);
            Assert.IsTrue(panel.Handle(book, cores, new Vector2(380,180), false,false,true));
            CollectionAssert.AreEqual(new[] {1,0,0}, book.slots);
            Assert.AreEqual(1, book.hand);
            Assert.IsTrue(book.Knows(2));
        }

        [Test]
        public void CancelledDragAndLockedItemPreserveHandAndSlots()
        {
            var panel = new CorePanel();
            var book = new CoreBook();
            book.Initialize(new Progress());
            book.Learn(1, false);
            book.Learn(2, true);
            book.Install(1);
            var cores = GameplayCatalog.Load().cores;
            panel.Handle(book, cores, new Vector2(240,730), true,true,false);
            Assert.IsFalse(panel.Handle(book, cores, new Vector2(950,590), false,false,true));
            panel.Handle(book, cores, new Vector2(640,730), true,true,false);
            Assert.IsFalse(panel.Handle(book, cores, new Vector2(950,330), false,false,true));
            CollectionAssert.AreEqual(new[] {0,2,0}, book.slots);
            Assert.AreEqual(2, book.hand);
        }

        [Test]
        public void ClickToInstallSwapTriggersAndRemove()
        {
            var panel = new CorePanel();
            var book = new CoreBook();
            book.Initialize(new Progress());
            book.Learn(1, false);
            var cores = GameplayCatalog.Load().cores;
            void Click(float x, float y)
            {
                panel.Handle(book, cores, new Vector2(x,y), true,true,false);
                panel.Handle(book, cores, new Vector2(x,y), false,false,true);
            }
            Click(240,730);
            Click(940,180);
            Assert.AreEqual(1, book.slots[0]);
            Click(490,180);
            Click(390,325);
            CollectionAssert.AreEqual(new[] {2,1,0}, book.triggers);
            Assert.AreEqual(1, book.slots[0]);
            Click(1480,180);
            Assert.AreEqual(0, book.slots[0]);
        }

        [Test]
        public void DraggingToRemoveButtonStillReplacesAndLastEventOpensUpward()
        {
            var panel = new CorePanel();
            var book = new CoreBook();
            book.Initialize(new Progress());
            book.Learn(2, true);
            book.Install(2);
            book.Learn(1, false);
            var cores = GameplayCatalog.Load().cores;
            panel.Handle(book, cores, new Vector2(230,720), true,true,false);
            Assert.IsTrue(panel.Handle(book, cores, new Vector2(1470,453), false,false,true));
            CollectionAssert.AreEqual(new[] {0,0,1}, book.slots);
            panel.Handle(book, cores, new Vector2(460,453), true,true,false);
            Assert.IsTrue(panel.Handle(book, cores, new Vector2(602,365), true,true,false));
            Assert.AreEqual((int)Trigger.Pulse, book.triggers[2]);
            CollectionAssert.AreEqual(new[] {0,0,1}, book.slots);
        }

        [Test]
        public void InterfaceArtAndEveryMapThumbnailAreAvailable()
        {
            Assert.AreEqual(6, CoreBook.Events.Length);
            Assert.AreEqual(CoreBook.Events.Length, System.Enum.GetValues(typeof(Trigger)).Length);
            Assert.AreEqual(Emblem.Blast, CoreDropView.Icon(1));
            Assert.AreEqual(Emblem.Repair, CoreDropView.Icon(2));
            Assert.AreEqual(Emblem.Guard, CoreDropView.Icon(3));
            var atlas = Resources.Load<Texture2D>("ALISGame/Interface/Icons");
            Assert.AreEqual(16,System.Enum.GetValues(typeof(Emblem)).Length);
            Assert.AreEqual(atlas.width,atlas.height);
            Assert.GreaterOrEqual(atlas.width,1024);
            Assert.IsNotNull(Resources.Load<Texture2D>("ALISGame/Interface/Clubroom"));
            foreach(var area in Sector.Scenes)
                Assert.IsNotNull(Resources.Load<Texture2D>("ALISGame/Interface/Areas/"+area),area);
        }
    }
}
