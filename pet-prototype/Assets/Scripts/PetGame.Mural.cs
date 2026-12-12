using UnityEngine;

namespace PetProto
{
    /// <summary>赤土高原的染色玩法＋壁畫謎題（原型）。規則寫在 PetMural。</summary>
    public partial class PetGame
    {
        private PetMural mural;
        private bool toldDye, toldWash, toldMural, toldBridge, toldSplit;
        private float muralCamW; private bool muralWant;
        private static Texture2D dotTex;

        private void SetupMural() => mural = PetMural.Attach(transform.Find("Map"));

        /// <summary>每一組（包含散在地上的）最下面那顆碰到顏料坑就沾色、碰到水窪就洗掉。</summary>
        private void StepPaint(float dt)
        {
            if (Trio == null || mural == null) return;
            mural.Step(dt);
            foreach (var g in Trio.Groups)
            {
                if (g.Lost || g.Root == null || g.M.Count == 0) continue;
                int bottom = PetTrio.Bottom(g);
                var p = g.Root.position;
                if (Mathf.Abs(p.y - PetMural.Floor) > 0.4f) continue;
                foreach (var pit in PetMural.Pits)
                {
                    if (PetPhys.FlatDist(p, pit.P) > pit.R - 0.1f || Trio.PaintOf(bottom) == pit.Paint) continue;
                    Trio.SetPaint(bottom, pit.Paint);
                    Popup("噗", p + Vector3.up * 0.5f, PetTrio.PigmentColor(pit.Paint), 1f);
                    if (!toldDye) { toldDye = true; Banner("沾到顏色了！陶土本來就吃得進顏色。（疊著的時候只有最下面那顆碰得到）", 6f); }
                }
                if (PetPhys.FlatDist(p, PetMural.PuddleC) < PetMural.PuddleR - 0.1f && Trio.PaintOf(bottom) != PetTrio.Pigment.None)
                {
                    Trio.SetPaint(bottom, PetTrio.Pigment.None);
                    Popup("嘩", p + Vector3.up * 0.5f, new Color(0.7f, 0.85f, 1f), 1f);
                    if (!toldWash) { toldWash = true; Banner("水把顏色洗掉了……陶土怕水，可是洗得乾乾淨淨。", 5f); }
                }
            }
        }

        /// <summary>壁畫附近的 E：蓋章、撿珠子、把散開的疊回來。回傳有沒有出現提示。</summary>
        private bool StepMuralActs(PetInput input, bool free)
        {
            if (Trio == null) return false;
            var pp = Player.transform.position;
            if (mural != null && !toldMural && PetMural.Dist(pp) < 6f)
            {
                toldMural = true;
                Banner("牆上的畫褪色了……圈圈裡還留著一點點原本的顏色。旁邊好像有人在哼歌。", 7f);
            }
            if (mural != null)
            {
                int best = -1; float bd = 0.85f;
                for (int i = 0; i < PetMural.Slots.Length; i++)
                {
                    float d = PetPhys.FlatDist(pp, PetMural.SlotStand(i));
                    if (d < bd) { bd = d; best = i; }
                }
                if (best >= 0)
                {
                    Prompt = "E 蓋章"; promptAt = PetMural.SlotWorld(best) + new Vector3(0f, PetMural.SlotR(best) + 0.35f, -0.1f);
                    if (free && input.Grab)
                    {
                        var say = mural.Stamp(best, Trio);
                        var at = PetMural.SlotWorld(best) + Vector3.back * 0.3f;
                        if (say != null) Banner(say, 4f);
                        else Popup("✓", at + Vector3.up * 0.3f, PetMural.MixColor(PetMural.Slots[best].Want), 1.3f);
                        if (mural.Solved && !toldBridge) { toldBridge = true; Banner("壁畫上的橋……出現在水上了！", 6f); }
                    }
                    return true;
                }
                if (mural.Solved && !mural.BeadTaken && PetPhys.FlatDist(pp, PetMural.IslandC) < 1.2f)
                {
                    Prompt = "E 撿起珠子"; promptAt = PetMural.BeadPos + Vector3.up * 0.4f;
                    if (free && input.Grab)
                    {
                        mural.TakeBead();
                        Popup("●", PetMural.BeadPos + Vector3.up * 0.3f, new Color(0.7f, 0.7f, 0.72f), 1.4f);
                        Banner("一顆灰色的珠子。握著的時候，好像聽見遠遠的有人在唱歌。", 7f);
                    }
                    return true;
                }
            }
            if (mural != null && PetPhys.FlatDist(pp, PetMural.SingerPos) < 2.0f)
            {
                Prompt = "E 聽歌"; promptAt = PetMural.SingerPos + Vector3.up * 2.7f;
                if (free && input.Grab)
                {
                    string line = mural.Solved ? "♪「……橋回來了。歌也回來了。」" : SingerLines[singerLine];
                    if (!mural.Solved) singerLine = (singerLine + 1) % SingerLines.Length;
                    Banner(line, 8f);
                    Popup("♪", PetMural.SingerPos + Vector3.up * 2.5f, new Color(1f, 0.85f, 0.5f), 1.3f);
                }
                return true;
            }
            // 把散在地上的那一組疊回來（Q 是全部叫回來；這個是只疊旁邊這一組）
            var near = Trio.Nearest(1.6f);
            if (near != null && !near.Lost)
            {
                Prompt = "E 疊上去"; promptAt = near.Root.position + Vector3.up * (0.9f);
                if (free && input.Grab) Trio.Merge(near);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 站到壁畫前面：鏡頭「不轉角度」，只慢慢往前推近一點（使用者 2026-12-12：大幅度、常常切換的視角會暈）。
        /// 進來和離開的範圍不一樣（離開要走遠一點），在牆前面走來走去不會一直推來推去。
        /// </summary>
        private void StepMuralCam(float dt)
        {
            var cam = Rig != null ? Rig.Camera : null;
            if (cam == null || mural == null || Player == null) return;
            var pp = Player.transform.position;
            float dx = Mathf.Abs(pp.x - PetMural.WallC.x);
            bool inZone = dx < PetMural.WallW * 0.5f + 0.3f && pp.z > PetMural.FaceZ - 2.4f && pp.z < PetMural.FaceZ + 0.2f;
            bool outZone = dx > PetMural.WallW * 0.5f + 1.8f || pp.z < PetMural.FaceZ - 4.2f || pp.z > PetMural.FaceZ + 1f;
            if (inZone) muralWant = true; else if (outZone) muralWant = false;
            muralCamW = Mathf.MoveTowards(muralCamW, muralWant ? 1f : 0f, dt * 0.7f);
            float e = Mathf.SmoothStep(0f, 1f, muralCamW);
            if (e <= 0.001f) return;
            var fwd = cam.transform.forward;
            var look = pp + Vector3.up * 0.4f;
            float d0 = Vector3.Dot(look - cam.transform.position, fwd);
            var target = Vector3.Lerp(look, new Vector3(PetMural.WallC.x - 0.4f, PetMural.Floor + 0.9f, PetMural.FaceZ), 0.35f);
            var pos = target - fwd * Mathf.Min(d0, 21f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, e);
        }

        /// <summary>歌者：跟壁畫有關的歌，一次唱一段（碎片化的提示）。</summary>
        private static readonly string[] SingerLines =
        {
            "♪「最大的太陽，紅紅地落在橋頭……」",
            "♪「中間的花兒，黃黃地開在橋下……」",
            "♪「最小的水滴，藍藍地掉進河裡……」",
            "♪「晚霞住在最高的地方——紅的背著黃的，才搆得到……」",
        };
        private int singerLine;
        /// <summary>左下角的三顆球：顏色、誰在操控、哪幾顆疊在一起（1 大、2 中、3 小）。</summary>
        private void DrawBallPanel(float W, float H)
        {
            if (Trio == null) return;
            if (dotTex == null)
            {
                const int n = 64; dotTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int py = 0; py < n; py++) for (int px = 0; px < n; px++)
                {
                    float d = Vector2.Distance(new Vector2(px + 0.5f, py + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    dotTex.SetPixel(px, py, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 24f)));
                }
                dotTex.Apply();
            }
            if (sText == null) return;
            float x0 = 26f, y0 = H - 128f;
            var old = GUI.color;
            var groups = Trio.Groups;
            float x = x0;
            // 一疊畫成一直排（大的在下面），分開的疊之間空一格
            var order = new System.Collections.Generic.List<PetTrio.Group>(groups);
            order.Sort((a, b) => a.M[0].CompareTo(b.M[0]));
            foreach (var g in order)
            {
                if (g.M.Count == 0) continue;
                float y = y0 + 60f;
                bool act = g.Active;
                for (int k = 0; k < g.M.Count; k++)
                {
                    int i = g.M[k];
                    float s = 34f - i * 7f;
                    y -= s;
                    if (act) { GUI.color = new Color(1f, 0.85f, 0.4f, 0.9f); GUI.DrawTexture(new Rect(x + 17f - s / 2f - 3f, y - 3f, s + 6f, s + 6f), dotTex); }
                    GUI.color = g.Lost ? new Color(0.4f, 0.4f, 0.4f, 0.6f) : PetTrio.PigmentColor(Trio.PaintOf(i));
                    GUI.DrawTexture(new Rect(x + 17f - s / 2f, y, s, s), dotTex);
                    GUI.color = Color.white;
                    Shadow(new Rect(x + 17f - 5f, y + s / 2f - 10f, 20f, 20f), (i + 1).ToString(), new Color(0.2f, 0.12f, 0.08f), sText);
                    DrawFirePips(x + 17f + s / 2f + 3f, y, s, i);
                    y -= 1f;
                }
                if (act) Shadow(new Rect(x - 6f, y0 + 62f, 60f, 20f), "操控中", new Color(1f, 0.9f, 0.6f), sText);
                x += 52f;
            }
            GUI.color = old;
        }
    }
}