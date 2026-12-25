using System;
using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>Small 單手拿、可以丟；Large 自動用雙手搬，不能丟。</summary>
    public enum ItemWeight { Small, Large }

    /// <summary>可以抓的東西。外觀可以換掉，碰撞、重量和原位都留在這裡。</summary>
    public sealed class FactoryItem : MonoBehaviour
    {
        private const float SmallMass = 1f, LargeMass = 30f;
        private const float AngularDrag = 1.5f;    // 丟出去會滾，但不會滾個不停

        public string Id { get; private set; }     // 存檔之後用這個，顯示名稱可以改
        public string Title { get; private set; }
        public ItemWeight Weight { get; private set; }
        /// <summary>自己座標的長寬高；大箱子的長邊放在 X，搬起來才會橫在身前。</summary>
        public Vector3 Size { get; private set; }
        public Rigidbody Body { get; private set; }
        public Collider Shape { get; private set; }
        public bool Held { get; private set; }
        /// <summary>已經裝在機關上，不能再拿走。</summary>
        public bool Locked { get; private set; }
        public bool Grabbable => !Held && !Locked;

        private Vector3 seat;
        private Quaternion seatTurn;

        public static FactoryItem Attach(GameObject made, string id, string title, ItemWeight weight, Vector3 size)
        {
            var item = made.AddComponent<FactoryItem>();
            item.Id = id;
            item.Title = title;
            item.Weight = weight;
            item.Size = size;
            item.Shape = made.GetComponent<Collider>();
            item.Body = made.AddComponent<Rigidbody>();
            item.Body.mass = weight == ItemWeight.Small ? SmallMass : LargeMass;
            item.Body.angularDrag = AngularDrag;
            // 小東西丟得快，要連續偵測才不會穿過薄板
            item.Body.collisionDetectionMode = weight == ItemWeight.Small ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;
            item.seat = made.transform.position;
            item.seatTurn = made.transform.rotation;
            return item;
        }

        public static FactoryItem Of(Collider shape) => shape.TryGetComponent<FactoryItem>(out var item) ? item : null;

        public void Hold(Collider owner)
        {
            Held = true;
            Body.velocity = Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Physics.IgnoreCollision(Shape, owner, true);
        }

        public void Release(Collider owner, Vector3 velocity)
        {
            Held = false;
            Body.isKinematic = false;
            Body.velocity = velocity;
            // 小東西一直不擋主角，散在地上才不會絆腳
            if (Weight == ItemWeight.Large) Physics.IgnoreCollision(Shape, owner, false);
        }

        public void Lock(Vector3 at, Quaternion turn)
        {
            Locked = true;
            Held = false;
            Body.isKinematic = true;
            transform.SetPositionAndRotation(at, turn);
        }

        /// <summary>送回一開始的位置。拿在手上的要先由 FactoryHands 放開。</summary>
        public void GoHome()
        {
            if (Locked) return;
            transform.SetPositionAndRotation(seat + Vector3.up * 0.05f, seatTurn);
            Body.velocity = Body.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>F 會自動瞄準的東西。之後的敵人和開關也實作這個，加進 FactoryWorld.ThrowTargets 就好。</summary>
    public interface IThrowTarget
    {
        string Title { get; }
        Vector3 AimAt { get; }
        /// <summary>還需要被丟嗎？丟這個東西有用嗎？</summary>
        bool Wants(FactoryItem item);
    }

    /// <summary>零件的缺口。拿著對的東西走近按 E 會裝上，丟得夠準也會自己卡進去。</summary>
    public sealed class FactorySocket : IThrowTarget
    {
        public const float Reach = 1.4f, SnapReach = 0.55f;

        public readonly string Accepts;
        public string Title { get; }
        public readonly Transform Point;
        public bool Filled { get; private set; }
        public event Action OnFilled;

        public FactorySocket(string accepts, string title, Transform point)
        {
            Accepts = accepts;
            Title = title;
            Point = point;
        }

        public bool Fits(FactoryItem item) => !Filled && item != null && item.Id == Accepts;
        public bool Wants(FactoryItem item) => Fits(item);
        public Vector3 AimAt => Point.position;

        public void Fill(FactoryItem item)
        {
            item.Lock(Point.position, Point.rotation);
            Filled = true;
            OnFilled?.Invoke();
        }
    }

    /// <summary>丟得中的圓靶。之後遠處的開關也可以用同一套判定。</summary>
    public sealed class FactoryBoard : IThrowTarget
    {
        private const float HitMargin = 0.6f, HitSpeed = 1.5f;   // 丟得快的東西一幀會前進約 0.17 m，留一點餘裕

        private readonly Renderer look;
        private readonly Material lit;
        public bool Hit { get; private set; }
        public event Action OnHit;
        public Transform Look => look.transform;
        public string Title => "靶子";
        public Vector3 AimAt => look.bounds.center;
        public bool Wants(FactoryItem item) => !Hit;

        public FactoryBoard(Renderer look, Material lit)
        {
            this.look = look;
            this.lit = lit;
        }

        public void Check(FactoryItem item)
        {
            if (Hit || item.Held || item.Body.isKinematic || item.Body.velocity.magnitude < HitSpeed) return;
            var area = look.bounds;
            area.Expand(HitMargin);
            if (!area.Contains(item.transform.position)) return;
            Hit = true;
            look.sharedMaterial = lit;
            OnHit?.Invoke();
        }
    }
}
