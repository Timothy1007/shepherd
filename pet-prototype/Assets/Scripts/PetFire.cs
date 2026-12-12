using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 傳火（使用者 2026-12-12）：場景裡燒著的火堆（可以吸火）、熄掉的火把（分一份火點亮）、大燈（要好幾份）。
    /// 灰盒等級的外觀：石圈＋木柴、木柱＋火盆、發光的火焰＋點光源。
    /// </summary>
    public sealed class PetFireSpot
    {
        public enum Kind { Campfire, Torch, GreatLamp }
        public Kind Type;
        public Vector3 Pos;          // 地面上的位置
        public Vector3 FlameAt;      // 火焰的位置
        public int Cost = 1;         // 點亮要幾份火
        public bool Lit;
        public bool Source => Type == Kind.Campfire;   // 燒著的火堆：可以吸火（吸不完）
        public Transform Flame;
        public Light Light;
        public float LitT;           // 剛點亮的動畫
        public float BaseRange, BaseIntensity, FlameScale;
        public float Dip;            // 被吸的時候火變小（0..1，由遊戲設定）

        public void SetLit(bool on)
        {
            Lit = on; LitT = on ? 0f : -1f;
            if (Flame != null) Flame.gameObject.SetActive(on);
            if (Light != null) Light.enabled = on;
        }

        public void Step(float t, float dt)
        {
            if (!Lit || Flame == null) return;
            if (LitT >= 0f) LitT = Mathf.Min(1f, LitT + dt / 0.6f);
            float grow = (LitT < 0f ? 1f : Mathf.SmoothStep(0f, 1f, LitT)) * (1f - 0.45f * Dip);
            float f = 1f + 0.12f * Mathf.Sin(t * 13f + Pos.x) + 0.08f * Mathf.Sin(t * 5.7f + Pos.z);
            Flame.localScale = new Vector3(FlameScale, FlameScale * 1.5f * f, FlameScale) * grow;
            if (Light != null) { Light.intensity = BaseIntensity * f * grow; Light.range = BaseRange * Mathf.Lerp(0.3f, 1f, grow); }
        }
    }

    public static class PetFire
    {
        static Material flameMat, stoneMat, woodMat, bowlMat, logMat;

        static void Mats()
        {
            if (flameMat != null) return;
            flameMat = PetArt.Glow("FireFlame", new Color(1f, 0.42f, 0.1f), 1.25f);
            stoneMat = PetRoom.Mat("FireStone", new Color(0.36f, 0.25f, 0.2f));
            woodMat = PetRoom.Mat("TorchWood", new Color(0.36f, 0.24f, 0.16f));
            bowlMat = PetRoom.Mat("TorchBowl", new Color(0.24f, 0.2f, 0.19f));
            logMat = PetRoom.Mat("FireLog", new Color(0.3f, 0.2f, 0.13f));
        }

        static Material coreMat;
        static Transform MakeFlame(Transform root, Vector3 at, float s, float range, float intensity, PetFireSpot sp)
        {
            if (coreMat == null) coreMat = PetArt.Glow("FireCore", new Color(1f, 0.78f, 0.3f), 1.8f);
            var f = PetRoom.Part(root, PrimitiveType.Sphere, at, Vector3.one * s, flameMat).transform;
            f.name = "Flame";
            f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var inner = PetRoom.Part(f, PrimitiveType.Sphere, new Vector3(0f, -0.1f, 0f), Vector3.one * 0.6f, coreMat);
            inner.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lg = new GameObject("FireLight").AddComponent<Light>();
            lg.transform.SetParent(root, false);
            lg.transform.position = at + Vector3.up * 0.3f;
            lg.type = LightType.Point; lg.color = new Color(1f, 0.6f, 0.3f); lg.shadows = LightShadows.None;
            lg.range = range; lg.intensity = intensity;
            sp.Flame = f; sp.Light = lg; sp.FlameScale = s; sp.BaseRange = range; sp.BaseIntensity = intensity;
            return f;
        }

        /// <summary>燒著的火堆（石圈＋木柴）。可以吸火。</summary>
        public static PetFireSpot Campfire(Transform root, Vector3 ground)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Campfire, Pos = ground, FlameAt = ground + Vector3.up * 0.45f };
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f * Mathf.Deg2Rad;
                PetRoom.Part(root, PrimitiveType.Sphere, ground + new Vector3(Mathf.Cos(a) * 0.62f, 0.08f, Mathf.Sin(a) * 0.62f), new Vector3(0.3f, 0.2f, 0.26f), stoneMat);
            }
            for (int i = 0; i < 3; i++)
                PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * 0.15f, new Vector3(0.12f, 0.4f, 0.12f), logMat, new Vector3(75f, i * 60f, 0f));
            MakeFlame(root, sp.FlameAt, 0.55f, 9f, 2.2f, sp);
            PetArt.SolidCylinder(root, "CampfireCol", ground, 0.55f, 0.4f);
            sp.SetLit(true);
            return sp;
        }

        /// <summary>火把（木柱＋火盆）。長影族的尺寸：比主角高很多。</summary>
        public static PetFireSpot Torch(Transform root, Vector3 ground, bool lit)
        {
            Mats();
            const float h = 2.1f;
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Torch, Pos = ground, FlameAt = ground + Vector3.up * (h + 0.32f) };
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * h * 0.5f, new Vector3(0.13f, h * 0.5f, 0.13f), woodMat);
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * (h + 0.08f), new Vector3(0.48f, 0.08f, 0.48f), bowlMat);
            PetRoom.Part(root, PrimitiveType.Sphere, ground + Vector3.up * (h + 0.14f), new Vector3(0.36f, 0.12f, 0.36f), logMat);   // 盆裡的炭
            MakeFlame(root, sp.FlameAt, 0.38f, 7f, 1.7f, sp);
            PetArt.SolidCylinder(root, "TorchCol", ground, 0.14f, h);
            sp.SetLit(lit);
            return sp;
        }

        /// <summary>大燈（聚落中間的燈柱）：火焰在燈柱頂端，要好幾份火才點得亮。燈柱本身在 PetRedEarth 裡。</summary>
        public static PetFireSpot GreatLamp(Transform root, Vector3 ground, float topY, int cost)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.GreatLamp, Pos = ground, FlameAt = new Vector3(ground.x, topY + 0.55f, ground.z), Cost = cost };
            MakeFlame(root, sp.FlameAt, 0.85f, 16f, 2.8f, sp);
            sp.SetLit(false);
            return sp;
        }
    }
}
