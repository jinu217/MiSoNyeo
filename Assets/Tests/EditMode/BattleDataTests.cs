using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MiSoNyeo.Tests
{
    public class BattleDataTests
    {
        BattleConfig config;

        [SetUp]
        public void SetUp() => config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Data/BattleConfig.asset");

        [Test]
        public void Player_MatchesDesign()
        {
            Assert.That(config.player.maxHp, Is.EqualTo(6));
            Assert.That(config.player.uniqueExpressionName, Is.EqualTo("경멸"));
        }

        [Test]
        public void Damage_MatchesDesign()
        {
            Assert.That(config.normalDamage, Is.EqualTo(1));
            Assert.That(config.uniqueDamage, Is.EqualTo(2));
        }

        // 결과 문자열: 상대가 미소, 분노, 냉소, 울상, 무표정일 때 (W 승리, L 패배, D 무승부)
        [Test]
        public void BasicMatchups_MatchDesign()
        {
            Assert.That(config.basicMatchups.Select(Results),
                Is.EqualTo(new[] { "DWWLL", "LDWWL", "LLDWW", "WLLDW", "WWLLD" }));
        }

        [Test]
        public void Stages_MatchDesign()
        {
            Assert.That(config.stages.Select(e => $"{e.uniqueExpressionName} {e.maxHp} {Results(e.uniqueMatchup)}"),
                Is.EqualTo(new[] { "광소 3 LWDLW", "격노 4 WDWLL", "조소 4 DLWWL", "절망 5 WLLWD", "군림 6 LWLDW" }));
        }

        [Test]
        public void UniqueExpressionLines_MatchDesign()
        {
            Assert.That(config.stages.Append(config.player).Select(c => c.uniqueExpressionLine), Is.EqualTo(new[]
            {
                "아하하하! 웃어봐! 아니면 울기라도 하던가!",
                "울든 입을 다물든 상관없어!",
                "아가, 화라도 내보렴. 아니면 그 무뚝뚝한 얼굴로 끝까지 버텨보겠니?",
                "차라리 화를 내든가… 비웃기라도 해줘.",
                "미소와 비웃음, 그 뒤에 숨겨진 네 오만함을 보여봐.",
                "…시시하네.",
            }));
        }

        [Test]
        public void Tendencies_MatchDesign()
        {
            Assert.That(config.stages.Select(e => (e.tendency, e.tendencyChance)), Is.EqualTo(new[]
            {
                (AiTendency.RepeatAfterWin, 0.5f),
                (AiTendency.ChangeAfterLoss, 0.6f),
                (AiTendency.CounterLastExpression, 0.65f),
                (AiTendency.AvoidRecentLosses, 0.7f),
                (AiTendency.CounterHabit, 0.75f),
            }));
        }

        static string Results(Matchup matchup) =>
            string.Concat(Enumerable.Range(0, 5).Select(i => "LDW"[(int)ExpressionJudge.Judge(matchup, (Expression)i)]));
    }
}
