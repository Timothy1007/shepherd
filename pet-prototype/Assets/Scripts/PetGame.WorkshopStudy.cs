using UnityEngine;

namespace PetProto
{
    // 工坊鏡頭試玩副本用的部分（WorkshopCameraStudy.cs 才會呼叫；正式版不會執行）。
    // 兩個提示都只播一次、不鎖操作、不出橫幅；看不到的時候先不播，不為了提示去轉鏡頭。
    public sealed partial class PetGame
    {
        private const float MidHintDelay = 0.6f;       // 吸完餘燼、呼一口氣之後再停一下
        private const float MidHintSeconds = 1.8f, MidHintAngle = 13f, MidHintRate = 2.4f;
        private const string MidHintSound = "喀啦……";
        private static readonly Vector3 MidCrumbEdge = new Vector3(-0.34f, -0.05f, 0f);   // 架子靠房間那一側的邊緣
        private const float HatchHintSeconds = 1.0f, HatchHintAngle = 4f;   // 邊緣抬起約 5 公分
        private const int HatchHintKnocks = 3;
        private const float HintScreenMargin = 0.05f;  // 太靠近畫面邊緣就當作看不到
        private const float HintLitShare = 0.85f;      // 黑暗的邊緣是漸層，留一點餘裕

        internal enum StudyHint { Waiting, Playing, Done }
        internal StudyHint MidHint { get; private set; }
        internal StudyHint HatchHint { get; private set; }
        private float midHintT, hatchHintT, lastWhimperT = float.MaxValue;
        private Quaternion hatchRest;
        private ParticleSystem studyDust;

        /// <summary>整段由過場接管的鏡頭：出洞翻滾、大景。</summary>
        internal bool StudyCutscene => VistaPlaying || Tumbling || RollingOut;

        /// <summary>1＝一般探索鏡頭；0＝特殊鏡頭（隧道側視、木筏、壁畫推近）完全照原版。中間跟著它們自己的漸變走。</summary>
        internal float StudyFreeView
        {
            get
            {
                if (StudyCutscene) return 0f;
                // StepMuralCam 的推近量是漸變的平方；用一樣的曲線，進谷時才不會先拉遠再推近
                float mural = Mathf.SmoothStep(0f, 1f, muralCamW);
                float special = Mathf.Max(Mathf.SmoothStep(0f, 1f, tunW), mural * mural, Rig.RiverView);
                return 1f - Mathf.Clamp01(special);
            }
        }

        internal void StepStudyHints(float dt)
        {
            if (!IsRuins || ruin == null || Trio == null) return;
            StepMidHint(dt);
            StepHatchHint(dt);
        }

        /// <summary>第一次吸到餘燼之後：架上那顆左右晃幾下。只在畫面上轉它的外框，陶球自己的動作（PetTrio）照常算。</summary>
        private void StepMidHint(float dt)
        {
            if (MidHint == StudyHint.Done || !EmberTaken) return;
            // 玩家已經自己找到它、或正在處理木箱：不用再提醒
            if (MidFound || midLost == null || midCueT >= 0f || CrateReady || held == ruin.Crate) { MidHint = StudyHint.Done; return; }
            var ball = Trio.BallTransform(1);
            if (MidHint == StudyHint.Waiting)
            {
                if (Trio.PuffT > 0f || absorbing) { midHintT = 0f; return; }
                midHintT += dt;
                if (midHintT < MidHintDelay || !StudySees(ball.position)) return;
                MidHint = StudyHint.Playing;
                midHintT = 0f;
                // 固定鏡頭從西南看，架上那顆整顆被屋頂擋住（使用者不要物件淡出）：
                // 靠從架子邊掉到地上的碎屑，和遊戲原有的抖動小字（畫在畫面上，屋頂蓋不住）讓人注意到那裡
                StudyDust(PetRuins.MidShelf + MidCrumbEdge, 0.14f, 14, 0.55f);
                Noise(MidHintSound, ball.position + Vector3.up * 0.25f);
            }
            midHintT += dt;
            float progress = midHintT / MidHintSeconds;
            if (progress >= 1f) { MidHint = StudyHint.Done; return; }
            float angle = MidHintAngle * Mathf.Sin(midHintT * MidHintRate * 2f * Mathf.PI) * Mathf.Sin(progress * Mathf.PI);
            // PetTrio 每一幀都會重寫球的位置和角度，所以疊上去的晃動不會累積
            var foot = ball.position + Vector3.down * Trio.BallHalf(1);
            ball.RotateAround(foot, PetPhys.Flat(Rig.Camera.transform.forward).normalized, angle);
        }

        /// <summary>聽見地板下的聲音時：活板門跟著震幾下。那時看不到就等下一次聲音。</summary>
        private void StepHatchHint(float dt)
        {
            bool cried = whimperT > lastWhimperT;   // 倒數被重設＝剛剛叫了一聲
            lastWhimperT = whimperT;
            if (HatchHint == StudyHint.Done) return;
            if (HatchOpen || hatchT > 0f || InCellar || MofuOut)   // 玩家已經打開：動畫交還給 StepProps
            {
                HatchHint = StudyHint.Done;
                return;
            }
            if (HatchHint == StudyHint.Waiting)
            {
                if (!cried || !heardWhimper || !StudySees(PetRuins.TrapPos)) return;
                HatchHint = StudyHint.Playing;
                hatchHintT = 0f;
                hatchRest = ruin.Hatch.rotation;
                StudyDust(PetRuins.TrapPos + Vector3.up * 0.06f, 0.4f, 12, 0.03f);
            }
            hatchHintT += dt;
            float progress = hatchHintT / HatchHintSeconds;
            if (progress >= 1f) { ruin.Hatch.rotation = hatchRest; HatchHint = StudyHint.Done; return; }
            float lift = Mathf.Abs(Mathf.Sin(progress * HatchHintKnocks * Mathf.PI)) * (1f - 0.5f * progress);
            ruin.Hatch.rotation = hatchRest * Quaternion.Euler(-HatchHintAngle * lift, 0f, 0f);
        }

        /// <summary>在畫面裡，而且不在黑暗中。</summary>
        private bool StudySees(Vector3 point)
        {
            if (Fade > 0.1f || InTunnel || InCellar || Rig.Camera == null) return false;
            var centre = WoodIn ? PetRuins.FirePos : Player.transform.position;
            if (Vector3.Distance(centre, point) > DarkRadius * HintLitShare) return false;
            var view = Rig.Camera.WorldToViewportPoint(point);
            return view.z > 0f && view.x > HintScreenMargin && view.x < 1f - HintScreenMargin
                && view.y > HintScreenMargin && view.y < 1f - HintScreenMargin;
        }

        /// <summary>一把散開的小碎屑。gravity 大＝往下掉，小＝飄起來的灰塵。</summary>
        private void StudyDust(Vector3 at, float radius, int count, float gravity)
        {
            if (ruin.MoteMat == null) return;
            if (studyDust == null)
            {
                studyDust = PetRuins.Motes(ruin.Root, "StudyDust", ruin.MoteMat, at, radius, 24);
                var emission = studyDust.emission; emission.rateOverTime = 0f;
            }
            var main = studyDust.main; main.gravityModifier = gravity;
            for (int i = 0; i < count; i++)
            {
                var side = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                studyDust.Emit(new ParticleSystem.EmitParams
                {
                    position = at + side * (radius * Random.Range(0.3f, 1.2f)) + Vector3.up * Random.Range(-0.04f, 0.1f), velocity = side * 0.12f + Vector3.up * Random.Range(0.05f, 0.2f),
                    startLifetime = Random.Range(0.7f, 1.3f), startSize = Random.Range(0.03f, 0.07f),
                    startColor = new Color(0.95f, 0.8f, 0.6f, 0.8f),
                }, 1);
            }
        }
    }
}
