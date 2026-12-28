using System.Collections.Generic;
using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>화면을 채운 이미지를 유리처럼 금 가게 하고 여러 조각으로 깨뜨린다. 시간은 부르는 쪽이 정한다.</summary>
    public class GlassShatter : MonoBehaviour
    {
        // 바깥 고리의 끝은 화면 테두리다.
        static readonly float[] RingRadius = { 0.14f, 0.38f, 0.68f, 1 };
        const float RadiusJitter = 0.1f;

        [Tooltip("조각과 금에 함께 쓴다.")]
        [SerializeField] Material material;
        [SerializeField] Color crackColor = new(0.9f, 0.97f, 1, 0.65f);
        [SerializeField] float crackWidth = 0.023f;
        [SerializeField] float minSpeed = 15f;
        [SerializeField] float maxSpeed = 24f;
        [SerializeField] float gravity = 10f;
        [Tooltip("초당 최대 회전 각도")]
        [SerializeField] float maxSpin = 320f;

        readonly List<Shard> shards = new();

        class Shard
        {
            public Transform transform;
            public Mesh mesh;
            public MeshRenderer renderer;
            public LineRenderer crack;
            public float crackAt;
            public Vector3 center;
            public Vector3 velocity;
            public Vector3 spin;
        }

        void OnDestroy()
        {
            foreach (var shard in shards) Destroy(shard.mesh);
        }

        /// <summary>금이 가기 전 상태로 만든다. image는 화면 중앙에서 size만큼을 채우고 있어야 한다.</summary>
        public void Build(SpriteRenderer image, Vector2 size)
        {
            var impact = Vector2.Scale(size, new Vector2(Random.Range(-0.08f, 0.08f), Random.Range(-0.08f, 0.08f)));
            var edge = EdgePoints(size);
            var count = edge.Count;
            while (shards.Count < count * RingRadius.Length) shards.Add(CreateShard());

            var texture = new MaterialPropertyBlock();
            texture.SetTexture("_MainTex", image.sprite.texture);
            var inner = new Vector2[count];
            for (var k = 0; k < count; k++) inner[k] = impact;

            for (var ring = 0; ring < RingRadius.Length; ring++)
            {
                var outer = new Vector2[count];
                for (var k = 0; k < count; k++)
                {
                    var jitter = ring == RingRadius.Length - 1 ? 0 : Random.Range(-RadiusJitter, RadiusJitter);
                    outer[k] = Vector2.Lerp(impact, edge[k], RingRadius[ring] + jitter);
                }
                for (var k = 0; k < count; k++)
                {
                    var next = (k + 1) % count;
                    var shard = shards[ring * count + k];
                    SetShape(shard, image, new[] { inner[k], outer[k], outer[next], inner[next] });
                    shard.renderer.SetPropertyBlock(texture);
                    shard.renderer.enabled = false;
                    shard.crack.enabled = false;
                    // 충격점에서 바깥으로 퍼진다.
                    shard.crackAt = (ring + Random.value) / RingRadius.Length;
                    var direction = (Vector2)shard.center - impact;
                    shard.velocity = direction.normalized * Random.Range(minSpeed, maxSpeed);
                    shard.spin = Random.insideUnitSphere * maxSpin;
                }
                inner = outer;
            }
        }

        /// <summary>0에서 1까지 금이 퍼진다.</summary>
        public void Crack(float t)
        {
            foreach (var shard in shards) shard.crack.enabled = shard.crackAt <= t;
        }

        /// <summary>깨진 뒤 지난 시간에 맞춰 조각을 옮긴다.</summary>
        public void Fly(float seconds)
        {
            foreach (var shard in shards)
            {
                shard.renderer.enabled = true;
                shard.transform.localPosition = shard.center + shard.velocity * seconds + Vector3.down * (gravity * seconds * seconds / 2);
                shard.transform.localRotation = Quaternion.Euler(shard.spin * seconds);
            }
        }

        // 네 모서리를 포함해 테두리를 한 바퀴 도는 점. 모서리가 있어야 조각이 화면을 빈틈없이 채운다.
        static List<Vector2> EdgePoints(Vector2 size)
        {
            var half = size / 2;
            var corners = new[] { new Vector2(-half.x, -half.y), new Vector2(-half.x, half.y), new Vector2(half.x, half.y), new Vector2(half.x, -half.y) };
            var points = new List<Vector2>();
            for (var side = 0; side < 4; side++)
            {
                // 세로 변은 2조각, 가로 변은 4조각으로 나눈다.
                var pieces = side % 2 == 0 ? 2 : 4;
                points.Add(corners[side]);
                for (var i = 1; i < pieces; i++)
                    points.Add(Vector2.Lerp(corners[side], corners[(side + 1) % 4], (i + Random.Range(-0.3f, 0.3f)) / pieces));
            }
            return points;
        }

        Shard CreateShard()
        {
            var shard = new Shard { mesh = new Mesh(), transform = new GameObject("Shard").transform };
            shard.transform.SetParent(transform, false);
            shard.transform.gameObject.AddComponent<MeshFilter>().sharedMesh = shard.mesh;
            shard.renderer = shard.transform.gameObject.AddComponent<MeshRenderer>();
            shard.renderer.sharedMaterial = material;

            // 렌더러는 오브젝트마다 하나씩만 둘 수 있다.
            var crack = new GameObject("Crack");
            crack.transform.SetParent(shard.transform, false);
            shard.crack = crack.AddComponent<LineRenderer>();
            shard.crack.sharedMaterial = material;
            shard.crack.useWorldSpace = false;
            shard.crack.loop = true;
            shard.crack.widthMultiplier = crackWidth;
            shard.crack.startColor = shard.crack.endColor = crackColor;
            shard.crack.sortingOrder = 1;
            return shard;
        }

        static void SetShape(Shard shard, SpriteRenderer image, Vector2[] corners)
        {
            var sprite = image.sprite;
            var textureSize = new Vector2(sprite.texture.width, sprite.texture.height);
            var center = (corners[0] + corners[1] + corners[2] + corners[3]) / 4;
            var vertices = new Vector3[4];
            var uv = new Vector2[4];
            for (var i = 0; i < 4; i++)
            {
                vertices[i] = corners[i] - center;
                var pixel = (corners[i] - (Vector2)image.transform.localPosition) / (Vector2)image.transform.localScale * sprite.pixelsPerUnit + sprite.pivot + sprite.rect.position;
                uv[i] = pixel / textureSize;
            }

            shard.center = center;
            shard.transform.localPosition = center;
            shard.transform.localRotation = Quaternion.identity;
            shard.mesh.Clear();
            shard.mesh.vertices = vertices;
            shard.mesh.uv = uv;
            shard.mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            shard.mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            shard.crack.positionCount = 4;
            shard.crack.SetPositions(vertices);
        }
    }
}
