using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleColors;
using UnityEngine.UI;

namespace SkyDeck
{
    // 绘制生命、护盾、连击、技能间隔、提示和必杀特写。
    internal sealed class CombatHud
    {
        readonly DeckBattle scene;
        readonly BattleArena arena;
        readonly PlayerModel combat;
        readonly HudCanvas ui;
        public CombatHud(DeckBattle scene, BattleArena arena, PlayerModel combat, HudCanvas ui)
        {
            this.scene = scene;
            this.arena = arena;
            this.combat = combat;
            this.ui = ui;
        }

        bool help = true;
        public void ToggleHelp() => help = !help;
        static Color Fade(Color c, float alpha)
        {
            c.a *= Clamp01(alpha);
            return c;
        }

        public void Draw(float bottom, float mid)
        {
            int max = combat.MaxHealth;
            bool low = combat.Health.hp <= max * .28f;
            if (low && !arena.State.finished)
            {
                for (int i = 0; i < 10; i++)
                {
                    Color tint = Fade(Red, (.34f + .1f * Sin(arena.clock * 6)) * (1 - i * .1f));
                    ui.Fill(0, i * 5, ui.uiWidth, 5, tint);
                    ui.Fill(0, ui.uiHeight - (i + 1) * 5, ui.uiWidth, 5, tint);
                    ui.Fill(i * 5, 0, 5, ui.uiHeight, tint);
                    ui.Fill(ui.uiWidth - (i + 1) * 5, 0, 5, ui.uiHeight, tint);
                }
            }

            foreach (var label in arena.Feedback.labels)
            {
                if (label.age < 0)
                    continue;
                var p = ui.Pixel(label.point);
                float y = p.y - 55 - label.age * 97;
                float alpha = (.68f - label.age) * 5;
                int size = label.size + RoundToInt(6 * Max(0, 1 - label.age * 9));
                ui.Text(label.text, p.x - 79, y + 2, 160, 40, size + 1, Fade(Navy, alpha));
                ui.Text(label.text, p.x - 80, y, 160, 40, size, Fade(label.color, alpha));
            }

            if (combat.combo >= 2)
            {
                float a = combat.comboTime * 2;
                ui.Fill(ui.uiWidth - 187, 94, 161, 45, Fade(Navy, a));
                ui.Text(combat.combo + "   连续击破", ui.uiWidth - 187, 93, 161, 44, 20, Fade(Amber, a));
                ui.Fill(ui.uiWidth - 187, 136, 161 * combat.comboTime / 3.2f, 3, Fade(Amber, a));
            }

            float y0 = bottom - 25;
            ui.Panel(26, y0, 291, 79, low ? Red : Aqua);
            ui.Text("爱丽丝", 39, y0 + 1, 82, 35, 19, Snow);
            ui.Text("HP   " + combat.Health.hp + " / " + max, 142, y0 + 1, 165, 35, 18, low ? Red : Snow);
            ui.Fill(40, y0 + 38, 263, 8, new Color(.18f, .33f, .5f));
            ui.HealthBar(40, y0 + 38, 263, 8, combat.Health.hp, combat.Health.playerLoss, max, low ? Red : Aqua);
            for (int i = 0; i < 3; i++)
            {
                ui.Fill(40 + i * 89, y0 + 58, 85, 9, new Color(.18f, .33f, .5f));
                ui.Fill(40 + i * 89, y0 + 58, 85 * Clamp01(combat.power * .03f - i), 9, combat.power == 100 ? Amber : Aqua);
            }

            if (combat.Health.Shield > 0)
            {
                ui.Panel(26, y0 - 38, 291, 33, Aqua);
                ui.Text($"紧急护盾    {combat.Health.Shield}     /     {combat.Health.ShieldTime:0.0} s", 26, y0 - 38, 291, 33, 16, Aqua);
            }
            Skill(ui.uiWidth - 426, y0, 0, "空格", arena.Chapter && arena.Chapter.data.dash ? "电磁冲刺" : "翻滚", combat.dash, combat.DashLimit);
            Skill(ui.uiWidth - 291, y0, 1, "E", combat.CanPulse ? "脉冲" : "未解锁", combat.pulse, scene.pulseCooldown);
            Skill(ui.uiWidth - 156, y0, 2, "Q", "光之剑", 100 - combat.power, 100);
            if (help)
            {
                float x = mid - 369;
                ui.Fill(x, bottom + 7, 632, 43, Navy);
                string keys = arena.Chapter ? "F 互动    M 地图    Tab 调试    Esc 暂停" : "空格 翻滚    E 脉冲    Q 必杀    H 隐藏";
                ui.Text("WASD 移动    左键 射击    " + (combat.CanCharge ? "右键 蓄力" : "滚轮 缩放") + "    " + keys, x, bottom + 7, 632, 43, 16, Snow);
            }

            if (arena.State.paused || arena.State.finished)
                return;
            if (combat.evadeFlash > 0)
            {
                float a = combat.evadeFlash * 4;
                ui.Fill(mid - 116, ui.uiHeight * .72f, 232, 39, Fade(Navy, a));
                ui.Text("极限闪避" + (combat.power < 100 ? "    +" + scene.balance.evadeEnergy : ""), mid - 116, ui.uiHeight * .72f, 232, 39, 21, Fade(Aqua, a));
            }

            if (combat.arrival > 0 && combat.rewardTime <= 0)
            {
                float a = Min(combat.arrival * 3, (2.6f - combat.arrival) * 3);
                float x = 24 - 280 * Pow(1 - Clamp01(a), 3);
                ui.Fill(x, 89, 259, 39, Fade(Navy, a));
                ui.Text("初次抵达  /  " + Sector.Titles[arena.room.index], x, 89, 259, 39, 17, Fade(Aqua, a));
            }

            if (combat.rewardTime > 0)
            {
                float x = 26 - 340 * Pow(1 - Clamp01(Min(combat.rewardTime, 3.6f - combat.rewardTime) * 4), 3);
                ui.Panel(x, 96, 326, 95, Amber);
                ui.Text(combat.rewardName, x + 8, 99, 147, 39, 21, Amber);
                ui.Text(combat.rewardKey, x + 149, 100, 170, 39, 17, Aqua);
                ui.Text(combat.rewardEffect, x + 5, 140, 316, 37, 17, Snow);
            }

            if (combat.Casting)
                CutIn();
        }

        void Skill(float x, float y, int id, string key, string name, float left, float limit)
        {
            bool locked = id == 1 && !combat.CanPulse;
            bool lit = id == 2 && combat.power == 100;
            Color tint = lit ? Amber : left > 0 || locked ? new Color(.53f, .68f, .81f) : Aqua;
            if (lit)
                ui.Fill(x - 4, y - 4, 136, 87, Fade(Amber, .5f + .3f * Sin(arena.clock * 10)));
            ui.Panel(x, y, 128, 79, tint);
            ui.Fill(x + 12, y + 10, 40, 26, lit ? Amber : Snow);
            ui.Text(key, x + 12, y + 9, 40, 26, 16, Navy);
            ui.Text(name, x + 45, y + 7, 82, 31, 16, lit ? Amber : Snow);
            if (id == 0)
            {
                for (int i = 0; i < 2; i++)
                    for (int j = -1; j <= 1; j += 2)
                        ui.Take<Image>(x + 21 + i * 10, y + 51 + j * 4, 13, 4, tint, -j * 42);
            }
            else if (id == 1)
            {
                ui.Take<Image>(x + 23, y + 44, 17, 17, tint, 45);
                ui.Take<Image>(x + 27, y + 48, 9, 9, Navy, 45);
            }
            else
            {
                ui.Take<Image>(x + 30, y + 40, 5, 24, tint, 39);
                ui.Take<Image>(x + 20, y + 56, 15, 3, tint, 39);
            }

            string state = locked ? "仓库" : id == 2 ? (lit ? "就绪" : combat.power + "%") : left > 0 ? left.ToString("0.0") + " s" : "就绪";
            ui.Text(state, x + 47, y + 36, 77, 32, 18, tint);
            if (!locked)
                ui.Fill(x + 10, y + 70, 110 * Clamp01(1 - left / limit), 4, lit ? Amber : Aqua);
        }

        void CutIn()
        {
            float t = 1 - combat.Weapon.windup / combat.Weapon.Windup;
            // Keep the portrait on the side opposite the locked shot.
            float slide = 510 * Pow(1 - Clamp01(Min(t, 1 - t) * 5), 3);
            float x = ui.Pixel(combat.Weapon.lockedTarget).x < ui.uiWidth * .5f ? ui.uiWidth - 428 + slide : -slide;
            float y = ui.uiHeight * .32f;
            ui.Take<Image>(x - 40, y, 464, 164, Navy, -5);
            ui.Take<Image>(x - 20, y + 164, 466, 6, Aqua, -5);
            ui.Take<Image>(x - 20, y - 6, 478, 4, Snow, -5);
            ui.Take<Image>(x + 5, y - 19, 203, 203, Snow, -5);
            if (scene.portrait)
            {
                var pic = ui.Take<RawImage>(x + 10, y - 14, 193, 193, Snow, -5);
                pic.texture = scene.portrait;
                pic.uvRect = new Rect(.05f + t * .04f, .035f, .88f, .88f);
            }

            ui.Text("光 之 剑   /   EX", x + 207, y + 11, 199, 39, 19, Aqua, -5);
            ui.Text("光啊！", x + 222, y + 52, 200, 80, 58, Snow, -5);
            for (int i = 0; i < 5; i++)
                ui.Take<Image>(x + 363 + i * 18, y + 126 - i * 2, 10, 10, i == 4 ? Amber : Aqua, 40);
        }
    }
}
