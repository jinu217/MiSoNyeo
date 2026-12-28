using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MiSoNyeo.Tests
{
    public class TutorialTests
    {
        BattleConfig config;
        Tutorial tutorial;

        [SetUp]
        public void SetUp()
        {
            config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Data/BattleConfig.asset");
            tutorial = new Tutorial(config);
        }

        void AssertState(int motherHp, Expression? expression)
        {
            Assert.That((tutorial.Battle.PlayerHp, tutorial.Battle.EnemyHp), Is.EqualTo((6, motherHp)));
            Assert.That(tutorial.IsWon, Is.EqualTo(motherHp == 0));
            if (expression.HasValue) Assert.That(tutorial.Step.expression, Is.EqualTo(expression.Value));
        }

        void AssertRejected(Expression player, Outcome expected)
        {
            var motherHp = tutorial.Battle.EnemyHp;
            var expression = tutorial.Step.expression;

            var turn = tutorial.PlayTurn(player);

            Assert.That((turn.player, turn.enemy, turn.outcome), Is.EqualTo((player, expression, expected)));
            AssertState(motherHp, expression);
        }

        [TestCase(Expression.Smile, Expression.Sneer)]
        [TestCase(Expression.Smile, Expression.Cry)]
        [TestCase(Expression.Neutral, Expression.Sneer)]
        [TestCase(Expression.Neutral, Expression.Cry)]
        public void CorrectExpressions_WinInTwoTurnsWithoutDamage(Expression first, Expression second)
        {
            AssertState(2, Expression.Anger);
            var turn = tutorial.PlayTurn(first);
            Assert.That((turn.enemy, turn.outcome), Is.EqualTo((Expression.Anger, Outcome.Win)));

            AssertState(1, Expression.Neutral);
            turn = tutorial.PlayTurn(second);
            Assert.That((turn.enemy, turn.outcome), Is.EqualTo((Expression.Neutral, Outcome.Win)));

            AssertState(0, null);
        }

        // 주인공 체력보다 많이 틀려도 지지 않고 같은 단계에 머문다.
        [Test]
        public void WrongExpressions_NeverChangeAnything()
        {
            for (var i = 0; i < 4; i++)
            {
                AssertRejected(Expression.Sneer, Outcome.Lose);
                AssertRejected(Expression.Cry, Outcome.Lose);
                AssertRejected(Expression.Anger, Outcome.Draw);
            }
            tutorial.PlayTurn(Expression.Smile);
            for (var i = 0; i < 4; i++)
            {
                AssertRejected(Expression.Smile, Outcome.Lose);
                AssertRejected(Expression.Anger, Outcome.Lose);
                AssertRejected(Expression.Neutral, Outcome.Draw);
            }
        }

        [Test]
        public void Data_MatchesDesign()
        {
            var data = config.tutorial;
            Assert.That((data.displayName, data.maxHp), Is.EqualTo(("어머니", 2)));
            Assert.That(config.stages.Contains(data), Is.False);
            Assert.That(data.steps.Select(s => (s.expression, s.highlightChart)), Is.EqualTo(new[] { (Expression.Anger, false), (Expression.Neutral, true) }));
            Assert.That(data.narration, Is.EqualTo(new[]
            {
                "미소녀란 무엇인가.",
                "단지 아름다운 얼굴을 가진 자인가?",
                "아니다.",
                "어떠한 도발에도 자신의 표정을 지켜내고, 단 한 번의 표정으로 상대의\n기세를 무너뜨리는 자.",
                "그 아름다움의 정점에 오르려는 소녀들이 모인 곳.",
                "그것이 바로 천하제일미 대회다.",
            }));
            Assert.That(new[] { data.correctLine, data.wrongLine, data.drawLine }, Is.EqualTo(new[]
            {
                "흠. 기본은 알고 있구나.",
                "그 표정을 왜 선택했니? 상성표를 다시 보렴.",
                "같은 표정이잖니. 다시.",
            }));
        }

        [Test]
        public void Dialogues_MatchDesign()
        {
            var data = config.tutorial;
            var scenes = new[] { data.beforeBattle, data.steps[0].lines, data.steps[1].lines, data.afterBattle };

            Assert.That(scenes.Select(s => s.Select(l => (l.isPlayer ? "주인공: " : "어머니: ") + l.text).ToArray()), Is.EqualTo(new[]
            {
                new[]
                {
                    "어머니: 천하제일미에 출전하겠다고? 지금 네 실력으로?",
                    "주인공: 왜요? 못 할 것 같아요?",
                    "어머니: 말대꾸하는 실력은 이미 천하제일이구나. 어디, 실력도 그런지 보자꾸나.",
                    "주인공: …후회하지 마세요.",
                },
                new[]
                {
                    "어머니: 표정은 다섯 가지. 우하단에서 네가 지을 표정을 선택하렴.",
                    "주인공: 그 정도는 저도 알아요.",
                    "어머니: 안다는 아이가 선택도 안 하고 있니?",
                    "어머니: 이번에는 분노란다. 상성표를 확인하렴.",
                },
                new[]
                {
                    "어머니: 아무 표정이나 지어서는 이길 수 없어. 상성표를 보렴.",
                    "주인공: 알고 있다니까요.",
                    "어머니: 그럼 직접 보여주도록 해.",
                    "어머니: 이번에는 무표정이다. 이번에도 제대로 골라 보렴.",
                },
                new[]
                {
                    "어머니: 그럭저럭 봐줄 만하구나.",
                    "주인공: 제가 이겼는데 그게 끝이에요?",
                    "어머니: 고작 연습 대결 한 번 이기고 기고만장해지기는.",
                    "주인공: 두고 보세요. 제가 꼭 천하제일미가 될 테니까.",
                    "어머니: 그래. 이왕 나가는 거, 지고 돌아올 생각은 하지 말렴.",
                },
            }));
        }
    }
}
