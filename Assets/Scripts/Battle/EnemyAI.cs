using System;
using System.Collections.Generic;
using System.Linq;

namespace MiSoNyeo
{
    /// <summary>지난 일반 턴 기록만 보고 적의 다음 표정을 고른다.</summary>
    public class EnemyAI
    {
        static readonly Expression[] All = (Expression[])Enum.GetValues(typeof(Expression));

        readonly BattleConfig config;
        readonly Random random;

        public EnemyAI(BattleConfig config, Random random)
        {
            this.config = config;
            this.random = random;
        }

        public Expression Choose(EnemyData enemy, IReadOnlyList<Turn> turns)
        {
            var candidates = All.Where(e => !UsedTwiceInRow(e, turns)).ToArray();

            if (turns.Count > 0 && random.NextDouble() < enemy.tendencyChance)
            {
                var preferred = Preferred(enemy.tendency, turns).Intersect(candidates).ToArray();
                if (preferred.Length > 0) candidates = preferred;
            }

            return candidates[random.Next(candidates.Length)];
        }

        /// <summary>경향에 맞는 후보. 조건을 만족하지 않으면 비어 있다. Turn.outcome은 플레이어 기준이다.</summary>
        IEnumerable<Expression> Preferred(AiTendency tendency, IReadOnlyList<Turn> turns)
        {
            var last = turns[^1];
            switch (tendency)
            {
                case AiTendency.RepeatAfterWin when last.outcome == Outcome.Lose:
                    return new[] { last.enemy };
                case AiTendency.ChangeAfterLoss when last.outcome == Outcome.Win:
                    return All.Where(e => e != last.enemy);
                case AiTendency.CounterLastExpression:
                    return CountersOf(last.player);
                case AiTendency.CounterHabit:
                    return CountersOf(PlayerHabit(turns));
                case AiTendency.AvoidRecentLosses:
                    return All.Except(turns.TakeLast(3).Where(t => t.outcome == Outcome.Win).Select(t => t.enemy));
                default:
                    return Array.Empty<Expression>();
            }
        }

        Expression[] CountersOf(Expression player) => config.basicMatchups[(int)player].losesTo;

        /// <summary>직전 두 턴에 같은 표정을 냈으면 그 표정, 아니면 이번 전투의 최다 표정. 동률은 무작위다.</summary>
        Expression PlayerHabit(IReadOnlyList<Turn> turns)
        {
            if (turns.Count >= 2 && turns[^1].player == turns[^2].player) return turns[^1].player;

            var groups = turns.GroupBy(t => t.player).ToArray();
            var max = groups.Max(g => g.Count());
            var mostUsed = groups.Where(g => g.Count() == max).ToArray();
            return mostUsed[random.Next(mostUsed.Length)].Key;
        }

        static bool UsedTwiceInRow(Expression expression, IReadOnlyList<Turn> turns) =>
            turns.Count >= 2 && turns[^1].enemy == expression && turns[^2].enemy == expression;
    }
}
