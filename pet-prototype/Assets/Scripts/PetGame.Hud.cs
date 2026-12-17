using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>畫面上的字：血條、波數、提示、浮動數字、「破綻！」標記、操作說明。</summary>
    public sealed partial class PetGame
    {
        private struct Pop { public string Text; public Vector3 Pos; public Color Color; public float Age, Size; public Transform Follow; public bool Noise; }
        private readonly List<Pop> pops = new List<Pop>();
        private string bannerText;
        private float bannerLeft;
        public string BannerText => bannerLeft > 0f ? bannerText : null;

        public void Popup(string text, Vector3 world, Color color, float size = 1f)
        {
            // 遺跡（使用者 2026-12-11）：飄字黏在說話的那個東西頭上（牠移動字就跟著），不往上飄
            Transform follow = null;
            if (IsRuins && Player != null && PetPhys.FlatDist(world, Player.transform.position) < 0.35f) follow = Player.transform;
            else if (IsRuins && Pet != null && PetPhys.FlatDist(world, Pet.transform.position) < 0.35f) follow = Pet.transform;
            if (follow != null) pops.RemoveAll(q => q.Follow == follow);   // 同一個說話者一次只留一句
            pops.Add(new Pop { Text = text, Pos = world, Color = color, Size = size, Follow = follow });
            if (pops.Count > 40) pops.RemoveAt(0);
        }

        // 工坊裡毛球的「話」和陶土碰到水的反應都用顏文字（使用者 2026-12-17：要可愛）。毛球的還是畫在泡泡裡。
        private const string MofuWhimper = "(´；ω；`)";   // 地板下傳上來的嗚咽聲（還看不到是誰）
        private const string MofuShy = "(´・ω・`)？";      // 剛被哄出來，怯怯的
        private const string MofuScared = "(>_<)";          // 跟著走的路上被嚇到
        private const string MofuRelieved = "(≧▽≦)♪";      // 踏進月光，安心了
        private const string MofuWonder = "(・ω・)？";      // 東聞西聞：箱子上
        private const string MofuHappy = "(*´▽`*)♪";       // 聞到麵包
        private const string MofuPuzzled = "(・_・;)？";    // 麵包已經被拿走了
        private const string MofuLove = "(*´ω`*)♥";        // 吃到麵包
        private const string ClayWet = "(°ロ°;)";          // 陶土碰到水，嚇得縮回岸上

        /// <summary>聲音（不是誰在說話）：不畫泡泡，只有一個會微微發抖的符號，例如地板下的嗚咽、風箱的「呼~」。</summary>
        public void Noise(string text, Vector3 world)
        {
            pops.Add(new Pop { Text = text, Pos = world, Color = Color.white, Size = 1f, Noise = true });
            if (pops.Count > 40) pops.RemoveAt(0);
        }

        // 打字機（使用者 2026-12-11）：字幕一個字一個字出來，讓玩家停一下讀；標點和刪節號會多停一下。
        private float bannerCursor, bannerWait;
        public string BannerTyped => BannerText == null ? null : bannerText.Substring(0, Mathf.Min(bannerText.Length, Mathf.FloorToInt(bannerCursor)));
        public void Banner(string text, float seconds)
        {
            if (text == bannerText && bannerLeft > 0f) { bannerLeft = Mathf.Max(bannerLeft, seconds * 0.6f); return; }   // 同一句重複觸發：不重打
            bannerText = text; bannerCursor = 0f; bannerWait = 0.1f;
            bannerLeft = seconds + TypeTime(text);
        }
        private static float CharCost(char c) => c == '…' ? 0.13f : c == '，' || c == '、' ? 0.16f : c == '。' || c == '？' || c == '！' ? 0.28f : 0.055f;
        private static float TypeTime(string s) { float t = 0.1f; foreach (var c in s) t += CharCost(c); return t; }
        private void StepTyping(float dt)
        {
            if (bannerText == null || bannerCursor >= bannerText.Length) return;
            bannerWait -= dt;
            while (bannerWait <= 0f && bannerCursor < bannerText.Length)
            {
                char c = bannerText[Mathf.FloorToInt(bannerCursor)];
                bannerCursor += 1f;
                bannerWait += CharCost(c);
            }
        }

        private void StepPopups(float dt)
        {
            bannerLeft -= dt;
            StepTyping(dt);
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.Age += dt;
                if (!IsRuins) p.Pos += Vector3.up * dt * 0.9f;
                if (p.Age > (IsRuins ? RuinPopLife : 1.3f)) pops.RemoveAt(i); else pops[i] = p;
            }
        }

        private GUIStyle sText, sCenter, sBig, sWorld;

        private void Styles()
        {
            if (sText != null) return;
            sText = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white }, wordWrap = false };
            sCenter = new GUIStyle(sText) { alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold };
            sBig = new GUIStyle(sCenter) { fontSize = 40 };
            sWorld = new GUIStyle(sCenter) { fontSize = 18 };
        }

        private void OnGUI()
        {
            if (Rig == null || Rig.Camera == null) return;
            Styles();
            var cam = Rig.Camera;
            float W = Screen.width, H = Screen.height;
            if (IsRuins) { DrawRuinsHud(cam, W, H); return; }
            if (IsRedEarth || IsGreybox) { DrawRedEarthHud(cam, W, H); return; }

            // ── 世界上的標記 ──
            foreach (var e in Enemies)
            {
                if (!e.Active) continue;
                float h = e.Kind == EnemyKind.Charger ? 1.75f : 2.25f;
                if (e.Kind == EnemyKind.Grazer) h = 1.4f;
                if (!ToScreen(cam, e.transform.position + Vector3.up * h, out var sp)) continue;
                if (e.Aggro || e.Health.Ratio < 0.999f || e.Stunned)
                    Bar(new Rect(sp.x - 26f, sp.y - 4f, 52f, 6f), e.Health.Ratio, e.Kind == EnemyKind.Grazer ? new Color(0.95f, 0.6f, 0.25f) : new Color(0.95f, 0.3f, 0.25f));
                if (e.State == EnemyState.Alert) Shadow(new Rect(sp.x - 30f, sp.y - 44f, 60f, 40f), "？", new Color(1f, 0.85f, 0.3f), sBig);
                else if (e.Stunned) Shadow(new Rect(sp.x - 70f, sp.y - 34f, 140f, 28f), "破綻！", new Color(1f, 0.9f, 0.25f), sWorld);
                else if (e.State == EnemyState.Windup) Shadow(new Rect(sp.x - 30f, sp.y - 44f, 60f, 40f), e.Kind == EnemyKind.Charger ? "！" : "…", new Color(1f, 0.25f, 0.2f), sBig);
            }
            if (Locked != null)
            {
                var at = Locked.transform.position + Vector3.up * (Locked.Kind == EnemyKind.Charger ? 2.5f : 3.0f);
                if (ToScreen(cam, at, out var sp))
                    Shadow(new Rect(sp.x - 30f, sp.y - 20f, 60f, 40f), "▼", new Color(1f, 0.3f, 0.25f), sBig);
            }
            if (!IsGlade && !World.Plate.Pressed) WorldLabel(cam, World.Plate.Center + Vector3.up * 0.6f, "壓力板", new Color(1f, 0.85f, 0.4f));
            foreach (var c in World.Crates)
                if (!c.Opened) WorldLabel(cam, c.Pos + Vector3.up * 1.4f, c.Big ? "大物資箱" : "物資箱", new Color(0.85f, 0.95f, 1f));
            if (Cleared && !IsWorld) WorldLabel(cam, World.ExitPos + Vector3.up * 2.6f, "出口", new Color(0.5f, 1f, 0.6f));
            if (IsWorld)
                foreach (var lb in Map.Labels)
                    if (PetPhys.FlatDist(lb.pos, Player.transform.position) < 26f) WorldLabel(cam, lb.pos + Vector3.up * 0.5f, lb.name, new Color(1f, 1f, 1f, 0.75f));
            if (IsWorld)
                foreach (var c in Camps)
                    if (c.AliveCount > 0 && PetPhys.FlatDist(c.Center, Player.transform.position) < 24f)
                        WorldLabel(cam, c.Center + Vector3.up * 3.5f, c.Name + "（" + c.AliveCount + "）", new Color(1f, 0.65f, 0.55f));
            if (Pet.Mode == PetMode.Downed) WorldLabel(cam, Pet.transform.position + Vector3.up * 0.9f, "救我！", new Color(1f, 0.5f, 0.45f));
            foreach (var p in pops)
            {
                if (!ToScreen(cam, p.Pos, out var sp)) continue;
                var c = p.Color; c.a = Mathf.Clamp01(1.6f - p.Age * 1.2f);
                int old = sWorld.fontSize;
                sWorld.fontSize = Mathf.RoundToInt(18 * p.Size);
                Shadow(new Rect(sp.x - 200f, sp.y - 16f, 400f, 32f), p.Text, c, sWorld);
                sWorld.fontSize = old;
            }

            // ── 左上：血量 ──
            Panel(new Rect(12f, 12f, 300f, 92f));
            Bar(new Rect(70f, 22f, 230f, 18f), Player.Health.Ratio, new Color(0.3f, 0.85f, 0.5f));
            Shadow(new Rect(22f, 20f, 60f, 22f), "你", Color.white, sText);
            Shadow(new Rect(76f, 20f, 220f, 22f), Mathf.CeilToInt(Player.Health.Current) + " / " + Player.Health.Max.ToString("0"), Color.white, sText);
            Bar(new Rect(70f, 48f, 230f, 18f), Pet.Health.Ratio, new Color(1f, 0.65f, 0.3f));
            Shadow(new Rect(22f, 46f, 60f, 22f), PetCompanion.Name, Color.white, sText);
            Shadow(new Rect(76f, 46f, 220f, 22f), Mathf.CeilToInt(Pet.Health.Current) + " / " + Pet.Health.Max.ToString("0"), Color.white, sText);
            Shadow(new Rect(22f, 72f, 290f, 22f), PetStatus(), new Color(1f, 0.92f, 0.75f), sText);

            // ── 右上：波數 ──
            string waveText = IsWorld ? "材料 " + Materials : !AutoWaves ? "測試模式（不出怪）" : Cleared ? "清空！" : Wave == 0 ? "準備" : "第 " + Wave + " / " + WaveCount + " 波";
            Panel(new Rect(W - 192f, 12f, 180f, 34f));
            Shadow(new Rect(W - 192f, 12f, 180f, 34f), waveText, Color.white, sCenter);

            if (IsWorld && ExtractProgress > 0f && !Won)
                Bar(new Rect(W / 2f - 160f, 108f, 320f, 14f), ExtractProgress / ExtractTime, new Color(0.4f, 1f, 0.55f));

            // ── 上方中間：公告 ──
            if (BannerText != null && !Won && !Lost)
            {
                var r = new Rect(W / 2f - 420f, 60f, 840f, 40f);
                Panel(r);
                Shadow(r, BannerText, new Color(1f, 0.95f, 0.7f), sCenter);
            }

            // ── 下方中間：互動提示＋開箱進度 ──
            if (!string.IsNullOrEmpty(Prompt))
            {
                var r = new Rect(W / 2f - 220f, H - 150f, 440f, 34f);
                Panel(r);
                Shadow(r, Prompt, Color.white, sCenter);
                if (CrateInRange != null && CrateInRange.Progress > 0f)
                    Bar(new Rect(W / 2f - 150f, H - 110f, 300f, 12f), CrateInRange.Progress / PetCrate.OpenTime, new Color(1f, 0.85f, 0.3f));
            }

            // ── 左下：操作 ──
            Panel(new Rect(12f, H - 66f, 900f, 54f));
            Shadow(new Rect(22f, H - 62f, 1400f, 22f), "提燈會自動對打你的怪放光球（連中 3 下會暈）　左鍵點地面 走過去（按住＝跟著滑鼠）　點怪＝提燈優先打牠　點石頭／箱子 撿／開　拿著東西＝丟　WASD 也能走　空白鍵 閃避（朝滑鼠）", Color.white, sText);
            Shadow(new Rect(22f, H - 38f, 880f, 22f), "右鍵 點怪＝" + PetCompanion.Name + "去咬、點壓力板＝去站　E 撿起／放下／救" + PetCompanion.Name + "　按住 E 開箱　Q 叫回來　滾輪 遠近　R 重來", Color.white, sText);

            if (IsGlade) DrawRealmHud(cam, W, H);

            // ── 結束 ──
            if (Won || Lost)
            {
                var r = new Rect(0f, H / 2f - 50f, W, 100f);
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                Shadow(r, bannerText, Won ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.6f, 0.5f), sBig);
            }
        }

        private string PetStatus()
        {
            switch (Pet.Mode)
            {
                case PetMode.Downed: return "倒下了！走過去按 E 救起來";
                case PetMode.Stay: return World.Plate.PressedByPet ? "站在壓力板上（柵門開著）" : "往壓力板走…";
                case PetMode.Attack: return Pet.Target != null && Pet.Target.Stunned ? "抓住破綻猛咬！" : Pet.Commanded != null ? "照你說的去咬！" : "被打了，反擊！";
                default: return Pet.Retreating ? "體力不足，躲在你身邊回血" : "跟著你";
            }
        }

        private void WorldLabel(Camera cam, Vector3 world, string text, Color c)
        {
            if (ToScreen(cam, world, out var sp)) Shadow(new Rect(sp.x - 80f, sp.y - 12f, 160f, 24f), text, c, sWorld);
        }

        private static bool ToScreen(Camera cam, Vector3 world, out Vector2 gui)
        {
            var sp = cam.WorldToScreenPoint(world);
            gui = new Vector2(sp.x, Screen.height - sp.y);
            return sp.z > 0.1f;
        }

        private static void Shadow(Rect r, string text, Color c, GUIStyle style)
        {
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.75f * c.a);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        private static void Panel(Rect r)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.4f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void Bar(Rect r, float ratio, Color c)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * Mathf.Clamp01(ratio), r.height - 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
