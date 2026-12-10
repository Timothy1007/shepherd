using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 提燈放光球（使用者 2026-12-10：攻擊要改成一定距離的遠程；點擊移動在怪堆裡很不方便，改成提燈自動鎖定放光球，一開始頻率慢）。
    /// 自動：鎖定範圍內「已經在打你」的失序體（不會自己去惹還沒發現你的怪）。
    /// 左鍵點怪＝指定提燈優先打牠（太遠就走到射程內，不會走到牠臉上）。
    /// 光球打中＝填「安定度」（目前沿用扣血），連中 3 下會暈＝破綻；也會打斷吐口水。
    /// </summary>
    public sealed partial class PetGame
    {
        public const float LanternRange = 8f, LanternInterval = 1.2f, OrbSpeed = 15f, OrbHitRadius = 0.7f;
        public static float LanternDamage => PetPlayer.AttackDamage;

        /// <summary>提燈自動攻擊（測試裡關掉，避免影響其他數值）。</summary>
        public bool AutoFire = true;
        /// <summary>左鍵指定的優先目標。</summary>
        public PetEnemy Focus { get; private set; }
        public int Shots { get; private set; }
        public float LanternCd { get; private set; }

        private sealed class Orb { public Vector3 Pos, Dir; public PetEnemy Target; public Transform Vis; public float Life; }
        private readonly List<Orb> orbs = new List<Orb>();
        private Material orbMat;
        private Transform focusRing;

        public void SetFocus(PetEnemy e) => Focus = e;

        /// <summary>這一幀提燈要打誰（null＝沒有）。</summary>
        public PetEnemy LanternTarget()
        {
            var pp = Player.transform.position;
            if (Focus != null && Focus.Active && PetPhys.FlatDist(Focus.transform.position, pp) <= LanternRange) return Focus;
            if (!AutoFire) return null;
            PetEnemy best = null; float bd = LanternRange;
            foreach (var e in Enemies)
            {
                if (!e.Hostile) continue;
                float d = PetPhys.FlatDist(e.transform.position, pp);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        private Vector3 LanternMuzzle => Lantern != null ? Lantern.transform.position : Player.transform.position + Vector3.up * 1.4f;

        private void StepLantern(float dt, bool control)
        {
            if (Focus != null && !Focus.Active) Focus = null;
            LanternCd = Mathf.Max(0f, LanternCd - dt);
            if (control && LanternCd <= 0f && Player.Carrying == null && !Player.Dodging && LanternMayFire())
            {
                var t = LanternTarget();
                if (t != null) FireOrb(t);
            }
            StepOrbs(dt);
            if (focusRing == null)
                focusRing = PetRoom.Part(transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.7f, 0.01f, 1.7f), PetArt.Glow("FocusRing", new Color(1f, 0.85f, 0.4f), 0.6f)).transform;
            focusRing.gameObject.SetActive(Focus != null);
            if (Focus != null)
            {
                focusRing.position = Focus.transform.position + Vector3.up * 0.05f;
                float s = 1.6f + 0.12f * Mathf.Sin(Clock * 6f);
                focusRing.localScale = new Vector3(s, 0.01f, s);
            }
        }

        private void FireOrb(PetEnemy target)
        {
            Shots++;
            LanternCd = LanternInterval;
            var from = LanternMuzzle;
            orbMat ??= PetArt.Glow("LightOrb", new Color(1f, 0.85f, 0.5f), 2.5f);
            var vis = PetRoom.Part(transform, PrimitiveType.Sphere, from, Vector3.one * 0.32f, orbMat).transform;
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var aim = target.transform.position + Vector3.up * 0.8f - from;
            orbs.Add(new Orb { Pos = from, Dir = aim.normalized, Target = target, Vis = vis, Life = 1.5f });
            if (Lantern != null) Lantern.OnFire(aim);
            OnLanternFired();
            Player.Cozy?.Cast();
        }

        private void StepOrbs(float dt)
        {
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i];
                o.Life -= dt;
                if (o.Target != null && o.Target.Active)
                {
                    // 會追蹤目標（溫和地轉向），不太會落空。
                    var to = o.Target.transform.position + Vector3.up * 0.8f - o.Pos;
                    o.Dir = Vector3.RotateTowards(o.Dir, to.normalized, 8f * dt, 0f);
                    if (to.magnitude <= OrbHitRadius + o.Target.Controller.radius * 0.5f) { OrbHit(o); o.Life = 0f; }
                }
                o.Pos += o.Dir * OrbSpeed * dt;
                if (o.Vis != null)
                {
                    o.Vis.position = o.Pos;
                    float s = 0.3f + 0.05f * Mathf.Sin(Clock * 30f + i);
                    o.Vis.localScale = Vector3.one * s;
                }
                if (o.Life <= 0f)
                {
                    if (o.Vis != null) Kill(o.Vis.gameObject);
                    orbs.RemoveAt(i);
                }
            }
        }

        private void OrbHit(Orb o)
        {
            var e = o.Target;
            e.Hurt(LanternDamage, Player.transform.position);
            e.Stagger();
            Popup(LanternDamage.ToString("0"), e.transform.position + Vector3.up * 1.7f, new Color(1f, 0.92f, 0.6f), 0.8f);
        }
    }
}
