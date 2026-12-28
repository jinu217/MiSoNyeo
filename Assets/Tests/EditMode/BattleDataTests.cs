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
        public void SituationLines_MatchDesign()
        {
            Assert.That(config.stages.Prepend(config.player).Select(c => new[] { c.startLine, c.halfHpLine, c.winLine, c.loseLine }), Is.EqualTo(new[]
            {
                new[] { "쓸데없는 말은 됐어. 시작하지.", "…방심했군.", "예상대로네.", "…판단을 잘못했어." },
                new[] { "표정 대결? 재밌겠다! 잘 부탁해!", "어라? 나 질지도 모르겠네!", "앗, 내가 이겼다!", "에에… 벌써 끝이야?" },
                new[] { "뭘 쳐다봐? 자신 있냐?", "이 자식이… 아직 안 끝났어!", "거봐. 상대가 안 되잖아.", "…씨, 한 번만 더 해." },
                new[] { "어머, 우리 아가. 언니랑 놀고 싶었어?", "어머나… 예쁘게 봐줬더니 버릇이 없어졌네?", "착하지? 다음부터는 자기 분수를 아는 거야.", "후후… 다 큰 줄 알았더니, 나도 아직 멀었네." },
                new[] { "저기… 꼭 싸워야 하는 거야?", "나… 조금 무서워졌어.", "내가… 이긴 거야?", "역시 나는 안 되는구나…" },
                new[] { "자, 마지막 무대를 시작해 볼까?", "훌륭해. 이제야 즐거워지는군.", "아직 네게는 무대가 좁군.", "…완벽한 막내림이군." },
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
