using System;
using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>대화 장면의 대사 한 줄. 적 또는 주인공이 말한다.</summary>
    [Serializable]
    public struct DialogueLine
    {
        [Tooltip("켜져 있으면 주인공, 꺼져 있으면 적의 대사")]
        public bool isPlayer;
        [TextArea] public string text;
    }
}
