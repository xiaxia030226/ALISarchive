using UnityEngine;
using UnityEngine.UI;

namespace SkyDeck
{
    // Shared vertex-only graphic, including the sloping edges, rim and shadow.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeckPanel : MaskableGraphic
    {
        internal enum Shape { Plate, Flat, Facets, Circle, Backdrop }
        Shape shape;
        float slant;
        internal void Style(Shape next, float lean)
        {
            if (shape == next && slant == lean) return;
            shape = next;
            slant = lean;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            float w = rect.width, h = rect.height;
            if (w <= 0 || h <= 0) return;
            void Vertex(float x, float y, Color tint) =>
                vh.AddVert(new Vector3(rect.xMin + x, rect.yMax - y), tint, Vector2.zero);
            void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tint)
            {
                int n = vh.currentVertCount;
                Vertex(a.x,a.y,tint); Vertex(b.x,b.y,tint); Vertex(c.x,c.y,tint);
                vh.AddTriangle(n,n+1,n+2);
            }

            if (shape == Shape.Backdrop)
            {
                Color sky = new Color32(180,225,247,255), pearl = new Color32(237,241,249,255);
                Vertex(0,0,sky); Vertex(w,0,sky); Vertex(w,h,pearl); Vertex(0,h,pearl);
                vh.AddTriangle(0,1,2); vh.AddTriangle(0,2,3);
                const float step = 272;
                for (int j=0; j*step*.82f < h; j++)
                for (int i=-1; i*step < w; i++)
                {
                    float x=(i+.5f*(j%2))*step, y=j*step*.82f;
                    int shade=(i*23+j*7+41)%5;
                    Triangle(new Vector2(x,y),new Vector2(x+step,y),new Vector2(x+step/2,y+step*.82f),
                        new Color(1,1,1,.034f*shade));
                    if (shade==1) Triangle(new Vector2(x,y),new Vector2(x+step/2,y+step*.82f),
                        new Vector2(x-step/2,y+step*.82f),new Color(.39f,.66f,.88f,.06f));
                }
                return;
            }

            float dx = Mathf.Min(h * slant, w*.14f);
            float radius = shape == Shape.Circle ? Mathf.Min(w,h)*.5f : Mathf.Min(8,Mathf.Min(w,h)*.17f);
            void Face(float offset, float margin, Color high, Color low)
            {
                int start = vh.currentVertCount;
                float r = Mathf.Max(0,radius-margin);
                int steps = shape == Shape.Circle ? 10 : 4;
                for (int corner=0;corner<4;corner++)
                {
                    float cx = corner==1 || corner==2 ? w-radius : radius;
                    float cy = corner<2 ? radius : h-radius;
                    for(int i=0;i<=steps;i++)
                    {
                        float a = (corner-2 + (float)i/steps)*Mathf.PI*.5f;
                        float y=cy+r*Mathf.Sin(a);
                        float x=cx+r*Mathf.Cos(a)+dx*(.5f-y/h);
                        Vertex(x,y+offset,Color.Lerp(high,low,y/h));
                    }
                }
                for(int k=start+1;k<vh.currentVertCount-1;k++) vh.AddTriangle(start,k,k+1);
            }
            var ink = new Color32(37,66,103,255);
            Color Mix(Color target,float t)
            {
                var c=Color.Lerp(color,target,t);
                c.a=color.a;
                return c;
            }
            if (shape != Shape.Flat)
            {
                Color shadow=new Color(.08f,.19f,.34f,.17f*color.a);
                Face(4,0,shadow,Color.clear);
                Face(2,0,shadow,shadow);
                Face(0,0,Mix(ink,.15f),Mix(ink,.31f));
            }
            Face(0,shape==Shape.Flat ? 0 : 1, Mix(Color.white,.045f), Mix(ink,shape==Shape.Flat ? 0 : .055f));
            if (shape != Shape.Facets) return;
            float d=Mathf.Min(w*.34f,h*1.25f);
            Triangle(new Vector2(w-d+dx/2,1),new Vector2(w-d*.25f+dx/2,1),
                new Vector2(w-d*.66f,h*.69f),new Color(1,1,1,.14f));
            Triangle(new Vector2(w-d*.94f,h-1),new Vector2(w-d*.47f,h*.32f),
                new Vector2(w-d*.26f-dx/2,h-1),new Color(1,1,1,.11f));
            Triangle(new Vector2(2+dx*.5f,h*.18f),new Vector2(d*.55f,1),
                new Vector2(2,h*.55f),new Color(.38f,.72f,.94f,.12f));
        }
    }
}
