using System;

namespace MiSoNyeo
{
    public enum Outcome
    {
        Lose,
        Draw,
        Win,
    }

    public static class ExpressionJudge
    {
        /// <summary>상성 주인 기준의 결과. 고유 표정 상성을 넘기면 Lose가 플레이어의 카운터 성공이다.</summary>
        public static Outcome Judge(Matchup matchup, Expression opponent)
        {
            if (Array.IndexOf(matchup.winsAgainst, opponent) >= 0) return Outcome.Win;
            if (Array.IndexOf(matchup.losesTo, opponent) >= 0) return Outcome.Lose;
            return Outcome.Draw;
        }
    }
}
