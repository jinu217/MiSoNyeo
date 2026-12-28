using UnityEngine;

namespace MiSoNyeo
{
    [CreateAssetMenu(menuName = "MiSoNyeo/Character")]
    public class CharacterData : ScriptableObject
    {
        public string displayName;
        [Min(1)] public int maxHp = 1;

        [Tooltip("미소, 분노, 냉소, 울상, 무표정 순서")]
        public Sprite[] expressionSprites = new Sprite[5];

        public string uniqueExpressionName;
        public Sprite uniqueExpressionSprite;
    }
}
