using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    // 工坊放大後的填充物，和第三人稱才看得到的補景（使用者 2026-12-22）。
    // 補景都掛在 ThirdDress 底下：原鏡頭從西南往屋裡看，南牆、西牆、屋頂和天花板補起來會擋住它。
    public static partial class PetRuins
    {
        private const float CellarCeilingY = 2.1f;
        private const float DecorScale = 1.3f;

        /// <summary>把剛做好的一組家具（網格的後半段＋新加的碰撞和小物件）以 pivot 為中心等比放大。</summary>
        private static void Grow(Transform root, List<Vector3> v, int fromVertex, int fromChild, Vector3 pivot, float scale)
        {
            for (int i = fromVertex; i < v.Count; i++) v[i] = pivot + (v[i] - pivot) * scale;
            for (int i = fromChild; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                child.position = pivot + (child.position - pivot) * scale;
                child.localScale *= scale;
            }
        }
        private static readonly Color NightSky = new Color(0.045f, 0.06f, 0.115f);   // 牆的缺口和破屋頂外面：很暗的夜空，不是全黑

        /// <summary>開關第三人稱的補景。</summary>
        public static void ShowThirdPersonDress(bool on)
        {
            if (Built == null || Built.ThirdDress == null) return;
            Built.ThirdDress.gameObject.SetActive(on);
            Built.HiddenRoof.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        public static Color ThirdPersonSky(bool inCellar) => inCellar ? Color.black : NightSky;

        /// <summary>補高的牆頂：大多接到屋頂，中間塌出一個看得到夜空的缺口（at＝缺口在牆上的位置）。</summary>
        private static float RuinedTop(float u, float at, float seed)
        {
            float gap = Mathf.Clamp01(1f - Mathf.Abs(u - at) / 0.11f);
            return WallH - 1.35f * Mathf.SmoothStep(0f, 1f, gap) - 0.3f * Mathf.PerlinNoise(u * 9f + seed, seed) * Mathf.Clamp01(gap * 3f);
        }

        private static void NoShadow(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>圓的陶罐：肚子、收口、口沿和裡面的暗面。shape 換三種高矮輪廓。</summary>
        private static void AddPot(List<Vector3> v, List<Color> c, List<int> tr, Vector3 bottom, float r, float h, Color col, int shape, int sides = 12)
        {
            float belly = shape % 3 == 1 ? 0.35f : 0.5f, neck = shape % 3 == 2 ? 0.95f : 0.68f;
            AddCyl(v, c, tr, bottom, r * 0.68f, h * belly, col * 0.94f, sides, r);
            AddCyl(v, c, tr, bottom + Vector3.up * h * belly, r, h * (0.92f - belly), col, sides, r * neck);
            AddCyl(v, c, tr, bottom + Vector3.up * h * 0.92f, r * neck * 1.1f, h * 0.08f, col * 1.05f, sides);
            AddCyl(v, c, tr, bottom + Vector3.up * h, r * neck * 0.85f, 0.003f, col * 0.35f, sides);
        }

        /// <summary>放大後空出來的南半邊：晾坯長凳、儲土的大陶甕、一座矮木架。都靠牆，中間留給跑動。</summary>
        private static void BuildRoomToGrow(Transform root, Material mat)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var wood = new Color(0.55f, 0.4f, 0.28f); var dark = new Color(0.36f, 0.26f, 0.19f);
            var clay = new Color(0.6f, 0.4f, 0.3f); var greenware = new Color(0.78f, 0.7f, 0.6f);
            float south = Z0 + WallT / 2f;

            var bench = new Vector3(1.7f, 0f, south + 0.35f);
            PetGlade.AddBox(v, c, tr, bench + Vector3.up * 0.4f, new Vector3(2.2f, 0.06f, 0.46f), Quaternion.identity, wood);
            foreach (float x in new[] { -0.95f, 0f, 0.95f })
                PetGlade.AddBox(v, c, tr, bench + new Vector3(x, 0.19f, 0f), new Vector3(0.08f, 0.38f, 0.4f), Quaternion.identity, dark);
            for (int k = 0; k < 7; k++)
                AddPot(v, c, tr, bench + new Vector3(-0.92f + k * 0.3f, 0.43f, (k % 2) * 0.12f - 0.06f), 0.09f + (k % 3) * 0.012f, 0.14f + (k * 5 % 3) * 0.05f, greenware * (0.9f + 0.03f * (k % 4)), k);
            PetArt.Solid(root, "BenchCol", bench + Vector3.up * 0.22f, new Vector3(2.2f, 0.44f, 0.46f));

            foreach (var (at, size) in new[] { (new Vector3(3.8f, 0f, south + 0.5f), 1f), (new Vector3(3.95f, 0f, south + 1.35f), 0.8f), (new Vector3(-5.7f, 0f, south + 0.55f), 1.05f), (new Vector3(-4.9f, 0f, south + 0.45f), 0.8f) })
            {
                AddPot(v, c, tr, at, 0.36f * size, 0.82f * size, clay * (0.85f + 0.12f * size), 0, 18);
                PetArt.SolidCylinder(root, "JarCol", at, 0.36f * size, 0.85f * size);
            }

            var rack = new Vector3(-6.0f, 0f, 1.9f);
            for (int s = 0; s < 3; s++)
            {
                PetGlade.AddBox(v, c, tr, rack + Vector3.up * (0.15f + s * 0.42f), new Vector3(0.38f, 0.04f, 1.1f), Quaternion.identity, wood * 0.95f);
                for (int k = 0; k < 3; k++) AddPot(v, c, tr, rack + new Vector3(0f, 0.17f + s * 0.42f, -0.35f + k * 0.35f), 0.1f, 0.16f + ((k + s) % 3) * 0.05f, clay * (0.9f + 0.05f * k), k + s);
            }
            foreach (float z in new[] { -0.52f, 0.52f }) PetGlade.AddBox(v, c, tr, rack + new Vector3(0f, 0.6f, z), new Vector3(0.38f, 1.2f, 0.05f), Quaternion.identity, dark);
            PetArt.Solid(root, "LowRackCol", rack + Vector3.up * 0.6f, new Vector3(0.4f, 1.2f, 1.1f));
            BuildClutter(root, v, c, tr);
            PetGlade.MeshObject(root, "RoomToGrow", v, c, tr, mat);
        }

        /// <summary>使用者 2026-12-23：放大後太空 → 把工坊的活動填回來：收納、運土、窯具、地上的墊子和碎料。中間的走道留 1.2 m 以上。</summary>
        private static void BuildClutter(Transform root, List<Vector3> v, List<Color> c, List<int> tr)
        {
            var rng = new System.Random(67);
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var wood = new Color(0.52f, 0.38f, 0.27f); var dark = new Color(0.35f, 0.25f, 0.18f); var clay = new Color(0.62f, 0.41f, 0.3f);
            var pale = new Color(0.76f, 0.68f, 0.58f); var sack = new Color(0.62f, 0.54f, 0.4f); var straw = new Color(0.66f, 0.56f, 0.36f);

            // 南牆的大櫃子：三層，擺滿罐子
            var cupboard = new Vector3(-2.7f, 0f, Z0 + WallT / 2f + 0.26f);
            foreach (float x in new[] { -1.05f, 0f, 1.05f }) PetGlade.AddBox(v, c, tr, cupboard + new Vector3(x, 0.95f, 0f), new Vector3(0.07f, 1.9f, 0.46f), Quaternion.identity, dark);
            PetGlade.AddBox(v, c, tr, cupboard + new Vector3(0f, 0.95f, -0.21f), new Vector3(2.1f, 1.9f, 0.03f), Quaternion.identity, dark * 0.8f);
            for (int s = 0; s < 4; s++)
            {
                float y = 0.1f + s * 0.58f;
                PetGlade.AddBox(v, c, tr, cupboard + new Vector3(0f, y, 0f), new Vector3(2.2f, 0.05f, 0.5f), Quaternion.identity, wood);
                for (int k = 0; k < 7; k++)
                {
                    if (rng.NextDouble() < 0.15) continue;
                    float r = Rn(0.09f, 0.135f);
                    AddPot(v, c, tr, cupboard + new Vector3(-0.9f + k * 0.3f, y + 0.025f, Rn(-0.04f, 0.06f)), r, Rn(0.18f, s == 3 ? 0.42f : 0.38f), (k % 3 == 0 ? pale : clay) * Rn(0.85f, 1.05f), rng.Next(3));
                }
            }
            PetArt.Solid(root, "CupboardCol", cupboard + Vector3.up * 0.95f, new Vector3(2.2f, 1.9f, 0.5f));

            // 運土的手推車：停在活板門西邊，車上是還沒卸的陶土塊
            var cart = new Vector3(-1.5f, 0f, -3.1f); var cq = Quaternion.Euler(0f, 24f, 0f);
            void CartBox(Vector3 at, Vector3 size, Color col, float tilt = 0f) => PetGlade.AddBox(v, c, tr, cart + cq * at, size, cq * Quaternion.Euler(0f, 0f, tilt), col);
            CartBox(new Vector3(0f, 0.36f, 0f), new Vector3(1.2f, 0.07f, 0.74f), wood);
            foreach (float z in new[] { -0.36f, 0.36f }) CartBox(new Vector3(0f, 0.5f, z), new Vector3(1.2f, 0.22f, 0.04f), wood * 0.92f);
            CartBox(new Vector3(-0.58f, 0.5f, 0f), new Vector3(0.04f, 0.22f, 0.7f), wood * 0.92f);
            foreach (float z in new[] { -0.28f, 0.28f }) CartBox(new Vector3(0.95f, 0.38f, z), new Vector3(0.8f, 0.05f, 0.05f), dark, 8f);
            foreach (float z in new[] { -0.44f, 0.44f })
                for (int k = 0; k < 6; k++)
                    PetGlade.AddBox(v, c, tr, cart + cq * new Vector3(-0.2f, 0.27f, z), new Vector3(0.52f, 0.15f, 0.06f), cq * Quaternion.Euler(0f, 0f, k * 30f), dark * (0.9f + 0.03f * k));
            for (int k = 0; k < 7; k++) CartBox(new Vector3(-0.36f + (k % 4) * 0.25f, 0.5f + (k / 4) * 0.19f, (k % 2) * 0.26f - 0.13f), new Vector3(0.24f, 0.19f, 0.26f), clay * Rn(0.88f, 1.08f), Rn(-3f, 3f));
            PetArt.Solid(root, "CartCol", cart + Vector3.up * 0.35f, new Vector3(1.25f, 0.7f, 0.9f), 24f);

            // 匣缽（燒窯時罩著陶坯的筒）疊在窯的東邊；西牆邊一堆土袋
            for (int k = 0; k < 4; k++) AddCyl(v, c, tr, new Vector3(3.95f + Rn(-0.02f, 0.02f), k * 0.21f, 2.25f), 0.27f, 0.2f, pale * (0.82f + 0.05f * (k % 3)), 14);
            AddCyl(v, c, tr, new Vector3(3.62f, 0f, 2.0f), 0.2f, 0.2f, pale * 0.78f, 14);
            PetArt.SolidCylinder(root, "SaggarCol", new Vector3(3.95f, 0f, 2.25f), 0.28f, 0.84f);
            foreach (var (at, yaw) in new[] { (new Vector3(-5.85f, 0.13f, -0.35f), 10f), (new Vector3(-5.8f, 0.13f, 0.15f), -14f), (new Vector3(-5.9f, 0.36f, -0.1f), 40f), (new Vector3(-5.3f, 0.13f, -0.15f), 80f) })
            {
                var q = Quaternion.Euler(0f, yaw, 0f);
                PetGlade.AddBox(v, c, tr, at, new Vector3(0.66f, 0.22f, 0.42f), q, sack * Rn(0.9f, 1.05f));
                PetGlade.AddBox(v, c, tr, at, new Vector3(0.56f, 0.27f, 0.34f), q, sack * Rn(0.9f, 1.05f));
                PetGlade.AddBox(v, c, tr, at + q * new Vector3(0.36f, 0.02f, 0f), new Vector3(0.1f, 0.1f, 0.16f), q, sack * 0.8f);
            }
            PetArt.Solid(root, "SackCol", new Vector3(-5.75f, 0.25f, -0.1f), new Vector3(0.9f, 0.5f, 1f));

            // 地上的草蓆（餐桌下、轆轤旁），一條條編的
            foreach (var (at, size, yaw) in new[] { (new Vector3(-3.3f, 0f, -2.9f), new Vector2(2.9f, 2.2f), -4f), (new Vector3(-1.5f, 0f, 0.0f), new Vector2(1.9f, 1.5f), 12f), (new Vector3(-4.0f, 0f, -0.6f), new Vector2(2.3f, 1.6f), 6f) })
                for (int k = 0; k < 14; k++)
                    PetGlade.AddBox(v, c, tr, at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.022f, (k / 13f - 0.5f) * size.y), new Vector3(size.x * Rn(0.96f, 1.02f), 0.014f, size.y / 14f * 0.92f), Quaternion.Euler(0f, yaw, 0f), straw * (k % 2 == 0 ? 0.72f : 0.62f));
            // 屋頂破洞底下掉下來的碎木板；牆邊散的陶片、土塊
            foreach (var hole in RoofHoles)
                for (int k = 0; k < 7; k++)
                    PetGlade.AddBox(v, c, tr, new Vector3(hole.center.x + Rn(-0.7f, 0.7f), 0.04f, hole.center.y - 0.6f + Rn(-0.7f, 0.5f)), new Vector3(Rn(0.3f, 0.65f), 0.035f, 0.13f), Quaternion.Euler(Rn(-4f, 4f), Rn(0f, 180f), 0f), wood * Rn(0.7f, 1f));
            for (int k = 0; k < 46; k++)
            {
                var at = new Vector3(Rn(X0 + 0.5f, X1 - 0.5f), 0.025f, Rn(Z0 + 0.5f, 1.2f));
                PetGlade.AddBox(v, c, tr, at, new Vector3(Rn(0.05f, 0.13f), 0.03f, Rn(0.04f, 0.09f)), Quaternion.Euler(Rn(-12f, 12f), Rn(0f, 180f), 0f), (k % 3 == 0 ? pale : clay) * Rn(0.75f, 1f));
            }
        }

        /// <summary>牆上的層板和工具、樑上掛的東西。掛在補高的牆和屋頂上，所以只有第三人稱看得到。</summary>
        private static void BuildHangings(Transform dress, Material mat)
        {
            var rng = new System.Random(83);
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var wood = new Color(0.52f, 0.38f, 0.27f); var dark = new Color(0.33f, 0.24f, 0.18f); var clay = new Color(0.62f, 0.41f, 0.3f); var pale = new Color(0.76f, 0.68f, 0.58f);
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            // 層板：along＝沿牆方向，face＝離牆方向
            void Ledge(Vector3 at, Vector3 along, Vector3 face, float length)
            {
                var q = Quaternion.LookRotation(face);
                PetGlade.AddBox(v, c, tr, at + face * 0.15f, new Vector3(length, 0.05f, 0.3f), q, wood);
                foreach (float e in new[] { -0.4f, 0.4f }) PetGlade.AddBox(v, c, tr, at + along * (length * e) + face * 0.1f - Vector3.up * 0.12f, new Vector3(0.05f, 0.2f, 0.18f), q, dark);
                for (float u = -length / 2f + 0.18f; u < length / 2f - 0.1f; u += Rn(0.24f, 0.4f))
                    AddPot(v, c, tr, at + along * u + face * 0.16f + Vector3.up * 0.025f, Rn(0.07f, 0.11f), Rn(0.14f, 0.3f), (rng.Next(2) == 0 ? clay : pale) * Rn(0.85f, 1.05f), rng.Next(3));
            }
            float west = X0 + WallT / 2f + 0.02f, south = Z0 + WallT / 2f + 0.02f;
            Ledge(new Vector3(west, 1.55f, -2.1f), Vector3.forward, Vector3.right, 1.9f);
            Ledge(new Vector3(west, 1.45f, 0.35f), Vector3.forward, Vector3.right, 1.3f);
            Ledge(new Vector3(1.7f, 1.35f, south), Vector3.right, Vector3.forward, 2.3f);
            Ledge(new Vector3(1.3f, 1.95f, south), Vector3.right, Vector3.forward, 1.5f);
            // 南牆掛的工具：木杓、拍板、繩圈
            for (int k = 0; k < 5; k++)
            {
                var at = new Vector3(-0.95f + k * 0.24f, 1.6f, south + 0.04f);
                PetGlade.AddBox(v, c, tr, at, new Vector3(0.045f, Rn(0.4f, 0.6f), 0.03f), Quaternion.Euler(0f, 0f, Rn(-5f, 5f)), wood * Rn(0.8f, 1.1f));
                PetGlade.AddBox(v, c, tr, at + Vector3.down * 0.28f, new Vector3(Rn(0.09f, 0.17f), Rn(0.12f, 0.2f), 0.03f), Quaternion.Euler(0f, 0f, Rn(-5f, 5f)), wood * 0.85f);
            }
            NoShadow(PetGlade.MeshObject(dress, "WallsUpper", v, c, tr, mat));   // 跟牆同一片：牆收起來時一起收

            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var herb = new Color(0.44f, 0.5f, 0.3f); var cloth = new Color(0.56f, 0.45f, 0.36f); var rope = new Color(0.6f, 0.52f, 0.38f);
            // 樑上：乾草藥、晾著的布、提籃。都在 1.7 m 以上，不擋路
            foreach (var (x, z, kind) in new[] { (-4.4f, -2.9f, 0), (-3.9f, -2.9f, 0), (-3.4f, -2.9f, 0), (-1.6f, -3.0f, 2), (0.9f, -3.0f, 2), (-5.2f, -0.2f, 1), (-4.2f, -0.2f, 1), (-0.2f, -0.2f, 0), (0.3f, -0.2f, 0), (-2.5f, -0.2f, 2) })
            {
                var top = new Vector3(x, RoofY - 0.2f, z);
                if (kind == 1)
                    for (int k = 0; k < 4; k++) PetGlade.AddBox(v, c, tr, top + new Vector3(k * 0.19f, -0.32f - 0.03f * (k % 2), 0.02f * (k % 2)), new Vector3(0.2f, 0.62f, 0.02f), Quaternion.Euler(0f, k % 2 == 0 ? 10f : -10f, 0f), cloth * (0.9f + 0.05f * k));
                else
                {
                    PetGlade.AddBox(v, c, tr, top + Vector3.down * 0.2f, new Vector3(0.02f, 0.4f, 0.02f), Quaternion.identity, rope);
                    if (kind == 0) for (int k = 0; k < 4; k++) PetGlade.AddBox(v, c, tr, top + Vector3.down * 0.52f, new Vector3(0.05f, 0.34f, 0.12f), Quaternion.Euler(Rn(-9f, 9f), k * 45f, Rn(-9f, 9f)), herb * Rn(0.8f, 1.1f));
                    else AddPot(v, c, tr, top + Vector3.down * 0.68f, 0.17f, 0.26f, rope * 0.85f, 1);
                }
            }
            NoShadow(PetGlade.MeshObject(dress, "HangingThings", v, c, tr, mat));
        }

        private static void BuildThirdPersonDress(Refs R, Material wallMat, Material mat)
        {
            var rng = new System.Random(41);
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            var beam = new Color(0.36f, 0.26f, 0.18f);

            // 大廳西南半邊的椽子（木板用原本只投影的那片）
            for (float x = X0 + 0.5f; x < RoofEastX; x += 1f)
                PetGlade.AddBox(v, c, tr, new Vector3(x, RoofY - 0.06f, (Z0 + RoofFrontZ) / 2f), new Vector3(0.15f, 0.17f, RoofFrontZ - Z0 + 0.4f), Quaternion.identity, beam);
            foreach (float z in new[] { Z0 + 2.2f, -0.2f })
                PetGlade.AddBox(v, c, tr, new Vector3((X0 + RoofEastX) / 2f, RoofY - 0.12f, z), new Vector3(RoofEastX - X0, 0.22f, 0.2f), Quaternion.identity, beam * 0.92f);
            NoShadow(PetGlade.MeshObject(R.ThirdDress, "HallRafters", v, c, tr, mat));

            BuildHangings(R.ThirdDress, mat);

            // 地窖：磚牆往上接到木頭天花板
            v = new List<Vector3>(); c = new List<Color>(); tr = new List<int>();
            var o = CellarO; var e1 = new Color(0.4f, 0.3f, 0.24f); var e2 = new Color(0.34f, 0.25f, 0.2f);
            float x0 = CellarX0, x1 = CellarX1, z0 = CellarZ0, z1 = CellarZ1;
            const float Back = 0.02f;   // 比原本的牆往後一點點，重疊的磚面不會閃
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x1 + 0.3f, o.z + z1 + Back, o.z + z1 + 0.3f, 0f, CellarCeilingY, null, e1, e2);
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x1 + 0.3f, o.z + z0 - 0.3f, o.z + z0 - Back, 0f, CellarCeilingY, null, e1, e2);
            BrickWall(v, c, tr, rng, o.x + x1 + Back, o.x + x1 + 0.3f, o.z + z0, o.z + z1, 0f, CellarCeilingY, null, e1, e2);
            BrickWall(v, c, tr, rng, o.x + x0 - 0.3f, o.x + x0 - Back, o.z + z0, o.z + z1, 0f, CellarCeilingY, null, e1, e2);
            var plank = new Color(0.3f, 0.22f, 0.16f);
            for (float z = z0 - 0.2f; z < z1 + 0.3f; z += 0.3f)
                for (float x = x0 - 0.2f; x < x1 + 0.2f; x += 1.5f)
                {
                    if (x < LadderPos.x - o.x + 0.3f && Mathf.Abs(z - (LadderPos.z - o.z)) < 0.45f) continue;   // 活板門的洞
                    PetGlade.AddBox(v, c, tr, o + new Vector3(x + 0.75f, CellarCeilingY + 0.05f, z), new Vector3(1.48f, 0.07f, 0.29f), Quaternion.identity, plank * Rn(0.85f, 1.1f));
                }
            for (float x = x0 + 0.9f; x < x1; x += 1.3f)
                PetGlade.AddBox(v, c, tr, o + new Vector3(x, CellarCeilingY - 0.05f, 0f), new Vector3(0.14f, 0.16f, z1 - z0 + 0.3f), Quaternion.identity, plank * 0.8f);
            for (int i = 0; i < c.Count; i++) { var k = c[i]; k.a = 1f; c[i] = k; }
            NoShadow(PetGlade.MeshObject(R.ThirdDress, "CellarShell", v, c, tr, mat));

            // 出口：山洞裡透出一點暖光，看得出那裡有路
            var glow = new GameObject("ExitGlow").AddComponent<Light>();
            glow.transform.SetParent(R.ThirdDress, false);
            glow.transform.position = new Vector3(6.6f, 1.1f, ExitPos.z);
            glow.type = LightType.Point; glow.color = new Color(1f, 0.6f, 0.36f); glow.range = 3.6f; glow.intensity = 1.6f; glow.shadows = LightShadows.None;
            R.ThirdDress.gameObject.SetActive(false);
        }
    }
}