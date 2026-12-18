using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 蒲公英幼崽（噬光獸一階試做）的程式動畫：沒有骨架，靠零件各自轉。
    /// 新版幼獸沿用原本的身體、雙翼和尾巴節點，另外提供頭和觸鬚。
    /// 只動子物件；根物件的大小和位置留給工坊、隧道、赤土高原原本的程式去調。
    /// </summary>
    public sealed class PetDandelionPupMotion : MonoBehaviour
    {
        // 站著時慢慢呼吸；跑起來呼吸停掉，改成一蹦一蹦。
        private const float BreatheSpeed = 2.4f;
        private const float BreatheAmount = 0.035f;
        // 跳的高度是模型單位（公尺，放大前）；放大後約 0.1 m，看得出來又不會像在彈跳床。
        private const float HopHeight = 0.055f;
        private const float HopRate = 10f;
        // 葉翅：站著輕輕搧，跑的時候拍得又快又大。
        private const float IdleFlapDegrees = 7f, RunFlapDegrees = 30f;
        private const float IdleFlapSpeed = 2.2f, RunFlapSpeed = 16f;
        // 尾巴絨球左右搖，跑起來搖得更開心。
        private const float TailWagDegrees = 16f, TailWagSpeed = 4.5f;
        // 絨毛隨風晃（CozyToon 的 _Wind，樹是 0.02）；太大整隻會像果凍。
        private const float FluffWind = 0.006f;
        // 世界速度到這個值就算「全速跑」。
        private const float FullRunSpeed = 3f;

        private Transform body, wingLeft, wingRight, tail;
        private Transform head, leftFeeler, rightFeeler;
        private Quaternion headRest, leftRest, rightRest;
        private Vector3 bodyPosition, bodyScale, bodyUpAxis, wingLeftPosition, wingRightPosition, tailPosition;
        private Quaternion wingLeftRotation, wingRightRotation, tailRotation;
        private Vector3 upAxis, forwardAxis;
        private Vector3 lastWorldPosition;
        private float run, hopPhase, clock;

        /// <summary>掛上動畫並把模型轉成面向 +Z（跟舊毛球一樣）。找不到零件就回傳 null。</summary>
        public static PetDandelionPupMotion Attach(Transform modelRoot)
        {
            var motion = modelRoot.gameObject.AddComponent<PetDandelionPupMotion>();
            if (!motion.Setup()) { Destroy(motion); return null; }
            return motion;
        }

        private bool Setup()
        {
            body = transform.Find("Body");
            wingLeft = transform.Find("WingL");
            wingRight = transform.Find("WingR");
            tail = transform.Find("Tail");
            if (body == null || wingLeft == null || wingRight == null || tail == null) return false;

            // 匯入的 FBX 可能帶著座標軸旋轉，所以「上」和「前」都從模型本身量出來，不寫死。
            upAxis = transform.InverseTransformDirection(Vector3.up).normalized;
            var towardHead = body.localPosition - tail.localPosition;
            forwardAxis = Vector3.ProjectOnPlane(towardHead, upAxis).normalized;
            FaceParentForward();
            head = transform.Find("Head");
            if (head != null)
            {
                head.SetParent(body, true);
                headRest = head.localRotation;
                foreach (string part in new[] { "EyeL", "EyeR", "FeelerL", "FeelerR" })
                    transform.Find(part)?.SetParent(head, true);
                leftFeeler = head.Find("FeelerL");
                rightFeeler = head.Find("FeelerR");
                if (leftFeeler) leftRest = leftFeeler.localRotation;
                if (rightFeeler) rightRest = rightFeeler.localRotation;
            }

            bodyPosition = body.localPosition;
            bodyScale = body.localScale;
            // 縮放是在 Body 自己的座標軸上算的，FBX 子物件可能轉過，所以另外量一次 Body 的「上」。
            bodyUpAxis = Abs(body.InverseTransformDirection(Vector3.up).normalized);
            wingLeftPosition = wingLeft.localPosition; wingLeftRotation = wingLeft.localRotation;
            wingRightPosition = wingRight.localPosition; wingRightRotation = wingRight.localRotation;
            tailPosition = tail.localPosition; tailRotation = tail.localRotation;
            lastWorldPosition = transform.position;

            var renderer = GetComponentInChildren<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_Wind"))
                renderer.sharedMaterial.SetFloat("_Wind", FluffWind);
            return true;
        }

        private void FaceParentForward()
        {
            if (transform.parent == null) return;
            var worldForward = transform.TransformDirection(forwardAxis);
            var worldUp = transform.TransformDirection(upAxis);
            var wanted = Vector3.ProjectOnPlane(transform.parent.forward, worldUp);
            float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(worldForward, worldUp), wanted, worldUp);
            transform.rotation = Quaternion.AngleAxis(yaw, worldUp) * transform.rotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            clock += dt;

            var moved = transform.position - lastWorldPosition;
            lastWorldPosition = transform.position;
            float speed = new Vector3(moved.x, 0f, moved.z).magnitude / dt;
            run = Mathf.MoveTowards(run, Mathf.Clamp01(speed / FullRunSpeed), dt * 4f);

            // 停下來時把跳的相位收回到落地，不會停在半空。
            if (run > 0.05f) hopPhase += dt * HopRate;
            else hopPhase = Mathf.MoveTowards(hopPhase, Mathf.Round(hopPhase / Mathf.PI) * Mathf.PI, dt * 6f);
            float hop = Mathf.Abs(Mathf.Sin(hopPhase)) * HopHeight * run;
            float airborne = HopHeight > 0f ? hop / HopHeight : 0f;
            var lift = upAxis * hop;

            float breathe = Mathf.Sin(clock * BreatheSpeed) * BreatheAmount * (1f - run);
            // 騰空時拉長一點、落地時壓扁一點，比只上下平移有彈性。
            float stretch = 1f + (airborne - 0.35f) * 0.12f * run + breathe;
            float widen = 1f / Mathf.Sqrt(Mathf.Max(0.5f, stretch));
            body.localPosition = bodyPosition + lift;
            var squash = Vector3.one * widen + bodyUpAxis * (stretch - widen);
            body.localScale = Vector3.Scale(bodyScale, squash);

            flapPhase += dt * Mathf.Lerp(IdleFlapSpeed, RunFlapSpeed, run);
            float flap = Mathf.Sin(flapPhase) * Mathf.Lerp(IdleFlapDegrees, RunFlapDegrees, run);
            wingLeft.localPosition = wingLeftPosition + lift;
            wingRight.localPosition = wingRightPosition + lift;
            wingLeft.localRotation = Quaternion.AngleAxis(flap, forwardAxis) * wingLeftRotation;
            wingRight.localRotation = Quaternion.AngleAxis(-flap, forwardAxis) * wingRightRotation;

            // 大尾巴擺幅收小，起停時累積相位，避免速度改變讓尾端突然跳位。
            wagPhase += dt * TailWagSpeed * (1f + run) * (head ? .58f : 1f);
            float wag = Mathf.Sin(wagPhase) * TailWagDegrees * (1f + run * 0.5f) * (head ? .62f : 1f);
            tail.localPosition = tailPosition + lift;
            tail.localRotation = Quaternion.AngleAxis(wag, upAxis) * tailRotation;
            if (!head) return;
            float tilt = Mathf.Sin(clock * 1.7f) * (1f - run) * 5f;
            head.localRotation = Quaternion.AngleAxis(tilt, forwardAxis) * headRest;
            if (leftFeeler) leftFeeler.localRotation = Quaternion.AngleAxis(9f * Mathf.Sin(wagPhase), forwardAxis) * leftRest;
            if (rightFeeler) rightFeeler.localRotation = Quaternion.AngleAxis(-7f * Mathf.Sin(wagPhase - .7f), forwardAxis) * rightRest;
        }

        private float flapPhase, wagPhase;

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
