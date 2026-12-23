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
        public void DrawHud(Vector3 pointer)
        {
            ui.Begin();
            float mid = ui.uiWidth * .5f, bottom = ui.uiHeight - 79;
            if (arena.Chapter && arena.State.loading)
            {
                ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, Navy);
                ui.Text("千 年   /   区 域 连 接 中", 0, ui.uiHeight * .5f - 30, ui.uiWidth, 60, 24, Aqua);
                ui.HideUnused();
                return;
            }

            if (journal != null && journal.ReadDialogue())
            {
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
                ui.Panel(28, 24, 239, 53, Aqua);
                ui.Text("01", 41, 22, 52, 54, 27, Aqua);
                ui.Fill(103, 37, 2, 26, new Color(.65f, .81f, 1, .45f));
                ui.Text("晴空训练场", 109, 23, 147, 53, 21, Snow);
                ui.Panel(ui.uiWidth - 310, 24, 201, 53, Aqua);
                ui.Text("WAVE   0" + arena.State.wave + "  /  03", ui.uiWidth - 305, 23, 196, 53, 21, Snow);
                ui.Panel(ui.uiWidth - 97, 24, 69, 53, Amber);
                ui.Text("× " + arena.State.kills, ui.uiWidth - 94, 23, 65, 53, 19, Amber);
                if (!arena.State.started || training.rest > 0 || training.banner > 0)
                {
                    float y = 94;
                    ui.Panel(mid - 155, y, 310, 42, Amber);
                    ui.Text(!arena.State.started ? "移动或开火，开始训练" : training.rest > 0 ? arena.State.wave == TrainingModel.Waves ? "全部击破！" : "区域安全    +20 HP" : "第 " + arena.State.wave + " 波   /   清除训练机", mid - 153, y - 1, 306, 42, 18, Snow);
                }
            }

            if (!arena.State.paused && !arena.State.finished)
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
            else if (!arena.Chapter)
            {
                ui.Fill(0, 0, ui.uiWidth, ui.uiHeight, new Color(.04f, .12f, .22f, .43f));
                float y = ui.uiHeight * .5f - 106;
                ui.Panel(mid - 248, y, 496, 212, combat.Health.hp <= 0 ? Red : Aqua);
                ui.Text(arena.State.paused ? "训练暂停" : combat.Health.hp > 0 ? "训练完成" : "训练中断", mid - 240, y + 18, 480, 63, 38, Snow);
                ui.Text("击破  " + arena.State.kills + "     /     用时  " + arena.elapsed.ToString("0.0") + " s", mid - 240, y + 79, 480, 43, 21, Aqua);
                ui.Text(arena.State.paused ? "ESC  继续       R  重新开始" : "R  重新开始", mid - 240, y + 136, 480, 47, 20, Amber);
            }

            ui.HideUnused();
        }
    }
}
