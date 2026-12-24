using UnityEngine;

namespace SkyDeck
{
    // HUD 共用颜色定义，调整风格时统一查看。
    internal static class BattleColors
    {
        public static readonly Color Ink = new Color32(46, 65, 93, 255),
            Slate = new Color32(53, 76, 112, 255), Paper = new Color32(253, 254, 255, 252),
            Pale = new Color32(230, 241, 249, 255), Quiet = new Color32(88, 112, 139, 255),
            Sky = new Color32(145, 221, 255, 255), Ocean = new Color32(32, 127, 179, 255),
            Sun = new Color32(255, 235, 90, 255), Brown = new Color32(99, 64, 35, 255);
        public static readonly Color Navy = new Color32(27, 43, 75, 242),
            Aqua = new Color32(110, 233, 255, 255), Snow = new Color32(248, 252, 255, 255),
            Amber = new Color32(255, 212, 104, 255), Red = new Color32(246, 73, 98, 255);
    }
}
