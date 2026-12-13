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
        /// <summary>Campfire 火堆（吸火）；Torch 火把／長竿燈（照路）；Beacon 烽火石堆（路標，點亮以後變成可以吸火的休息點）；Brazier 火盆；GreatLamp 大燈。</summary>
        public enum Kind { Campfire, Torch, GreatLamp, Beacon, Brazier }
        public Kind Type;
        public Vector3 Pos;          // 地面上的位置
        public Vector3 FlameAt;      // 火焰的位置
        public int Cost = 1;         // 點亮要幾份火
        public bool Lit;
        public bool Source => Type == Kind.Campfire || (Type == Kind.Beacon && Lit);   // 燒著的火堆、點亮的烽火：可以吸火（吸不完）
        /// <summary>E 提示的距離（從 Pos 算）。</summary>
        public float Reach = 1.5f;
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
            // 火焰形狀輕輕晃；照到地上的光幾乎不閃（使用者 2026-12-13：火一閃一閃不穩定）
            float f = 1f + 0.07f * Mathf.Sin(t * 8f + Pos.x) + 0.05f * Mathf.Sin(t * 3.7f + Pos.z);
            float lf = 1f + 0.035f * Mathf.Sin(t * 2.3f + Pos.x);
            Flame.localScale = new Vector3(FlameScale, FlameScale * 1.5f * f, FlameScale) * grow;
            if (Light != null) { Light.intensity = BaseIntensity * lf * grow; Light.range = BaseRange * Mathf.Lerp(0.3f, 1f, grow); }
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

        /// <summary>點火時吐出去的小火球（發光的球＋一盞小光，光不照在陶土球身上）。</summary>
        public static Transform FireBall(Transform root, out Light light)
        {
            Mats();
            if (coreMat == null) coreMat = PetArt.Glow("FireCore", new Color(1f, 0.78f, 0.3f), 1.8f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "SpitFireBall";
            go.transform.SetParent(root, false);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = flameMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var core = PetRoom.Part(go.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.6f, coreMat);
            core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            light = new GameObject("FireBallLight").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.type = LightType.Point; light.color = new Color(1f, 0.6f, 0.3f); light.range = 2.6f; light.intensity = 1.2f; light.shadows = LightShadows.None;
            PetTrio.NoSelfLights.Add(light);
            go.SetActive(false);
            return go.transform;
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

        /// <summary>長竿燈（長影族牧人的燈）：長竿頂上彎出去，吊著一個陶燈。照路用。</summary>
        public static PetFireSpot PoleLamp(Transform root, Vector3 ground, float yaw, bool lit)
        {
            Mats();
            const float h = 2.9f;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var fwd = rot * Vector3.forward;
            var potAt = ground + fwd * 0.7f + Vector3.up * 2.05f;
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Torch, Pos = ground, FlameAt = potAt + Vector3.up * 0.2f };
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * h * 0.5f, new Vector3(0.11f, h * 0.5f, 0.11f), woodMat);
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * (h - 0.05f) + fwd * 0.38f, new Vector3(0.08f, 0.4f, 0.08f), woodMat, new Vector3(90f, yaw, 0f));   // 彎出去的頭
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + fwd * 0.7f + Vector3.up * 2.55f, new Vector3(0.025f, 0.32f, 0.025f), bowlMat);   // 吊繩
            PetRoom.Part(root, PrimitiveType.Sphere, potAt, new Vector3(0.42f, 0.34f, 0.42f), stoneMat);                                        // 陶燈
            PetRoom.Part(root, PrimitiveType.Cylinder, potAt + Vector3.up * 0.15f, new Vector3(0.3f, 0.03f, 0.3f), bowlMat);
            PetRoom.Part(root, PrimitiveType.Sphere, ground + Vector3.up * 0.1f, new Vector3(0.6f, 0.3f, 0.55f), stoneMat);                     // 壓住竿子的石頭
            MakeFlame(root, sp.FlameAt, 0.26f, 6.5f, 1.6f, sp);
            PetArt.SolidCylinder(root, "PoleLampCol", ground, 0.22f, h);
            sp.Reach = 1.8f;
            sp.SetLit(lit);
            return sp;
        }

        /// <summary>烽火石堆（牧人疊的石堆，頂上一個火盆）：遠遠就看得到，光照得很遠；點亮以後可以回來吸火（休息點）。</summary>
        public static PetFireSpot Beacon(Transform root, Vector3 ground, bool lit)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Beacon, Pos = ground, FlameAt = ground + Vector3.up * 2.55f };
            var rng = new System.Random(Mathf.RoundToInt(ground.x * 31f + ground.z * 7f));
            float[] ringR = { 1.05f, 0.85f, 0.62f, 0.42f }; int[] ringN = { 10, 8, 6, 5 };
            for (int k = 0; k < 4; k++)
                for (int i = 0; i < ringN[k]; i++)
                {
                    float a = (i + 0.5f * k) * Mathf.PI * 2f / ringN[k];
                    float s = 0.6f - 0.09f * k + (float)rng.NextDouble() * 0.12f;
                    PetRoom.Part(root, PrimitiveType.Sphere, ground + new Vector3(Mathf.Cos(a) * ringR[k], 0.24f + k * 0.5f, Mathf.Sin(a) * ringR[k]), new Vector3(s, s * 0.75f, s * 0.9f), stoneMat, new Vector3(0f, (float)rng.NextDouble() * 180f, 0f));
                }
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * 1.0f, new Vector3(1.3f, 1.0f, 1.3f), stoneMat);    // 石堆的芯
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * 2.12f, new Vector3(0.95f, 0.1f, 0.95f), bowlMat);   // 頂上的火盆
            for (int i = 0; i < 4; i++)
                PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * 2.28f, new Vector3(0.1f, 0.32f, 0.1f), logMat, new Vector3(70f, i * 45f, 0f));
            MakeFlame(root, sp.FlameAt, 0.6f, 13f, 2.4f, sp);
            PetArt.SolidCylinder(root, "BeaconCol", ground, 1.1f, 2.2f);
            sp.Reach = 2.1f;
            sp.SetLit(lit);
            return sp;
        }

        /// <summary>火盆（三隻腳的陶盆，矮矮的）。</summary>
        public static PetFireSpot Brazier(Transform root, Vector3 ground, bool lit)
        {
            Mats();
            var sp = new PetFireSpot { Type = PetFireSpot.Kind.Brazier, Pos = ground, FlameAt = ground + Vector3.up * 1.0f };
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                PetRoom.Part(root, PrimitiveType.Cylinder, ground + new Vector3(Mathf.Cos(a) * 0.3f, 0.3f, Mathf.Sin(a) * 0.3f), new Vector3(0.08f, 0.32f, 0.08f), woodMat, new Vector3(Mathf.Sin(a) * 12f, 0f, -Mathf.Cos(a) * 12f));
            }
            PetRoom.Part(root, PrimitiveType.Sphere, ground + Vector3.up * 0.72f, new Vector3(0.85f, 0.42f, 0.85f), stoneMat);   // 陶盆
            PetRoom.Part(root, PrimitiveType.Cylinder, ground + Vector3.up * 0.86f, new Vector3(0.7f, 0.03f, 0.7f), logMat);
            MakeFlame(root, sp.FlameAt, 0.4f, 7.5f, 1.8f, sp);
            PetArt.SolidCylinder(root, "BrazierCol", ground, 0.45f, 1.0f);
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
