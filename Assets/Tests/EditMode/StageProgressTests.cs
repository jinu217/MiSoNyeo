using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MiSoNyeo.Tests
{
    public class StageProgressTests
    {
        BattleConfig config;
        List<(EnemyData enemy, int turnCount)> aiCalls;
        StageProgress progress;
        int? originalSave;

        [SetUp]
        public void SetUp()
        {
            config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Data/BattleConfig.asset");
            aiCalls = new List<(EnemyData, int)>();
            originalSave = PlayerPrefs.HasKey(StageProgress.SaveKey) ? PlayerPrefs.GetInt(StageProgress.SaveKey) : null;
            PlayerPrefs.DeleteKey(StageProgress.SaveKey);
            StartGame();
        }

        // 테스트가 에디터에 저장된 실제 진행을 바꾸지 않게 되돌린다.
        [TearDown]
        public void TearDown()
        {
            if (originalSave.HasValue) PlayerPrefs.SetInt(StageProgress.SaveKey, originalSave.Value);
            else PlayerPrefs.DeleteKey(StageProgress.SaveKey);
            PlayerPrefs.Save();
        }

        // 새 StageProgress를 만드는 것이 게임 재실행에 해당한다. 적은 항상 분노를 낸다. 미소로 이기고 울상으로 진다.
        void StartGame()
        {
            progress = new StageProgress(config, (enemy, turns) =>
            {
                aiCalls.Add((enemy, turns.Count));
                return Expression.Anger;
            });
        }

        Expression FinisherDraw()
        {
            var matchup = progress.Enemy.uniqueMatchup;
            return ((Expression[])Enum.GetValues(typeof(Expression))).Except(matchup.winsAgainst).Except(matchup.losesTo).Single();
        }

        void PlayNormalTurns(Expression player)
        {
            while (progress.Battle.Phase == BattlePhase.Normal) progress.Battle.PlayTurn(player);
        }

        void Win()
        {
            PlayNormalTurns(Expression.Smile);
            progress.Battle.PlayFinisher(progress.Enemy.uniqueMatchup.losesTo[0]);
        }

        void LoseInFinisher()
        {
            PlayNormalTurns(Expression.Smile);
            while (progress.Battle.Phase == BattlePhase.Finisher)
                progress.Battle.PlayFinisher(progress.Enemy.uniqueMatchup.winsAgainst[0]);
        }

        void AssertFreshBattle(int stage)
        {
            Assert.That(progress.StageIndex, Is.EqualTo(stage));
            Assert.That(progress.Battle.Phase, Is.EqualTo(BattlePhase.Normal));
            Assert.That(progress.Battle.PlayerHp, Is.EqualTo(config.player.maxHp));
            Assert.That(progress.Battle.EnemyHp, Is.EqualTo(config.stages[stage].maxHp));
            Assert.That(aiCalls[^1], Is.EqualTo((config.stages[stage], 0)), "새 전투의 AI는 빈 기록으로 시작한다");
        }

        [Test]
        public void Winning_AdvancesThroughAllStagesInOrder()
        {
            for (var stage = 0; stage < config.stages.Length; stage++)
            {
                AssertFreshBattle(stage);
                progress.Battle.PlayTurn(Expression.Cry);
                Win();
                Assert.That(progress.IsCleared, Is.EqualTo(stage == config.stages.Length - 1));
                if (!progress.IsCleared) progress.Continue();
            }

            Assert.Throws<InvalidOperationException>(() => progress.Continue());
        }

        [Test]
        public void Losing_RestartsSameStage()
        {
            Win();
            progress.Continue();
            progress.Battle.PlayTurn(Expression.Smile);
            PlayNormalTurns(Expression.Cry);
            Assert.That(progress.Battle.Phase, Is.EqualTo(BattlePhase.Lost));

            progress.Continue();

            AssertFreshBattle(1);
        }

        void WinUntilBoss()
        {
            while (progress.StageIndex < config.stages.Length - 1)
            {
                Win();
                progress.Continue();
            }
        }

        void AssertUniqueExpressionLocked()
        {
            Assert.That(progress.CanUseUniqueExpression, Is.False);
            Assert.Throws<InvalidOperationException>(() => progress.UseUniqueExpression());
            Assert.That(progress.IsEnding, Is.False);
        }

        [Test]
        public void UniqueExpression_StaysLockedUntilBossIsDefeated()
        {
            AssertUniqueExpressionLocked();
            Win();
            AssertUniqueExpressionLocked();
            progress.Continue();

            WinUntilBoss();
            AssertUniqueExpressionLocked();
            PlayNormalTurns(Expression.Smile);
            Assert.That(progress.Battle.Phase, Is.EqualTo(BattlePhase.Finisher));
            AssertUniqueExpressionLocked();
        }

        [Test]
        public void UniqueExpression_StaysLockedAfterLosingToBoss()
        {
            WinUntilBoss();
            PlayNormalTurns(Expression.Cry);

            Assert.That(progress.Battle.Phase, Is.EqualTo(BattlePhase.Lost));
            AssertUniqueExpressionLocked();
        }

        [Test]
        public void UniqueExpression_LeadsToEndingOnceAfterBossIsDefeated()
        {
            WinUntilBoss();
            Win();
            Assert.That((progress.CanUseUniqueExpression, progress.IsEnding), Is.EqualTo((true, false)), "플레이어가 고르기 전에는 엔딩으로 가지 않는다");

            progress.UseUniqueExpression();

            Assert.That((progress.CanUseUniqueExpression, progress.IsEnding), Is.EqualTo((false, true)));
            Assert.Throws<InvalidOperationException>(() => progress.UseUniqueExpression());
        }

        [Test]
        public void UniqueExpression_UnlocksAfterRetryingLostBossFinisher()
        {
            WinUntilBoss();
            LoseInFinisher();
            AssertUniqueExpressionLocked();
            progress.Continue();
            AssertUniqueExpressionLocked();

            Win();

            Assert.That(progress.CanUseUniqueExpression, Is.True);
        }

        [Test]
        public void FirstCutIn_IsShownOncePerEnemyEvenAfterRetry()
        {
            Assert.That(progress.TryShowFirstCutIn(), Is.False, "일반 전투");
            PlayNormalTurns(Expression.Smile);
            Assert.That(progress.TryShowFirstCutIn(), Is.True, "최초 발동");
            progress.Battle.PlayFinisher(progress.Enemy.uniqueMatchup.winsAgainst[0]);
            Assert.That(progress.TryShowFirstCutIn(), Is.False, "같은 전투의 재대결");

            LoseInFinisher();
            progress.Continue();
            PlayNormalTurns(Expression.Smile);
            Assert.That(progress.TryShowFirstCutIn(), Is.False, "스테이지 재도전");

            Win();
            progress.Continue();
            PlayNormalTurns(Expression.Smile);
            Assert.That(progress.TryShowFirstCutIn(), Is.True, "다음 적의 최초 발동");
        }

        [Test]
        public void FirstCutIn_IsNotRepeatedAfterDraw_ForEveryEnemy()
        {
            for (var stage = 0; stage < config.stages.Length; stage++)
            {
                if (stage > 0) progress.Continue();
                PlayNormalTurns(Expression.Smile);
                Assert.That(progress.TryShowFirstCutIn(), Is.True);

                Assert.That(progress.Battle.PlayFinisher(FinisherDraw()), Is.EqualTo(Outcome.Draw));
                Assert.That(progress.TryShowFirstCutIn(), Is.False);

                Win();
            }
        }

        [Test]
        public void HalfHp_IsReportedAgainAfterRetry()
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                PlayNormalTurns(Expression.Smile);
                var fail = progress.Enemy.uniqueMatchup.winsAgainst[0];
                // 주인공 체력 6 → 4 → 2
                progress.Battle.PlayFinisher(fail);
                Assert.That(progress.Battle.JustReachedHalfHp, Is.Null);
                progress.Battle.PlayFinisher(fail);
                Assert.That(progress.Battle.JustReachedHalfHp, Is.EqualTo(config.player));
                progress.Battle.PlayFinisher(FinisherDraw());
                Assert.That(progress.Battle.JustReachedHalfHp, Is.Null);

                LoseInFinisher();
                progress.Continue();
            }
        }

        [Test]
        public void Restart_ResumesFromStartOfLatestStage()
        {
            for (var stage = 0; stage < config.stages.Length; stage++)
            {
                if (stage > 0) progress.Continue();
                progress.Battle.PlayTurn(Expression.Cry);
                StartGame();
                AssertFreshBattle(stage);

                PlayNormalTurns(Expression.Cry);
                progress.Continue();
                StartGame();
                AssertFreshBattle(stage);

                Win();
            }
        }

        // 엔딩 이후의 시작 위치는 기획서에 따로 없어 '가장 최근 도달한 스테이지'를 그대로 따른다.
        [Test]
        public void Restart_AfterEnding_ResumesFromBoss()
        {
            WinUntilBoss();
            Win();
            progress.UseUniqueExpression();

            StartGame();

            AssertFreshBattle(config.stages.Length - 1);
            Assert.That(progress.IsEnding, Is.False);
            AssertUniqueExpressionLocked();
        }

        [TestCase(-1, 0)]
        [TestCase(99, 4)]
        public void Restart_ClampsInvalidSave(int saved, int expectedStage)
        {
            PlayerPrefs.SetInt(StageProgress.SaveKey, saved);

            StartGame();

            AssertFreshBattle(expectedStage);
        }

        [Test]
        public void Continue_IsRejectedBeforeBattleEnds()
        {
            Assert.Throws<InvalidOperationException>(() => progress.Continue());

            PlayNormalTurns(Expression.Smile);
            Assert.That(progress.Battle.Phase, Is.EqualTo(BattlePhase.Finisher));
            Assert.Throws<InvalidOperationException>(() => progress.Continue());
        }
    }
}
