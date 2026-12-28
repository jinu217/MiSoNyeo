using UnityEngine;

namespace MiSoNyeo
{
    [CreateAssetMenu(menuName = "MiSoNyeo/Battle Config")]
    public class BattleConfig : ScriptableObject
    {
        [Tooltip("미소, 분노, 냉소, 울상, 무표정 순서")]
        public Matchup[] basicMatchups = new Matchup[5];

        [Min(1)] public int normalDamage = 1;
        [Min(1)] public int uniqueDamage = 2;

        public CharacterData player;

        [Tooltip("본선 전에 한 번 하는 어머니와의 연습 대결")]
        public TutorialData tutorial;

        [Tooltip("진행 순서")]
        public EnemyData[] stages;
    }
}
