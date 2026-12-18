using UnityEngine;

namespace Aris
{
    public sealed class RangeTarget : MonoBehaviour
    {
        public Transform dial, gauge;
        public SpriteRenderer core;
        public const int Capacity = 100;
        public int Health { get; private set; } = Capacity;
        Vector3 anchor;
        float flash, reset;

        void Awake() => anchor = transform.localPosition;

        public void Hit(int damage)
        {
            if (Health == 0) return;
            Health = Mathf.Max(0, Health - damage);
            flash = .14f;
            if (Health == 0) reset = 1.4f;
        }

        void Update()
        {
            flash -= Time.deltaTime;
            if (Health == 0 && (reset -= Time.deltaTime) <= 0) Health = Capacity;
            float pulse = Mathf.Clamp01(flash / .14f);
            transform.localPosition = anchor + Vector3.up * (.075f * Mathf.Sin(Time.time * 2.8f + anchor.x));
            dial.Rotate(0, 0, Time.deltaTime * (32 + pulse * 350));
            core.color = Color.Lerp(new Color(1, .31f, .39f), Color.white, pulse);
            float size = Health > 0 ? 1 + .13f * pulse : .16f + pulse;
            transform.localScale = Vector3.one * size;
            gauge.localScale = new Vector3(.86f * Health / Capacity, .052f, 1);
        }
    }
}