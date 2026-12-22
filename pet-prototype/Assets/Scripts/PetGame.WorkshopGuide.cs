using UnityEngine;

namespace PetProto
{
    public sealed partial class PetGame
    {
        // Fade the old instruction before changing the verb, even if two objects overlap.
        private const float GuideIn = .32f, GuideOut = .18f;
        private string workshopLine;
        private float guideOpacity, movementPractice, splitPractice, stuckAtShelf;
        private bool triedSwitch;
        private GUIStyle guideStyle;

        private void StepWorkshopGuide(float dt, PetInput input, bool free)
        {
            bool visible = (free || absorbing) && !InTunnel && Fade < .1f && !RollingOut;
            if (visible)
            {
                if (input.Move.sqrMagnitude > .01f) movementPractice += dt;
                if (BigFound && !Trio.AllTogether && (input.Switch || input.SelectBall > 0)) triedSwitch = true;
                if (BigFound && !Trio.AllTogether) splitPractice += dt;
                else splitPractice = 0;
                if (EmberTaken && !MidFound && !CrateReady && held == null && Player.transform.position.z < 1.8f)
                    stuckAtShelf += dt;
            }
            if (BannerText != null)
            {
                guideOpacity = 0;
                workshopLine = null;
                return;
            }
            string next = visible ? WorkshopInstruction() : null;
            if (guideOpacity <= 0) workshopLine = next;
            bool showing = next != null && next == workshopLine;
            guideOpacity = Mathf.MoveTowards(guideOpacity, showing ? 1 : 0, dt / (showing ? GuideIn : GuideOut));
        }

        private string WorkshopInstruction()
        {
            if (!EmberTaken && movementPractice < .32f && !absorbing) return "W A S D　移動";
            if (held != null)
            {
                if (held == ruin.Crate && CrateReady) return "E　放開木箱，讓牠跳下來";
                return "W A S D　推拉物品     E　放開";
            }
            if (InCellar && !MofuOut && Prompt == "E 看看縫隙" && !Trio.SmallOnly)
                return Trio.ActiveCount > 1 ? "F　拆開，讓小球鑽過去" : "3　切換到小球";
            bool needsGroup = InCellar ? MofuFreed : Fed || (WoodIn && !FireAbsorbed) || Prompt == "E 下去";
            if (BigFound && !Trio.AllTogether && needsGroup)
                return "Q　呼喚同伴回來";
            if (!triedSwitch && splitPractice > 1 && splitPractice < 6 && Prompt == "E 疊在一起")
                return "1　2　3　切換陶土球";
            if (Prompt != null && Prompt.StartsWith("E "))
            {
                if (Prompt.Contains("按住")) return EmberTaken ? "按住 E　吸收窯火" : "按住 E　吸收餘燼";
                return "E　" + Prompt.Substring(2);
            }
            if (!MidFound && !CrateReady && stuckAtShelf > 35f) return "試著把木箱推到架子下方。";
            if (!triedSwitch && splitPractice > 1 && splitPractice < 6) return "1　2　3　切換陶土球";
            if (BigFound && !Trio.AllTogether && splitPractice > 8 && splitPractice < 13 && !InCellar)
                return "Q　呼喚同伴回來";
            return null;
        }

        private void DrawWorkshopGuide(float width, float height)
        {
            if (Trio == null || Stage == RuinStage.Leaving || InTunnel || RollingOut) return;
            if (BannerText != null) return;
            if (guideOpacity <= 0 || workshopLine == null)
            {
                string goal = Objective();
                if (goal != null && (movementPractice >= .32f || EmberTaken))
                    Shadow(new Rect(22, 16, width-44, 44), goal, Color.white, sText);
                return;
            }
            if (guideStyle == null) guideStyle = new GUIStyle(sCenter) { fontSize = 17, fontStyle = FontStyle.Normal };
            float alpha = Mathf.SmoothStep(0, 1, guideOpacity);
            var rect = new Rect(0, height * SubtitleTop, width, 52);
            Shadow(rect, workshopLine, new Color(1,1,1,alpha), guideStyle);
        }
    }
}
