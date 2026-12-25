using UnityEngine;

namespace SkyDeck
{
    // Dialogue.json 中的行号仍代表角色，列号按从左到右、从上到下的顺序选表情。
    internal sealed class DialoguePortraits
    {
        static readonly string[] Names = { "Aris", "Momoi", "Midori", "Yuzu", "Yuuka" };
        readonly Texture2D[] sheets = new Texture2D[Names.Length];

        public Texture2D Get(int row, int expression, out Rect crop)
        {
            if (!sheets[row])
                sheets[row] = Resources.Load<Texture2D>("ALISGame/Chapter/Portraits/" + Names[row]);
            var sheet = sheets[row];
            // Keep the last four source pixels out of trilinear samples at cell boundaries.
            float pad = 4f / sheet.width;
            crop = new Rect((expression % 2) * .5f + pad, (1 - expression / 2) * .5f + pad,
                .5f - 2 * pad, .5f - 2 * pad);
            return sheet;
        }
    }
}
