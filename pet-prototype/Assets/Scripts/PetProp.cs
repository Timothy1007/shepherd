using UnityEngine;

namespace PetProto
{
    public enum PropKind { Rock, Barrel }
    public enum PropState { Ground, Carried, Flying, Gone }

    /// <summary>
    /// 可以撿起來丟的東西。石頭：丟中＝暈（破綻），掉在地上可以再撿。桶子：碰到東西就爆炸，範圍傷害＋暈，每波結束會補回來。
    /// </summary>
    public sealed class PetProp : MonoBehaviour
    {
        public const float RockDamage = 6f, RockStun = 2f;
        public const float BarrelDamage = 25f, BarrelStun = 2.5f, BarrelRadius = 3.5f;
        public const float ThrowSpeed = 16f, Gravity = 22f;

        public PropKind Kind { get; private set; }
        public PropState State { get; private set; }
        public PetGame Game { get; private set; }
        public Vector3 Home { get; private set; }
        public Vector3 Velocity;
        public int Hits { get; private set; }

        /// <summary>飛行時的碰撞半徑。</summary>
        public float Radius => Kind == PropKind.Rock ? 0.22f : 0.4f;
        /// <summary>放在地上時中心離地多高。</summary>
        private float RestHeight => Kind == PropKind.Rock ? 0.22f : 0.45f;
        private float flyT;

        public static PetProp Create(PetGame game, PropKind kind, Vector3 groundPos)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(game.transform, false);
            var p = go.AddComponent<PetProp>();
            p.Game = game; p.Kind = kind;
            Transform model = kind == PropKind.Rock
                ? (PetCozy.Spawn("CozyRock2", go.transform, Vector3.zero, 0.85f, Random.Range(0f, 360f))
                   ?? PetArt.Spawn("Env/rock_single_C", go.transform, Vector3.zero, 2.4f, Random.Range(0f, 360f)))
                : PetArt.Spawn("Env/barrel", go.transform, Vector3.zero, 4.2f, Random.Range(0f, 360f));
            if (model != null)
            {
                model.localPosition = new Vector3(0f, kind == PropKind.Rock ? -0.2f : -0.45f, 0f);
                if (kind == PropKind.Rock && model.name.StartsWith("Cozy"))
                {
                    // 拿起來會閃白：自己一份材質。
                    var mat = PetCozy.NewMaterial("CozyRockProp");
                    foreach (var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                }
                if (kind == PropKind.Barrel)
                {
                    // 會爆炸的桶子：染紅＋一圈黃色警示帶。
                    PetArt.MakeMaterialsUnique(model.gameObject, new Color(1f, 0.5f, 0.38f));
                    PetRoom.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.86f, 0.05f, 0.86f), PetArt.Glow("BarrelBand", new Color(1f, 0.8f, 0.15f), 0.6f));
                }
            }
            else if (kind == PropKind.Rock)
            {
                var m = PetRoom.Mat("Rock", new Color(0.62f, 0.62f, 0.66f));
                PetRoom.Part(go.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.5f, 0.4f, 0.46f), m);
            }
            else
            {
                var m = PetRoom.Mat("Barrel", new Color(0.85f, 0.35f, 0.15f));
                var band = PetRoom.Mat("BarrelBand", new Color(1f, 0.85f, 0.2f));
                PetRoom.Part(go.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.65f, 0.45f, 0.65f), m);
                PetRoom.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.67f, 0.06f, 0.67f), band);
                PetRoom.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.12f, 0f), new Vector3(0.67f, 0.06f, 0.67f), band);
            }            p.Home = groundPos;
            p.Land(groundPos);
            return p;
        }

        public void PickUp() { State = PropState.Carried; transform.rotation = Quaternion.identity; }

        public void Drop(Vector3 near) => Land(near);

        /// <summary>丟向目標點（拋物線，固定水平速度）。</summary>
        public void Throw(Vector3 target)
        {
            var from = transform.position;
            var d = target - from;
            var flat = new Vector3(d.x, 0f, d.z);
            float t = Mathf.Clamp(flat.magnitude / ThrowSpeed, 0.15f, 1.2f);
            Velocity = flat / t + Vector3.up * ((d.y + 0.5f * Gravity * t * t) / t);
            State = PropState.Flying;
            flyT = 0f;
        }

        public void Respawn()
        {
            gameObject.SetActive(true);
            Land(Home);
        }

        public void Step(float dt)
        {
            if (State == PropState.Carried)
            {
                transform.position = Game.Player.transform.position + Vector3.up * (2.0f + RestHeight);
                return;
            }
            if (State != PropState.Flying) return;

            flyT += dt;
            Velocity.y -= Gravity * dt;
            var pos = transform.position;
            var step = Velocity * dt;
            var next = pos + step;
            foreach (var e in Game.Enemies)
            {
                if (!e.Active) continue;
                var ep = e.transform.position;
                if (PetPhys.FlatDist(next, ep) < 0.85f + Radius && next.y < ep.y + 1.9f && next.y > ep.y - 0.3f)
                {
                    HitEnemy(e, next);
                    return;
                }
            }
            if (flyT > 0.05f && PetPhys.SphereCast(pos, Radius, step, out var hit))
            {
                if (Kind == PropKind.Barrel) Explode(hit.point);
                else Land(hit.point - step.normalized * 0.35f);
                return;
            }
            if (next.y - Radius <= PetPhys.GroundY(next) || flyT > 3f)
            {
                if (Kind == PropKind.Barrel) Explode(next);
                else Land(next);
                return;
            }
            transform.position = next;
            transform.Rotate(new Vector3(400f, 130f, 0f) * dt, Space.Self);
        }

        private void HitEnemy(PetEnemy e, Vector3 at)
        {
            Hits++;
            if (Kind == PropKind.Barrel) { Explode(at); return; }
            e.Hurt(RockDamage, at);
            e.Stun(RockStun);
            Game.Popup("暈！", e.transform.position + Vector3.up * 2.2f, new Color(1f, 0.9f, 0.3f), 1.1f);
            var back = PetPhys.Flat(-Velocity);
            Land(e.transform.position + (back.sqrMagnitude > 1e-4f ? back.normalized : Vector3.back) * 1.1f);
        }

        private void Explode(Vector3 at)
        {
            foreach (var e in Game.Enemies)
            {
                if (!e.Active) continue;
                if (PetPhys.FlatDist(e.transform.position, at) > BarrelRadius) continue;
                e.Hurt(BarrelDamage, at);
                e.Stun(BarrelStun);
            }
            Game.Boom(at, BarrelRadius);
            State = PropState.Gone;
            gameObject.SetActive(false);
        }

        private void Land(Vector3 p)
        {
            State = PropState.Ground;
            Velocity = Vector3.zero;
            float gy = PetPhys.GroundY(new Vector3(p.x, Mathf.Max(p.y, 0f) + 0.5f, p.z));
            transform.position = new Vector3(p.x, gy + RestHeight, p.z);
            transform.rotation = Quaternion.identity;
        }
    }
}
