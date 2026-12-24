using UnityEngine;

namespace SkyDeck
{
    // 依据相机方向换算移动，并区分按住开火、按下冲刺和训练开始条件。
    // Sample all combat controls once. Menus and chapter interactions have priority.
    internal readonly struct BattleInput
    {
        public readonly Vector3 move;
        public readonly bool fire, charge, dash, pulse, sword, manual, startsTraining;

        public BattleInput(float cameraYaw, bool hasSkills, bool menuClick = false)
        {
            int x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            int z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            // 先归一化消除斜走加速，再按相机朝向把屏幕方向转到地面。
            move = Quaternion.Euler(0, cameraYaw, 0) * new Vector3(x, 0, z).normalized;
            fire = !menuClick && Input.GetMouseButton(0);
            charge = Input.GetMouseButton(1);
            dash = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
            pulse = Input.GetKeyDown(KeyCode.E);
            sword = Input.GetKeyDown(KeyCode.Q);
            manual = Input.GetKeyDown(KeyCode.G);
            // 开始训练看持续按住的输入，实际冲刺与技能只响应按下瞬间。
            startsTraining = fire || charge || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift)
                || Input.GetKey(KeyCode.E) || (hasSkills && Input.GetKey(KeyCode.G))
                || x != 0 || z != 0;
        }
    }
}
