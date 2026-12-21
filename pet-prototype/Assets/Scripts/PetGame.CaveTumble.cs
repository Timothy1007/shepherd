using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 從工坊鑽出山洞（使用者 2026-12-17）：一進洞就不能操控，三顆球疊著順著微微往下斜的管道滾下去，越滾越快、越來越暗；
    /// 全黑的時候換到赤土高原（蓋地圖的那一下藏在黑畫面裡），亮起來時三顆從洞口被摔出來、散在洞口外，
    /// 愣一下再屁顛屁顛地走回來疊好，接著播原本的大景運鏡。整段都不能操控。
    /// </summary>
    public sealed partial class PetGame
    {
        // ───────── 工坊那頭：滾下去 ─────────
        private float rollOutT = -1f, rollX, rollSpeed;
        /// <summary>走進缺口多深就開始滾（m，從缺口算）：側面剖視鏡頭轉好了才開始。</summary>
        private const float RollTriggerDepth = 0.5f;
        // 使用者 2026-12-17：第一版（1.4 起步、加速 1.8、最快 5.5）太快，放慢；從入口到切換點約 3.6 秒
        private const float RollStartSpeed = 1.1f;   // m/s，比走路慢一點，看得清楚三顆在滾
        private const float RollAccel = 0.7f;        // 斜坡上慢慢加速
        private const float RollMaxSpeed = 3.0f;
        /// <summary>從哪裡開始變暗（x）：滾到最後一小段才暗下去（使用者：黑太久）。離切換點（14）約 1 m，接近最快時約 0.35 秒就全黑。</summary>
        private const float RollDarkFrom = 12.9f;
        public bool RollingOut => rollOutT >= 0f;

        private void StartRollOut()
        {
            rollOutT = 0f;
            rollX = Player.transform.position.x;
            rollSpeed = Mathf.Max(RollStartSpeed, Player.Velocity.x);
            CancelOrder();
            Prompt = null; promptAt = null;
            PetRedEarth.PrepareInBackground();   // 滾的這 3 秒多先在背景算好高原的地面和草，換場的黑畫面才短
        }

        private void StepRollOut(float dt)
        {
            rollOutT += dt;
            rollSpeed = Mathf.Min(RollMaxSpeed, rollSpeed + RollAccel * dt);
            rollX += rollSpeed * dt;
            var p = Player.transform.position;
            // 角色控制器只在平地上走；往下斜的是外觀（StepTunnel 照著路線的高度擺三顆球、鏡頭跟著往下）。
            Player.Teleport(new Vector3(rollX, p.y, PetRuins.ExitPos.z), 90f, Vector3.right * rollSpeed);
            Fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RollDarkFrom, PetRuins.CutX - 0.1f, rollX));
            if (rollX >= PetRuins.CutX) Stage = RuinStage.Leaving;   // 這一幀最後換到高原（已經全黑）
        }

        // ───────── 高原那頭：從洞口摔出來 ─────────
        private float tumbleT = -1f, tumbleSettleT;
        private bool tumbleCalled;
        private Vector3 tumbleFrom;
        private readonly PetTrio.Group[] tumbleGroups = new PetTrio.Group[3];
        public bool Tumbling => tumbleT >= 0f;

        /// <summary>先全黑一下：第一次畫高原時顯示卡要準備（shader、貼圖），那一頓藏在黑畫面裡。</summary>
        private const float TumbleBlack = 0.05f;    // 使用者：黑太久（兩次）。剩一點點給顯示卡第一次畫高原
        private const float TumbleFadeIn = 0.3f;
        private const float TumbleFlight = 0.6f;    // 每顆從洞裡飛到第一次著地
        private const float TumbleStagger = 0.14f;  // 一顆接一顆噴出來
        private const float TumbleArc = 0.8f;       // 拋物線最高點比起點和落點的連線高多少（m）
        private const float TumbleBounce = 0.3f;    // 著地後再往前彈一下
        private const float TumbleBounceHeight = 0.16f;
        private const float TumbleBounceReach = 0.35f;
        private const float TumbleDaze = 0.6f;      // 摔完愣一下才爬起來走回去
        private const float TumbleSettle = 0.45f;   // 疊好後停一下再開始大景運鏡
        /// <summary>走不回來（被什麼卡住）就直接疊回去，不要讓玩家一直看著。</summary>
        private const float TumbleGiveUp = 9f;
        /// <summary>三顆最後停下來的位置（大、中、小）：洞口外的平台上，往左右散開（從洞口外的鏡頭看才不會疊在一起）。</summary>
        private static readonly Vector3[] TumbleRest =
        {
            new Vector3(-21.9f, 0f, 8.5f), new Vector3(-20.9f, 0f, 7.7f), new Vector3(-22.9f, 0f, 7.5f),
        };
        /// <summary>每顆空中翻幾圈（整數圈，落地時才不會突然轉回正面）。小的被甩得最遠、翻最多。</summary>
        private static readonly int[] TumbleTurns = { 1, 2, 2 };
        // 洞口外的鏡頭（使用者 2026-12-17：不要橫切面，外面的地圖切開會看到只有一層地皮）。
        // 站在洞口南邊偏西、比平台高一點，正對著洞口往北看：背後是大山，不會看到地圖邊緣。
        private static readonly Vector3 TumbleLookAt = new Vector3(-21.9f, 0.7f, 8.9f);       // y＝離洞口地板的高度
        private static readonly Vector3 TumbleCameraOffset = new Vector3(-1.6f, 2.3f, -6.4f);  // 從 TumbleLookAt 往後拉
        private const float TumbleFov = 38f;
        /// <summary>大景運鏡開場用的位置（它的第一段改成從洞口外的鏡頭接過去，見 VistaCamera）。</summary>
        private const float TumbleShotZ = 9.6f;
        private bool vistaFromTumble;
        private Vector3 vistaFromPos;
        private Quaternion vistaFromRot;
        private float vistaFromFov;

        private void TumbleCamera()
        {
            var cam = Rig.Camera;
            if (cam == null) return;
            var look = PetRedEarth.Westward(TumbleLookAt) + Vector3.up * PetRedEarth.MouthFloor;
            var pos = look + TumbleCameraOffset;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            cam.fieldOfView = TumbleFov;
            cam.nearClipPlane = 0.3f;
        }

        // ───────── 洞口從外面看 ─────────
        // 隧道是給側面剖視用的（一邊開著、有切口），從洞口外面看會露出切口、地板邊、缺一面牆，很雜亂（使用者 2026-12-17）。
        // 在外面時把它關掉，換成一個簡單的洞內：地板、兩面牆、天花板、底，顏色從洞口的岩色一路暗到全黑。
        private GameObject tunnelMesh, tunnelCut, mouthInside;
        private const float InsideHalfWidth = 1.25f;   // 比地形挖開的洞（半寬 1.3 m）窄一點，牆藏在洞口石頭後面
        private const float InsideHeight = 2.3f;       // 地形挖到洞口地板上 2.35 m
        private const float InsideFront = -0.6f;       // 從地形挖洞的最前緣開始（相對洞口中心的 z）
        private const float InsideBack = 2.6f;         // 洞底；比地形挖洞的後緣（1.9 m）深，從外面看不到底
        private const float InsideDarkAt = 1.6f;       // 到這裡就全黑
        private static readonly Color InsideRock = new Color(0.42f, 0.2f, 0.13f);
        private static readonly Color InsideDark = new Color(0.03f, 0.015f, 0.012f);

        private void SetupMouthDark()
        {
            var map = transform.Find("Map");
            if (map == null) return;
            var tunnel = map.Find("Tunnel"); tunnelMesh = tunnel != null ? tunnel.gameObject : null;
            var cut = map.Find("TunnelCut"); tunnelCut = cut != null ? cut.gameObject : null;
            var o = new Vector3(PetRedEarth.MouthC.x, PetRedEarth.MouthFloor, PetRedEarth.MouthC.z);
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            float w = InsideHalfWidth, h = InsideHeight;
            // 地板略低於洞口地板，門口留著的地形地面會蓋在上面，不會閃
            InsideQuad(v, c, tr, o, new Vector3(-w, -0.01f, 0f), new Vector3(w, -0.01f, 0f), Vector3.up);
            InsideQuad(v, c, tr, o, new Vector3(-w, h, 0f), new Vector3(w, h, 0f), Vector3.down);
            InsideQuad(v, c, tr, o, new Vector3(-w, -0.01f, 0f), new Vector3(-w, h, 0f), Vector3.right);
            InsideQuad(v, c, tr, o, new Vector3(w, -0.01f, 0f), new Vector3(w, h, 0f), Vector3.left);
            int n = v.Count;
            foreach (var (x, y) in new[] { (-w, -0.01f), (w, -0.01f), (w, h), (-w, h) })
            { v.Add(o + new Vector3(x, y, InsideBack)); c.Add(InsideDark); }
            tr.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
            var mat = PetCozy.NewMaterial("MouthInside");
            if (mat != null) mat.SetFloat("_RimStrength", 0f);
            mouthInside = PetGlade.MeshObject(map, "MouthInside", v, c, tr, mat);
            var r = mouthInside.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StepMouthDark();
        }

        /// <summary>沿著洞往裡的一長條面（a→b 是橫切的那一邊），分段上色：洞口是岩色，越裡面越黑。</summary>
        private static void InsideQuad(List<Vector3> v, List<Color> c, List<int> tr, Vector3 o, Vector3 a, Vector3 b, Vector3 inward)
        {
            float[] depths = { InsideFront, 0.2f, 0.8f, InsideDarkAt, InsideBack };
            int start = v.Count;
            foreach (float z in depths)
            {
                var col = Color.Lerp(InsideRock, InsideDark, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, InsideDarkAt, z)));
                v.Add(o + a + Vector3.forward * z); v.Add(o + b + Vector3.forward * z);
                c.Add(col); c.Add(col);
            }
            for (int k = 0; k < depths.Length - 1; k++)
            {
                int i = start + k * 2;
                // 讓面朝著洞裡面（inward 方向）
                var normal = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]);
                if (Vector3.Dot(normal, inward) > 0f) tr.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
                else tr.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
        }

        private void StepMouthDark()
        {
            bool sideView = tunW > 0.01f;   // 在隧道裡的側面剖視：用原本的隧道（有切口），不要洞內
            if (tunnelMesh != null && tunnelMesh.activeSelf != sideView) tunnelMesh.SetActive(sideView);
            if (tunnelCut != null && tunnelCut.activeSelf != sideView) tunnelCut.SetActive(sideView);
            if (mouthInside != null && mouthInside.activeSelf == sideView) mouthInside.SetActive(!sideView);
        }

        private float TumbleLaunch(int ball) => TumbleBlack + TumbleFadeIn * 0.5f + ball * TumbleStagger;

        private void StartTumble()
        {
            tumbleT = 0f; tumbleSettleT = 0f; tumbleCalled = false;
            tunW = crawlK = mofuTunK = 0f;
            TunnelS = -1f;
            Fade = 1f;
            float floor = PetRedEarth.MouthFloor;
            tumbleFrom = new Vector3(PetRedEarth.MouthC.x, floor, PetRedEarth.MouthC.z + 1.3f);
            vistaStart = new Vector3(PetRedEarth.MouthC.x, floor, TumbleShotZ);
            vistaTime = 0f;
            Player.Teleport(tumbleFrom + Vector3.up * 0.02f, 180f);
            tumbleGroups[0] = null;
            if (Trio != null)
            {
                tumbleGroups[2] = Trio.Strand(2, tumbleFrom, 180f, PetTrio.Pose.Normal);
                tumbleGroups[1] = Trio.Strand(1, tumbleFrom, 180f, PetTrio.Pose.Normal);
            }
            Pet.PopTo(tumbleFrom + new Vector3(0f, 0.5f, 0.6f));
        }

        /// <summary>第 ball 顆現在腳底的位置；done＝已經停下來了。</summary>
        private Vector3 TumbleFeet(int ball, out bool done)
        {
            var rest = PetRedEarth.OnGround(PetRedEarth.Westward(TumbleRest[ball]));
            var away = PetPhys.Flat(rest - tumbleFrom).normalized;
            var touch = PetRedEarth.OnGround(rest - away * TumbleBounceReach);
            float since = tumbleT - TumbleLaunch(ball);
            done = false;
            if (since <= 0f) return tumbleFrom;
            if (since < TumbleFlight)
            {
                float k = since / TumbleFlight;
                return Vector3.Lerp(tumbleFrom, touch, k) + Vector3.up * (4f * TumbleArc * k * (1f - k));
            }
            float b = (since - TumbleFlight) / TumbleBounce;
            if (b < 1f) return Vector3.Lerp(touch, rest, b) + Vector3.up * (Mathf.Sin(b * Mathf.PI) * TumbleBounceHeight);
            done = true;
            return rest;
        }

        private void StepTumble(float dt)
        {
            tumbleT += dt;
            Fade = 1f - Mathf.Clamp01((tumbleT - TumbleBlack) / TumbleFadeIn);
            if (Trio == null) { StartVistaAfterTumble(); return; }
            bool allDown = true;
            for (int i = 0; i < 3; i++)
            {
                var feet = TumbleFeet(i, out bool done);
                allDown &= done;
                if (done && tumbleCalled) continue;
                if (i == 0) Player.Teleport(feet, 180f);
                else if (tumbleGroups[i] != null && tumbleGroups[i].Root != null) tumbleGroups[i].Root.position = feet;
            }
            float lastDown = TumbleLaunch(2) + TumbleFlight + TumbleBounce;
            if (allDown && !tumbleCalled && tumbleT >= lastDown + TumbleDaze)
            {
                // 爬起來，自己走回大的那顆身邊疊上去（跟 Q 呼喚一樣：大的先、小的後）
                tumbleCalled = true;
                for (int i = 1; i < 3; i++) if (tumbleGroups[i] != null) Trio.HopThenCall(tumbleGroups[i]);
            }
            if (!tumbleCalled) return;
            if (tumbleT > TumbleGiveUp)
                foreach (var g in Trio.Groups.ToArray()) if (!g.Active) Trio.Merge(g);
            if (Trio.AllTogether && !Trio.Busy) tumbleSettleT += dt;
            if (tumbleSettleT >= TumbleSettle) StartVistaAfterTumble();
        }

        /// <summary>空中翻滾（在 Trio.Step 擺好球之後再轉，不然會被蓋掉）。</summary>
        private void SpinTumble()
        {
            if (Trio == null) return;
            for (int i = 0; i < 3; i++)
            {
                var axis = Vector3.Cross(Vector3.up, PetPhys.Flat(PetRedEarth.Westward(TumbleRest[i]) - tumbleFrom).normalized);   // 往飛的方向往前翻
                float k = (tumbleT - TumbleLaunch(i)) / (TumbleFlight + TumbleBounce);
                if (k <= 0f || k >= 1f) continue;
                float eased = 1f - (1f - k) * (1f - k);   // 一飛出去轉最快，落地前慢下來
                var ball = Trio.BallTransform(i);
                ball.rotation = Quaternion.AngleAxis(360f * TumbleTurns[i] * eased, axis) * ball.rotation;
            }
        }

        private void StartVistaAfterTumble()
        {
            tumbleT = -1f;
            Fade = 0f;
            var cam = Rig.Camera;
            vistaFromTumble = cam != null;
            if (cam != null) { vistaFromPos = cam.transform.position; vistaFromRot = cam.transform.rotation; vistaFromFov = cam.fieldOfView; }
            VistaPlaying = true;
            vistaTime = 0f;
        }
    }
}
