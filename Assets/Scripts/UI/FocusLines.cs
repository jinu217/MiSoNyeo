using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>켜져 있는 동안 화면 가장자리에서 중앙으로 모이는 집중선을 그린다.</summary>
    public class FocusLines : MonoBehaviour
    {
        [SerializeField] MeshFilter target;
        [SerializeField] Color color = new(0, 0, 0, 0.5f);
        [SerializeField] int count = 56;
        [Tooltip("화면 모서리보다 멀어야 한다.")]
        [SerializeField] float outerRadius = 14f;
        [SerializeField] float minInnerRadius = 5.8f;
        [SerializeField] float maxInnerRadius = 9.3f;
        [Tooltip("선 하나의 최대 굵기(도)")]
        [SerializeField] float maxAngle = 2.2f;
        [Tooltip("모양이 바뀌는 간격(초)")]
        [SerializeField] float interval = 0.07f;

        /// <summary>1이면 원래 진하기, 0이면 보이지 않는다.</summary>
        public float Strength { get; set; } = 1;

        Mesh mesh;
        float nextTime;

        void Awake() => target.sharedMesh = mesh = new Mesh();

        void OnDestroy() => Destroy(mesh);

        void OnEnable() => nextTime = 0;

        void Update()
        {
            if (Time.time < nextTime) return;

            nextTime = Time.time + interval;
            var vertices = new Vector3[count * 3];
            var colors = new Color[count * 3];
            var triangles = new int[count * 3];
            for (var i = 0; i < count; i++)
            {
                var angle = (i + Random.value) * 360 / count;
                var width = Random.Range(maxAngle / 4, maxAngle);
                vertices[i * 3] = Point(angle, Random.Range(minInnerRadius, maxInnerRadius));
                vertices[i * 3 + 1] = Point(angle - width / 2, outerRadius);
                vertices[i * 3 + 2] = Point(angle + width / 2, outerRadius);
            }
            for (var i = 0; i < triangles.Length; i++)
            {
                triangles[i] = i;
                colors[i] = new Color(color.r, color.g, color.b, color.a * Strength);
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
        }

        static Vector3 Point(float angle, float radius) => Quaternion.Euler(0, 0, angle) * Vector3.right * radius;
    }
}
