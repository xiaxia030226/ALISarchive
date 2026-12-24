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

        readonly DialoguePortraits portraits = new DialoguePortraits();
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

            float y0 = bottom - 24;
            ui.Card(25,y0,309,82,Slate,DeckPanel.Shape.Facets);
            ui.Card(35,y0+4,72,72,Paper,DeckPanel.Shape.Plate,0);
            var picture=ui.Take<RawImage>(38,y0+7,66,66,Color.white);
            picture.texture=portraits.Get(0,low ? 3 : 0,out var crop);
            picture.uvRect=crop;
            ui.Left("爱丽丝",119,y0+2,90,36,19,Snow);
            ui.Text(combat.Health.hp+" / "+max,202,y0+3,119,34,18,low ? Amber : Snow);
            ui.Fill(119,y0+40,193,9,Ink);
            ui.HealthBar(119,y0+40,193,9,combat.Health.hp,combat.Health.playerLoss,max,low ? Red : Aqua);
            for (int i=0;i<3;i++)
            {
                ui.Fill(119+i*65,y0+59,62,7,Ink);
                ui.Fill(119+i*65,y0+59,62*Clamp01(combat.power*.03f-i),7,combat.power==100 ? Sun : Sky);
            }

            if (combat.Health.Shield > 0)
            {
                ui.Panel(26, y0 - 38, 291, 33, Aqua);
                ui.Text($"紧急护盾    {combat.Health.Shield}     /     {combat.Health.ShieldTime:0.0} s", 26, y0 - 38, 291, 33, 16, Aqua);
            }
            Skill(ui.uiWidth-416,y0,0,"空格",arena.Chapter && arena.Chapter.data.dash ? "电磁冲刺" : "翻滚",combat.dash,combat.DashLimit);
            Skill(ui.uiWidth-283,y0,1,"E",combat.CanPulse ? "脉冲" : "未解锁",combat.pulse,scene.pulseCooldown);
            Skill(ui.uiWidth-150,y0,2,"Q","光之剑",100-combat.power,100);
            if (help)
            {
                float x=mid-361;
                ui.Card(x,bottom+14,639,42,new Color32(249,253,255,239),DeckPanel.Shape.Facets);
                ui.Text("WASD  移动     左键  射击     "+(combat.CanCharge ? "右键  蓄力" : "滚轮  缩放"),
                    x+7,bottom+14,302,42,16,Ink);
                ui.Fill(x+312,bottom+22,1,26,Sky);
                if (arena.Chapter)
                {
                    ui.Text("F  互动",x+318,bottom+14,74,42,16,Ink);
                    Quick(MenuCommand.Map,"M  地图",x+392,bottom+14,96);
                    Quick(MenuCommand.Cores,"Tab  核心",x+488,bottom+14,145);
                }
                else ui.Text("空格  翻滚    E  脉冲    Q  必杀    H  隐藏",x+315,bottom+14,320,42,16,Ink);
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

        void Quick(MenuCommand action,string label,float x,float y,float width)
        {
            if (ui.Hover(x,y,width,42)) ui.Card(x,y,width,42,Sky,DeckPanel.Shape.Flat);
            ui.Text(label,x,y,width,42,16,Ocean);
            ui.Bind(action,x,y,width,42);
        }

        void Skill(float x,float y,int id,string key,string name,float left,float limit)
        {
            bool locked=id==1 && !combat.CanPulse;
            bool lit=id==2 && combat.power==100;
            bool ready=!locked && left<=0;
            if(lit) ui.Card(x-3,y-3,130,88,Fade(Sun,.6f+.28f*Sin(arena.clock*9)),DeckPanel.Shape.Flat);
            ui.Card(x,y,124,82,lit ? Sun : ready ? Paper : Pale,DeckPanel.Shape.Facets);
            ui.Icon(locked ? Emblem.Lock : (Emblem)id,x-3,y-4,66,ready ? 1 : .69f);
            ui.Card(x+78,y-11,49,27,Slate,DeckPanel.Shape.Flat);
            ui.Text(key,x+78,y-12,49,27,15,Snow);
            string state=locked ? "仓库" : id==2 && !lit ? combat.power+"%" : ready ? "就绪" : left.ToString("0.0")+" s";
            ui.Text(state,x+57,y+21,61,30,16,lit ? Brown : ready ? Ocean : Quiet);
            ui.Text(name,x+4,y+50,112,26,16,lit ? Brown : Ink);
            if(!locked) ui.Fill(x+7,y+77,103*Clamp01(1-left/limit),4,lit ? Brown : Ocean);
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
