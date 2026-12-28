using System;

namespace MiSoNyeo
{
    /// <summary>표정 하나의 상성. 어느 쪽에도 없는 표정과는 무승부다.</summary>
    [Serializable]
    public struct Matchup
    {
        public Expression[] winsAgainst;
        public Expression[] losesTo;
    }
}
