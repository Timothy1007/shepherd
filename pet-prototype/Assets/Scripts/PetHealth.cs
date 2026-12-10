using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>血量（玩家、寵物、怪共用）。</summary>
    public sealed class PetHealth
    {
        public float Max, Current;
        /// <summary>被打到時閃一下白（秒）。</summary>
        public float Flash;
        public bool Dead => Current <= 0f;
        public float Ratio => Max <= 0f ? 0f : Current / Max;

        public PetHealth(float max) { Max = Current = max; }

        public bool Damage(float amount)
        {
            if (Dead || amount <= 0f) return false;
            Current = Mathf.Max(0f, Current - amount);
            Flash = 0.18f;
            return true;
        }

        public void Heal(float amount) { if (!Dead) Current = Mathf.Min(Max, Current + amount); }
        public void Tick(float dt) { Flash = Mathf.Max(0f, Flash - dt); }
    }

    /// <summary>把一個物件底下所有材質一起染色（被打閃白、蓄力變紅、倒下變灰）。</summary>
    public sealed class PetFlash
    {
        private readonly Material[] mats;
        private readonly Color[] baseColors;

        public PetFlash(GameObject root)
        {
            var list = new List<Material>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && !list.Contains(r.sharedMaterial)) list.Add(r.sharedMaterial);
            mats = list.ToArray();
            baseColors = new Color[mats.Length];
            for (int i = 0; i < mats.Length; i++) baseColors[i] = PetRoom.GetColor(mats[i]);
        }

        public void Apply(Color tint, float amount)
        {
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i].HasProperty("_Flash"))
                {
                    // 溫馨卡通材質：直接疊一層顏色（白色模型也看得出閃）。
                    mats[i].SetFloat("_Flash", Mathf.Clamp01(amount));
                    mats[i].SetColor("_FlashColor", tint);
                    continue;
                }
                PetRoom.SetColor(mats[i], Color.Lerp(baseColors[i], tint, Mathf.Clamp01(amount)));
            }
        }
    }

    /// <summary>物理查詢：牆、柱子、箱子算「世界」；角色（CharacterController）不算。</summary>
    public static class PetPhys
    {
        public static bool IsActor(Collider c) => c is CharacterController;

        public static bool SphereCast(Vector3 from, float radius, Vector3 step, out RaycastHit hit)
        {
            hit = default;
            float len = step.magnitude;
            if (len < 1e-5f) return false;
            float best = float.MaxValue; bool found = false;
            foreach (var h in Physics.SphereCastAll(from, radius, step / len, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (IsActor(h.collider) || h.distance <= 0f) continue;
                if (h.distance < best) { best = h.distance; hit = h; found = true; }
            }
            return found;
        }

        public static bool LineBlocked(Vector3 a, Vector3 b)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 1e-5f) return false;
            foreach (var h in Physics.RaycastAll(a, d / len, len, ~0, QueryTriggerInteraction.Ignore))
                if (!IsActor(h.collider)) return true;
            return false;
        }

        /// <summary>這個位置底下的地面高度（地板、高台、斜坡）。</summary>
        public static float GroundY(Vector3 p)
        {
            float best = float.MaxValue, y = 0f;
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (IsActor(h.collider)) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; }
            }
            return y;
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        public static float FlatDist(Vector3 a, Vector3 b) { var d = a - b; d.y = 0f; return d.magnitude; }
    }
}
