using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DemoCollection
{
    public sealed class DemoList : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public int number;
            public string title;
            public Texture2D portrait;
            public string scenePath;
        }

        public const string ScenePath = "Assets/Launcher/Scenes/DemoList.unity";
        static string returningFrom;
        float inputDelay;

        public static bool ReturnFrom(Scene demo)
        {
            int target = SceneUtility.GetBuildIndexByScenePath(ScenePath);
            if (target < 0 || target == demo.buildIndex) return false;
            if (SceneManager.LoadSceneAsync(target, LoadSceneMode.Single) == null) return false;
            returningFrom = demo.path;
            return true;
        }

        public Entry[] entries;
        public Texture2D background, header;
        int index;
        bool loading, armed, keyboardFocus = true;
        ListPlate frame, portrait, button;
        Text title, number, action, status;
        Font font;

        const int Width = 1440, Height = 810;
        static readonly Rect Card = new Rect(80, 152, 1280, 132);
        static readonly Rect Previous = new Rect(0, 163, 80, 110);
        static readonly Rect Next = new Rect(1360, 163, 80, 110);
        static readonly Color Ink = new Color32(38, 61, 96, 255);

        void Start()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            Initialize(returningFrom);
            returningFrom = null;
        }

        internal void Initialize(string sourceScene = null)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Microsoft JhengHei", "SimHei", "Arial" }, 40);
            BuildLayout();
            int target = 0;
            if (!string.IsNullOrEmpty(sourceScene))
            {
                target = Array.FindIndex(entries, e => e.scenePath == sourceScene);
                inputDelay = .25f;
            }
            Select(Mathf.Max(0, target));
        }

        T Element<T>(string label, Rect box) where T : Graphic
        {
            var obj = new GameObject(label, typeof(RectTransform));
            obj.transform.SetParent(transform, false);
            var g = obj.AddComponent<T>();
            g.raycastTarget = false;
            g.rectTransform.sizeDelta = box.size;
            g.rectTransform.anchoredPosition = new Vector2(box.center.x - Width / 2, Height / 2 - box.center.y);
            return g;
        }

        Text Label(string value, Rect box, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Element<Text>(value, box);
            t.font = font;
            t.fontStyle = FontStyle.Bold;
            t.fontSize = size;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = size;
            t.color = color;
            t.alignment = align;
            t.text = value;
            return t;
        }

        ListPlate Plate(string name, Rect bounds, Color color, float tilt = 0, float shade = 0)
        {
            var plate = Element<ListPlate>(name, bounds);
            plate.color = color;
            plate.slant = tilt;
            plate.shade = shade;
            return plate;
        }

        void Highlight(bool focus, bool held)
        {
            frame.color = held ? new Color32(39, 179, 224, 255) :
                focus ? new Color32(255, 210, 48, 255) : new Color32(181, 208, 226, 255);
            button.color = held ? new Color32(255, 188, 48, 255) :
                focus ? new Color32(255, 228, 74, 255) : new Color32(255, 236, 126, 255);
        }

        void BuildLayout()
        {
            var bg = Element<RawImage>("Background", new Rect(0, 0, Width, Height));
            bg.texture = background;
            if (!background) bg.color = new Color32(209, 234, 250, 255);
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.sizeDelta = Vector2.zero;
            Element<RawImage>("Header", new Rect(72, 42, 346, 80)).texture = header;
            Label("Demo 列表", new Rect(166, 42, 220, 76), 34, Ink, TextAnchor.MiddleLeft);
            Plate("Shadow", new Rect(Card.x, Card.y + 6, Card.width, Card.height), new Color32(37, 73, 119, 42), 14);
            frame = Plate("Card", Card, Color.white, 14);
            Plate("Surface", new Rect(84, 156, 1272, 124), Color.white, 14, .045f);
            portrait = Plate("Portrait", new Rect(104, 168, 100, 100), Color.white);
            Plate("Number badge", new Rect(234, 176, 122, 32), Ink, 6);
            number = Label("Demo", new Rect(234, 174, 122, 34), 19, Color.white);
            title = Label("Title", new Rect(232, 208, 838, 56), 38, Ink, TextAnchor.MiddleLeft);
            Plate("Button shadow", new Rect(1140, 191, 174, 62), new Color32(190, 143, 46, 150), 10);
            button = Plate("Enter", new Rect(1140, 187, 174, 62), Color.white, 10, .08f);
            action = Label("进入", new Rect(1142, 184, 136, 64), 27, new Color32(99, 64, 35, 255));
            Label("»", new Rect(1260, 180, 44, 66), 36, new Color32(119, 86, 24, 255));
            status = Label("Status", new Rect(80, 300, 1280, 54), 24, Ink);
            if (entries.Length > 1)
            {
                Label("〈", Previous, 42, Ink);
                Label("〉", Next, 42, Ink);
            }
        }

        void Select(int offset)
        {
            index = (index + offset + entries.Length) % entries.Length;
            var entry = entries[index];
            title.text = entry.title;
            number.text = $"Demo {entry.number:00}";
            portrait.texture = entry.portrait;
            portrait.color = entry.portrait ? Color.white : new Color32(219, 238, 250, 255);
            status.text = "";
            keyboardFocus = true;
            armed = false;
            Highlight(true, false);
        }

        void Update()
        {
            if (loading) return;
            // Consume the return click and repeated confirmation before accepting another launch.
            if (inputDelay > 0)
            {
                if (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter))
                    inputDelay = .25f;
                else inputDelay -= Time.unscaledDeltaTime;
                return;
            }
            Vector2 mouse = Input.mousePosition;
            float scale = Mathf.Min(Screen.width / (float)Width, Screen.height / (float)Height);
            var point = new Vector2((mouse.x - Screen.width * .5f) / scale + Width / 2,
                (Screen.height * .5f - mouse.y) / scale + Height / 2);
            int direction = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow) ? -1 :
                Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow) ? 1 : 0;
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            Handle(point, Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), direction, confirm);
        }

        internal void Handle(Vector2 point, bool down, bool up, int direction, bool confirm)
        {
            if (loading) return;
            bool over = Card.Contains(point);
            if (entries.Length > 1 && down)
            {
                if (Previous.Contains(point)) direction = -1;
                if (Next.Contains(point)) direction = 1;
            }
            if (direction != 0) Select(direction);
            if (down)
            {
                armed = over;
                if (direction == 0) keyboardFocus = over;
            }
            bool click = armed && over && up;
            if (up) armed = false;
            Highlight(over || keyboardFocus, armed && over);
            if (click || confirm)
                StartCoroutine(Enter(entries[index]));
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) armed = false;
        }

        IEnumerator Enter(Entry entry)
        {
            if (loading) yield break;
            loading = true;
            action.text = "加载中";
            status.text = $"正在进入 {entry.title}…";
            Highlight(true, true);
            yield return null;
            AsyncOperation operation = null;
            try
            {
                int buildIndex = SceneUtility.GetBuildIndexByScenePath(entry.scenePath);
                if (buildIndex >= 0 && buildIndex != gameObject.scene.buildIndex)
                    operation = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
            }
            catch (Exception error) { Debug.LogException(error); }
            if (operation == null)
            {
                action.text = "进入";
                status.text = $"无法进入 {entry.title}，请重试";
                loading = false;
                yield break;
            }

            // Keep the launcher alive until the confirming press and any double click have ended.
            operation.allowSceneActivation = false;
            float quiet = 0;
            while (operation.progress < .9f || quiet < .3f)
            {
                yield return null;
                bool held = Input.GetMouseButton(0) || Input.GetMouseButton(1) ||
                    Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
                quiet = held ? 0 : quiet + Time.unscaledDeltaTime;
            }
            operation.allowSceneActivation = true;
        }
    }
}
