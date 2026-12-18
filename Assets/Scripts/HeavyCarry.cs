using UnityEngine;

namespace Aris
{
    // The animated pivot represents the load between the palms. Solve the arms
    // in torso space so the same bend works on either side of a mirrored rig.
    public sealed class HeavyCarry : MonoBehaviour
    {
        [System.Serializable]
        public class Arm
        {
            public Transform shoulder, elbow, palm;
            public float upperLength = .19f, lowerLength = .235f;

            public void FollowGrip()
            {
                Transform torso = shoulder.parent;
                Vector2 start = shoulder.localPosition;
                Vector2 end = torso.InverseTransformPoint(palm.position);
                Vector2 delta = end - start;
                float reach = Mathf.Max(delta.magnitude, .001f);
                Vector2 axis = delta / reach;
                float along = (upperLength * upperLength - lowerLength * lowerLength + reach * reach) / (2 * reach);
                float bend = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
                Vector2 joint = start + axis * along + new Vector2(axis.y, -axis.x) * bend;
                elbow.localPosition = joint;
                Align(shoulder, joint - start, upperLength);
                Align(elbow, end - joint, lowerLength);
            }

            static void Align(Transform bone, Vector2 vector, float length)
            {
                float angle = Mathf.Atan2(vector.x, -vector.y) * Mathf.Rad2Deg;
                bone.localRotation = Quaternion.Euler(0, 0, angle);
                bone.localScale = new Vector3(1, vector.magnitude / length, 1);
            }
        }

        public Arm near, far;
        public Transform load, cradle;
        public Vector2 aimPosition = new Vector2(.31f, .045f);
        public float liftTime = .10f, lowerTime = .22f;
        float raised;

        public bool Pose(bool aiming, float dt)
        {
            raised = Mathf.MoveTowards(raised, aiming ? 1 : 0, dt / (aiming ? liftTime : lowerTime));
            float blend = Mathf.SmoothStep(0, 1, raised);
            // Load and cradle are siblings. Leave the parent Grip free for recoil.
            cradle.localPosition = Vector3.Lerp(load.localPosition, aimPosition, blend);
            cradle.localRotation = Quaternion.Slerp(load.localRotation, Quaternion.identity, blend);
            near.FollowGrip();
            far.FollowGrip();
            return raised >= 1;
        }
    }
}