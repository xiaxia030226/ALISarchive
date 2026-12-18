using UnityEngine;

namespace Aris
{
    [RequireComponent(typeof(Camera))]
    public sealed class RangeView : MonoBehaviour
    {
        public Railgun weapon;
        public Transform sky;
        public bool showControls = true;
        Camera cam;
        GUIStyle label;
        static readonly string[] Commands = {
            "A / D   MOVE", "SPACE   JUMP", "SHIFT   DASH", "J   FIRE", "K   CHARGE",
            "L   SPREAD", "U   SALVO", "I   PULSE"
        };

        void Awake() => cam = GetComponent<Camera>();

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.H)) showControls = !showControls;
            float height = Mathf.Max(7, 12.45f / cam.aspect);
            cam.orthographicSize = height / 2;
            transform.position = new Vector3(0, height * .345f, -10);
            sky.position = new Vector3(0, height * .345f, 2);
            sky.localScale = new Vector3(height * cam.aspect, height, 1);
        }

        void OnGUI()
        {
            if (!showControls || !weapon) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) {
                fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.width / 1440f));
            float y = Screen.height * 1440f / Screen.width - 62;
            for (int i = 0; i < Commands.Length; i++)
            {
                var r = new Rect(64 + i * 165, y, 157, 40);
                GUI.color = new Color(.055f, .14f, .28f, .89f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(r, Commands[i], label);
                float ready = i == 4 ? weapon.Charge :
                    i == 5 ? 1 - weapon.SpreadLeft / weapon.spreadCooldown :
                    i == 6 ? 1 - weapon.SalvoLeft / weapon.salvoCooldown :
                    i == 7 ? 1 - weapon.PulseLeft / weapon.pulseCooldown : 1;
                GUI.color = i < 4 ? new Color(.8f,.89f,1) : new Color(.17f,.95f,1);
                GUI.DrawTexture(new Rect(r.x, y+38, r.width * ready, 3), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            GUI.matrix = previous;
        }
    }
}