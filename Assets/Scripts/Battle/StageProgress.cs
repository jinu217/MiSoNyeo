using System;
using System.Collections.Generic;

namespace MiSoNyeo
{
    /// <summary>스테이지 순서와 재도전. 전투마다 Battle을 새로 만들어 체력과 AI 기록을 초기화한다.</summary>
    public class StageProgress
    {
        readonly BattleConfig config;
        readonly Func<EnemyData, IReadOnlyList<Turn>, Expression> chooseEnemyExpression;

        public int StageIndex { get; private set; }
        public Battle Battle { get; private set; }
        public EnemyData Enemy => config.stages[StageIndex];
        public bool IsCleared => StageIndex == config.stages.Length - 1 && Battle.Phase == BattlePhase.Won;

        public StageProgress(BattleConfig config, Func<EnemyData, IReadOnlyList<Turn>, Expression> chooseEnemyExpression)
        {
            this.config = config;
            this.chooseEnemyExpression = chooseEnemyExpression;
            StartBattle();
        }

        /// <summary>끝난 전투 다음으로 진행한다. 이겼으면 다음 스테이지, 졌으면 같은 스테이지부터다.</summary>
        public void Continue()
        {
            if (IsCleared || Battle.Phase is not (BattlePhase.Won or BattlePhase.Lost))
                throw new InvalidOperationException($"다음 전투를 시작할 수 없는 상태: 스테이지 {StageIndex}, {Battle.Phase}");

            if (Battle.Phase == BattlePhase.Won) StageIndex++;
            StartBattle();
        }

        void StartBattle()
        {
            var enemy = Enemy;
            Battle = new Battle(config, enemy, turns => chooseEnemyExpression(enemy, turns));
        }
    }
}
