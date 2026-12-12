using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 山洞通道的走法（使用者 2026-12-12）：走出工坊東邊的缺口 → 鏡頭轉到側面（剖面）→ 前面的管道太矮，
    /// 三顆球自己拆成一排滾著鑽過去 → 滾到一半（最窄、最暗的地方）偷偷切到高原那邊的同一條管道 → 爬出山洞口，鏡頭慢慢拉高看到整片高原。
    /// 只是外觀：角色控制器照常走（管道上面沒有碰撞），三顆球的位置在每一幀最後蓋掉。
    /// </summary>
    public sealed partial class PetGame
    {
        private Vector3[] tunPath;
        private float tunEnter, tunDuct0, tunDuct1, tunExit = float.MaxValue, tunCut = -1f;
        private Vector3 tunSide;
        private float tunW, crawlK, mofuTunK;
        /// <summary>現在在通道路線上的位置（沿著路線的距離）。</summary>
        public float TunnelS { get; private set; } = -1f;
        public float TunnelCam => tunW;
        public bool Crawling => crawlK > 0.5f;
        private float TunnelYaw => Quaternion.LookRotation(-tunSide).eulerAngles.y;
        /// <summary>方向鍵對應的世界方向（側面視角時換成側面的方向）。</summary>
        public Quaternion MoveRotation => Quaternion.Euler(0f, tunPath != null && tunW > 0.5f ? TunnelYaw : Rig.Yaw, 0f);

        private const float SideDist = 6.5f, SidePitch = 8f, SideFov = 30f, CrawlBlend = 0.35f;

        private void SetupTunnel(Vector3[] path, float enter, float duct0, float duct1, float exit, float cut, Vector3 camSide)
        {
            tunPath = path; tunEnter = enter; tunDuct0 = duct0; tunDuct1 = duct1; tunExit = exit; tunCut = cut;
            camSide.y = 0f; tunSide = camSide.normalized;
        }

        private float PathS(Vector3 p, out float lateral, out float floorY)
        {
            float best = float.MaxValue, bestS = 0f, acc = 0f; floorY = tunPath[0].y;
            var q = new Vector2(p.x, p.z);
            for (int i = 0; i + 1 < tunPath.Length; i++)
            {
                var a = new Vector2(tunPath[i].x, tunPath[i].z); var b = new Vector2(tunPath[i + 1].x, tunPath[i + 1].z);
                var ab = b - a; float L = ab.magnitude;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / (L * L));
                float d = Vector2.Distance(q, a + ab * t);
                if (d < best) { best = d; bestS = acc + t * L; floorY = Mathf.Lerp(tunPath[i].y, tunPath[i + 1].y, t); }
                acc += L;
            }
            lateral = best;
            return bestS;
        }

        private Vector3 PathAt(float s, out Vector3 dir)
        {
            float acc = 0f;
            for (int i = 0; i + 1 < tunPath.Length; i++)
            {
                var a = tunPath[i]; var b = tunPath[i + 1];
                var ab = b - a; ab.y = 0f; float L = ab.magnitude;
                if (s <= acc + L || i + 2 == tunPath.Length) { dir = ab / L; return Vector3.Lerp(a, b, (s - acc) / L); }
                acc += L;
            }
            dir = Vector3.forward; return tunPath[0];
        }

        /// <summary>每一幀最後呼叫（三顆球、毛球、鏡頭都在別的東西更新完之後蓋掉）。</summary>
        private void StepTunnel(float dt)
        {
            if (tunPath == null) return;
            var pp = Player.transform.position;
            float s = PathS(pp, out float lat, out float floorY);
            bool onPath = lat < 1.6f && Mathf.Abs(pp.y - floorY) < 1.5f;
            TunnelS = onPath ? s : -1f;
            // 鏡頭：在通道裡＝側面；走出山洞口慢慢拉回原本的鏡頭（看到整片高原）
            float want = onPath && s > tunEnter ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tunExit - 2.5f, tunExit + 2.2f, s)) : 0f;
            bool slowOut = tunExit < float.MaxValue && want < tunW;
            tunW = Mathf.MoveTowards(tunW, want, dt * (slowOut ? 0.42f : 2.2f));
            // 管道：拆成一排滾過去
            bool crawl = onPath && s > tunDuct0 - 0.3f && s < tunDuct1 + 0.3f;
            crawlK = Mathf.MoveTowards(crawlK, crawl ? 1f : 0f, dt / CrawlBlend);
            mofuTunK = Mathf.MoveTowards(mofuTunK, onPath && s > tunEnter && s < tunExit - 0.2f ? 1f : 0f, dt / 0.6f);
            float lineLen = 0f;
            if (Trio != null && Trio.AllTogether)
            {
                int[] order = { 2, 1, 0 };   // 最小的打頭陣
                float back = 0f, prevR = 0f;
                for (int k = 0; k < 3; k++)
                {
                    int i = order[k];
                    float r = PetTrio.Radius(i);
                    if (k > 0) back += prevR + r + 0.05f;
                    prevR = r;
                    if (crawlK <= 0.001f) continue;
                    float si = s - back;
                    var p = PathAt(si, out var dir);
                    p.y = floorY + Trio.BallHalf(i) + 0.01f;
                    var rot = Quaternion.AngleAxis(si / r * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, dir)) * Quaternion.LookRotation(dir);
                    var T = Trio.BallTransform(i);
                    float e = Mathf.SmoothStep(0f, 1f, crawlK);
                    T.position = Vector3.Lerp(T.position, p, e);
                    T.rotation = Quaternion.Slerp(T.rotation, rot, e);
                }
                lineLen = back + prevR;
            }
            // 毛球：跟在最後面，貼著地飛（管道很矮）
            if (mofuTunK > 0.001f && Pet != null)
            {
                var mp = PathAt(s - lineLen - 0.55f, out _);
                float bottom = PetBottom();
                float lift = Pet.transform.position.y - bottom;
                mp.y = floorY + 0.06f + lift + (crawlK > 0.5f ? 0f : 0.25f);
                Pet.transform.position = Vector3.Lerp(Pet.transform.position, mp, Mathf.SmoothStep(0f, 1f, mofuTunK));
            }
            if (tunW > 0.001f) { TunnelCamera(s, floorY); tunCamDirty = true; }
            else if (tunCamDirty && Rig.Camera != null) { Rig.Camera.fieldOfView = tunCamFov; Rig.Camera.nearClipPlane = tunCamNear; tunCamDirty = false; }
        }

        private float PetBottom()
        {
            float m = float.MaxValue;
            foreach (var r in Pet.GetComponentsInChildren<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) m = Mathf.Min(m, r.bounds.min.y);
            return m == float.MaxValue ? Pet.transform.position.y : m;
        }

        private void TunnelCamera(float s, float floorY)
        {
            var cam = Rig.Camera; if (cam == null) return;
            float e = Mathf.SmoothStep(0f, 1f, tunW);
            var focus = PathAt(Mathf.Clamp(s, tunEnter, Mathf.Min(tunExit, tunDuct1 + 3f)), out _);
            focus.y = floorY + 0.45f;
            var rot = Quaternion.Euler(SidePitch, TunnelYaw, 0f);
            var pos = focus - rot * Vector3.forward * SideDist;
            if (!tunCamInit) { tunCamFov = cam.fieldOfView; tunCamInit = true; }
            cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position, pos, e), Quaternion.Slerp(cam.transform.rotation, rot, e));
            cam.fieldOfView = Mathf.Lerp(tunCamFov, SideFov, e);
            cam.nearClipPlane = Mathf.Lerp(tunCamNear, 0.2f, e);
        }
        private bool tunCamInit, tunCamDirty; private float tunCamFov = 28f, tunCamNear = 1f;
        /// <summary>鏡頭原本的視角（換場景、換鏡頭設定後重新記下來）。</summary>
        private void TunnelCamBase(float fov, float near) { tunCamFov = fov; tunCamNear = near; tunCamInit = true; }
    }
}
