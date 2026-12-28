using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static MiSoNyeo.Expression;
using static MiSoNyeo.Outcome;

namespace MiSoNyeo.Tests
{
    public class EnemyAITests
    {
        const int Draws = 10000;

        EnemyAI ai;
        EnemyData enemy;

        [SetUp]
        public void SetUp()
        {
            ai = new EnemyAI(AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Data/BattleConfig.asset"), new System.Random(1));
            enemy = ScriptableObject.CreateInstance<EnemyData>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(enemy);

        void UseTendency(AiTendency tendency, float chance = 1f)
        {
            enemy.tendency = tendency;
            enemy.tendencyChance = chance;
        }

        // 플레이어는 항상 미소를 낸다. outcome은 플레이어 기준이므로 Lose가 적의 승리다.
        static Turn T(Expression enemy, Outcome outcome) => new(Smile, enemy, outcome);

        // 플레이어 표정만 의미 있는 기록. 적은 연속 제한에 걸리지 않게 번갈아 낸다.
        static Turn[] PlayerHistory(params Expression[] players) =>
            players.Select((p, i) => new Turn(p, i % 2 == 0 ? Smile : Anger, Draw)).ToArray();

        Dictionary<Expression, int> Count(params Turn[] turns) =>
            Enumerable.Range(0, Draws).GroupBy(_ => ai.Choose(enemy, turns)).ToDictionary(g => g.Key, g => g.Count());

        void AssertUniform(Turn[] turns, params Expression[] expected)
        {
            var counts = Count(turns);

            Assert.That(counts.Keys, Is.EquivalentTo(expected));
            Assert.That(counts.Values, Is.All.EqualTo(Draws / expected.Length).Within(250));
        }

        [Test]
        public void FirstTurn_IsUniform([Values] AiTendency tendency)
        {
            UseTendency(tendency);

            AssertUniform(new Turn[0], Smile, Anger, Sneer, Cry, Neutral);
        }

        [Test]
        public void ExpressionUsedTwiceInRow_IsExcluded() =>
            AssertUniform(new[] { T(Cry, Draw), T(Anger, Draw), T(Anger, Draw) }, Smile, Sneer, Cry, Neutral);

        [Test]
        public void ExpressionUsedOnceOrSeparately_IsNotExcluded()
        {
            AssertUniform(new[] { T(Anger, Draw) }, Smile, Anger, Sneer, Cry, Neutral);
            AssertUniform(new[] { T(Anger, Draw), T(Anger, Draw), T(Cry, Draw) }, Smile, Anger, Sneer, Cry, Neutral);
        }

        [Test]
        public void LongBattle_NeverUsesSameExpressionThreeTimesInRow([Values] AiTendency tendency)
        {
            UseTendency(tendency);
            var turns = new List<Turn>();
            for (var i = 0; i < Draws; i++) turns.Add(T(ai.Choose(enemy, turns), Lose));

            Assert.That(Enumerable.Range(2, Draws - 2).Any(i => turns[i].enemy == turns[i - 1].enemy && turns[i].enemy == turns[i - 2].enemy), Is.False);
            Assert.That(Enumerable.Range(1, Draws - 1).Any(i => turns[i].enemy == turns[i - 1].enemy), Is.True, "연속 2회까지는 허용한다");
        }

        [Test]
        public void RepeatAfterWin_RepeatsOnlyAfterWinning()
        {
            UseTendency(AiTendency.RepeatAfterWin);

            AssertUniform(new[] { T(Cry, Lose) }, Cry);
            AssertUniform(new[] { T(Anger, Win) }, Smile, Anger, Sneer, Cry, Neutral);
            AssertUniform(new[] { T(Smile, Draw) }, Smile, Anger, Sneer, Cry, Neutral);
            AssertUniform(new[] { T(Cry, Lose), T(Cry, Lose) }, Smile, Anger, Sneer, Neutral);
        }

        [Test]
        public void ChangeAfterLoss_ExcludesLastExpressionOnlyAfterLosing()
        {
            UseTendency(AiTendency.ChangeAfterLoss);

            AssertUniform(new[] { T(Anger, Win) }, Smile, Sneer, Cry, Neutral);
            AssertUniform(new[] { T(Cry, Lose) }, Smile, Anger, Sneer, Cry, Neutral);
            AssertUniform(new[] { T(Smile, Draw) }, Smile, Anger, Sneer, Cry, Neutral);
        }

        [TestCase(Smile, Cry, Neutral)]
        [TestCase(Anger, Smile, Neutral)]
        [TestCase(Sneer, Smile, Anger)]
        [TestCase(Cry, Anger, Sneer)]
        [TestCase(Neutral, Sneer, Cry)]
        public void CounterTendencies_PickFromTwoCounters(Expression player, Expression counter1, Expression counter2)
        {
            UseTendency(AiTendency.CounterLastExpression);
            AssertUniform(PlayerHistory(player), counter1, counter2);

            UseTendency(AiTendency.CounterHabit);
            AssertUniform(PlayerHistory(player), counter1, counter2);
        }

        [TestCase(AiTendency.CounterLastExpression)]
        [TestCase(AiTendency.CounterHabit)]
        public void CounterTendencies_SkipCounterUsedTwiceInRow(AiTendency tendency)
        {
            UseTendency(tendency);

            AssertUniform(new[] { T(Cry, Lose), T(Cry, Lose) }, Neutral);
        }

        [Test]
        public void CounterHabit_PrefersLastTwoOverMostUsed()
        {
            UseTendency(AiTendency.CounterHabit);

            AssertUniform(PlayerHistory(Smile, Smile, Smile, Anger, Anger), Smile, Neutral);
        }

        [Test]
        public void CounterHabit_CountersMostUsedInWholeBattle()
        {
            UseTendency(AiTendency.CounterHabit);

            AssertUniform(PlayerHistory(Cry, Cry, Smile, Sneer), Anger, Sneer);
        }

        [Test]
        public void CounterHabit_BreaksTiesUniformly()
        {
            UseTendency(AiTendency.CounterHabit);

            // 미소의 카운터(울상, 무표정)와 냉소의 카운터(미소, 분노)가 반반이다.
            AssertUniform(PlayerHistory(Smile, Sneer), Cry, Neutral, Smile, Anger);

            // 미소의 카운터(울상, 무표정)와 분노의 카운터(미소, 무표정)는 무표정이 겹쳐 절반을 차지한다.
            var counts = Count(PlayerHistory(Smile, Anger));
            Assert.That(counts.Keys, Is.EquivalentTo(new[] { Smile, Cry, Neutral }));
            Assert.That(counts[Neutral], Is.EqualTo(Draws / 2).Within(250));
            Assert.That(counts[Smile], Is.EqualTo(Draws / 4).Within(250));
        }

        [Test]
        public void AvoidRecentLosses_LooksAtLastThreeTurns()
        {
            UseTendency(AiTendency.AvoidRecentLosses);

            // 4턴 전에 진 무표정과 비긴 울상은 피하지 않는다.
            AssertUniform(new[] { T(Neutral, Win), T(Anger, Win), T(Cry, Draw), T(Sneer, Win) }, Smile, Cry, Neutral);
            AssertUniform(new[] { T(Cry, Lose) }, Smile, Anger, Sneer, Cry, Neutral);
        }

        [Test]
        public void TendencyChance_MixesWithUniformChoice()
        {
            UseTendency(AiTendency.RepeatAfterWin, 0.5f);

            // 반복 50% + 무작위 50% 중 1/5 = 60%
            Assert.That(Count(T(Cry, Lose))[Cry], Is.EqualTo(Draws * 0.6).Within(250));
        }
    }
}
