using UnityEngine;

namespace MiSoNyeo
{
    // 에셋에 숫자로 저장되므로 값을 바꾸지 않는다.
    public enum AiTendency
    {
        None = 0,
        RepeatAfterWin = 1,        // 이기면 직전 표정 반복
        ChangeAfterLoss = 2,       // 지면 직전 표정 제외
        CounterLastExpression = 3, // 플레이어 직전 표정을 카운터
        AvoidRecentLosses = 4,     // 최근 3턴에 진 표정 제외
        CounterHabit = 5,          // 플레이어가 2연속 낸 표정, 아니면 최다 표정을 카운터
    }

    [CreateAssetMenu(menuName = "MiSoNyeo/Enemy")]
    public class EnemyData : CharacterData
    {
        [Tooltip("대결 장소 배경")]
        public Sprite background;

        [Header("전투 전후 대화 장면")]
        public DialogueLine[] beforeBattle;
        public DialogueLine[] afterBattle;

        [Header("적만 쓰는 음성")]
        public AudioClip beforeBattleVoice;
        public AudioClip halfHpVoice;
        public AudioClip afterBattleVoice;

        [Header("필살기 대결을 반복할 때의 대사")]
        [TextArea] public string finisherDrawLine;
        [Tooltip("주인공이 카운터에 실패하고 살아남았을 때. 카운터 표정의 단서를 준다.")]
        [TextArea] public string finisherFailLine;

        [Tooltip("고유 표정 기준. Loses To가 플레이어의 카운터 표정이다.")]
        public Matchup uniqueMatchup;

        public AiTendency tendency;

        [Tooltip("경향을 적용할 확률. 적용하지 않으면 균등 무작위로 고른다.")]
        [Range(0f, 1f)] public float tendencyChance;
    }
}
