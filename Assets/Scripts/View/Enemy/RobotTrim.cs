using UnityEngine;

namespace SkyDeck
{
    // 用共享部件给专职敌人和支援无人机增加识别特征。
    // Reuse the game's vertex-coloured meshes and shared material for equipment.
    internal static class RobotTrim
    {
        static readonly Color Ink = new Color32(23,40,68,255);
        static readonly Color Mint = new Color32(32,239,151,255);
        static readonly Color Orange = new Color32(255,137,38,255);

        static void Plate(Transform parent, PulseFX fx, Color color, Vector3 center, Vector3 size, float tilt = 0)
        {
            var obj = new GameObject("Plating");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = center;
            obj.transform.localScale = size;
            obj.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
            obj.AddComponent<MeshFilter>().sharedMesh = fx.rod;
            var mesh = obj.AddComponent<MeshRenderer>();
            mesh.sharedMaterial = fx.lightMaterial;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Tint", color);
            mesh.SetPropertyBlock(block);
        }

        public static void Support(Transform t, PulseFX fx)
        {
            Plate(t, fx, PulseFX.Cyan, new Vector3(0,.6f,0), new Vector3(1.35f,.12f,.3f));
            Plate(t, fx, PulseFX.Cyan, new Vector3(0,.6f,0), new Vector3(.3f,.12f,1.35f));
        }

        public static void Equip(EnemyView e, PulseFX fx)
        {
            var t = e.t;
            void Part(Color c, float x, float y, float z, float w, float h, float d, float tilt = 0)
                => Plate(t,fx,c,new Vector3(x,y,z),new Vector3(w,h,d),tilt);
            switch (e.kind)
            {
                case EnemyKind.Bulwark:
                    Part(Ink,0,0,.88f,2.04f,1.62f,.18f);
                    Part(new Color(.06f,.42f,1),0,.61f,.18f,1.64f,.24f,1.3f);
                    Part(Color.white,0,.75f,.18f,.24f,.08f,1.3f);
                    Part(new Color(.06f,.42f,1),0,0,1,1.94f,1.52f,.14f);
                    Part(Color.white,0,0,1.1f,.19f,1.45f,.1f);
                    Part(Color.white,0,.18f,1.1f,1.9f,.14f,.1f);
                    break;
                case EnemyKind.Medic:
                    Part(Mint,0,.38f,0,1.2f,.26f,1.1f);
                    Part(Color.white,0,.56f,0,.24f,.11f,.92f);
                    Part(Color.white,0,.56f,0,.92f,.11f,.24f);
                    break;
                case EnemyKind.Mortar:
                    Part(Ink,0,.63f,0,1.05f,.26f,.89f);
                    Part(Orange,0,.92f,.2f,.53f,1.12f,.53f,32);
                    Part(Ink,0,1.36f,.48f,.62f,.24f,.62f,32);
                    Part(Orange,0,1.47f,.55f,.44f,.04f,.44f,32);
                    Part(Ink,0,1.50f,.57f,.32f,.04f,.32f,32);
                    for(int side=-1; side<=1; side+=2)
                    {
                        Part(Ink,side*.83f,-.51f,0,.44f,.65f,1.68f);
                        for(int n=-2;n<=2;n++) Part(Orange,side*.84f,-.49f,n*.32f,.48f,.46f,.17f);
                    }
                    break;
                case EnemyKind.Phantom:
                    e.PrepareCloak(fx.CloakMaterial);
                    for(int side=-1;side<=1;side+=2)
                        Part(new Color(.69f,.31f,1),side*.62f,.13f,0,.09f,.11f,.98f,-19);
                    break;
                case EnemyKind.Turret:
                    Part(Ink,0,-.6f,0,1.35f,.53f,1.35f);
                    Part(PulseFX.Coral,0,-.34f,0,1.18f,.09f,1.18f);
                    break;
                case EnemyKind.Carrier:
                    Part(Color.white,0,.36f,0,2.7f,.28f,1.24f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Part(Ink,side*1.16f,.29f,0,.37f,.56f,1.57f);
                        Part(PulseFX.Cyan,side*1.16f,.32f,-.81f,.25f,.3f,.11f);
                    }
                    break;
                case EnemyKind.Elite:
                    t.localScale *= 1.14f;
                    Part(Ink,0,.58f,0,1.94f,.34f,1.26f);
                    Part(PulseFX.Coral,0,.78f,0,.32f,.08f,1.26f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Part(Ink,side*.84f,.24f,0,.58f,.96f,1.4f);
                        Part(PulseFX.Coral,side*.84f,.78f,0,.38f,.07f,.92f);
                        Part(PulseFX.Coral,side*.84f,.3f,.73f,.38f,.1f,.06f);
                    }
                    break;
            }
        }
    }
}
