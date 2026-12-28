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
        static readonly Color EmptyPip = new(0.45f, 0.42f, 0.7f);

        [SerializeField] BattleConfig config;
        [SerializeField] QuillPointer pointer;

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
        [SerializeField] float splitPush = 4.4f;
        [Tooltip("분할 화면 위에 표시하는 표정 이름과 결과판 전체")]
        [SerializeField] GameObject splitUI;
        [SerializeField] TMP_Text enemyChoiceText;
        [SerializeField] TMP_Text playerChoiceText;
        [SerializeField] GameObject resultPlaque;
        [SerializeField] TMP_Text resultText;

        [Header("전체 화면 (필살기, 엔딩)")]
        [SerializeField] ImageSlot fullScreen;
        [SerializeField] Sprite endingSprite;

        [Header("체력")]
        [SerializeField] TMP_Text enemyName;
        [SerializeField] TMP_Text playerName;
        [Tooltip("왼쪽부터 한 칸씩. 가장 큰 최대 체력만큼 필요하다.")]
        [SerializeField] Image[] enemyPips;
        [SerializeField] Image[] playerPips;
        [SerializeField] TMP_Text enemyHpText;
        [SerializeField] TMP_Text playerHpText;

        [Header("턴 표시")]
        [SerializeField] TMP_Text turnText;
        [SerializeField] TMP_Text turnGuide;

        [Header("전투 컷인")]
        [SerializeField] Image cutIn;
        [SerializeField] Sprite startCutIn;
        [SerializeField] Sprite winCutIn;
        [SerializeField] Sprite loseCutIn;

        [Header("대화창")]
        [Tooltip("화면 전체를 덮는 버튼. 어디를 눌러도 다음 대사로 넘어간다.")]
        [SerializeField] Button dialogue;
        [SerializeField] TMP_Text speakerName;
        [SerializeField] TMP_Text dialogueLine;

        [Header("버튼")]
        [Tooltip("표정 버튼과 상성표 전체. 표정을 고를 때만 보인다.")]
        [SerializeField] GameObject expressionPanel;
        [Tooltip("미소, 분노, 냉소, 울상, 무표정 순서")]
        [SerializeField] Button[] expressionButtons;
        [Tooltip("고유 표정 버튼과 안내 문구 전체")]
        [SerializeField] GameObject uniquePanel;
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
        Camera view;
        Vector2 screenSize;
        bool clicked;
        Expression choice;

        Battle Battle => progress.Battle;
        EnemyData Enemy => progress.Enemy;
        CharacterData Player => config.player;

        void Awake()
        {
            view = Camera.main;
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
            splitUI.SetActive(false);
            fullScreen.Hide();
            expressionPanel.SetActive(false);
            uniquePanel.SetActive(false);
            retryButton.gameObject.SetActive(false);
            enemyName.text = Enemy.displayName;
            playerName.text = Player.displayName;
            ShowTurn(1, "");
            ShowHp();
        }

        IEnumerator PlayBattle()
        {
            yield return PlayCutIn(startCutIn);
            yield return Talk(Enemy.startLine, Player.startLine);

            for (var turn = 1; Battle.Phase == BattlePhase.Normal; turn++) yield return PlayTurn(turn);
            if (Battle.Phase == BattlePhase.Finisher) yield return PlayFinisher();
            turnGuide.text = "";

            var won = Battle.Phase == BattlePhase.Won;
            yield return PlayCutIn(won ? winCutIn : loseCutIn);
            ShowFullScreen(won ? Enemy : Player, won ? Enemy.defeatSprite : Player.defeatSprite, "패배 전용 표정");
            yield return new WaitForSeconds(closeUpTime);
            yield return Talk(won ? Enemy.loseLine : Enemy.winLine, won ? Player.winLine : Player.loseLine);
            fullScreen.Hide();
        }

        IEnumerator PlayTurn(int number)
        {
            ShowTurn(number, "표정을 선택하세요");
            yield return WaitForExpression();
            ShowTurn(number, "상성 판정");
            var turn = Battle.PlayTurn(choice);

            enemyFace.Show(Enemy.expressionSprites[(int)turn.enemy], $"{Enemy.displayName}\n{ExpressionNames[(int)turn.enemy]}");
            playerFace.Show(Player.expressionSprites[(int)turn.player], $"{Player.displayName}\n{ExpressionNames[(int)turn.player]}");
            enemyChoiceText.text = ExpressionNames[(int)turn.enemy];
            playerChoiceText.text = ExpressionNames[(int)turn.player];
            resultText.text = turn.outcome == Outcome.Win ? "우세" : turn.outcome == Outcome.Lose ? "열세" : "무승부";
            MoveSplitLine(0);
            split.SetActive(true);
            resultPlaque.SetActive(false);
            splitUI.SetActive(true);
            yield return new WaitForSeconds(revealTime);

            // 중앙선이 진 쪽으로 밀린다.
            var target = turn.outcome == Outcome.Win ? -splitPush : turn.outcome == Outcome.Lose ? splitPush : 0;
            yield return Animate(moveTime, t => MoveSplitLine(Mathf.Lerp(0, target, t)));
            ShowHp();
            resultPlaque.SetActive(true);
            yield return new WaitForSeconds(revealTime);
            split.SetActive(false);
            splitUI.SetActive(false);
            turnGuide.text = "";

            var half = Battle.JustReachedHalfHp;
            if (half) yield return Talk(half == Enemy ? half.halfHpLine : null, half == Player ? half.halfHpLine : null);
        }

        IEnumerator PlayFinisher()
        {
            turnGuide.text = "피니시";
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
            turnGuide.text = "피니시";
            uniquePanel.SetActive(true);
            yield return WaitForClick();
            progress.UseUniqueExpression();
            uniquePanel.SetActive(false);

            ShowFullScreen(Player, Player.uniqueExpressionSprite, $"{Player.uniqueExpressionName} 컷인");
            yield return Talk(null, Player.uniqueExpressionLine);
            yield return Fade(1);
            battleUI.SetActive(false);
            fullScreen.Show(endingSprite, "엔딩\n새로운 천하제일미의 탄생");
            yield return Fade(0);
        }

        IEnumerator WaitForExpression()
        {
            expressionPanel.SetActive(true);
            yield return WaitForClick();
            expressionPanel.SetActive(false);
        }

        IEnumerator WaitForClick()
        {
            clicked = false;
            pointer.Locked = false;
            while (!clicked) yield return null;
            pointer.Locked = true;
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

        /// <summary>왼쪽에서 들어와 잠시 멈췄다가 오른쪽으로 나간다.</summary>
        IEnumerator PlayCutIn(Sprite sprite)
        {
            var width = ((RectTransform)cutIn.canvas.transform).rect.width;
            var rect = cutIn.rectTransform;
            rect.localScale = Vector3.one * (width / rect.rect.width);
            cutIn.sprite = sprite;
            cutIn.gameObject.SetActive(true);
            yield return Animate(moveTime, t => rect.anchoredPosition = new Vector2(Mathf.Lerp(-width, 0, t), 0));
            yield return new WaitForSeconds(closeUpTime);
            yield return Animate(moveTime, t => rect.anchoredPosition = new Vector2(Mathf.Lerp(0, width, t), 0));
            cutIn.gameObject.SetActive(false);
        }

        void MoveSplitLine(float x)
        {
            var half = screenSize.x / 2;
            splitLine.localPosition = new Vector3(x, 0);
            enemyFace.transform.localPosition = new Vector3((x - half) / 2, 0);
            playerFace.transform.localPosition = new Vector3((x + half) / 2, 0);
            enemyFace.Resize(new Vector2(half + x, screenSize.y));
            playerFace.Resize(new Vector2(half - x, screenSize.y));
            PlaceAbove(enemyChoiceText.transform, enemyFace.transform);
            PlaceAbove(playerChoiceText.transform, playerFace.transform);
        }

        /// <summary>UI를 월드에 있는 대상과 같은 가로 위치에 둔다.</summary>
        void PlaceAbove(Transform ui, Transform target) =>
            ui.position = new Vector3(view.WorldToScreenPoint(target.position).x, ui.position.y);

        void ShowUniqueExpression() => ShowFullScreen(Enemy, Enemy.uniqueExpressionSprite, $"{Enemy.uniqueExpressionName} 컷인");

        void ShowFullScreen(CharacterData character, Sprite sprite, string imageName) =>
            fullScreen.Show(sprite, $"{character.displayName}\n{imageName}");

        void ShowTurn(int number, string guide)
        {
            turnText.text = $"TURN {number:00}";
            turnGuide.text = guide;
        }

        void ShowHp()
        {
            ShowHp(enemyPips, enemyHpText, Battle.EnemyHp, Enemy.maxHp);
            ShowHp(playerPips, playerHpText, Battle.PlayerHp, Player.maxHp);
        }

        static void ShowHp(Image[] pips, TMP_Text text, int hp, int maxHp)
        {
            for (var i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(i < maxHp);
                pips[i].color = i < hp ? Color.white : EmptyPip;
            }
            text.text = $"{hp} / {maxHp}";
        }

        /// <summary>적, 주인공 순서로 말한다. null이면 말하지 않는다.</summary>
        IEnumerator Talk(string enemy, string player) =>
            Talk(new DialogueLine { text = enemy }, new DialogueLine { isPlayer = true, text = player });

        /// <summary>한 명씩 말하고 클릭하면 다음으로 넘어간다.</summary>
        IEnumerator Talk(params DialogueLine[] lines)
        {
            dialogue.gameObject.SetActive(true);
            foreach (var line in lines)
            {
                if (line.text == null) continue;

                speakerName.text = (line.isPlayer ? Player : Enemy).displayName;
                dialogueLine.text = line.text;
                yield return WaitForClick();
            }
            dialogue.gameObject.SetActive(false);
        }
    }
}
