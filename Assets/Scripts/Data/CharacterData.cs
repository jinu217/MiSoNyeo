using UnityEngine;

namespace MiSoNyeo
{
    [CreateAssetMenu(menuName = "MiSoNyeo/Character")]
    public class CharacterData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int maxHp = 1;

        [Tooltip("기본 대치 화면. 적은 상반신, 주인공은 뒷모습")]
        public Sprite standingSprite;

        [Tooltip("미소, 분노, 냉소, 울상, 무표정 순서")]
        public Sprite[] expressionSprites = new Sprite[5];

        public string uniqueExpressionName;
        public Sprite uniqueExpressionSprite;
        [Tooltip("패배 전용 표정")] public Sprite defeatSprite;

        [Tooltip("고유 표정을 처음 발동할 때의 대사")]
        [TextArea] public string uniqueExpressionLine;

        [Header("상황별 대사")]
        [TextArea] public string startLine;
        [TextArea] public string halfHpLine;
        [TextArea] public string winLine;
        [TextArea] public string loseLine;

        [Header("음성 (비어 있으면 소리 없이 넘어간다)")]
        public AudioClip startVoice;
        [Tooltip("일반 턴에서 이겼을 때")] public AudioClip turnWinVoice;
        [Tooltip("일반 턴에서 맞았을 때")] public AudioClip hitVoice;
        public AudioClip uniqueExpressionVoice;
        public AudioClip defeatVoice;

        [Header("주인공만 쓰는 음성")]
        [Tooltip("일반 턴에서 표정을 공개할 때")] public AudioClip revealVoice;
        public AudioClip counterSuccessVoice;
        public AudioClip counterFailVoice;
    }
}
