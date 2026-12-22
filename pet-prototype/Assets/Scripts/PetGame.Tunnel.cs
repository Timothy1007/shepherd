using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 山洞通道的走法（使用者 2026-12-12）：走出工坊東邊的缺口 → 側視通道 → 前方岩層收窄，
    /// 三顆球自己拆成一排滾著鑽過去 → 滾到一半（最窄、最暗的地方）偷偷切到高原那邊的同一條管道 → 爬出山洞口，鏡頭慢慢拉高看到整片高原。
    /// 只是外觀：角色控制器照常走（管道上面沒有碰撞），三顆球的位置在每一幀最後蓋掉。
    /// </summary>
    public sealed partial class PetGame
    {
        private Vector3[] tunPath;
        private float tunEnter, tunDuct0, tunDuct1, tunExit = float.MaxValue, tunCut = -1f;
        private Vector3 tunnelForward;
        private float tunW, crawlK, mofuTunK;
        /// <summary>現在在通道路線上的位置（沿著路線的距離）。</summary>
        public float TunnelS { get; private set; } = -1f;
        public float TunnelCam => tunW;
        public bool Crawling => crawlK > 0.5f;
        private float TunnelYaw => Quaternion.LookRotation(Vector3.Cross(tunnelForward,Vector3.up)).eulerAngles.y;
        /// <summary>方向鍵對應的世界方向（通道內向右）。</summary>
        public Quaternion MoveRotation => Quaternion.Euler(0f, tunPath != null && tunW > 0.5f ? TunnelYaw : ViewYaw, 0f);

        private Vector2 enteringKeys;
        private Vector3 TunnelInput(Vector2 input)
        {
            var world = MoveRotation * new Vector3(input.x,0,input.y);
            if (tunW>.5f && enteringKeys == Vector2.zero)
            {
                // Keep the party on the visible side-view track, away from the cut plane.
                float lateral = Vector3.Dot(Player.transform.position-tunPath[0], MoveRotation * Vector3.forward);
                return tunnelForward*input.x - (MoveRotation * Vector3.forward)*Mathf.Clamp(lateral*3,-.35f,.35f);
            }
            if (tunW <= 0f || input.sqrMagnitude < .01f)
            {
                enteringKeys = Vector2.zero;
                return world;
            }
            // Keep a held entrance direction moving along the passage until released.
            if (tunW < .5f && Vector3.Dot(world,tunnelForward) > .35f)
                enteringKeys = input.normalized;
            if (Vector2.Dot(input.normalized,enteringKeys) > .98f)
                return tunnelForward * input.magnitude;
            enteringKeys = Vector2.zero;
            return world;
        }

        private const float CrawlBlend = 0.35f;

        private void SetupTunnel(Vector3[] path, float enter, float duct0, float duct1, float exit, float cut)
        {
            tunPath = path; tunEnter = enter; tunDuct0 = duct0; tunDuct1 = duct1; tunExit = exit; tunCut = cut;
            tunnelForward = (path[1]-path[0]).normalized;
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
            if (tunPath == null || Tumbling) return;
            var pp = Player.transform.position;
            float s = PathS(pp, out float lat, out float floorY);
            bool onPath = lat < 1.6f && Mathf.Abs(pp.y - floorY) < 1.5f;
            TunnelS = onPath ? s : -1f;
            if (IsRedEarth && !revealShown && onPath && s>=tunExit+.55f)
            {
                vistaStart=Player.transform.position;
                VistaPlaying=true;
                vistaTime=0;
                tunW=crawlK=mofuTunK=0;
                tunCamDirty=false;
                TunnelS=-1;
                VistaCamera();
                return;
            }
            if (IsRedEarth && revealShown) TunnelS = -1f;
            float want = onPath && s > tunEnter && (!IsRedEarth || !revealShown) ? 1f : 0f;
            tunW = Mathf.MoveTowards(tunW,want,dt/1.28f);
            // 管道：拆成一排滾過去
            // 鑽出山洞的過場（使用者 2026-12-17）：一進洞就開始滾
            bool crawl = want>0 && onPath && (RollingOut || s > tunDuct0 - 0.3f && s < tunDuct1 + 0.3f);
            crawlK = Mathf.MoveTowards(crawlK, crawl ? 1f : 0f, dt / CrawlBlend);
            mofuTunK = Mathf.MoveTowards(mofuTunK, want>0 && onPath && s > tunEnter && s < tunExit - 0.2f ? 1f : 0f, dt / 0.6f);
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
                    p.y += Trio.BallHalf(i) + 0.01f;   // 路線本身的高度（管道往下斜時，後面那顆比較高）
                    float roll = si - (IsRuins ? tunCut : PetRedEarth.TunnelStartS);
                    var rot = Quaternion.AngleAxis(roll / r * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, dir)) * Quaternion.LookRotation(dir);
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
                mp -= Vector3.Cross(Vector3.up,tunnelForward)*.06f;
                mp.y += 0.06f + lift + (crawlK > 0.5f ? 0f : 0.25f);   // PathAt 已經是那一點的地板高度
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

        private const float SideRange=6.6f, SidePitch=2.5f, SideFov=32f, SideNear=SideRange-.38f;
        private void TunnelCamera(float s,float floorY)
        {
            var cam=Rig.Camera;
            if(!cam)return;
            var e=Mathf.SmoothStep(0,1,tunW);
            var target=PathAt(s,out _) + tunnelForward*.18f;
            target.y=floorY+.76f;
            var start=cam.transform;
            var focus=Vector3.Lerp(start.position+start.forward*ViewRange,target,e);
            var rot=Quaternion.Slerp(start.rotation,Quaternion.Euler(SidePitch,TunnelYaw,0),e);
            float range=SideRange*Mathf.Pow(ViewRange/SideRange,1f-e);
            cam.transform.SetPositionAndRotation(focus-rot*Vector3.forward*range,rot);
            cam.fieldOfView=Mathf.Lerp(tunCamFov,SideFov,e);
            cam.nearClipPlane=Mathf.Lerp(tunCamNear,SideNear,e);
            // From the third-person trial the camera swings through the east wall; cut it early like the side view does.
            if(third!=null)
                cam.nearClipPlane=Mathf.Lerp(tunCamNear,range-(SideRange-SideNear),Mathf.InverseLerp(.08f,.4f,e));
        }
        private bool tunCamDirty; private float tunCamFov = 28f, tunCamNear = 1f;
        /// <summary>鏡頭原本的視角（換場景、換鏡頭設定後重新記下來）。</summary>
        private void TunnelCamBase(float fov, float near) { tunCamFov = fov; tunCamNear = near; }
    }
}
