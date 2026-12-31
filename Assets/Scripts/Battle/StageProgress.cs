using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>스테이지 순서와 재도전, 자동 저장. 전투마다 Battle을 새로 만들어 체력과 AI 기록을 초기화한다.</summary>
    public class StageProgress
    {
        public const string SaveKey = "StageIndex";

        readonly BattleConfig config;
        readonly Func<EnemyData, IReadOnlyList<Turn>, Expression> chooseEnemyExpression;

        public int StageIndex { get; private set; }
        public Battle Battle { get; private set; }
        public EnemyData Enemy => config.stages[StageIndex];
        public bool IsFinalStage => StageIndex == config.stages.Length - 1;
        public bool IsCleared => IsFinalStage && Battle.Phase == BattlePhase.Won;

        /// <summary>주인공의 고유 표정은 최종 보스를 이긴 뒤 이벤트에서 한 번만 쓸 수 있다.</summary>
        public bool CanUseUniqueExpression => IsCleared && !IsEnding;
        public bool IsEnding { get; private set; }

        /// <summary>본선에 들어간 적이 있는지. 없으면 프롤로그부터 시작한다.</summary>
        public static bool HasSave => PlayerPrefs.HasKey(SaveKey);

        /// <summary>저장이 있어도 프롤로그부터 시작할지. 타이틀이 전투 씬을 열기 직전에 정하고, 전투 씬이 읽은 뒤 끈다.</summary>
        public static bool StartOver { get; set; }

        // 도메인 리로드가 꺼져 있어, 씬 전환 도중 플레이를 멈추면 값이 다음 실행까지 남는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStartOver() => StartOver = false;

        public static void ClearSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        /// <summary>저장된 스테이지의 시작부터 재개한다. 저장이 없으면 첫 스테이지다.</summary>
        public StageProgress(BattleConfig config, Func<EnemyData, IReadOnlyList<Turn>, Expression> chooseEnemyExpression)
        {
            this.config = config;
            this.chooseEnemyExpression = chooseEnemyExpression;
            StageIndex = Mathf.Clamp(PlayerPrefs.GetInt(SaveKey), 0, config.stages.Length - 1);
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

        public void UseUniqueExpression()
        {
            if (!CanUseUniqueExpression) throw new InvalidOperationException("주인공의 고유 표정은 최종 이벤트에서만 쓸 수 있다.");

            IsEnding = true;
        }

        void StartBattle()
        {
            PlayerPrefs.SetInt(SaveKey, StageIndex);
            PlayerPrefs.Save();
            var enemy = Enemy;
            Battle = new Battle(config, enemy, turns => chooseEnemyExpression(enemy, turns));
        }
    }
}
