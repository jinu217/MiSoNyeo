using System;
using System.Collections.Generic;

namespace MiSoNyeo
{
    public enum BattlePhase
    {
        Normal,
        Finisher,
        Won,
        Lost,
    }

    /// <summary>일반 턴 하나의 기록. outcome은 플레이어 기준이다.</summary>
    public readonly struct Turn
    {
        public readonly Expression player;
        public readonly Expression enemy;
        public readonly Outcome outcome;

        public Turn(Expression player, Expression enemy, Outcome outcome)
        {
            this.player = player;
            this.enemy = enemy;
            this.outcome = outcome;
        }
    }

    /// <summary>적 하나와의 전투. 재도전하거나 다음 스테이지로 가면 새로 만든다.</summary>
    public class Battle
    {
        readonly BattleConfig config;
        readonly EnemyData enemy;
        readonly Func<IReadOnlyList<Turn>, Expression> chooseEnemyExpression;
        readonly List<Turn> turns = new();
        Expression enemyChoice;

        public int PlayerHp { get; private set; }
        public int EnemyHp { get; private set; }
        public BattlePhase Phase { get; private set; }

        /// <param name="chooseEnemyExpression">지난 일반 턴 기록만 받아 적의 다음 표정을 고른다.</param>
        public Battle(BattleConfig config, EnemyData enemy, Func<IReadOnlyList<Turn>, Expression> chooseEnemyExpression)
        {
            this.config = config;
            this.enemy = enemy;
            this.chooseEnemyExpression = chooseEnemyExpression;
            PlayerHp = config.player.maxHp;
            EnemyHp = enemy.maxHp;
            enemyChoice = chooseEnemyExpression(turns);
        }

        public Turn PlayTurn(Expression player)
        {
            if (Phase != BattlePhase.Normal) throw new InvalidOperationException($"일반 턴을 진행할 수 없는 상태: {Phase}");

            var outcome = ExpressionJudge.Judge(config.basicMatchups[(int)player], enemyChoice);
            var turn = new Turn(player, enemyChoice, outcome);
            turns.Add(turn);

            if (outcome == Outcome.Win) EnemyHp = Math.Max(0, EnemyHp - config.normalDamage);
            else if (outcome == Outcome.Lose) PlayerHp = Math.Max(0, PlayerHp - config.normalDamage);

            if (PlayerHp == 0) Phase = BattlePhase.Lost;
            else if (EnemyHp == 0) Phase = BattlePhase.Finisher;
            else enemyChoice = chooseEnemyExpression(turns);

            return turn;
        }

        /// <summary>필살기 대결 한 번. 플레이어 기준 결과를 돌려주며 Win이 카운터 성공이다.</summary>
        public Outcome PlayFinisher(Expression player)
        {
            if (Phase != BattlePhase.Finisher) throw new InvalidOperationException($"필살기 대결을 진행할 수 없는 상태: {Phase}");

            switch (ExpressionJudge.Judge(enemy.uniqueMatchup, player))
            {
                case Outcome.Lose:
                    Phase = BattlePhase.Won;
                    return Outcome.Win;
                case Outcome.Win:
                    PlayerHp = Math.Max(0, PlayerHp - config.uniqueDamage);
                    if (PlayerHp == 0) Phase = BattlePhase.Lost;
                    return Outcome.Lose;
                default:
                    return Outcome.Draw;
            }
        }
    }
}
