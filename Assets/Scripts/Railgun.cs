using System.Collections;
using UnityEngine;

namespace Aris
{
    [RequireComponent(typeof(ArisMotor))]
    public sealed class Railgun : MonoBehaviour
    {
        public Transform muzzle, chargeOrb;
        public HeavyCarry carry;
        System.Action pendingShot;
        float holdUntil;
        public Sprite bar, ring;
        public float spreadCooldown = 1.5f, salvoCooldown = 2.6f, pulseCooldown = 3.5f;
        public float SpreadLeft => Mathf.Max(0, spreadReady - Time.time);
        public float SalvoLeft => Mathf.Max(0, salvoReady - Time.time);
        public float PulseLeft => Mathf.Max(0, pulseReady - Time.time);
        public float Charge => charging ? Mathf.Clamp01((Time.time - chargeStart) / 1.05f) : 0;
        static readonly Color Cyan = new Color(.02f, .82f, 1);
        static readonly Color Violet = new Color(.5f, .35f, 1);
        ArisMotor motor;
        bool charging, salvo;
        float chargeStart, spreadReady, salvoReady, pulseReady, unlock;

        void Awake()
        {
            motor = GetComponent<ArisMotor>();
            // Four field markers orbit the core as the rails charge.
            for (int i = 0; i < 4; i++)
            {
                var marker = Effect(bar, Vector2.zero, 75);
                marker.name = "Field Marker";
                var t = marker.transform;
                t.SetParent(chargeOrb, false);
                t.localRotation = Quaternion.Euler(0, 0, 90*i);
                t.localPosition = t.localRotation * Vector3.up * .61f;
                t.localScale = new Vector3(.29f, .062f, 1);
                marker.color = Violet;
            }
        }

        void Update()
        {
            if (charging)
            {
                if (!Input.GetKey(KeyCode.K)) Release();
                return;
            }
            if (Input.GetKey(KeyCode.K)) ChargeUp();
            else if (Input.GetKeyDown(KeyCode.L)) Scatter();
            else if (Input.GetKeyDown(KeyCode.U)) Salvo();
            else if (Input.GetKeyDown(KeyCode.I)) Pulse();
            else if (Input.GetKey(KeyCode.J) || Input.GetMouseButton(0)) Shoot();
        }

        bool Ready => pendingShot == null && !charging && !salvo && Time.time >= unlock;

        void Action(string clip, float duration)
        {
            unlock = Time.time + duration;
            holdUntil = unlock + .14f;
            motor.rig.Play("Weapon." + clip, 1, 0);
        }

        public void Shoot()
        {
            if (!Ready) return;
            pendingShot = FireSingle;
        }

        void FireSingle()
        {
            Action("Shoot", .20f);
            Fire(0, 12, .085f, Cyan);
        }

        public void ChargeUp()
        {
            if (!Ready) return;
            charging = true;
            chargeStart = Time.time;
            Action("Charge", 0);
            chargeOrb.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            // Evaluate the current animation and both hand constraints before
            // spawning a beam. Even a one-frame tap survives the lift.
            bool level = carry.Pose(charging || pendingShot != null || salvo || Time.time < holdUntil, Time.deltaTime);
            if (level && pendingShot != null)
            {
                var shot = pendingShot;
                pendingShot = null;
                shot();
            }
            if (!charging) return;
            chargeOrb.Rotate(0, 0, (120 + Charge * 240) * Time.deltaTime);
            chargeOrb.localScale = Vector3.one * (.18f + .5f * Charge + .04f * Mathf.Sin(Time.time * 34));
        }

        public void Release()
        {
            if (!charging) return;
            float power = Charge;
            charging = false;
            chargeOrb.gameObject.SetActive(false);
            pendingShot = () => FireCharged(power);
        }

        void FireCharged(float power)
        {
            Action("Burst", .42f);
            Fire(0, Mathf.RoundToInt(22 + power * 88), .17f + .36f * power, Violet, true);
        }

        public void Scatter()
        {
            if (!Ready || SpreadLeft > 0) return;
            pendingShot = FireSpread;
        }

        void FireSpread()
        {
            spreadReady = Time.time + spreadCooldown;
            Action("Scatter", .35f);
            for (int i = -2; i <= 2; ++i) Fire(i * 11, 18, .10f, Cyan);
        }

        public void Salvo()
        {
            if (Ready && SalvoLeft == 0) pendingShot = BeginSalvo;
        }

        void BeginSalvo() => StartCoroutine(FireSalvo());

        IEnumerator FireSalvo()
        {
            salvoReady = Time.time + salvoCooldown;
            salvo = true;
            for (int i = 0; i < 5; i++)
            {
                Action("Shoot", .16f);
                Fire(0, 16, .12f, i % 2 == 0 ? Violet : Cyan);
                yield return new WaitForSeconds(.11f);
            }
            salvo = false;
        }

        public void Pulse()
        {
            if (!Ready || PulseLeft > 0) return;
            pendingShot = FirePulse;
        }

        void FirePulse()
        {
            pulseReady = Time.time + pulseCooldown;
            Action("Pulse", .48f);
            Vector2 center = transform.position + Vector3.up;
            Wave(center, 6.6f, Cyan, .32f);
            Wave(center, 6.2f, Violet, .48f);
            foreach (var target in FindObjectsByType<RangeTarget>(FindObjectsSortMode.None))
                if (Vector2.Distance(target.transform.position, center) <= 3.3f) target.Hit(65);
        }

        // Cast from the wielder so targets inside the length of the barrel still register.
        void Fire(float angle, int damage, float width, Color tint, bool pierce = false)
        {
            Vector2 start = muzzle.position;
            Vector2 direction = Quaternion.Euler(0, 0, angle) * Vector2.right * motor.Facing;
            Vector2 origin = new Vector2(transform.position.x, start.y);
            float reach = 18;
            RangeTarget first = null;
            foreach (var target in FindObjectsByType<RangeTarget>(FindObjectsSortMode.None))
            {
                if (target.Health <= 0) continue;
                Vector2 delta = (Vector2)target.transform.position - origin;
                float forward = Vector2.Dot(delta, direction);
                float distance = Vector2.Dot((Vector2)target.transform.position - start, direction);
                Vector2 closest = distance < 0 ? new Vector2(target.transform.position.x, start.y) : start + direction * distance;
                if (forward < 0 || distance >= reach || (angle != 0 && distance < 0) ||
                    Vector2.Distance(closest, target.transform.position) > .45f + width * .5f) continue;
                if (pierce) Impact(target, damage, tint);
                else { first = target; reach = distance; }
            }
            if (first) Impact(first, damage, tint);
            Vector2 end = start + direction * Mathf.Max(.16f, reach);
            float life = pierce ? .32f : .13f;
            Streak(start, end, width * 1.9f, new Color(.09f, .25f, .96f, .48f), life, 81);
            Streak(start, end, width * 1.4f, tint, life, 82);
            Streak(start, end, width * .67f, Color.white, life, 83);
            if (angle != 0) return;
            Wave(start, .58f + width * 2, tint, .18f);
            var flash = Vector2.up * (.32f + width);
            Streak(start-flash, start+flash, .11f, tint, .12f, 84);
            Streak(start-flash, start+flash, .054f, Color.white, .12f, 85);
            if (!pierce) return;
            // Twin ion trails peel off the charged beam.
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 offset = Vector2.up * i * width;
                Streak(start + offset, end + offset, .038f, Cyan, .26f, 85);
                Streak(start + offset * .7f, end + offset * .7f, .022f, Color.white, .21f, 85);
            }
        }

        void Impact(RangeTarget target, int damage, Color tint)
        {
            target.Hit(damage);
            Vector2 center = target.transform.position;
            Wave(center, target.Health == 0 ? 2 : 1, tint, .25f);
            for (int i = 0; i < 7; ++i)
            {
                Vector2 d = Quaternion.Euler(0, 0, 51.43f * i + Time.time * 100) * Vector2.right;
                Streak(center + .22f * d, center + (.65f + .15f * (i % 2)) * d, .06f, tint, .15f, 85);
            }
        }

        void Streak(Vector2 a, Vector2 b, float width, Color c, float life, int order)
        {
            var fx = Effect(bar, (a+b)*.5f, order);
            fx.transform.right = b-a;
            StartCoroutine(Fade(fx, c, life, new Vector2(Vector2.Distance(a,b), width), false));
        }

        void Wave(Vector2 center, float diameter, Color c, float life) =>
            StartCoroutine(Fade(Effect(ring, center, 84), c, life, Vector2.one * diameter, true));

        static SpriteRenderer Effect(Sprite sprite, Vector2 position, int order)
        {
            var fx = new GameObject("Flux").AddComponent<SpriteRenderer>();
            fx.sprite = sprite;
            fx.sortingOrder = order;
            fx.transform.position = position;
            return fx;
        }

        static IEnumerator Fade(SpriteRenderer fx, Color color, float life, Vector2 size, bool expand)
        {
            for (float elapsed = 0; elapsed < life; elapsed += Time.deltaTime)
            {
                float t = elapsed / life;
                fx.color = new Color(color.r, color.g, color.b, color.a * (1-t*t));
                fx.transform.localScale = expand ? size * (1-(1-t)*(1-t)) : new Vector2(size.x, size.y*(1-t));
                yield return null;
            }
            Destroy(fx.gameObject);
        }
    }
}