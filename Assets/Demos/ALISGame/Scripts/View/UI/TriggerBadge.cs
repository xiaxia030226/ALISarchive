using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace SkyDeck
{
    // Skill emblems share a hexagonal enamel border. Coordinates are in a 100-unit square.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TriggerBadge : MaskableGraphic
    {
        Trigger action;
        RuleEffect? rule;
        internal void Set(Trigger next)
        {
            if (!rule.HasValue && next == action) return;
            rule = null;
            action = next;
            SetVerticesDirty();
        }

        internal void Set(RuleEffect next)
        {
            if (next == rule) return;
            rule = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            Color white = Color.white, ice = new Color32(145,240,255,255);
            void Point(Vector2 p, Color c) => mesh.AddVert(
                new Vector3(box.xMin + p.x * box.width / 100, box.yMax - p.y * box.height / 100),
                c * color, Vector2.zero);

            void Disc(float x, float y, float radius, Color top, Color bottom, int sides = 6)
            {
                int start = mesh.currentVertCount;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * PI * 2 / sides;
                    var d = new Vector2(Sin(a), -Cos(a));
                    Point(new Vector2(x,y) + radius*d, Color.Lerp(top, bottom, .5f + .5f*d.y));
                    if (i > 1) mesh.AddTriangle(start, start+i-1, start+i);
                }
            }
            void Stroke(float x, float y, float u, float v, float width, Color tint, float end = -1)
            {
                var a = new Vector2(x,y);
                var b = new Vector2(u,v);
                var d = Vector2.Perpendicular(b-a).normalized*.5f;
                int k = mesh.currentVertCount;
                Point(a+d*width,tint);
                Point(a-d*width,tint);
                Point(b-d*(end<0 ? width : end),tint);
                Point(b+d*(end<0 ? width : end),tint);
                mesh.AddTriangle(k,k+1,k+2);
                mesh.AddTriangle(k,k+2,k+3);
            }
            void Spark(float x, float y, float r)
            {
                Stroke(x,y,x,y-r,r*.49f,white,0);
                Stroke(x,y,x,y+r,r*.49f,white,0);
                Stroke(x,y,x-r*.79f,y,r*.49f,white,0);
                Stroke(x,y,x+r*.79f,y,r*.49f,white,0);
            }

            Disc(50,51,49,BattleColors.Slate,BattleColors.Ink);
            Disc(50,50,46,white,new Color32(198,226,244,255));
            if (rule.HasValue)
            {
                // Shared bevel with the event emblems. Two trajectories or a delayed second wave.
                var lilac = new Color32(207,198,255,255);
                Disc(50,50,41,new Color32(171,165,255,255),new Color32(82,65,175,255));
                Disc(50,50,37,new Color32(127,111,225,255),new Color32(71,61,160,255));
                if (rule == RuleEffect.SideShot)
                {
                    Stroke(20,65,49,35,1,white,8);
                    Disc(49,35,4,white,white,18);
                    Stroke(33,74,65,44,1,white,9);
                    Disc(65,44,4.5f,white,white,18);
                    Stroke(19,53,34,37,0,ice,3);
                    Stroke(47,74,67,56,0,lilac,3);
                    Spark(61,27,8);
                    Spark(74,36,5);
                }
                else
                {
                    for(int j=0;j<48;j++)
                    {
                        float a=j*PI/24, b=(j+1.1f)*PI/24;
                        if (j<33 || j>39)
                            Stroke(50+26*Cos(a),50+26*Sin(a),50+26*Cos(b),50+26*Sin(b),4,white);
                        Stroke(50+17*Cos(a),50+17*Sin(a),50+17*Cos(b),50+17*Sin(b),2,lilac);
                    }
                    Stroke(40,30,51,24,0,white,13);
                    Spark(50,50,15);
                    Spark(67,30,7);
                }
                return;
            }
            Disc(50,50,40,new Color32(69,198,249,255),new Color32(28,91,166,255));
            switch(action)
            {
                case Trigger.Shot:
                    Stroke(22,65,56,45,3,white,13);
                    Disc(56,45,6.5f,white,white,16);
                    Stroke(19,53,40,41,1,ice,4);
                    Stroke(37,69,55,58,1,ice,4);
                    Spark(66,35,12);
                    break;
                case Trigger.Charge:
                    Stroke(22,67,62,37,1,white,14);
                    Stroke(21,57,53,30,1,ice,4);
                    Stroke(34,70,69,47,1,ice,4);
                    Stroke(45,36,58,54,4,white);
                    Stroke(35,46,46,61,3,white);
                    Spark(65,36,16);
                    break;
                case Trigger.Roll:
                    Disc(57,35,8,white,white,16);
                    Stroke(55,44,69,57,9,white,6);
                    Stroke(56,45,34,54,13,white,8);
                    Stroke(35,54,49,60,9,white,8);
                    Stroke(48,58,32,70,8,white,3);
                    Stroke(18,42,40,42,0,ice,5);
                    Stroke(25,32,44,32,0,ice,4);
                    break;
                case Trigger.Evade:
                    for(int x=27; x<=46; x+=19)
                    {
                        Stroke(x+6,35,x+16,49,6,white,9);
                        Stroke(x+16,47,x-3,66,10,white,4);
                    }
                    Spark(68,33,11);
                    break;
                case Trigger.Kill:
                    for(int j=0;j<32;j++)
                    {
                        float a=j*PI/16, b=a+PI/16;
                        Stroke(50+20*Cos(a),50+20*Sin(a),50+20*Cos(b),50+20*Sin(b),5,white);
                        if(j%8==0) Stroke(50+13*Cos(a),50+13*Sin(a),50+29*Cos(a),50+29*Sin(a),5,white);
                    }
                    Spark(50,50,11);
                    break;
                case Trigger.Pulse:
                    for(int j=0;j<32;j++)
                    {
                        float a=j*PI/16, b=a+PI/16;
                        Stroke(50+27*Cos(a),54+11*Sin(a),50+27*Cos(b),54+11*Sin(b),4,ice);
                    }
                    Stroke(55,25,41,51,4,white,13);
                    Stroke(40,50,60,50,7,white);
                    Stroke(58,49,45,76,13,white,1);
                    break;
            }
        }
    }
}
