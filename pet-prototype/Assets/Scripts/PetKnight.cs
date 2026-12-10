using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 主角的外觀：KayKit 騎士（CC0）＋單手劍＋圓盾，播動畫（跑、待機、揮劍、閃避、撿、丟、被打、倒下）。
    /// 動畫由這裡自己推時間再 Sample（測試、截圖、正式玩都一樣）。揮劍時沿著劍尖畫一道劍光。
    /// </summary>
    public sealed class PetKnight
    {
        public const float Height = 1.8f;
        public const string Slash = "1H_Melee_Attack_Slice_Horizontal";
        public const float SlashSpeed = 2.3f;

        public Transform Root { get; private set; }
        public string Current => cur;

        private Animation anim;
        private string cur, prev;
        private float curT, prevT, curSpeed = 1f, prevSpeed = 1f, fade, fadeLen;
        private bool curLoop = true, prevLoop = true;
        private float actionLeft;
        private int lastSwings, lastHits;
        private PetProp lastCarry;
        private Transform sword;
        private Vector3 swordBase, swordTip;
        private readonly List<(Vector3 a, Vector3 b, float age)> trail = new List<(Vector3, Vector3, float)>();
        private Mesh trailMesh;
        private Transform trailT;

        public static PetKnight Create(Transform body)
        {
            var model = PetArt.Spawn("Characters/Knight", body, body.position, 1f);
            if (model == null) return null;
            var k = new PetKnight { Root = model };
            // 只留單手劍和圓盾。
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == "1H_Sword_Offhand" || t.name == "Badge_Shield" || t.name == "Rectangle_Shield" || t.name == "Spike_Shield" || t.name == "2H_Sword")
                    t.gameObject.SetActive(false);
            k.sword = FindDeep(model, "1H_Sword");
            PetArt.MakeMaterialsUnique(model.gameObject);
            k.anim = model.GetComponent<Animation>();
            if (k.anim != null)
            {
                k.anim.playAutomatically = false;
                k.anim.Stop();
                foreach (AnimationState s in k.anim) { s.enabled = false; s.speed = 0f; s.weight = 0f; }
                k.Play("Idle", 1f, true, 0f);
                k.Tick(0f);
            }
            // 量身高（不算劍盾），縮放到 1.8 m。
            var b = PetArt.RendererBounds(model.gameObject, r => r.name.StartsWith("Knight_"));
            if (b.size.y > 0.1f) model.localScale = Vector3.one * (Height / b.size.y);
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            if (k.sword != null)
            {
                var mf = k.sword.GetComponent<MeshFilter>();
                var mb = mf != null ? mf.sharedMesh.bounds : new Bounds(Vector3.up * 0.5f, new Vector3(0.1f, 1f, 0.1f));
                // 劍身沿著最長的軸。
                Vector3 axis = mb.size.y >= mb.size.x && mb.size.y >= mb.size.z ? Vector3.up : mb.size.x >= mb.size.z ? Vector3.right : Vector3.forward;
                float ext = Vector3.Dot(mb.extents, axis);
                k.swordTip = mb.center + axis * ext;
                k.swordBase = mb.center - axis * ext * 0.1f;
            }
            k.trailMesh = new Mesh { name = "SwordTrail" };
            k.trailMesh.MarkDynamic();
            var tgo = new GameObject("SwordTrail");
            tgo.AddComponent<MeshFilter>().sharedMesh = k.trailMesh;
            var tr = tgo.AddComponent<MeshRenderer>();
            tr.sharedMaterial = PetArt.TrailMat();
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            k.trailT = tgo.transform;
            k.trailT.SetParent(body.parent != null ? body.parent.parent : null, false);
            return k;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        public void Play(string clip, float speed = 1f, bool loop = true, float fadeTime = 0.12f, bool restart = false)
        {
            if (anim == null || anim[clip] == null) return;
            if (clip == cur && !restart) { curSpeed = speed; return; }
            if (cur != null && fadeTime > 0f && clip != cur) { prev = cur; prevT = curT; prevSpeed = curSpeed; prevLoop = curLoop; fade = 0f; fadeLen = fadeTime; }
            else { prev = null; fadeLen = 0f; }
            cur = clip; curT = 0f; curSpeed = speed; curLoop = loop;
        }

        public void Tick(float dt)
        {
            if (anim == null || cur == null) return;
            curT += dt * curSpeed;
            prevT += dt * prevSpeed;
            fade += dt;
            foreach (AnimationState s in anim) { s.enabled = false; s.weight = 0f; }
            float w = fadeLen > 0f ? Mathf.Clamp01(fade / fadeLen) : 1f;
            if (prev != null && w < 1f) Apply(prev, prevT, prevLoop, 1f - w);
            else prev = null;
            Apply(cur, curT, curLoop, prev != null ? w : 1f);
            anim.Sample();
        }

        private void Apply(string clip, float t, bool loop, float weight)
        {
            var s = anim[clip];
            s.enabled = true;
            s.weight = weight;
            s.speed = 0f;
            s.time = loop ? Mathf.Repeat(t, s.length) : Mathf.Min(t, s.length - 0.001f);
        }

        private float Length(string clip) => anim != null && anim[clip] != null ? anim[clip].length : 0.5f;

        private void Action(string clip, float speed)
        {
            Play(clip, speed, false, 0.06f, true);
            actionLeft = Length(clip) / speed;
        }

        /// <summary>依照玩家的狀態選動畫（每幀呼叫）。</summary>
        public void UpdateFrom(PetPlayer p, float dt)
        {
            actionLeft -= dt;
            if (p.Dead)
            {
                if (cur != "Death_A") Play("Death_A", 1.2f, false, 0.1f, true);
            }
            else
            {
                if (p.Swings != lastSwings) Action(Slash, SlashSpeed);
                else if (p.Carrying != null && lastCarry == null) Action("PickUp", 2.8f);
                else if (p.Carrying == null && lastCarry != null && lastCarry.State == PropState.Flying) Action("Throw", 2.6f);
                else if (p.Hits != lastHits && actionLeft <= 0f) Action("Hit_A", 1.6f);

                if (p.Dodging) Play("Dodge_Forward", 1.7f, false, 0.05f);
                else if (actionLeft > 0f) { }
                else if (p.Interacting) Play("Interact", 1.2f, true, 0.15f);
                else
                {
                    float sp = new Vector3(p.Velocity.x, 0f, p.Velocity.z).magnitude;
                    if (sp > 0.6f) Play("Running_A", Mathf.Clamp(sp / PetPlayer.WalkSpeed, 0.6f, 1.2f), true, 0.12f);
                    else Play("Idle", 1f, true, 0.18f);
                }
            }
            lastSwings = p.Swings; lastHits = p.Hits; lastCarry = p.Carrying;
            Tick(dt);
            UpdateTrail(dt);
        }

        private void UpdateTrail(float dt)
        {
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                var s = trail[i]; s.age += dt; trail[i] = s;
                if (s.age > 0.16f) trail.RemoveAt(i);
            }
            bool slashing = cur == Slash && actionLeft > 0f;
            if (slashing && sword != null)
            {
                float k = 1f - actionLeft * SlashSpeed / Length(Slash);   // 0→1 動畫進度
                if (k > 0.12f && k < 0.62f) trail.Add((sword.TransformPoint(swordBase), sword.TransformPoint(swordTip), 0f));
            }
            trailMesh.Clear();
            if (trail.Count < 2) return;
            var v = new Vector3[trail.Count * 2];
            var c = new Color[trail.Count * 2];
            var tris = new int[(trail.Count - 1) * 6];
            for (int i = 0; i < trail.Count; i++)
            {
                float a = Mathf.Clamp01(1f - trail[i].age / 0.16f);
                v[i * 2] = trail[i].a; v[i * 2 + 1] = trail[i].b;
                c[i * 2] = new Color(0.8f, 0.95f, 1f, 0f);
                c[i * 2 + 1] = new Color(1f, 1f, 1f, 0.85f * a);
                if (i == 0) continue;
                int t = (i - 1) * 6, o = (i - 1) * 2;
                tris[t] = o; tris[t + 1] = o + 1; tris[t + 2] = o + 2;
                tris[t + 3] = o + 1; tris[t + 4] = o + 3; tris[t + 5] = o + 2;
            }
            trailMesh.vertices = v; trailMesh.colors = c; trailMesh.triangles = tris;
            trailMesh.RecalculateBounds();
        }
    }
}
