using UnityEngine;

namespace PetProto
{
    /// <summary>左鍵點擊要做的事。</summary>
    public enum ClickOrder { None, Move, Attack, Pick, Crate, Revive }

    /// <summary>
    /// 滑鼠左鍵點擊移動（使用者 2026-12-09：不喜歡鍵盤移動，要像 LoL／暗黑那樣用點的；WASD 保留）。
    /// 左鍵點地面＝走過去（按住＝一直跟著滑鼠走）；點怪＝指定提燈優先打牠（射程外才走近）；
    /// 點石頭／桶子＝走過去撿；點物資箱＝走過去開；點倒下的毛球＝走過去救。
    /// 拿著東西：點的地方丟得到（11 m 內）＝丟過去；太遠＝走過去。按 WASD 會取消點擊的指令。
    /// </summary>
    public sealed partial class PetGame
    {
        public const float MaxThrowRange = 11f, EnemyClickRadius = 1.5f, PropClickRadius = 1.1f, CrateClickRadius = 1.4f;

        public ClickOrder Order { get; private set; }
        public Vector3 OrderPoint { get; private set; }
        public PetEnemy OrderEnemy { get; private set; }
        private PetProp orderProp;
        private PetCrate orderCrate;
        private float stuckT;
        private Vector3 stuckFrom;
        private Transform moveMarker;

        public void CancelOrder()
        {
            Order = ClickOrder.None;
            OrderEnemy = null; orderProp = null; orderCrate = null;
        }

        private void SetOrder(ClickOrder o, Vector3 point)
        {
            Order = o; OrderPoint = point; stuckT = 0f; stuckFrom = Player.transform.position;
        }

        private PetEnemy EnemyNear(Vector3 p, float radius)
        {
            PetEnemy best = null; float bd = radius;
            foreach (var e in Enemies)
            {
                if (!e.Active) continue;
                float d = PetPhys.FlatDist(e.transform.position, p);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        private void OnLeftClick(PetInput input)
        {
            var aim = input.Aim;
            var pp = Player.transform.position;
            CancelOrder();
            if (Player.Carrying != null)
            {
                if (PetPhys.FlatDist(aim, pp) <= MaxThrowRange) { ThrowAt(aim); return; }
                SetOrder(ClickOrder.Move, aim);
                return;
            }
            if (Pet.Mode == PetMode.Downed && PetPhys.FlatDist(aim, Pet.transform.position) < 1.4f) { SetOrder(ClickOrder.Revive, Pet.transform.position); return; }
            var e = EnemyNear(aim, EnemyClickRadius);
            if (e != null)
            {
                // 點怪＝提燈優先打牠；在射程外才走過去（走到射程內就停）。
                SetFocus(e);
                if (PetPhys.FlatDist(e.transform.position, pp) > LanternRange - 0.5f) { OrderEnemy = e; SetOrder(ClickOrder.Attack, e.transform.position); }
                return;
            }
            PetProp prop = null; float bd = PropClickRadius;
            foreach (var p in Props)
            {
                if (p.State != PropState.Ground) continue;
                float d = PetPhys.FlatDist(p.transform.position, aim);
                if (d < bd) { bd = d; prop = p; }
            }
            if (prop != null) { orderProp = prop; SetOrder(ClickOrder.Pick, prop.transform.position); return; }
            foreach (var c in World.Crates)
                if (!c.Opened && PetPhys.FlatDist(c.Pos, aim) < CrateClickRadius) { orderCrate = c; SetOrder(ClickOrder.Crate, c.Pos); return; }
            SetOrder(ClickOrder.Move, aim);
        }

        /// <summary>左鍵按住：走路＝目的地一直跟著滑鼠。</summary>
        private void OnLeftHeld(PetInput input)
        {
            if (Order == ClickOrder.Move && Player.Carrying == null) OrderPoint = input.Aim;
        }

        /// <summary>往目標走；走到（stop 公尺內）回傳 true。卡住（0.6 秒幾乎沒前進）就放棄。</summary>
        private Vector3 GoTo(Vector3 p, float stop, float dt, out bool arrived)
        {
            var pp = Player.transform.position;
            var to = PetPhys.Flat(p - pp);
            float d = to.magnitude;
            arrived = d <= stop;
            if (arrived) return Vector3.zero;
            stuckT += dt;
            if (stuckT > 0.6f)
            {
                if (PetPhys.FlatDist(pp, stuckFrom) < 0.35f) { CancelOrder(); return Vector3.zero; }
                stuckT = 0f; stuckFrom = pp;
            }
            return to / d * Mathf.Clamp(d / 0.5f, 0.35f, 1f);
        }

        private Vector3 StepOrder(float dt)
        {
            bool arrived;
            switch (Order)
            {
                case ClickOrder.Move:
                {
                    var m = GoTo(OrderPoint, 0.25f, dt, out arrived);
                    if (arrived) CancelOrder();
                    return m;
                }
                case ClickOrder.Attack:
                {
                    var e = OrderEnemy;
                    if (e == null || !e.Active) { CancelOrder(); return Vector3.zero; }
                    // 走到提燈射程內就停（提燈會自己打 Focus）。
                    OrderPoint = e.transform.position;
                    var m = GoTo(e.transform.position, LanternRange - 1f, dt, out arrived);
                    if (arrived) CancelOrder();
                    return m;
                }
                case ClickOrder.Pick:
                {
                    if (orderProp == null || orderProp.State != PropState.Ground) { CancelOrder(); return Vector3.zero; }
                    var m = GoTo(orderProp.transform.position, PickupReach - 0.3f, dt, out arrived);
                    if (arrived) { orderProp.PickUp(); Player.Carrying = orderProp; CancelOrder(); }
                    return m;
                }
                case ClickOrder.Crate:
                {
                    if (orderCrate == null || orderCrate.Opened) { CancelOrder(); return Vector3.zero; }
                    var m = GoTo(orderCrate.Pos, PetCrate.Reach - 0.45f, dt, out arrived);
                    return m;   // 走到後由 Interact 自動開（等同按住 E）
                }
                case ClickOrder.Revive:
                {
                    if (Pet.Mode != PetMode.Downed) { CancelOrder(); return Vector3.zero; }
                    var m = GoTo(Pet.transform.position, ReviveReach - 0.5f, dt, out arrived);
                    if (arrived) { RevivePet(); CancelOrder(); }
                    return m;
                }
            }
            return Vector3.zero;
        }

        private void RevivePet()
        {
            Pet.Revive();
            Popup(PetCompanion.Name + "站起來了！", Pet.transform.position + Vector3.up * 1.2f, new Color(0.6f, 1f, 0.6f), 1.1f);
        }

        private void UpdateMoveMarker()
        {
            if (moveMarker == null)
            {
                moveMarker = PetRoom.Part(transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.7f, 0.01f, 0.7f), PetRoom.Mat("MoveMarker", new Color(0.55f, 1f, 0.75f))).transform;
            }
            bool show = Order == ClickOrder.Move || Order == ClickOrder.Pick || Order == ClickOrder.Crate;
            moveMarker.gameObject.SetActive(show);
            if (show)
            {
                moveMarker.position = new Vector3(OrderPoint.x, PetPhys.GroundY(OrderPoint) + 0.03f, OrderPoint.z);
                float s = 0.6f + 0.15f * Mathf.Sin(Clock * 10f);
                moveMarker.localScale = new Vector3(s, 0.01f, s);
            }
        }
    }
}
