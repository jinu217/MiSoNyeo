using UnityEngine;

namespace MiSoNyeo
{
    [CreateAssetMenu(menuName = "MiSoNyeo/Enemy")]
    public class EnemyData : CharacterData
    {
        [Tooltip("고유 표정 기준. Loses To가 플레이어의 카운터 표정이다.")]
        public Matchup uniqueMatchup;
    }
}
