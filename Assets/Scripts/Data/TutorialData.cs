using System;
using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>튜토리얼에서 한 번 이길 때까지의 단계. 어머니의 표정은 고정이다.</summary>
    [Serializable]
    public struct TutorialStep
    {
        public Expression expression;
        [Tooltip("켜져 있으면 상성표, 꺼져 있으면 표정 버튼을 강조한다.")]
        public bool highlightChart;
        public DialogueLine[] lines;
    }

    /// <summary>프롤로그의 어머니와 연습 대결. 본선 스테이지에는 넣지 않는다.</summary>
    [CreateAssetMenu(menuName = "MiSoNyeo/Tutorial")]
    public class TutorialData : EnemyData
    {
        [Header("튜토리얼")]
        [Tooltip("화자 없이 나오는 오프닝 내레이션")]
        [TextArea] public string[] narration;

        [Tooltip("이길 때마다 다음 단계로 간다. 최대 체력만큼 필요하다.")]
        public TutorialStep[] steps;

        [TextArea] public string correctLine;
        [TextArea] public string wrongLine;
        [TextArea] public string drawLine;

        [Tooltip("단계마다 표정을 안내할 때")] public AudioClip guideVoice;
        public AudioClip correctVoice;
        [Tooltip("패배 상성과 무승부")] public AudioClip wrongVoice;
    }
}
