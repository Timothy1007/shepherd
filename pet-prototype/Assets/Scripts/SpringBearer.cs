using UnityEngine;

namespace PetProto
{
    public sealed class SpringBearer : MonoBehaviour
    {
        const float Size = .97f;
        static readonly Quaternion Facing = Quaternion.Euler(0, 225, 0);

        public static void Spawn(Transform map)
        {
            // Leave the sandstone outcrop and the driftwood sightline clear of the folded legs.
            var bed = PetRedEarth.OnGround(new Vector3(24.25f, 0, -5.65f), -.035f);
            var animal = PetCozy.Spawn("SpringBearer", map, bed, Size, Facing.eulerAngles.y);
            if (!animal) return;
            animal.gameObject.AddComponent<SpringBearer>();

            // Keep the folded legs solid without blocking the open space below the crown.
            void Body(float x, float z, float radius, float height)
            {
                var p = bed + Facing * new Vector3(-x, 0, -z) * Size;
                PetArt.SolidCylinder(map, "SpringBearerBody", p, radius * Size, height * Size);
            }
            Body(-1.88f, 0, 1.16f, 2.3f);
            Body(-.22f, 0, 1.22f, 2.48f);
            Body(1.02f, -.53f, .65f, 1.52f);
            Body(1.02f, .53f, .65f, 1.52f);
            Body(1.94f, 0, .46f, 1.54f);
            Body(2.55f, -.14f, .30f, .87f);
        }

        void Update()
        {
            // The ground pivot keeps the paws still during a slow exhale.
            float cycle = Time.time * (2 * Mathf.PI / 6.8f);
            float breath = Mathf.Sin(cycle) - .19f * Mathf.Sin(2 * cycle);
            transform.localScale = new Vector3(1, 1 + .018f * breath, 1) * Size;
        }
    }
}
