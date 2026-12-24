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
        public void InterfaceArtAndEveryMapThumbnailAreAvailable()
        {
            var atlas = Resources.Load<Texture2D>("Interface/Icons");
            Assert.AreEqual(16,System.Enum.GetValues(typeof(Emblem)).Length);
            Assert.AreEqual(atlas.width,atlas.height);
            Assert.GreaterOrEqual(atlas.width,1024);
            Assert.IsNotNull(Resources.Load<Texture2D>("Interface/Clubroom"));
            foreach(var area in Sector.Scenes)
                Assert.IsNotNull(Resources.Load<Texture2D>("Interface/Areas/"+area),area);
        }
    }
}
