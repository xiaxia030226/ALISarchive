using UnityEngine;
using static UnityEngine.Mathf;
using static SkyDeck.BattleColors;
using System.Collections.Generic;
using UnityEngine.UI;

namespace SkyDeck
{
    // 创建与复用 UI 图元，将世界位置投影到界面坐标。
    internal sealed partial class HudCanvas
    {
        readonly Camera view;
        public HudCanvas(Camera view)
        {
            this.view = view;
            InitHud();
        }

        Font font;
        public float uiWidth, uiHeight, scale = 1;
        Canvas canvas;
        readonly List<Graphic> elements = new List<Graphic>();
        int used;
        public UnityEngine.UI.Text LastText => (UnityEngine.UI.Text)elements[used - 1];
        void InitHud()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Microsoft JhengHei", "SimHei", "Arial" }, 30);
            canvas = new GameObject("Flight HUD", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = view;
            canvas.planeDistance = 1;
            // Draw the camera-space HUD after world effects, including Transparent+ queues.
            canvas.sortingOrder = 100;
        }

        public T Take<T>(float x, float y, float w, float h, Color color, float angle = 0)
            where T : Graphic
        {
            // Reuse graphics even when floating labels change the draw order.
            if (used < elements.Count && !(elements[used] is T))
            {
                for (int i = used + 1; i < elements.Count; i++)
                    if (elements[i] is T)
                    {
                        var found = elements[i];
                        elements.RemoveAt(i);
                        elements.Insert(used, found);
                        found.transform.SetSiblingIndex(used);
                        break;
                    }
            }

            if (used >= elements.Count || !(elements[used] is T))
            {
                var obj = new GameObject(typeof(T).Name, typeof(RectTransform));
                obj.transform.SetParent(canvas.transform, false);
                obj.transform.SetSiblingIndex(used);
                var el = obj.AddComponent<T>();
                el.raycastTarget = false;
                el.rectTransform.anchorMin = el.rectTransform.anchorMax = new Vector2(0, 1);
                elements.Insert(used, el);
            }

            var g = (T)elements[used++];
            g.gameObject.SetActive(true);
            g.rectTransform.anchoredPosition = new Vector2(x + w * .5f, -y - h * .5f);
            g.rectTransform.sizeDelta = new Vector2(w, h);
            g.rectTransform.localRotation = Quaternion.Euler(0, 0, -angle);
            g.color = color;
            return g;
        }

        public void Fill(float x, float y, float w, float h, Color color)
        {
            if (w > 0 && h > 0)
                Take<Image>(x, y, w, h, color);
        }

        public void Text(string s, float x, float y, float w, float h, int size, Color c, float angle = 0)
        {
            var t = Take<UnityEngine.UI.Text>(x, y, w, h, c, angle);
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = s;
        }

        public void Panel(float x, float y, float w, float h, Color edge)
        {
            Card(x,y,w,h,Navy,DeckPanel.Shape.Facets);
            Fill(x+13,y+h-3,Mathf.Min(70,w*.38f),3,edge);
        }

        public Vector2 Pixel(Vector3 p)
        {
            var v = view.WorldToScreenPoint(p);
            return new Vector2(v.x / scale, uiHeight - v.y / scale);
        }

        public void HealthBar(float x, float y, float width, float height, int life, float loss, int max, Color tint)
        {
            Fill(x, y, width * Min(1, (life + loss) / max), height, Snow);
            Fill(x, y, width * life / max, height, tint);
        }

        public void Begin()
        {
            used = 0;
            commands.BeginLayout();
            scale = Mathf.Min(view.pixelWidth / 1440f, view.pixelHeight / 810f);
            canvas.scaleFactor = scale;
            uiWidth = view.pixelWidth / scale;
            uiHeight = view.pixelHeight / scale;
        }

        // 仅隐藏本帧未使用的图元，下一帧仍可复用。
        public void HideUnused()
        {
            for (int i = used; i < elements.Count; i++)
                elements[i].gameObject.SetActive(false);
        }
    }
}
