using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiSoNyeo
{
    /// <summary>버튼 입력을 전투 로직에 전달하고 결과를 화면에 표시한다.</summary>
    public class BattleScreen : MonoBehaviour
    {
        // Expression 순서와 같다.
        static readonly string[] ExpressionNames = { "미소", "분노", "냉소", "울상", "무표정" };

        [SerializeField] BattleConfig config;

        [Header("타이틀")]
        [SerializeField] ImageSlot title;
        [SerializeField] Sprite titleSprite;
        [SerializeField] Button startButton;
        [Tooltip("체력, 대사, 전투 버튼 전체. 타이틀에서는 숨긴다.")]
        [SerializeField] GameObject battleUI;

        [Header("기본 대치")]
        [SerializeField] ImageSlot background;
        [SerializeField] ImageSlot enemyStanding;
        [SerializeField] ImageSlot playerStanding;

        [Header("분할 화면 대결")]
        [SerializeField] GameObject split;
        [SerializeField] ImageSlot enemyFace;
        [SerializeField] ImageSlot playerFace;
        [SerializeField] Transform splitLine;
        [SerializeField] float splitPush = 4f;

        [Header("전체 화면 (필살기, 엔딩)")]
        [SerializeField] ImageSlot fullScreen;
        [SerializeField] Sprite endingSprite;

        [Header("체력")]
        [SerializeField] TMP_Text enemyName;
        [SerializeField] TMP_Text playerName;
        [SerializeField] Slider enemyHp;
        [SerializeField] Slider playerHp;
        [SerializeField] TMP_Text enemyHpText;
        [SerializeField] TMP_Text playerHpText;

        [Header("대화창")]
        [Tooltip("화면 전체를 덮는 버튼. 어디를 눌러도 다음 대사로 넘어간다.")]
        [SerializeField] Button dialogue;
        [SerializeField] TMP_Text speakerName;
        [SerializeField] TMP_Text dialogueLine;

        [Header("버튼")]
        [Tooltip("표정 버튼 전체. 대화 중에는 숨긴다.")]
        [SerializeField] GameObject expressionPanel;
        [Tooltip("미소, 분노, 냉소, 울상, 무표정 순서")]
        [SerializeField] Button[] expressionButtons;
        [SerializeField] Button uniqueButton;
        [SerializeField] Button retryButton;

        [Header("장면 전환")]
        [Tooltip("화면 전체를 덮는 검은 이미지")]
        [SerializeField] Image fade;

        [Header("연출 시간(초)")]
        [SerializeField] float revealTime = 0.7f;
        [SerializeField] float moveTime = 0.3f;
        [SerializeField] float closeUpTime = 1f;
        [SerializeField] float fadeTime = 0.5f;

        StageProgress progress;
        Vector2 screenSize;
        bool clicked;
        Expression choice;

        Battle Battle => progress.Battle;
        EnemyData Enemy => progress.Enemy;
        CharacterData Player => config.player;

        void Awake()
        {
            var view = Camera.main;
            screenSize = new Vector2(view.aspect, 1) * (view.orthographicSize * 2);
            title.Resize(screenSize);
            background.Resize(screenSize);
            fullScreen.Resize(screenSize);

            for (var i = 0; i < expressionButtons.Length; i++)
            {
                var expression = (Expression)i;
                expressionButtons[i].onClick.AddListener(() =>
                {
                    choice = expression;
                    clicked = true;
                });
            }
            startButton.onClick.AddListener(() => clicked = true);
            dialogue.onClick.AddListener(() => clicked = true);
            uniqueButton.onClick.AddListener(() => clicked = true);
            retryButton.onClick.AddListener(() => clicked = true);
        }

        IEnumerator Start()
        {
            title.Show(titleSprite, "타이틀 화면");
            battleUI.SetActive(false);
            startButton.gameObject.SetActive(true);
            yield return WaitForClick();
            yield return Fade(1);
            title.Hide();
            startButton.gameObject.SetActive(false);
            battleUI.SetActive(true);

            progress = new StageProgress(config, new EnemyAI(config, new System.Random()).Choose);
            var isRetry = false;
            while (true)
            {
                ShowStage();
                yield return Fade(0);
                if (!isRetry) yield return Talk(Enemy.beforeBattle);
                yield return PlayBattle();
                if (Battle.Phase == BattlePhase.Won) yield return Talk(Enemy.afterBattle);
                if (progress.IsCleared) break;

                isRetry = Battle.Phase == BattlePhase.Lost;
                if (isRetry)
                {
                    retryButton.gameObject.SetActive(true);
                    yield return WaitForClick();
                }
                yield return Fade(1);
                progress.Continue();
            }
            yield return PlayEnding();
        }

        void ShowStage()
        {
            background.Show(Enemy.background, $"{Enemy.displayName} 대결 장소 배경");
            enemyStanding.Show(Enemy.standingSprite, $"{Enemy.displayName}\n상반신");
            playerStanding.Show(Player.standingSprite, $"{Player.displayName}\n뒷모습");
            split.SetActive(false);
            fullScreen.Hide();
            uniqueButton.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(false);
            enemyName.text = Enemy.displayName;
            playerName.text = Player.displayName;
            ShowHp();
        }

        IEnumerator PlayBattle()
        {
            yield return Talk(Enemy.startLine, Player.startLine);

            while (Battle.Phase == BattlePhase.Normal) yield return PlayTurn();
            if (Battle.Phase == BattlePhase.Finisher) yield return PlayFinisher();

            var won = Battle.Phase == BattlePhase.Won;
            ShowFullScreen(won ? Enemy : Player, won ? Enemy.defeatSprite : Player.defeatSprite, "패배 전용 표정");
            yield return new WaitForSeconds(closeUpTime);
            yield return Talk(won ? Enemy.loseLine : Enemy.winLine, won ? Player.winLine : Player.loseLine);
            fullScreen.Hide();
        }

        IEnumerator PlayTurn()
        {
            yield return WaitForExpression();
            var turn = Battle.PlayTurn(choice);

            enemyFace.Show(Enemy.expressionSprites[(int)turn.enemy], $"{Enemy.displayName}\n{ExpressionNames[(int)turn.enemy]}");
            playerFace.Show(Player.expressionSprites[(int)turn.player], $"{Player.displayName}\n{ExpressionNames[(int)turn.player]}");
            MoveSplitLine(0);
            split.SetActive(true);
            yield return new WaitForSeconds(revealTime);

            // 중앙선이 진 쪽으로 밀린다.
            var target = turn.outcome == Outcome.Win ? -splitPush : turn.outcome == Outcome.Lose ? splitPush : 0;
            yield return Animate(moveTime, t => MoveSplitLine(Mathf.Lerp(0, target, t)));
            ShowHp();
            yield return new WaitForSeconds(revealTime);
            split.SetActive(false);

            var half = Battle.JustReachedHalfHp;
            if (half) yield return Talk(half == Enemy ? half.halfHpLine : null, half == Player ? half.halfHpLine : null);
        }

        IEnumerator PlayFinisher()
        {
            ShowUniqueExpression();
            if (progress.TryShowFirstCutIn())
            {
                yield return Animate(moveTime, t => fullScreen.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1, t));
                yield return Talk(Enemy.uniqueExpressionLine, null);
            }
            else yield return Talk("(재도전 시 짧은 대사 자리)", null);

            while (true)
            {
                yield return WaitForExpression();
                ShowFullScreen(Player, Player.expressionSprites[(int)choice], ExpressionNames[(int)choice]);
                yield return new WaitForSeconds(closeUpTime);

                var outcome = Battle.PlayFinisher(choice);
                if (outcome == Outcome.Lose)
                {
                    ShowHp();
                    var home = fullScreen.transform.localPosition;
                    yield return Animate(moveTime, t => fullScreen.transform.localPosition = home + (Vector3)UnityEngine.Random.insideUnitCircle * (0.3f * (1 - t)));
                }
                if (Battle.Phase != BattlePhase.Finisher) yield break;

                ShowUniqueExpression();
                // 문구가 정해지면 EnemyData의 대사로 바꾼다(T14).
                yield return Talk(outcome == Outcome.Draw ? "(무승부 추가 대사 자리)" : "(카운터 실패 힌트 대사 자리)", Battle.JustReachedHalfHp ? Player.halfHpLine : null);
            }
        }

        IEnumerator PlayEnding()
        {
            uniqueButton.gameObject.SetActive(true);
            yield return WaitForClick();
            progress.UseUniqueExpression();
            uniqueButton.gameObject.SetActive(false);

            ShowFullScreen(Player, Player.uniqueExpressionSprite, $"{Player.uniqueExpressionName} 컷인");
            yield return Talk(null, Player.uniqueExpressionLine);
            yield return Fade(1);
            battleUI.SetActive(false);
            fullScreen.Show(endingSprite, "엔딩\n새로운 천하제일미의 탄생");
            yield return Fade(0);
        }

        IEnumerator WaitForExpression()
        {
            foreach (var button in expressionButtons) button.interactable = true;
            yield return WaitForClick();
            foreach (var button in expressionButtons) button.interactable = false;
        }

        IEnumerator WaitForClick()
        {
            clicked = false;
            while (!clicked) yield return null;
        }

        static IEnumerator Animate(float duration, Action<float> apply)
        {
            for (var time = 0f; time < duration; time += Time.deltaTime)
            {
                apply(time / duration);
                yield return null;
            }
            apply(1);
        }

        IEnumerator Fade(float alpha)
        {
            fade.gameObject.SetActive(true);
            var from = fade.color.a;
            yield return Animate(fadeTime, t => fade.color = new Color(0, 0, 0, Mathf.Lerp(from, alpha, t)));
            fade.gameObject.SetActive(alpha > 0);
        }

        void MoveSplitLine(float x)
        {
            var half = screenSize.x / 2;
            splitLine.localPosition = new Vector3(x, 0);
            enemyFace.transform.localPosition = new Vector3((x - half) / 2, 0);
            playerFace.transform.localPosition = new Vector3((x + half) / 2, 0);
            enemyFace.Resize(new Vector2(half + x, screenSize.y));
            playerFace.Resize(new Vector2(half - x, screenSize.y));
        }

        void ShowUniqueExpression() => ShowFullScreen(Enemy, Enemy.uniqueExpressionSprite, $"{Enemy.uniqueExpressionName} 컷인");

        void ShowFullScreen(CharacterData character, Sprite sprite, string imageName) =>
            fullScreen.Show(sprite, $"{character.displayName}\n{imageName}");

        void ShowHp()
        {
            ShowHp(enemyHp, enemyHpText, Battle.EnemyHp, Enemy.maxHp);
            ShowHp(playerHp, playerHpText, Battle.PlayerHp, Player.maxHp);
        }

        static void ShowHp(Slider slider, TMP_Text text, int hp, int maxHp)
        {
            slider.maxValue = maxHp;
            slider.value = hp;
            text.text = $"{hp} / {maxHp}";
        }

        /// <summary>적, 주인공 순서로 말한다. null이면 말하지 않는다.</summary>
        IEnumerator Talk(string enemy, string player) =>
            Talk(new DialogueLine { text = enemy }, new DialogueLine { isPlayer = true, text = player });

        /// <summary>한 명씩 말하고 클릭하면 다음으로 넘어간다.</summary>
        IEnumerator Talk(params DialogueLine[] lines)
        {
            expressionPanel.SetActive(false);
            dialogue.gameObject.SetActive(true);
            foreach (var line in lines)
            {
                if (line.text == null) continue;

                speakerName.text = (line.isPlayer ? Player : Enemy).displayName;
                dialogueLine.text = line.text;
                yield return WaitForClick();
            }
            dialogue.gameObject.SetActive(false);
            expressionPanel.SetActive(true);
        }
    }
}
