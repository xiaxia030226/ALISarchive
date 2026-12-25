using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SkyDeck.Tests
{
    public sealed class CampusTests
    {
        [Test]
        public void PreviousSecondConversationDoesNotSkipBoss()
        {
            var p=new Progress{gates=128,visited=3,book=new CoreBook{version=1,read=6,bugs=1,tested=true}};
            ChapterFlow.Migrate(p);
            Assert.IsTrue(p.book.Seen(1));
            Assert.IsFalse(p.book.Seen(2));
            Assert.AreEqual(1,p.book.bugs);
            Assert.IsTrue(p.book.Knows(1));
            p.book.read|=4;
            ChapterFlow.Migrate(p);
            Assert.IsTrue(p.book.Seen(2));
            var boss=new Progress{checkpoint=6,gates=128};
            ChapterFlow.Migrate(boss);
            Assert.AreEqual(5,boss.checkpoint);
            var won=new Progress{complete=true};
            ChapterFlow.Migrate(won);
            Assert.IsTrue(won.book.Seen(1)&&won.book.Seen(2));
        }

        [Test]
        public void SweepStopsAtFirstEnemyAndBeamStopsAtWall()
        {
            var room=new RoomModel(0,Vector2.one*20,new List<Rect>{new Rect(8,-2,.25f,4)},new DeviceModel[0]);
            float wall=LineOfSight.ShotLimit(room,Vector3.zero,Vector3.right);
            var enemies=new List<Enemy>();
            foreach(int x in new[]{9,6,4,2})
                enemies.Add(new Enemy(EnemyKind.Scout,Vector3.right*x,Vector3.zero,900,0,0));
            float end=.6f;
            Assert.IsNull(PlayerWeapons.Sweep(enemies,Vector3.zero,Vector3.right,0,ref end,wall));
            end=wall;
            Assert.AreSame(enemies[3],PlayerWeapons.Sweep(enemies,Vector3.zero,Vector3.right,.6f,ref end,wall));
            foreach(var e in enemies)
                Assert.AreEqual(e.Position.x<8,BattleMath.InLane(e.Position,Vector3.zero,Vector3.right,wall,1));
        }
    }
}
