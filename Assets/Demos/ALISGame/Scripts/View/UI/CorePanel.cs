using System;
using UnityEngine;
using UnityEngine.UI;
using static SkyDeck.DeckPanel.Shape;
using static SkyDeck.BattleColors;
using static SkyDeck.CoreBook;

namespace SkyDeck
{
    internal sealed class CorePanel
    {
        // Use the same logical width as the rest of the HUD. Pointer tests use panel coordinates.
        const float Scale = 1440f / 1672;
        const int Capacity = 7;
        static readonly Color TileBlue = new Color32(214,235,250,255);
        static readonly Color Muted = new Color32(206,221,235,255);
        static readonly Color Selected = new Color32(255,213,37,255);
        static Rect Row(int i) => new Rect(116, 158 + i * 121, 1440, 112);
        static Rect Tile(int i) => new Rect(135 + i * 202, 622, 190, 185);
        static Rect Option(int row, int i)
        {
            float y = row == 2 ? Row(row).y - 164 : Row(row).yMax - 8;
            return new Rect(276 + i % 2 * 237, y + i / 2 * 52, 231, 48);
        }
        static readonly Rect Next = new Rect(1347, 554, 184, 51);
        HudCanvas ui;
        Vector2 origin, mouse, press;
        int page, active, pending, menu = -1, lastFrame = -2;
        bool dragging;
        Rect ScreenRect(Rect r) => new Rect(origin + r.position * Scale, r.size * Scale);

        public bool Show(HudCanvas canvas, GameplayCatalog catalog, ChapterModel chapter)
        {
            ui = canvas;
            origin = new Vector2((ui.uiWidth - 1672 * Scale) / 2, (ui.uiHeight - 810) / 2);
            if (lastFrame + 1 != Time.frameCount || !Application.isFocused)
            {
                pending = 0;
                dragging = false;
                menu = -1;
            }
            lastFrame = Time.frameCount;
            var pointer = (ui.Mouse - origin) / Scale;
            bool down = ui.Click(0, 0, ui.uiWidth, ui.uiHeight);
            bool changed = Handle(chapter.State.book, catalog.cores, pointer, down,
                Input.GetMouseButton(0), Input.GetMouseButtonUp(0));
            Draw(chapter.State, catalog);
            return changed;
        }

        int HoverRow()
        {
            for (int i = 0; i < 3; i++)
                if (Row(i).Contains(mouse)) return i;
            return -1;
        }

        internal bool Handle(CoreBook book, CoreDefinition[] cores, Vector2 pointer, bool down, bool held, bool up)
        {
            mouse = pointer;
            int row = HoverRow();
            if (down)
            {
                pending = 0;
                dragging = false;
                if (menu >= 0)
                {
                    int slot = menu;
                    menu = -1;
                    for (int i = 0; i < Events.Length; i++)
                        if (Option(slot, i).Contains(mouse))
                        {
                            book.SetTrigger(slot, i);
                            return true;
                        }
                    return false;
                }
                if (row >= 0)
                {
                    active = row;
                    if (mouse.x < 755) menu = row;
                    else if (mouse.x >= 1410 && book.slots[row] != 0)
                    {
                        book.slots[row] = 0;
                        return true;
                    }
                    else if (book.Knows(book.hand))
                    {
                        book.Install(row);
                        return true;
                    }
                    return false;
                }
                int pages = (cores.Length + Capacity - 1) / Capacity;
                if (pages > 1 && Next.Contains(mouse)) page = (page + 1) % pages;
                for (int i = 0; i < Capacity && page * Capacity + i < cores.Length; i++)
                {
                    int id = cores[page * Capacity + i].id;
                    if (!Tile(i).Contains(mouse) || !book.Knows(id)) continue;
                    pending = id;
                    press = mouse;
                    break;
                }
            }

            // A press is tentative. Cancelling a drag must also preserve the quick-slot selection.
            if (pending == 0) return false;
            dragging |= (press - mouse).sqrMagnitude > 64;
            if (!up && held) return false;
            int core = pending;
            bool place = dragging && row >= 0;
            bool commit = up && (place || !dragging) && book.Knows(core);
            pending = 0;
            dragging = false;
            if (!commit) return false;
            book.hand = core;
            if (place)
            {
                active = row;
                book.Install(row);
            }
            return true;
        }

        void Card(Rect bounds, Color color, DeckPanel.Shape style = Flat, float tilt = 0)
        {
            var r = ScreenRect(bounds);
            ui.Card(r.x,r.y,r.width,r.height,color,style,tilt);
        }

        void Label(string value, Rect bounds, int size, Color tint, bool left = false)
        {
            var r = ScreenRect(bounds);
            ui.Text(value,r.x,r.y,r.width,r.height,size,tint);
            var text = ui.LastText;
            if (left) text.alignment = TextAnchor.MiddleLeft;
            if (text.preferredWidth > r.width)
                text.fontSize = Mathf.Max(12, Mathf.FloorToInt(size*r.width/text.preferredWidth));
        }

        void Badge(int trigger, float x, float y, float size)
        {
            var r = ScreenRect(new Rect(x-size/2,y-size/2,size,size));
            ui.Take<TriggerBadge>(r.x,r.y,r.width,r.height,Color.white).Set((Trigger)trigger);
        }

        void Icon(Emblem id, float x, float y, float size, float alpha = 1)
        {
            var r = ScreenRect(new Rect(x-size/2,y-size/2,size,size));
            ui.Icon(id,r.x,r.y,r.width,alpha);
        }

        void Line(float x, float y, float w, float h, float angle, Color tint)
        {
            var r = ScreenRect(new Rect(x-w/2,y-h/2,w,h));
            ui.Take<Image>(r.x,r.y,r.width,r.height,tint,angle);
        }

        void Draw(Progress state, GameplayCatalog catalog)
        {
            var book = state.book;
            Card(new Rect(100,145,1472,381),Paper,Plate);
            for (int i = 0; i < 3; i++)
                DrawRow(i,state,catalog);
            Inventory(state,catalog);
            if (menu >= 0)
            {
                var first = Option(menu,0);
                Card(new Rect(first.x-10,first.y-10,488,172),Slate,Plate);
                for (int i = 0; i < Events.Length; i++)
                {
                    var r = Option(menu,i);
                    bool current = book.triggers[menu] == i;
                    Card(r,r.Contains(mouse) ? Sky : current ? Sun : Paper);
                    Badge(i,r.x+35,r.center.y,43);
                    Label(Events[i],new Rect(r.x+66,r.y,154,r.height),19,Ink,true);
                }
            }
            if (dragging)
            {
                float x = Mathf.Clamp(mouse.x+24,44,1628), y = Mathf.Max(44,mouse.y-64);
                Card(new Rect(x-42,y-42,84,84),Sun,Circle);
                Card(new Rect(x-38,y-38,76,76),Paper,Circle);
                Icon(CoreDropView.Icon(pending),x,y,84);
            }
        }

        void DrawRow(int i, Progress state, GameplayCatalog catalog)
        {
            var book = state.book;
            int trigger = book.triggers[i], old = book.slots[i];
            var row = Row(i);
            float y = row.center.y;
            bool hover = menu<0 && row.Contains(mouse);
            bool target = dragging && hover;
            bool input = menu==i || hover && !dragging && mouse.x<755;
            bool remove = hover && !dragging && mouse.x>=1410 && old!=0;
            bool install = hover && !input && !remove && book.Knows(book.hand);
            bool focus = hover || menu==i || menu<0 && !dragging && HoverRow()<0 && active==i;
            if (target || install) Card(row,target ? Selected : Sky);
            Card(new Rect(row.x+4,row.y+4,row.width-8,row.height-8),target ? new Color32(255,249,211,255) : focus ? TileBlue : Pale);
            Card(new Rect(142,y-39,94,78),Slate,Facets,.13f);
            Label("0"+(i+1),new Rect(142,y-40,94,78),29,Sun);
            Card(new Rect(263,y-42,478,84),input ? Sky : Paper,Facets,.12f);
            Badge(trigger,330,y,78);
            Label(Events[trigger],new Rect(389,y-40,253,78),28,Ink,true);
            float sign = menu==i ? -1 : 1;
            Line(677,y,19,5,sign*42,Ocean);
            Line(689,y,19,5,-sign*42,Ocean);
            for (int j=0;j<2;j++)
            {
                Color tint = j==0 ? new Color32(136,193,219,255) : Ocean;
                Line(794+j*17,y-7,23,6,43,tint);
                Line(794+j*17,y+7,23,6,-43,tint);
            }
            int key = target && old==0 ? pending : old;
            var core = catalog.Find(key);
            if (core == null)
            {
                Card(new Rect(877,y-37,74,74),input || !install ? Muted : Sky,Circle);
                Line(914,y,35,6,0,Snow);
                Line(914,y,35,6,90,Snow);
                Label("装入核心",new Rect(998,y-38,355,76),24,Quiet,true);
                return;
            }
            Icon(CoreDropView.Icon(key),914,y,110);
            Label(core.title,new Rect(998,y-45,365,47),26,Ink,true);
            bool missing = core.requiresPower && !state.HasPower;
            string effect = key switch
            {
                1 => $"在{Locations[trigger]}引发爆炸",
                2 => $"在{Locations[trigger]}留下维修区",
                3 => $"清除{Locations[trigger]}附近的敌弹",
                _ => core.Summary()
            };
            Label(missing ? "需要仓库供电模块" : effect,new Rect(998,y+2,389,39),18,missing ? Red : Quiet,true);
            if (target)
            {
                Card(new Rect(1366,y-27,164,54),Sun,Facets,.12f);
                Label(old==pending ? "已装入" : old==0 ? "松开装入" : "替换为"+catalog.Title(pending),
                    new Rect(1374,y-27,148,54),17,Ink);
            }
            else
            {
                Card(new Rect(1413,y-28,116,56),remove ? Sky : Paper,Facets,.12f);
                Label("卸下",new Rect(1413,y-28,116,56),19,Ink);
            }
        }

        void Inventory(Progress state, GameplayCatalog catalog)
        {
            var book = state.book;
            int selected = pending==0 ? book.hand : pending;
            bool pages = catalog.cores.Length > Capacity;
            Card(new Rect(100,540,1472,284),Paper,Plate);
            Card(new Rect(114,552,1444,55),Slate,Facets,.1f);
            Label("核心背包",new Rect(144,551,140,55),22,Snow,true);
            int knownCount = 0;
            foreach (var item in catalog.cores) if (book.Knows(item.id)) knownCount++;
            Label($"{knownCount} / {catalog.cores.Length}",new Rect(270,551,94,55),17,Sun);
            string hint = "拖动核心到事件行，或选中核心后点击右侧装入";
            int target = HoverRow();
            if (menu>=0) hint = "选择已绑定的事件时，两行的触发条件会互换";
            else if (dragging)
            {
                hint = "松开装入，拖到行外取消";
                if (target>=0)
                {
                    int old = book.slots[target];
                    hint = $"{catalog.Title(pending)}  →  {Events[book.triggers[target]]}";
                    if (old!=0 && old!=pending) hint += "    将替换"+catalog.Title(old);
                }
            }
            else if (book.known==0) hint = "靠近训练场的自爆机残骸，按 F 拆卸核心";
            else if (target>=0 && mouse.x<755) hint = "点击切换触发事件";
            else if (target>=0 && mouse.x<1410 && book.Knows(selected) &&
                     book.slots[target]!=0 && book.slots[target]!=selected)
                hint = $"点击后将用「{catalog.Title(selected)}」替换「{catalog.Title(book.slots[target])}」";
            Label(hint,new Rect(373,551,pages ? 954 : 1141,55),18,dragging ? Sun : Aqua);
            if (pages) Label("下一页  ›",Next,18,Next.Contains(mouse) ? Sun : Snow);
            var detail = catalog.Find(selected);
            for (int i=0;i<Capacity;i++)
            {
                var tile = Tile(i);
                int index = page*Capacity+i;
                var core = index<catalog.cores.Length ? catalog.cores[index] : null;
                bool known = core!=null && book.Knows(core.id);
                bool chosen = known && core.id==selected;
                bool hover = !dragging && menu<0 && tile.Contains(mouse);
                float x = tile.center.x, y = tile.y;
                if (core==null)
                {
                    Card(tile,new Color32(224,235,244,255),Flat,.06f);
                    continue;
                }
                if (hover) detail = core;
                if (chosen || hover) Card(tile,chosen ? Selected : Sky,Plate,.06f);
                Card(new Rect(tile.x+5,y+5,tile.width-10,tile.height-10),
                    !known ? Muted : chosen ? Paper : TileBlue,Facets,.06f);
                if (known)
                    Icon(CoreDropView.Icon(core.id),x,y+73,hover ? 143 : 134);
                else
                {
                    Icon(Emblem.Lock,x,y+52,84,.76f);
                    Label(core.source,new Rect(x-82,y+91,164,39),15,Ink);
                }
                Card(new Rect(x-84,y+134,164,40),chosen ? Sun : known ? Slate : Quiet,Flat,.12f);
                Label(known ? core.title : "未收录",new Rect(x-84,y+134,164,40),19,chosen ? Brown : Snow);
                int slot = Array.IndexOf(book.slots,core.id);
                if (known && slot>=0)
                {
                    Card(new Rect(tile.xMax-53,y+4,50,37),Slate,Plate,.14f);
                    Label("0"+(slot+1),new Rect(tile.xMax-53,y+4,50,37),16,Sun);
                }
            }
            if (detail==null) return;
            bool unlocked = book.Knows(detail.id);
            string desc = !unlocked ? "来源  ·  "+detail.source :
                (detail.requiresPower && !state.HasPower ? "需要仓库供电模块    " : "") + detail.Summary();
            Card(new Rect(112,853,173,50),Slate,Facets,.12f);
            Label(unlocked ? detail.title : "未收录",new Rect(112,853,173,50),19,Snow);
            Label(desc,new Rect(312,845,915,67),18,Ink,true);
        }
    }
}
