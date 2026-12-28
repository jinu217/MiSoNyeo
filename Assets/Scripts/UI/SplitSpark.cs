using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>켜져 있는 동안 분할선을 따라 지지직거리는 전기 스파크. 색이 다른 선을 어긋나게 겹쳐 색 분리를 표현한다.</summary>
    public class SplitSpark : MonoBehaviour
    {
        const int PointCount = 28;

        [Tooltip("왼쪽으로 어긋난 색, 가운데, 오른쪽으로 어긋난 색 순서")]
        [SerializeField] LineRenderer[] lines;
        [SerializeField] float height = 11f;
        [SerializeField] float width = 0.2f;
        [SerializeField] float separation = 0.06f;
        [SerializeField] float noise = 0.045f;
        [Tooltip("모양이 바뀌는 간격(초)")]
        [SerializeField] float interval = 0.05f;

        readonly float[] shape = new float[PointCount];
        float nextTime;

        void OnEnable() => nextTime = 0;

        void Update()
        {
            if (Time.time < nextTime) return;

            nextTime = Time.time + interval;
            for (var i = 0; i < PointCount; i++) shape[i] = Random.Range(-width, width);
            for (var l = 0; l < lines.Length; l++)
            {
                lines[l].positionCount = PointCount;
                for (var i = 0; i < PointCount; i++)
                    lines[l].SetPosition(i, new Vector3(
                        shape[i] + (l - 1) * separation + Random.Range(-noise, noise),
                        height * ((float)i / (PointCount - 1) - 0.5f)));
            }
        }
    }
}
