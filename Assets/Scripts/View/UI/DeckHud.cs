using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleColors;
using UnityEngine.UI;

namespace SkyDeck
{
    // 组织加载、战斗、训练、冒险与准星绘制顺序。
    internal sealed class DeckHud
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        public DeckHud(DeckBattle scene, BattleArena arena, PlayerModel combat, ChapterModel chapter, TrainingModel training)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            ui = new HudCanvas(scene.view);
            status = new CombatHud(scene, arena, combat, ui);
            if (chapter != null)
                journal = new Journal(arena, combat, ui, chapter);
            this.training = training;
        }

        readonly Journal journal;
        readonly CombatHud status;
        readonly TrainingModel training;
        readonly HudCanvas ui;
        public void ToggleHelp() => status.ToggleHelp();
        public MenuCommand MenuInput() => ui.ReadCommand();
        public void DrawHud(Vector3 pointer)
        {
            ui.Begin();
            float mid = ui.uiWidth * .5f, bottom = ui.uiHeight - 79;
            if (arena.Chapter && arena.State.loading)
            {
                ui.Background();
                ui.Icon(Emblem.Radio,mid-60,ui.uiHeight*.5f-108,120);
                ui.Text("正在连接区域…",0,ui.uiHeight*.5f+15,ui.uiWidth,60,24,Ink);
                ui.HideUnused();
                return;
            }

            if (journal != null && journal.ReadDialogue())
            {
                ui.HideUnused();
                return;
            }
            if (arena.State.paused || arena.State.finished)
            {
                if (journal != null) journal.Menu(mid);
                else TrainingMenu(mid);
                ui.HideUnused();
                return;
            }
            status.Draw(bottom, mid);
            if (combat.Health.hurt > 0)
                ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color(1, .08f, .12f, combat.Health.hurt * .52f));
            foreach (var e in arena.enemies)
            {
                if (e.kind == EnemyKind.Sentinel)
                {
                    journal.BossBar(e);
                    continue;
                }

                if (e.cloaked) continue;
                float height = e.kind == EnemyKind.Mortar ? 1.85f : e.Specialist ? 1.48f : e.Large ? 1.15f : .81f;
                Vector2 p = ui.Pixel(e.Position + Vector3.up * height);
                if (p.x < 32 || p.x > ui.uiWidth - 32 || p.y < 35 || p.y > ui.uiHeight - 35)
                {
                    var edge = p - new Vector2(mid, ui.uiHeight * .5f);
                    edge /= Mathf.Max(Mathf.Abs(edge.x) / (mid - 22), Mathf.Abs(edge.y) / (ui.uiHeight * .5f - 24));
                    var a = new Vector2(mid, ui.uiHeight * .5f) + edge;
                    ui.Text("▶", a.x - 15, a.y - 15, 30, 30, 23, Red, Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg);
                    continue;
                }

                float w = e.Large ? 86 : 57;
                if (e.Specialist)
                {
                    ui.Fill(p.x - 54, p.y - 23, 108, 20, Navy);
                    ui.Text(e.Title, p.x - 54, p.y - 23, 108, 20, 13, e.kind == EnemyKind.Elite ? Amber : Snow);
                }
                ui.Fill(p.x - w * .5f - 2, p.y - 2, w + 4, 9, Navy);
                ui.HealthBar(p.x - w * .5f, p.y, w, 5, e.hp, e.loss, e.max, e.Flash > 0 ? Snow : e.Heavy ? Amber : Red);
                if (e.Beam && e.timer < .82f)
                    journal.Sight(e);
                if (!e.Specialist && e.kind != EnemyKind.Mine && e.timer < Enemy.LockTime)
                {
                    ui.Fill(p.x - 11, p.y - 32, 22, 25, Red);
                    ui.Text("!", p.x - 11, p.y - 34, 22, 26, 21, Snow);
                    var from = ui.Pixel(e.Position);
                    var to = ui.Pixel(e.Position + e.aim * 8);
                    for (int i = 1; i < 19; i++)
                    {
                        var q = Vector2.Lerp(from, to, i / 18f);
                        ui.Fill(q.x - 2, q.y - 2, 5, 5, Red);
                    }
                }
            }

            if (arena.Chapter)
                journal.Draw(mid, bottom);
            else
            {
                ui.AreaTag("01","晴空训练场");
                ui.Card(ui.uiWidth-400,19,295,56,Paper,DeckPanel.Shape.Facets);
                ui.Text($"WAVE   {arena.State.wave:00}  /  {TrainingModel.Waves:00}",ui.uiWidth-393,19,163,56,19,Ink);
                ui.Icon(Emblem.Medal,ui.uiWidth-226,21,52);
                ui.Text("× "+arena.State.kills,ui.uiWidth-179,19,66,56,20,Ink);
                ui.PauseKey();
                if (!arena.State.started || training.rest > 0 || training.banner > 0)
                {
                    float y = 94;
                    ui.Panel(mid - 155, y, 310, 42, Amber);
                    ui.Text(!arena.State.started ? "移动或开火，开始训练" : training.rest > 0 ? arena.State.wave == TrainingModel.Waves ? "全部击破！" : "区域安全    +20 HP" : "第 " + arena.State.wave + " 波   /   清除训练机", mid - 153, y - 1, 306, 42, 18, Snow);
                }
            }

            Aim(pointer);
            ui.HideUnused();
        }

        void TrainingMenu(float mid)
        {
            bool paused=arena.State.paused;
            ui.Background(true);
            float x=mid+42, y=ui.uiHeight*.5f-176;
            ui.Card(x,y,544,276,Paper,DeckPanel.Shape.Plate,0);
            ui.Card(x+15,y+14,514,66,Slate,DeckPanel.Shape.Facets);
            ui.Text(paused ? "训练暂停" : combat.Health.hp>0 ? "训练完成" : "训练中断",x,y+12,544,66,30,Snow);
            ui.Icon(Emblem.Medal,x+32,y+104,125);
            ui.Left("晴空训练场",x+186,y+97,338,58,26,Ink);
            ui.Left($"击破  {arena.State.kills}      /      用时  {arena.elapsed:0.0} s",x+186,y+151,336,52,21,Quiet);
            ui.Left($"WAVE    {arena.State.wave:00}   /   {TrainingModel.Waves:00}",x+186,y+204,330,38,19,Ocean);
            if (paused) ui.Command(MenuCommand.Back,"Esc   继续",x+4,y+300,237,74);
            ui.Command(MenuCommand.Retry,"R   重新开始",x+264,y+300,273,74,true);
        }

        void Aim(Vector3 pointer)
        {
            var aim = combat.Casting ? ui.Pixel(combat.Weapon.lockedTarget) : new Vector2(pointer.x / ui.scale, ui.uiHeight - pointer.y / ui.scale);
            float x = aim.x, y = aim.y;
            Color c = combat.Perfect ? Snow : combat.hitMark > 0 ? Red : combat.Weapon.charge >= scene.balance.piercingThreshold ? Amber : Aqua;
            if (combat.Perfect)
            {
                float r = 22 + combat.Weapon.fullAge * 94;
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * .5f;
                    ui.Take<Image>(x - 3 + r * Mathf.Cos(a), y - 3 + r * Mathf.Sin(a), 6, 6, Amber, 45);
                }

                ui.Fill(x - 38, y + 39, 76, 24, Navy);
                ui.Text("完美", x - 38, y + 39, 76, 24, 16, Amber);
            }

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90 + (combat.hitMark > 0 ? 45 : 0);
                float cx = x + 14 * Mathf.Sin(angle * Mathf.Deg2Rad), cy = y - 14 * Mathf.Cos(angle * Mathf.Deg2Rad);
                ui.Take<Image>(cx - 2.5f, cy - 6, 5, 12, Navy, angle);
                ui.Take<Image>(cx - 1.5f, cy - 5, 3, 10, c, angle);
            }

            ui.Fill(x - 2, y - 2, 4, 4, Navy);
            if (combat.Weapon.charge > 0)
            {
                ui.Fill(x - 41, y + 26, 82, 9, Navy);
                ui.Fill(x - 39, y + 28, 78 * combat.Weapon.charge, 5, c);
            }
        }
    }
}
