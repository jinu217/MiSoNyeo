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

        [Test]
        public void PlayTurn_RevealsEnemyChoiceMadeForThatTurn()
        {
            var battle = new Battle(config, enemy, turns => turns.Count == 0 ? Expression.Anger : Expression.Cry);

            Assert.That(battle.PlayTurn(Expression.Smile).enemy, Is.EqualTo(Expression.Anger));
            Assert.That(battle.PlayTurn(Expression.Smile).enemy, Is.EqualTo(Expression.Cry));
        }

        // 고유 표정은 분노에 이기고 미소에 지며, 냉소와 무승부다.
        Battle StartFinisher(int playerHp)
        {
            config.player.maxHp = playerHp;
            enemy.maxHp = 1;
            enemy.uniqueMatchup = new Matchup { winsAgainst = new[] { Expression.Anger }, losesTo = new[] { Expression.Smile } };
            var battle = new Battle(config, enemy, _ => Expression.Anger);
            battle.PlayTurn(Expression.Smile);
            return battle;
        }

        [Test]
        public void PlayFinisher_Counter_WinsImmediately()
        {
            var battle = StartFinisher(3);

            Assert.That(battle.PlayFinisher(Expression.Smile), Is.EqualTo(Outcome.Win));
            Assert.That((battle.Phase, battle.PlayerHp), Is.EqualTo((BattlePhase.Won, 3)));
            Assert.Throws<InvalidOperationException>(() => battle.PlayFinisher(Expression.Smile));
        }

        [Test]
        public void PlayFinisher_Draw_RetriesWithoutDamage()
        {
            var battle = StartFinisher(3);

            Assert.That(battle.PlayFinisher(Expression.Sneer), Is.EqualTo(Outcome.Draw));
            Assert.That((battle.Phase, battle.PlayerHp, battle.EnemyHp), Is.EqualTo((BattlePhase.Finisher, 3, 0)));
        }

        [Test]
        public void PlayFinisher_Fail_DealsTwoAndRetriesUntilPlayerFalls()
        {
            var battle = StartFinisher(3);

            Assert.That(battle.PlayFinisher(Expression.Anger), Is.EqualTo(Outcome.Lose));
            Assert.That((battle.Phase, battle.PlayerHp, battle.EnemyHp), Is.EqualTo((BattlePhase.Finisher, 1, 0)));

            battle.PlayFinisher(Expression.Anger);
            Assert.That((battle.Phase, battle.PlayerHp), Is.EqualTo((BattlePhase.Lost, 0)));
        }

        [Test]
        public void PlayFinisher_Fail_DefeatsPlayerAtExactlyTwoHp()
        {
            var battle = StartFinisher(2);

            battle.PlayFinisher(Expression.Anger);

            Assert.That((battle.Phase, battle.PlayerHp), Is.EqualTo((BattlePhase.Lost, 0)));
        }

        [Test]
        public void PlayFinisher_IsNotRecordedInTurnHistory()
        {
            IReadOnlyList<Turn> history = null;
            config.player.maxHp = 3;
            enemy.maxHp = 1;
            enemy.uniqueMatchup = new Matchup { winsAgainst = new[] { Expression.Anger }, losesTo = new[] { Expression.Smile } };
            var battle = new Battle(config, enemy, turns =>
            {
                history = turns;
                return Expression.Anger;
            });
            battle.PlayTurn(Expression.Smile);

            battle.PlayFinisher(Expression.Sneer);
            battle.PlayFinisher(Expression.Anger);
            battle.PlayFinisher(Expression.Smile);

            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(history.Count, Is.EqualTo(1));
        }

        // 미소를 내면 적이, 울상을 내면 플레이어가 턴마다 피해 1을 받는다. expectedTurn은 대사가 나오는 턴이다.
        [TestCase(Expression.Smile, 4, 2)]
        [TestCase(Expression.Smile, 3, 2)]
        [TestCase(Expression.Smile, 1, 0)]
        [TestCase(Expression.Cry, 6, 3)]
        [TestCase(Expression.Cry, 1, 0)]
        public void HalfHp_IsReportedOnceAndNotAtZero(Expression player, int maxHp, int expectedTurn)
        {
            CharacterData damaged = player == Expression.Smile ? enemy : config.player;
            damaged.maxHp = maxHp;
            var battle = new Battle(config, enemy, _ => Expression.Anger);

            for (var turn = 1; battle.Phase == BattlePhase.Normal; turn++)
            {
                battle.PlayTurn(player);
                Assert.That(battle.JustReachedHalfHp, Is.EqualTo(turn == expectedTurn ? damaged : null), $"{turn}번째 턴");
            }
        }

        [Test]
        public void HalfHp_IsClearedByNextDraw()
        {
            var battle = new Battle(config, enemy, _ => Expression.Anger);
            battle.PlayTurn(Expression.Smile);
            Assert.That(battle.JustReachedHalfHp, Is.EqualTo(enemy));

            battle.PlayTurn(Expression.Anger);

            Assert.That(battle.JustReachedHalfHp, Is.Null);
        }

        [TestCase(6, false)]
        [TestCase(4, true)]
        [TestCase(3, true)]
        [TestCase(2, false)]
        public void HalfHp_IsReportedForFinisherDamage(int playerHp, bool expected)
        {
            var battle = StartFinisher(playerHp);

            battle.PlayFinisher(Expression.Anger);

            Assert.That(battle.JustReachedHalfHp, Is.EqualTo(expected ? config.player : null));
        }

        [Test]
        public void PlayFinisher_IsRejectedDuringNormalPhase()
        {
            var battle = new Battle(config, enemy, _ => Expression.Anger);

            Assert.Throws<InvalidOperationException>(() => battle.PlayFinisher(Expression.Smile));
        }
    }
}
