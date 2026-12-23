using UnityEngine;

namespace SkyDeck
{
    // 收集指针、滚轮、菜单按键、预设、时间和战斗输入快照。
    // Gameplay and overlays see the same snapshot, including on a pause transition.
    internal readonly struct GameInput
    {
        public readonly BattleInput Battle;
        public readonly Vector3 Pointer;
        public readonly float Scroll, RealDelta, FinishDelta;
        public readonly bool Retry, Use, Confirm, Pause, Map, DebugMenu, ResetHeld, Help, Previous, Next;
        readonly int slots;
        public bool Slot(int index) => (slots & (1 << index)) != 0;

        public GameInput(float yaw, bool hasSkills)
        {
            Battle = new BattleInput(yaw, hasSkills);
            Pointer = Input.mousePosition;
            Scroll = Input.mouseScrollDelta.y;
            // 暂停菜单长按重置仍使用原始帧时长，战斗时间另由时间系统裁剪。
            RealDelta = Time.unscaledDeltaTime;
            FinishDelta = Mathf.Min(Time.deltaTime, .05f);
            Retry = Input.GetKeyDown(KeyCode.R);
            Use = Input.GetKeyDown(KeyCode.F);
            Confirm = Input.GetKeyDown(KeyCode.Return);
            Pause = Input.GetKeyDown(KeyCode.Escape);
            Map = Input.GetKeyDown(KeyCode.M);
            DebugMenu = Input.GetKeyDown(KeyCode.Tab);
            ResetHeld = Input.GetKey(KeyCode.N);
            Help = Input.GetKeyDown(KeyCode.H);
            Previous = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            Next = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            slots = ReadKeys(KeyCode.Alpha1, 3);
        }

        // 每一位对应一个快捷键，允许同一帧独立检查多个按键。
        static int ReadKeys(KeyCode first, int count)
        {
            int bits = 0;
            for (int i = 0; i < count; i++)
                if (Input.GetKeyDown(first + i)) bits |= 1 << i;
            return bits;
        }
    }
}
