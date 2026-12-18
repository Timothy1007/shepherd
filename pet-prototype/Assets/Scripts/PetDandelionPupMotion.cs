using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 蒲公英幼崽（噬光獸一階試做）的程式動畫：新版尾巴用蒙皮骨架，其餘零件各自轉。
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
        private readonly Transform[] brush = new Transform[8];
        private readonly Quaternion[] rest = new Quaternion[8];
        private readonly float[] extension = new float[8], steering = new float[8];
        private Vector3 previousForward, brushOrigin;
        private bool hasBrush;
        private float previousRun, rebound, reboundSpeed;

        private void BindBrush()
        {
            foreach (var bone in tail.GetComponent<SkinnedMeshRenderer>().bones)
            {
                for (int i = 0; i < brush.Length; i++)
                    if (bone.name == "Brush" + i) brush[i] = bone;
            }
            for (int i = 0; i < brush.Length; i++)
            {
                if (!brush[i]) return;
                rest[i] = brush[i].localRotation;
            }
            brushOrigin = brush[0].localPosition;
            previousForward = transform.TransformDirection(forwardAxis);
            hasBrush = true;
        }

        // 尾根先跟身體轉，尾尖慢半拍。每節都從原始姿勢計算，避免長時間累積扭曲。
        private void SwingBrush(float dt, Vector3 lift)
        {
            const float turnRate = 300f; // 一秒轉近一圈就達到最大的拖曳角。
            const float response = .056f; // 秒，讓轉彎沿五節尾身依序傳到末梢。
            Vector3 facing = transform.TransformDirection(forwardAxis);
            float turn = Mathf.Clamp(Vector3.SignedAngle(facing, previousForward, Vector3.up) / (dt * turnRate), -1, 1);
            previousForward = facing;
            reboundSpeed += Mathf.Max(0, previousRun - run) * 12f;
            previousRun = run;
            // 欠阻尼回彈，低幀率時仍以小步長積分。
            for (float left = Mathf.Min(dt, .12f); left > 0; left -= .01f)
            {
                float step = Mathf.Min(left, .01f);
                reboundSpeed -= (120f * rebound + 9f * reboundSpeed) * step;
                rebound += reboundSpeed * step;
            }
            var up = transform.TransformDirection(upAxis);
            var right = Vector3.Cross(up, facing);
            var baseParent = brush[0].parent;
            brush[0].localPosition = brushOrigin + baseParent.InverseTransformVector(transform.TransformVector(lift));
            for (int i = 0; i < brush.Length; i++)
            {
                int parent = Mathf.Min(i - 1, 4);
                float blend = 1f - Mathf.Exp(-dt / (response + Mathf.Max(0, i - 5) * .018f));
                extension[i] = Mathf.Lerp(extension[i], i == 0 ? run : extension[parent], blend);
                steering[i] = Mathf.Lerp(steering[i], i == 0 ? turn : steering[parent], blend);
                float phase = wagPhase - i * .52f;
                float yaw = Mathf.Sin(phase) * (i < 2 ? 6f : 3f) + steering[i] * 8f;
                float pitch = Mathf.Cos(phase) * 3.8f - extension[i] * (i < 3 ? 11f : 6f) + rebound * 5f;
                if (i >= 5)
                    pitch += (6 - i) * (4f + 6f * Mathf.Sin(phase) + 9f * rebound);
                Transform joint = brush[i];
                Quaternion frame = joint.parent.rotation;
                var bend = Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(pitch, right);
                joint.localRotation = Quaternion.Inverse(frame) * bend * frame * rest[i];
            }
        }

        /// <summary>掛上動畫並把模型轉成面向 +Z（跟舊毛球一樣）。找不到零件就回傳 null。</summary>
        public static PetDandelionPupMotion Attach(Transform modelRoot)
        {
            var motion = modelRoot.gameObject.AddComponent<PetDandelionPupMotion>();
            if (!motion.Setup()) { Destroy(motion); return null; }
            return motion;
        }

        private readonly Transform[] limbs = new Transform[10];
        private readonly Quaternion[] limbRest = new Quaternion[10];
        private Quaternion bodyRest;
        private float bank, glide, stroke, brake;
        private Vector3 flightFacing;
        private bool flying;

        private void BindFlight()
        {
            var rig = transform.Find("FlightRig");
            if (!rig) return;
            string[] names = { "Hips", "Chest", "ForeL", "ForeR", "HindL", "HindR", "ForeLPaw", "ForeRPaw", "HindLPaw", "HindRPaw" };
            var bones = rig.GetComponentsInChildren<Transform>();
            for (int i = 0; i < names.Length; i++)
            {
                limbs[i] = System.Array.Find(bones, bone => bone.name == names[i]);
                if (!limbs[i]) return;
                limbRest[i] = limbs[i].localRotation;
            }
            rig.SetParent(body, true);
            bodyRest = body.localRotation;
            flightFacing = transform.TransformDirection(forwardAxis);
            flying = true;
        }

        private void PoseFlight(float dt)
        {
            const float maxTurn = 220f;
            var facing = transform.TransformDirection(forwardAxis);
            float turn = Vector3.SignedAngle(flightFacing, facing, Vector3.up) / (dt * maxTurn);
            flightFacing = facing;
            bank = Mathf.Lerp(bank, Mathf.Clamp(turn, -1, 1) * run, 1 - Mathf.Exp(-7f * dt));
            brake = Mathf.Min(1, brake * Mathf.Exp(-5f * dt) + Mathf.Max(0, glide - run) * dt * 11f);
            glide = Mathf.Lerp(glide, run, 1 - Mathf.Exp(-6f * dt));
            stroke += dt * (2.3f + 4.1f * glide);
            float paddle = (.26f + .74f * glide) * (.62f + .38f * Mathf.Sin(clock * 2.1f));
            float pitch = -8f + 20f * glide - 24f * brake + 2f * Mathf.Sin(stroke);
            body.localRotation = Quaternion.AngleAxis(-16f * bank, forwardAxis)
                * Quaternion.AngleAxis(pitch, Vector3.Cross(upAxis, forwardAxis)) * bodyRest;
            Vector3 right = transform.TransformDirection(Vector3.Cross(upAxis, forwardAxis));
            for (int i = 0; i < limbs.Length; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float kick = side * paddle * Mathf.Sin(stroke - (i >= 6 ? .78f : 0));
                float angle;
                if (i == 0) angle = -4f * Mathf.Sin(stroke - .6f);
                else if (i == 1) angle = 6f * Mathf.Sin(stroke);
                else if (i < 4) angle = -4f - 19f * glide - 18f * brake + 28f * kick;
                else if (i < 6) angle = 8f + 40f * glide - 50f * brake - 24f * kick;
                else angle = 12f * kick + (i < 8 ? 17f - 24f * glide : 8f * glide);
                Vector3 axis = limbs[i].parent.InverseTransformDirection(right);
                limbs[i].localRotation = Quaternion.AngleAxis(angle, axis) * limbRest[i];
            }
            head.localRotation = Quaternion.AngleAxis(-pitch * .6f, body.InverseTransformDirection(right)) * head.localRotation;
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
            if (tail.GetComponent<SkinnedMeshRenderer>()) BindBrush();
            if (head) BindFlight();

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
            Animate(Time.deltaTime);
        }

        private void Animate(float dt)
        {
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
            if (flying) hop = .018f * Mathf.Sin(clock * 2.7f) + .014f * run * Mathf.Sin(stroke - .55f);
            float airborne = HopHeight > 0f ? hop / HopHeight : 0f;
            var lift = upAxis * hop;

            float breathe = Mathf.Sin(clock * BreatheSpeed) * BreatheAmount * (1f - run);
            // 騰空時拉長一點、落地時壓扁一點，比只上下平移有彈性。
            float stretch = 1f + (airborne - 0.35f) * 0.12f * run + breathe;
            if (flying) stretch = 1f + breathe * .5f;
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
            if (hasBrush) SwingBrush(dt, lift);
            else
            {
                tail.localPosition = tailPosition + lift;
                tail.localRotation = Quaternion.AngleAxis(wag, upAxis) * tailRotation;
            }
            if (!head) return;
            float tilt = Mathf.Sin(clock * 1.7f) * (1f - run) * 5f;
            head.localRotation = Quaternion.AngleAxis(tilt, forwardAxis) * headRest;
            if (flying) PoseFlight(dt);
            if (leftFeeler) leftFeeler.localRotation = Quaternion.AngleAxis(9f * Mathf.Sin(wagPhase), forwardAxis) * leftRest;
            if (rightFeeler) rightFeeler.localRotation = Quaternion.AngleAxis(-7f * Mathf.Sin(wagPhase - .7f), forwardAxis) * rightRest;
        }

        private float flapPhase, wagPhase;

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
