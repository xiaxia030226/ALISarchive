using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SkyDeck.BattleColors;
using static SkyDeck.DeckPanel.Shape;

namespace SkyDeck
{
    internal enum Emblem { Dash, Pulse, Sword, Lock, Blast, Repair, Guard, Bug, Map, Album, Core, Card, Power, Gem, Medal, Radio }

    internal sealed class MenuBindings
    {
        readonly List<(Rect bounds, MenuCommand action)> commands = new List<(Rect, MenuCommand)>();
        public bool Captured { get; private set; }
        public void Add(Rect bounds,MenuCommand action) => commands.Add((bounds,action));
        public void BeginLayout() => commands.Clear();

        // Sample the last visible layout before gameplay input. Keep the entire press
        // until release, including the first battle frame after a resume click.
        public MenuCommand Read(Vector2 mouse,bool pressed,bool held)
        {
            if (!held || pressed) Captured=false;
            if (pressed)
            {
                for (int i=commands.Count-1;i>=0;i--)
                    if (commands[i].bounds.Contains(mouse))
                    {
                        Captured=true;
                        return commands[i].action;
                    }
            }
            return Captured ? MenuCommand.Held : MenuCommand.None;
        }
    }

    internal sealed partial class HudCanvas
    {
        readonly MenuBindings commands = new MenuBindings();
        Texture2D icons, room;
        public Vector2 Mouse => new Vector2(Input.mousePosition.x/scale, uiHeight-Input.mousePosition.y/scale);
        public bool Hover(float x,float y,float w,float h) => new Rect(x,y,w,h).Contains(Mouse);
        public bool Click(float x,float y,float w,float h) =>
            !commands.Captured && Input.GetMouseButtonDown(0) && Hover(x,y,w,h);
        public MenuCommand ReadCommand() =>
            commands.Read(Mouse,Input.GetMouseButtonDown(0),Input.GetMouseButton(0));

        public void Bind(MenuCommand action,float x,float y,float w,float h) =>
            commands.Add(new Rect(x,y,w,h),action);

        public void Card(float x,float y,float w,float h,Color tint,DeckPanel.Shape shape=DeckPanel.Shape.Plate,float lean=.135f)
        {
            if(w>0 && h>0) Take<DeckPanel>(x,y,w,h,tint).Style(shape,lean);
        }

        public void Left(string text,float x,float y,float w,float h,int size,Color tint,bool wrap=false)
        {
            Text(text,x,y,w,h,size,tint);
            LastText.alignment=TextAnchor.MiddleLeft;
            if (wrap) LastText.horizontalOverflow=HorizontalWrapMode.Wrap;
        }

        public void Icon(Emblem id,float x,float y,float size,float alpha=1)
        {
            if (!icons) icons=Resources.Load<Texture2D>("ALISGame/Interface/Icons");
            int i=(int)id;
            var graphic=Take<RawImage>(x,y,size,size,new Color(1,1,1,alpha));
            graphic.texture=icons;
            graphic.uvRect=new Rect((i%4)*.25f+.007f,(3-i/4)*.25f+.007f,.236f,.236f);
        }

        public void Background(bool character=false)
        {
            if (!character)
            {
                Card(0,0,uiWidth,uiHeight,Color.white,Backdrop,0);
                return;
            }
            if (!room) room=Resources.Load<Texture2D>("ALISGame/Interface/Clubroom");
            float w=Mathf.Max(uiWidth,uiHeight*room.width/room.height);
            float h=w*room.height/room.width;
            // Keep the eyes in the left column on wide or narrow screens.
            var art=Take<RawImage>(Mathf.Clamp(uiWidth*.5f-320-w*.27f,uiWidth-w,0),
                (uiHeight-h)*.41f,w,h,Color.white);
            art.texture=room;
            art.uvRect=new Rect(0,0,1,1);
        }

        public void Arrow(float x,float y,bool left,Color color)
        {
            float direction=left ? 1 : -1;
            for (int i=-1;i<=1;i+=2)
                Take<Image>(x-10,y-2+i*6,20,4,color,i*direction*40);
        }

        public void Command(MenuCommand action,string label,float x,float y,float w,float h,bool primary=false,int size=22)
        {
            bool hover=Hover(x,y,w,h);
            Card(x,y,w,h,primary ? hover ? new Color32(255,246,146,255) : Sun : hover ? Sky : Paper,Facets);
            Text(label,x,y,w,h,size,primary ? Brown : Ink);
            Bind(action,x,y,w,h);
        }

        public void Header(string title,string context,MenuCommand back=MenuCommand.Back)
        {
            // A short title strip keeps the scene visible and reserves the right side for gameplay.
            bool canReturn = back!=MenuCommand.None;
            float x=uiWidth*.5f-651;
            float start=x+(canReturn ? 110 : 38);
            float divider=start+title.Length*30+35;
            Card(x,-12,divider-x+347,68,Paper,Facets,.16f);
            if (canReturn)
            {
                Card(x+25,8,64,64,Hover(x+25,8,64,64) ? Ocean : Slate,Circle,0);
                Arrow(x+48,40,true,Snow);
                Fill(x+44,38,31,4,Snow);
                Bind(back,x+25,8,64,64);
            }
            Left(title,start,0,300,55,30,Ink);
            Fill(start,51,30*title.Length,4,Sky);
            Fill(divider,15,2,25,new Color32(180,201,222,255));
            Left(context,divider+26,0,292,55,17,Quiet);
        }

        public void Section(float x,float y,float width,string title,string status)
        {
            Card(x,y,width,52,Slate,Facets,.06f);
            Left(title,x+25,y-1,width*.55f,52,22,Snow);
            Text(status,x+width*.55f,y-1,width*.45f-32,52,17,Aqua);
            LastText.alignment=TextAnchor.MiddleRight;
        }

        public void AreaTag(string number,string title)
        {
            Card(29,19,272,62,Paper,Facets);
            Card(29,19,80,62,Slate,Facets);
            Text(number,29,17,80,62,29,Sun);
            Text(title,109,18,184,62,22,Ink);
        }

        public void PauseKey()
        {
            float x=uiWidth-88;
            Card(x,19,59,56,Hover(x,19,59,56) ? Sky : Paper,Facets);
            for(int j=0;j<2;j++) Fill(x+19+j*14,35,7,24,Slate);
            Bind(MenuCommand.Back,x,19,59,56);
        }
    }
}
