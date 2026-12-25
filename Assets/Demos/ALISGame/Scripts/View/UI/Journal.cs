using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleColors;
using UnityEngine.UI;

namespace SkyDeck
{
    // 显示当前目标、交互提示、首领、地图、暂停与核心调试。
    internal sealed partial class Journal
    {
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly HudCanvas ui;
        readonly ChapterModel chapter;
        readonly ChapterOverlay overlay;
        string CoreCount => System.Linq.Enumerable.Count(arena.Cores.Catalog.cores, c => chapter.State.book.Knows(c.id))
            + " / " + arena.Cores.Catalog.cores.Length;
        public bool ReadDialogue()
        {
            if (!chapter.Guide.Playing) return false;
            overlay.Dialogue();
            return true;
        }
        public Journal(BattleArena arena, PlayerModel combat, HudCanvas ui, ChapterModel chapter)
        {
            this.arena = arena;
            this.combat = combat;
            this.ui = ui;
            this.chapter = chapter;
            overlay = new ChapterOverlay(ui, arena, chapter);
        }

        string Objective()
        {
            if(chapter.Area==Sector.Trial && chapter.trial.Running)return $"挑战庭院   {CeilToInt(chapter.trial.Remaining)} 秒";
            if(chapter.Area==Sector.Trial && chapter.trial.Completed)return "挑战完成    /    延迟重演已收录";
            if(chapter.Area==6)return "安保中枢   /   大魔王优香";
            if(chapter.Area==3 && !chapter.State.HasPower &&
                BattleMath.Flat(arena.Pos-Campus.Power).sqrMagnitude<5.29f)return "F   启动仓库电源";
            return chapter.State.HasPower ? "闸门、维护坡道已通电    /    蓝塔 ›" : "闸门断电    /    仓库电源";
        }

        public void Sight(Enemy e)
        {
            if (e.aim.sqrMagnitude < .1f)
                return;
            var a = ui.Pixel(e.Position);
            var b = ui.Pixel(e.Position + e.aim * 24);
            var line = b - a;
            float angle = Atan2(line.y, line.x) * Rad2Deg;
            var mid = (a + b) / 2;
            ui.Take<Image>(mid.x - line.magnitude * .5f, mid.y - 2, line.magnitude, 4, new Color(1, .12f, .25f, .72f), angle);
        }

        public void BossBar(Enemy e)
        {
            if (e.timer < .82f && e.wind <= 0 && e.rush <= 0 && chapter.Boss.sweep <= 0)
                Sight(e);
            var core = ui.Pixel(e.Position);
            ui.Take<Image>(core.x - 13, core.y - 13, 26, 26, Navy, 45);
            ui.Take<Image>(core.x - 9, core.y - 9, 18, 18, e.wind > 0 ? Amber : Aqua, 45);
            float x = ui.uiWidth * .5f - 233;
            ui.Panel(x, 22, 466, 58, Red);
            ui.Text("大魔王优香    /    0" + chapter.Boss.stage + (e.wind > 0 ? "    核心暴露！" : e.rush > 0 ? "    冲撞！" : chapter.Boss.sweep > 0 ? "    扫射！" : ""), x, 24, 466, 33, 18, e.wind > 0 ? Amber : Snow);
            ui.HealthBar(x + 14, 63, 438, 8, e.hp, e.loss, e.max, Red);
            foreach (float r in new[]
            {
                chapter.Balance.thirdStage,
                chapter.Balance.secondStage
            }

            )
                ui.Fill(x + 14 + 438 * r, 61, 2, 12, Snow);
        }

        public void Draw(float mid, float bottom)
        {
            if(chapter.Area!=6)
            {
                var tower=ui.Pixel(Vector3.zero);
                float y=Clamp(tower.y,120,bottom-150);
                ui.Card(ui.uiWidth-130,y,116,32,Slate);
                ui.Text("安保蓝塔  ›",ui.uiWidth-130,y,116,32,16,Aqua);
            }
            ui.AreaTag((chapter.Area + 1).ToString("00"), Sector.Titles[chapter.Area]);
            float target = ui.uiWidth - 476;
            ui.Card(target, 19, 372, 56, Paper, DeckPanel.Shape.Facets);
            ui.Icon(Emblem.Radio,target+5,19,56);
            ui.Text(Objective(),target+58,18,304,56,17,Ink);
            ui.PauseKey();
            if (chapter.notice > 0 && !arena.State.paused && !arena.State.finished || arena.Chapter.SaveError)
            {
                ui.Panel(mid - 320, bottom - 84, 640, 42, Amber);
                ui.Text(arena.Chapter.SaveError ? "无法写入进度，请检查存档目录" : chapter.message, mid - 317, bottom - 84, 634, 42, 17, Snow);
            }

            overlay.Field(combat.rewardTime>0 ? 201 : combat.arrival>0 ? 139 : 93);
            if (chapter.transition > 0 && !arena.State.paused && !arena.State.finished)
                ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color(.77f, .94f, 1, chapter.transition * .82f));
        }
    }
}
