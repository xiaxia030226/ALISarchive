using UnityEngine;

namespace SkyDeck
{
    // Gameplay and overlays see the same snapshot, including on a pause transition.
    internal readonly struct GameInput
    {
        public readonly BattleInput Battle;
        public readonly Vector3 Pointer;
        public readonly float Scroll, RealDelta, FinishDelta;
        public readonly bool Retry, Use, Confirm, Pause, Map, Chips, ResetHeld, Help, Previous, Next;
        readonly int slots, presets;
        public bool Slot(int index) => (slots & (1 << index)) != 0;
        public bool Preset(int index) => (presets & (1 << index)) != 0;

        public GameInput(float yaw, bool hasSkills)
        {
            Battle = new BattleInput(yaw, hasSkills);
            Pointer = Input.mousePosition;
            Scroll = Input.mouseScrollDelta.y;
            RealDelta = Time.unscaledDeltaTime;
            FinishDelta = Mathf.Min(Time.deltaTime, .05f);
            Retry = Input.GetKeyDown(KeyCode.R);
            Use = Input.GetKeyDown(KeyCode.F);
            Confirm = Input.GetKeyDown(KeyCode.Return);
            Pause = Input.GetKeyDown(KeyCode.Escape);
            Map = Input.GetKeyDown(KeyCode.M);
            Chips = Input.GetKeyDown(KeyCode.Tab);
            ResetHeld = Input.GetKey(KeyCode.N);
            Help = Input.GetKeyDown(KeyCode.H);
            Previous = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            Next = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            slots = ReadKeys(KeyCode.Alpha1, 5);
            presets = ReadKeys(KeyCode.F1, ChipProgression.Presets.Length);
        }

        static int ReadKeys(KeyCode first, int count)
        {
            int bits = 0;
            for (int i = 0; i < count; i++)
                if (Input.GetKeyDown(first + i)) bits |= 1 << i;
            return bits;
        }
    }
}
