using NUnit.Framework;
using static MiSoNyeo.Expression;

namespace MiSoNyeo.Tests
{
    public class ExpressionJudgeTests
    {
        // expected: 상대가 미소, 분노, 냉소, 울상, 무표정일 때의 결과 (W 승리, L 패배, D 무승부)
        [TestCase("미소", new[] { Anger, Sneer }, new[] { Cry, Neutral }, "DWWLL")]
        [TestCase("분노", new[] { Sneer, Cry }, new[] { Smile, Neutral }, "LDWWL")]
        [TestCase("냉소", new[] { Cry, Neutral }, new[] { Smile, Anger }, "LLDWW")]
        [TestCase("울상", new[] { Smile, Neutral }, new[] { Anger, Sneer }, "WLLDW")]
        [TestCase("무표정", new[] { Smile, Anger }, new[] { Sneer, Cry }, "WWLLD")]
        [TestCase("광소", new[] { Anger, Neutral }, new[] { Smile, Cry }, "LWDLW")]
        [TestCase("격노", new[] { Smile, Sneer }, new[] { Cry, Neutral }, "WDWLL")]
        [TestCase("조소", new[] { Sneer, Cry }, new[] { Anger, Neutral }, "DLWWL")]
        [TestCase("절망", new[] { Smile, Cry }, new[] { Anger, Sneer }, "WLLWD")]
        [TestCase("군림", new[] { Anger, Neutral }, new[] { Smile, Sneer }, "LWLDW")]
        public void Judge_MatchesDesignTable(string name, Expression[] winsAgainst, Expression[] losesTo, string expected)
        {
            var matchup = new Matchup { winsAgainst = winsAgainst, losesTo = losesTo };

            for (var i = 0; i < expected.Length; i++)
            {
                var opponent = (Expression)i;
                var outcome = expected[i] == 'W' ? Outcome.Win : expected[i] == 'L' ? Outcome.Lose : Outcome.Draw;
                Assert.That(ExpressionJudge.Judge(matchup, opponent), Is.EqualTo(outcome), $"{name} vs {opponent}");
            }
        }
    }
}
