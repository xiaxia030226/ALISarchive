using System.Collections.Generic;
using UnityEngine;

namespace SkyDeck
{
    // 一个机型共用一套静态装备，旋翼、镜头和炮管仍由原机体驱动。
    internal static class RobotTrim
    {
        static readonly Dictionary<string, Mesh> Kits = new Dictionary<string, Mesh>();
        static Material paint;

        static void Attach(Transform parent, string key)
        {
            // Also covers a scene change that unloaded the cached Unity objects.
            if (!Kits.TryGetValue(key, out var kit) || !kit)
            {
                foreach (var mesh in Resources.LoadAll<Mesh>("ALISGame/Chapter/Specialists"))
                    Kits[mesh.name] = mesh;
                kit = Kits[key];
            }
            if (!paint) paint = Resources.Load<Material>("ALISGame/Chapter/SpecialistPaint");

            var mount = new GameObject(key + " equipment");
            mount.transform.SetParent(parent, false);
            mount.layer = parent.gameObject.layer;
            mount.AddComponent<MeshFilter>().sharedMesh = kit;
            mount.AddComponent<MeshRenderer>().sharedMaterial = paint;
        }

        public static void Support(ScoutFlight drone)
        {
            Attach(drone.transform, "Support");
            drone.surfaces = drone.GetComponentsInChildren<Renderer>();
        }

        public static void Equip(EnemyView e, PulseFX fx)
        {
            if (e.kind == EnemyKind.Elite) e.t.localScale *= 1.14f;
            Attach(e.t, e.kind.ToString());
            if (e.rig) e.rig.RefreshSurfaces();
            if (e.flight) e.flight.surfaces = e.t.GetComponentsInChildren<Renderer>();
            // Capture the attachment too, so the fins disappear with the airframe.
            if (e.kind == EnemyKind.Phantom) e.PrepareCloak(fx.CloakMaterial);
        }
    }
}
