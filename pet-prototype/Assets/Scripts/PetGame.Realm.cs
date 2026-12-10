using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>異域裡一樣「屬於現實」的東西：燈照到才看得見；撿起來放回原位，那一塊就永久恢復顏色。</summary>
    public sealed class PetRelic
    {
        public string Name, HomeName;
        public Transform Vis;
        public Vector3 Spot;    // 一開始藏在哪
        public Vector3 Home;    // 原本應該在哪
        public bool Carried, Placed;
    }

    /// <summary>小區域異域裡的機關（PetGlade 蓋好）。</summary>
    public sealed class PetRealm
    {
        public GameObject BridgeVis;
        public Vector3 BridgeCenter, BridgeA, BridgeB;
        public readonly List<Collider> BridgeCols = new List<Collider>();
        public readonly List<(Vector3 pos, Collider col)> Steps = new List<(Vector3, Collider)>();
        public readonly List<PetRelic> Relics = new List<PetRelic>();
    }

    /// <summary>
    /// 提燈照出現實（使用者 2026-12-10）：
    /// 異域裡一切都是灰的；提燈在角色周圍照出一圈「現實」——顏色、風回來，現實裡才有的東西（斷掉的橋、遺失的物品）浮現，
    /// 只存在異域的東西（黑暗中的水晶台階）消失。F 開／關燈。
    /// 燈在異域裡會耗能量（約 25 秒），熄燈或離開異域會充回來；異域裡放光球也要燈亮著、每發耗一點能量。
    /// 找回 2 樣東西放回原位 → 異域解除。
    /// </summary>
    public sealed partial class PetGame
    {
        public const float LightRadius = 1.7f, LightMax = 100f, LightDrain = 4f, LightRecharge = 18f, ShotCost = 6f, RelicReach = 1.2f, PlaceReach = 1.6f;

        public bool LightOn { get; private set; } = true;
        public float LightEnergy { get; private set; } = LightMax;
        public float LightRadiusNow { get; private set; }
        public bool VoidCleared { get; private set; }
        public PetVoidZone Zone { get; private set; }
        public PetRealm Realm { get; private set; }
        public bool PlayerInVoid => Zone != null && Zone.InVoid(Player.transform.position);
        public int RelicsPlaced { get { int n = 0; if (Realm != null) foreach (var r in Realm.Relics) if (r.Placed) n++; return n; } }

        private Vector3 lastSafe;

        private void InitRealm()
        {
            Zone = Room != null ? Room.GetComponent<PetVoidZone>() : null;
            Realm = PetGlade.Realm;
        }

        public void SetLight(bool on)
        {
            if (on && LightEnergy < 5f) { Popup("燈沒力了，熄燈休息一下", Player.transform.position + Vector3.up * 2.2f, new Color(1f, 0.8f, 0.5f), 0.9f); return; }
            LightOn = on;
        }

        /// <summary>這個位置現在被燈照到嗎（照到＝看得到現實）。</summary>
        public bool Lit(Vector3 p) => LightRadiusNow > 0.5f && PetPhys.FlatDist(p, Player.transform.position) < LightRadiusNow - 0.25f;

        /// <summary>現實的東西在這裡看得到、碰得到嗎（異域外＝一直都在）。</summary>
        public bool RealHere(Vector3 p) => Zone == null || !Zone.InVoid(p) || Lit(p) || FixedHere(p);

        private bool FixedHere(Vector3 p)
        {
            if (Zone == null) return false;
            foreach (var f in Zone.Fixes) if (f.w > 0f && PetPhys.FlatDist(p, new Vector3(f.x, 0f, f.z)) < f.w - 0.5f) return true;
            return false;
        }

        /// <summary>現實的橋：異域外、修好了，或燈照到橋的任何一段（光圈小，只照得到腳邊那一截）。</summary>
        private bool BridgeReal()
        {
            if (!Zone.InVoid(Realm.BridgeCenter) || FixedHere(Realm.BridgeCenter)) return true;
            if (LightRadiusNow <= 0.5f) return false;
            var a = PetPhys.Flat(Realm.BridgeA); var ab = PetPhys.Flat(Realm.BridgeB) - a; var p = PetPhys.Flat(Player.transform.position);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (a + ab * t - p).magnitude < LightRadiusNow - 0.2f;
        }

        /// <summary>異域裡放光球：燈要亮著、有能量。</summary>
        private bool LanternMayFire() => !IsGlade || !PlayerInVoid || (LightOn && LightEnergy >= ShotCost);

        private void OnLanternFired()
        {
            if (IsGlade && PlayerInVoid) LightEnergy = Mathf.Max(0f, LightEnergy - ShotCost);
        }

        private void StepRealm(float dt, PetInput input, bool control)
        {
            if (Zone == null) return;
            var pp = Player.transform.position;
            if (control && input.Light) SetLight(!LightOn);

            // 能量：異域裡亮著會耗；熄燈或在外面會充。
            bool inVoid = PlayerInVoid;
            if (LightOn && inVoid) LightEnergy = Mathf.Max(0f, LightEnergy - LightDrain * dt);
            else LightEnergy = Mathf.Min(LightMax, LightEnergy + LightRecharge * dt * (LightOn ? 0.5f : 1f));
            if (LightOn && LightEnergy <= 0f) { LightOn = false; Popup("燈沒力了…", pp + Vector3.up * 2.2f, new Color(1f, 0.75f, 0.5f), 1f); }
            float want = LightOn ? LightRadius * Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(LightEnergy / 30f)) : 0f;
            LightRadiusNow = Mathf.MoveTowards(LightRadiusNow, want, LightRadius * 5f * dt);
            Zone.LightPos = pp;
            Zone.LightRadius = LightRadiusNow;

            if (Realm != null && !VoidCleared)
            {
                // 現實的橋：照著才走得過去。
                bool bridge = BridgeReal();
                foreach (var c in Realm.BridgeCols) if (c != null && c.enabled != bridge) c.enabled = bridge;
                // 異域的水晶台階：燈一照就消失。
                foreach (var (pos, col) in Realm.Steps)
                {
                    bool solid = Zone.InVoid(pos) && !Lit(pos);
                    if (col != null && col.enabled != solid) col.enabled = solid;
                }
                // 掉進護城溝（燈熄了、橋不見了）→ 拉回剛才站的那一側。
                float di = Vector2.Distance(new Vector2(pp.x, pp.z), PetGlade.IslandC);
                bool nearMoat = di > 1.4f && di < PetGlade.MoatR + 1.6f;
                if (pp.y > PetGlade.Level - 0.25f && (di < 1.6f || di > PetGlade.MoatR + 1.3f)) lastSafe = pp;
                if (pp.y < PetGlade.Level - 0.7f && nearMoat)
                {
                    Player.Teleport(lastSafe + Vector3.up * 0.1f, Player.transform.eulerAngles.y);
                    Popup("燈一熄，橋就不見了", Player.transform.position + Vector3.up * 2.2f, new Color(0.8f, 0.85f, 1f), 1f);
                }

                // 東西：撿（照得到才撿得到）、跟著你、放回原位。
                int k = 0;
                foreach (var r in Realm.Relics)
                {
                    if (r.Placed) { r.Vis.position = r.Home + Vector3.up * (0.04f * Mathf.Sin(Clock * 2f)); continue; }
                    if (r.Carried)
                    {
                        var hold = pp + Vector3.up * (2.15f + 0.4f * k) + Vector3.up * (0.06f * Mathf.Sin(Clock * 3f + k));
                        r.Vis.position = Vector3.Lerp(r.Vis.position, hold, 1f - Mathf.Exp(-14f * dt));
                        r.Vis.Rotate(0f, 60f * dt, 0f, Space.World);
                        k++;
                        if (PetPhys.FlatDist(pp, r.Home) < PlaceReach && Mathf.Abs(pp.y - r.Home.y) < 2.5f) PlaceRelic(r);
                        continue;
                    }
                    r.Vis.position = r.Spot + Vector3.up * (0.08f * Mathf.Sin(Clock * 2.2f + r.Spot.x));
                    r.Vis.Rotate(0f, 35f * dt, 0f, Space.World);
                    if (control && RealHere(r.Spot) && PetPhys.FlatDist(pp, r.Spot) < RelicReach && Mathf.Abs(pp.y - r.Spot.y) < 1.4f)
                    {
                        r.Carried = true;
                        Popup("找到了：" + r.Name + "（放回" + r.HomeName + "）", pp + Vector3.up * 2.6f, new Color(1f, 0.95f, 0.6f), 1.1f);
                    }
                }
            }
            Zone.Tick(dt);
        }

        private void PlaceRelic(PetRelic r)
        {
            r.Carried = false; r.Placed = true;
            r.Vis.position = r.Home; r.Vis.rotation = Quaternion.Euler(0f, 20f, 0f);
            for (int i = 0; i < Zone.Fixes.Length; i++)
                if (Zone.Fixes[i].w <= 0f) { Zone.Fixes[i] = new Vector4(r.Home.x, r.Home.y, r.Home.z, 3.2f); break; }
            Popup(r.Name + "放回" + r.HomeName + "了", r.Home + Vector3.up * 1.4f, new Color(0.7f, 1f, 0.7f), 1.1f);
            if (RelicsPlaced >= Realm.Relics.Count)
            {
                VoidCleared = true;
                Zone.Restore();
                foreach (var c in Realm.BridgeCols) if (c != null) c.enabled = true;
                foreach (var (_, col) in Realm.Steps) if (col != null) col.enabled = false;
                Banner("異域解除了！顏色、風、聲音都回來了", 8f);
            }
        }

        private void DrawRealmHud(Camera cam, float W, float H)
        {
            if (Zone == null) return;
            // 燈的能量（左上血條下面）
            var r = new Rect(12f, 110f, 300f, 54f);
            Panel(r);
            Bar(new Rect(70f, 120f, 230f, 14f), LightEnergy / LightMax, LightOn ? new Color(1f, 0.85f, 0.4f) : new Color(0.6f, 0.6f, 0.65f));
            Shadow(new Rect(22f, 116f, 60f, 22f), "燈", Color.white, sText);
            string relics = Realm != null ? "　找回 " + RelicsPlaced + " / " + Realm.Relics.Count : "";
            Shadow(new Rect(22f, 138f, 290f, 22f), (LightOn ? "亮著（F 熄燈）" : "熄了（F 點燈）") + relics, new Color(1f, 0.92f, 0.75f), sText);
            if (Realm == null || VoidCleared) return;
            foreach (var rl in Realm.Relics)
                if (rl.Carried) WorldLabel(cam, rl.Home + Vector3.up * 1.2f, "把" + rl.Name + "放回這裡", new Color(0.75f, 1f, 0.75f));
        }
    }
}
