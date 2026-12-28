using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MiSoNyeo.Tests
{
    public class BattleTests
    {
        BattleConfig config;
        EnemyData enemy;

        [SetUp]
        public void SetUp()
        {
            config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Data/BattleConfig.asset"));
            config.player = ScriptableObject.CreateInstance<CharacterData>();
            config.player.maxHp = 2;
            enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.maxHp = 2;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config.player);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(enemy);
        }

        // 적은 항상 분노를 낸다.
        [TestCase(Expression.Smile, Outcome.Win, 2, 1)]
        [TestCase(Expression.Cry, Outcome.Lose, 1, 2)]
        [TestCase(Expression.Anger, Outcome.Draw, 2, 2)]
        public void PlayTurn_DamagesLoserByOne(Expression player, Outcome outcome, int playerHp, int enemyHp)
        {
            var battle = new Battle(config, enemy, _ => Expression.Anger);

            var turn = battle.PlayTurn(player);

            Assert.That(turn.enemy, Is.EqualTo(Expression.Anger));
            Assert.That(turn.outcome, Is.EqualTo(outcome));
            Assert.That((battle.PlayerHp, battle.EnemyHp), Is.EqualTo((playerHp, enemyHp)));
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Normal));
        }

        [TestCase(Expression.Smile, BattlePhase.Finisher)]
        [TestCase(Expression.Cry, BattlePhase.Lost)]
        public void PlayTurn_EndsNormalPhaseAtZeroHp(Expression player, BattlePhase expected)
        {
            var battle = new Battle(config, enemy, _ => Expression.Anger);

            battle.PlayTurn(player);
            battle.PlayTurn(player);

            Assert.That(battle.Phase, Is.EqualTo(expected));
            Assert.Throws<InvalidOperationException>(() => battle.PlayTurn(player));
        }

        [Test]
        public void EnemyChoice_IsMadeBeforePlayerInput_FromPastTurnsOnly()
        {
            var seenTurnCounts = new List<int>();
            var battle = new Battle(config, enemy, turns =>
            {
                seenTurnCounts.Add(turns.Count);
                return Expression.Anger;
            });
            Assert.That(seenTurnCounts, Is.EqualTo(new[] { 0 }));

            battle.PlayTurn(Expression.Smile);
            Assert.That(seenTurnCounts, Is.EqualTo(new[] { 0, 1 }));

            battle.PlayTurn(Expression.Smile);
            Assert.That(seenTurnCounts, Is.EqualTo(new[] { 0, 1 }), "일반 전투가 끝나면 더 고르지 않는다");
        }
    }
}
