namespace MiSoNyeo
{
    /// <summary>프롤로그 연습 대결. 이기는 표정만 전투에 반영하므로 주인공은 피해를 받지 않고, 어머니 체력이 0이면 끝난다.</summary>
    public class Tutorial
    {
        readonly BattleConfig config;
        int stepIndex;

        public Battle Battle { get; }
        public TutorialStep Step => config.tutorial.steps[stepIndex];
        public bool IsWon => Battle.EnemyHp == 0;

        public Tutorial(BattleConfig config)
        {
            this.config = config;
            Battle = new Battle(config, config.tutorial, _ => Step.expression);
        }

        /// <summary>패배 상성과 무승부는 결과만 알려주고 같은 단계에서 다시 고르게 한다.</summary>
        public Turn PlayTurn(Expression player)
        {
            var outcome = ExpressionJudge.Judge(config.basicMatchups[(int)player], Step.expression);
            if (outcome != Outcome.Win) return new Turn(player, Step.expression, outcome);

            // 전투가 다음 표정을 바로 확정하므로 단계를 먼저 넘긴다.
            stepIndex++;
            return Battle.PlayTurn(player);
        }
    }
}
