using UnityEngine;

namespace SkyDeck
{
    // Sample all combat controls once. Menus and chapter interactions have priority.
    internal readonly struct BattleInput
    {
        public readonly Vector3 move;
        public readonly bool fire, charge, dash, pulse, sword, manual, startsTraining;

        public BattleInput(float cameraYaw, bool hasSkills)
        {
            int x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            int z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            move = Quaternion.Euler(0, cameraYaw, 0) * new Vector3(x, 0, z).normalized;
            fire = Input.GetMouseButton(0);
            charge = Input.GetMouseButton(1);
            dash = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
            pulse = Input.GetKeyDown(KeyCode.E);
            sword = Input.GetKeyDown(KeyCode.Q);
            manual = Input.GetKeyDown(KeyCode.G);
            startsTraining = fire || charge || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift)
                || Input.GetKey(KeyCode.E) || (hasSkills && Input.GetKey(KeyCode.G))
                || x != 0 || z != 0;
        }
    }
}
