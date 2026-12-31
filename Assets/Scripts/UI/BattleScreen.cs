using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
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
        [SerializeField] SoundPlayer sound;

        [Tooltip("체력, 턴 표시, 전투 버튼 전체. 엔딩에서는 숨긴다.")]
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
        [SerializeField] SplitSpark splitSpark;
        [SerializeField] float splitPush = 4.4f;
        [Tooltip("분할선이 밀려도 진 쪽에 남겨 두는 폭. 좁은 화면에서 얼굴이 잘리지 않게 한다.")]
        [SerializeField] float minFaceWidth = 5.2f;
        [Tooltip("대치하는 동안 분할선이 떨리는 폭")]
        [SerializeField] float splitTremble = 0.06f;
        [Tooltip("무승부에서 분할선이 흔들리는 폭")]
        [SerializeField] float drawSwing = 0.6f;
        [SerializeField] float shakeSize = 0.25f;
        [Tooltip("진 쪽 얼굴이 뒤로 밀리는 거리")]
        [SerializeField] float recoil = 0.6f;
        [Tooltip("분할 화면 위에 표시하는 표정 카드와 결과판 전체")]
        [SerializeField] GameObject splitUI;
        [Tooltip("턴 표시 양옆에 놓는 카드. 표정 버튼의 이미지를 함께 쓴다.")]
        [SerializeField] Image enemyCard;
        [SerializeField] Image playerCard;
        [SerializeField] GameObject resultPlaque;
        [SerializeField] TMP_Text resultText;

        [Header("전체 화면 (필살기, 엔딩)")]
        [SerializeField] ImageSlot fullScreen;
        [SerializeField] Sprite endingSprite;

        [Header("피니시")]
        [SerializeField] GlassShatter glass;
        [SerializeField] FocusLines focusLines;
        [Tooltip("패배 표정이 나오는 순간의 카메라 크기 비율. 여기서 1까지 줌아웃한다.")]
        [SerializeField, Range(0.3f, 1)] float finishZoom = 0.72f;
        [SerializeField] float finishShake = 0.46f;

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
        [SerializeField] Transform matchupChart;
        [Tooltip("고유 표정 버튼과 안내 문구 전체")]
        [SerializeField] GameObject uniquePanel;
        [SerializeField] Button uniqueButton;
        [SerializeField] Button retryButton;
        [Tooltip("엔딩에서 타이틀로 돌아가는 버튼")]
        [SerializeField] Button titleButton;
        [Tooltip("엔딩 장면이 나온 뒤 타이틀로 버튼이 나타나기까지의 시간")]
        [SerializeField] float titleButtonDelay = 5f;

        [Header("장면 전환")]
        [Tooltip("화면 전체를 덮는 검은 이미지")]
        [SerializeField] Image fade;
        [Tooltip("판정 순간 섬광의 세기")]
        [SerializeField, Range(0, 1)] float flashAlpha = 0.25f;

        [Header("연출 시간(초)")]
        [Tooltip("일반 턴: 얼굴 등장 → 대치 → 히트 스톱 → 분할선 이동 → 결과. 합해서 1~2초가 되게 한다.")]
        [SerializeField] float slideTime = 0.15f;
        [SerializeField] float clashTime = 0.5f;
        [SerializeField] float hitStopTime = 0.08f;
        [SerializeField] float pushTime = 0.12f;
        [SerializeField] float drawSwingTime = 0.3f;
        [SerializeField] float shakeTime = 0.3f;
        [SerializeField] float resultTime = 0.7f;
        [SerializeField] float moveTime = 0.3f;
        [SerializeField] float closeUpTime = 1f;
        [SerializeField] float fadeTime = 0.5f;
        [Tooltip("피니시: 히트 스톱 → 암전 → 균열 → 파쇄와 절규 → 패배 표정 유지(Close Up Time)")]
        [SerializeField] float finishStopTime = 0.12f;
        [SerializeField] float blackoutTime = 0.2f;
        [SerializeField] float crackTime = 0.7f;
        [SerializeField] float screamTime = 1.2f;
        [Tooltip("대사 한 글자가 나오는 간격")]
        [SerializeField] float typeTime = 0.04f;
        [Tooltip("튜토리얼에서 강조한 대상이 커졌다 작아지는 주기")]
        [SerializeField] float highlightTime = 0.8f;
        [SerializeField] float highlightScale = 1.08f;

        // 튜토리얼 중에만 있고, 본선에서는 progress를 쓴다.
        Tutorial tutorial;
        StageProgress progress;
        Camera view;
        Vector2 screenSize;
        bool clicked;
        Expression choice;

        Battle Battle => tutorial != null ? tutorial.Battle : progress.Battle;
        EnemyData Enemy => tutorial != null ? config.tutorial : progress.Enemy;
        CharacterData Player => config.player;

        void Awake()
        {
            view = Camera.main;
            screenSize.y = view.orthographicSize * 2;
            FitScreen();

            for (var i = 0; i < expressionButtons.Length; i++)
            {
                var expression = (Expression)i;
                expressionButtons[i].onClick.AddListener(() =>
                {
                    if (Time.timeScale > 0) choice = expression;
                    SelectButton();
                });
            }
            uniqueButton.onClick.AddListener(SelectButton);
            retryButton.onClick.AddListener(SelectButton);
            titleButton.onClick.AddListener(SelectButton);
            dialogue.onClick.AddListener(() => clicked |= Time.timeScale > 0);
        }

        void Update()
        {
            // 플레이 중에 창 크기나 전체 화면이 바뀌면 화면 비율도 바뀐다.
            if (!Mathf.Approximately(screenSize.x, screenSize.y * view.aspect)) FitScreen();
        }

        void FitScreen()
        {
            screenSize.x = screenSize.y * view.aspect;
            // 16:10보다 좁으면 체력과 턴 표시 사이에 카드가 들어갈 자리가 없어 그 아래에 둔다.
            foreach (var card in new[] { enemyCard.rectTransform, playerCard.rectTransform })
                card.anchoredPosition = new Vector2(card.anchoredPosition.x, view.aspect < 1.58f ? -210 : -92);
            background.Resize(screenSize);
            fullScreen.Resize(screenSize);
            if (split.activeSelf) MoveSplitLine(splitLine.localPosition.x);
        }

        void SelectButton()
        {
            // 여러 손가락으로 동시에 누르면 음량 창이 열린 프레임에도 뒤쪽 버튼의 입력이 들어온다.
            if (Time.timeScale == 0) return;

            sound.Play(Sfx.ButtonSelect);
            clicked = true;
        }

        IEnumerator Start()
        {
            // 타이틀의 암전에서 이어진다.
            pointer.Locked = true;
            fade.color = Color.black;
            fade.gameObject.SetActive(true);

            var startOver = StageProgress.StartOver || !StageProgress.HasSave;
            StageProgress.StartOver = false;
            if (startOver)
            {
                yield return PlayTutorial();
                // 연습 대결 도중에 나가도 이전 진행은 남도록 본선에 들어갈 때 지운다.
                StageProgress.ClearSave();
            }
            progress = new StageProgress(config, new EnemyAI(config, new System.Random()).Choose);
            var isRetry = false;
            while (true)
            {
                ShowStage();
                if (!isRetry) sound.PlayMusic(Bgm.Dialogue);
                yield return Fade(0);
                if (!isRetry)
                {
                    sound.PlayEnemyVoice(Enemy.beforeBattleVoice);
                    yield return Talk(Enemy.beforeBattle);
                }
                yield return PlayBattle();
                if (Battle.Phase == BattlePhase.Won)
                {
                    sound.PlayEnemyVoice(Enemy.afterBattleVoice);
                    yield return Talk(Enemy.afterBattle);
                }
                if (progress.IsCleared) break;

                isRetry = Battle.Phase == BattlePhase.Lost;
                if (isRetry)
                {
                    retryButton.gameObject.SetActive(true);
                    yield return WaitForClick();
                }
                yield return Fade(1);
                progress.Continue();
                if (!isRetry) sound.Play(Sfx.StageChange);
            }
            yield return PlayEnding();
        }

        IEnumerator PlayTutorial()
        {
            tutorial = new Tutorial(config);
            sound.PlayMusic(Bgm.Tutorial);
            dialogue.gameObject.SetActive(true);
            foreach (var line in config.tutorial.narration) yield return Say("", line);
            dialogue.gameObject.SetActive(false);

            ShowStage();
            yield return Fade(0);
            sound.PlayEnemyVoice(Enemy.beforeBattleVoice);
            yield return Talk(Enemy.beforeBattle);
            sound.PlayPlayerVoice(Player.startVoice);
            yield return PlayCutIn(startCutIn, Sfx.BattleStart);
            for (var turn = 1; !tutorial.IsWon; turn++) yield return PlayTutorialStep(turn);
            yield return PlayCutIn(winCutIn, Sfx.Victory);
            sound.PlayEnemyVoice(Enemy.afterBattleVoice);
            yield return Talk(Enemy.afterBattle);
            yield return Fade(1);
            tutorial = null;
            sound.Play(Sfx.StageChange);
        }

        IEnumerator PlayTutorialStep(int number)
        {
            var step = tutorial.Step;
            enemyStanding.Show(Enemy.expressionSprites[(int)step.expression], $"{Enemy.displayName}\n{ExpressionNames[(int)step.expression]}");
            ShowTurn(number, "");
            sound.PlayEnemyVoice(config.tutorial.guideVoice);
            yield return Talk(step.lines);

            var highlighted = step.highlightChart ? new[] { matchupChart } : expressionButtons.Select(b => b.transform).ToArray();
            while (true)
            {
                ShowTurn(number, "표정을 선택하세요");
                var highlight = StartCoroutine(Highlight(highlighted));
                yield return WaitForExpression();
                StopCoroutine(highlight);
                SetScale(highlighted, 1);

                var turn = tutorial.PlayTurn(choice);
                if (turn.outcome == Outcome.Win)
                {
                    ShowTurn(number, "상성 판정");
                    yield return ShowJudgement(turn);
                    // 피격 음성이 정답 음성에 잘리지 않게 하고, 정답 대사를 넘기면 기다리던 음성은 취소한다.
                    var voice = sound.PlayEnemyVoiceNext(config.tutorial.correctVoice);
                    StartCoroutine(voice);
                    yield return Talk(config.tutorial.correctLine, null);
                    StopCoroutine(voice);
                    yield break;
                }
                ShowTurn(number, "");
                sound.Play(Sfx.WrongChoice);
                sound.PlayEnemyVoice(config.tutorial.wrongVoice);
                yield return Talk(turn.outcome == Outcome.Draw ? config.tutorial.drawLine : config.tutorial.wrongLine, null);
            }
        }

        IEnumerator Highlight(Transform[] targets)
        {
            for (var time = 0f; ; time += Time.deltaTime)
            {
                SetScale(targets, Mathf.Lerp(1, highlightScale, Mathf.PingPong(time * 2 / highlightTime, 1)));
                yield return null;
            }
        }

        static void SetScale(Transform[] targets, float scale)
        {
            foreach (var target in targets) target.localScale = Vector3.one * scale;
        }

        void ShowStage()
        {
            // 앞 장면의 음성이 새 상대의 대사까지 이어지지 않게 한다.
            sound.StopVoices();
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
            sound.PlayMusic(progress.IsFinalStage ? Bgm.BossBattle : Bgm.Battle);
            yield return PlayCutIn(startCutIn, Sfx.BattleStart);
            sound.PlayEnemyVoice(Enemy.startVoice);
            yield return Talk(Enemy.startLine, null);
            sound.PlayPlayerVoice(Player.startVoice);
            yield return Talk(null, Player.startLine);

            for (var turn = 1; Battle.Phase == BattlePhase.Normal; turn++) yield return PlayTurn(turn);
            if (Battle.Phase == BattlePhase.Finisher) yield return PlayFinisher();

            var won = Battle.Phase == BattlePhase.Won;
            if (won)
            {
                // 최종 보스의 피니시는 경멸을 쓴 뒤에 나온다.
                if (!progress.IsCleared) yield return PlayFinish();
                yield return Fade(1);
                HideFullScreen();
                sound.PlayMusic(progress.IsFinalStage ? Bgm.FinalEvent : Bgm.Dialogue);
            }
            turnGuide.text = "";
            if (won) yield return Fade(0);
            yield return PlayCutIn(won ? winCutIn : loseCutIn, won ? Sfx.Victory : null);
            if (!won)
            {
                ShowDefeat(Player);
                sound.PlayPlayerVoice(Player.defeatVoice);
                yield return new WaitForSeconds(closeUpTime);
            }
            yield return Talk(won ? Enemy.loseLine : Enemy.winLine, won ? Player.winLine : Player.loseLine);
            HideFullScreen();
        }

        IEnumerator PlayTurn(int number)
        {
            ShowTurn(number, "표정을 선택하세요");
            yield return WaitForExpression();
            ShowTurn(number, "상성 판정");
            yield return ShowJudgement(Battle.PlayTurn(choice));

            var half = Battle.JustReachedHalfHp;
            if (half == Enemy) sound.PlayEnemyVoice(Enemy.halfHpVoice);
            if (half) yield return Talk(half == Enemy ? half.halfHpLine : null, half == Player ? half.halfHpLine : null);
        }

        IEnumerator ShowJudgement(Turn turn)
        {
            enemyFace.Show(Enemy.expressionSprites[(int)turn.enemy], $"{Enemy.displayName}\n{ExpressionNames[(int)turn.enemy]}");
            playerFace.Show(Player.expressionSprites[(int)turn.player], $"{Player.displayName}\n{ExpressionNames[(int)turn.player]}");
            enemyCard.sprite = expressionButtons[(int)turn.enemy].image.sprite;
            playerCard.sprite = expressionButtons[(int)turn.player].image.sprite;
            resultText.text = turn.outcome == Outcome.Win ? "우세" : turn.outcome == Outcome.Lose ? "열세" : "무승부";
            resultPlaque.SetActive(false);
            ShowStanding(false);
            split.SetActive(true);
            sound.Play(Sfx.FaceReveal);
            sound.PlayPlayerVoice(Player.revealVoice);

            // 양쪽 얼굴이 화면 밖에서 들어와 가운데에서 맞붙는다.
            yield return Animate(slideTime, t =>
            {
                MoveSplitLine(0);
                var outside = Vector3.right * (screenSize.x / 2 * (1 - t));
                enemyFace.transform.localPosition -= outside;
                playerFace.transform.localPosition += outside;
            });
            splitUI.SetActive(true);
            splitSpark.gameObject.SetActive(true);
            yield return Animate(clashTime, _ => MoveSplitLine(UnityEngine.Random.Range(-splitTremble, splitTremble)));

            // 판정 순간에 멈추고 섬광을 터뜨린다.
            splitSpark.enabled = false;
            ShowFlash(1);
            yield return new WaitForSeconds(hitStopTime);
            splitSpark.enabled = true;

            if (turn.outcome == Outcome.Draw)
            {
                sound.Play(Sfx.Draw);
                yield return Animate(drawSwingTime, t =>
                {
                    ShowFlash(1 - t);
                    MoveSplitLine(drawSwing * Mathf.Sin(t * Mathf.PI * 4) * (1 - t));
                });
                splitSpark.gameObject.SetActive(false);
                resultPlaque.SetActive(true);
                yield return new WaitForSeconds(resultTime);
            }
            else
            {
                // 중앙선이 진 쪽으로 밀린다.
                var won = turn.outcome == Outcome.Win;
                var side = won ? -1 : 1;
                sound.Play(Sfx.ResultImpact);
                yield return Animate(pushTime, t =>
                {
                    ShowFlash(1 - t);
                    MoveSplitLine(side * splitPush * (1 - (1 - t) * (1 - t)));
                });
                splitSpark.gameObject.SetActive(false);

                sound.Play(won ? Sfx.EnemyHit : Sfx.PlayerHit);
                sound.PlayPlayerVoice(won ? Player.turnWinVoice : Player.hitVoice);
                sound.PlayEnemyVoice(won ? Enemy.hitVoice : Enemy.turnWinVoice);
                ShowDamage();
                // 이긴 카드는 밝은 이미지(마우스 오버), 진 카드는 어두운 이미지(클릭)로 바꾼다.
                var enemyStates = expressionButtons[(int)turn.enemy].spriteState;
                var playerStates = expressionButtons[(int)turn.player].spriteState;
                enemyCard.sprite = won ? enemyStates.pressedSprite : enemyStates.highlightedSprite;
                playerCard.sprite = won ? playerStates.highlightedSprite : playerStates.pressedSprite;
                // 튜토리얼에는 필살기 대결이 없다.
                if (Battle.Phase == BattlePhase.Finisher && tutorial == null) sound.Play(Sfx.FinisherStart);
                resultPlaque.SetActive(true);
                yield return PlayHit(won ? enemyFace : playerFace, side, won ? enemyPips[Battle.EnemyHp] : playerPips[Battle.PlayerHp]);
            }
            split.SetActive(false);
            splitUI.SetActive(false);
            ShowStanding(true);
            turnGuide.text = "";
        }

        /// <summary>화면이 흔들리고 진 쪽 얼굴이 밀렸다 돌아오며, 방금 줄어든 체력 칸이 깜빡인다.</summary>
        IEnumerator PlayHit(ImageSlot loser, int side, Image lostPip)
        {
            yield return Animate(resultTime, t =>
            {
                var power = Mathf.Max(0, 1 - t * resultTime / shakeTime);
                SetCamera(1, shakeSize * power);
                loser.Nudge(side * recoil * power);
                lostPip.color = t < 1 && (int)(t * 6) % 2 == 0 ? Color.white : EmptyPip;
            });
        }

        /// <summary>zoom이 1보다 작으면 확대한다. 흔들리는 만큼 더 당겨서 화면 밖이 보이지 않게 한다.</summary>
        void SetCamera(float zoom, float shake)
        {
            var offset = UnityEngine.Random.insideUnitCircle * shake;
            view.transform.position = new Vector3(offset.x, offset.y, view.transform.position.z);
            view.orthographicSize = screenSize.y / 2 * zoom - shake;
        }

        /// <summary>화면 전환용 이미지를 하얗게 켠다. 0이면 끈다.</summary>
        void ShowFlash(float strength)
        {
            fade.color = new Color(1, 1, 1, strength * flashAlpha);
            fade.gameObject.SetActive(strength > 0);
        }

        IEnumerator PlayFinisher()
        {
            turnGuide.text = "피니시";
            sound.PlayMusic(Bgm.Finisher);
            ShowUniqueExpression();
            yield return Animate(moveTime, t => fullScreen.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1, t));
            sound.Play(Sfx.FinisherCutIn);
            sound.PlayEnemyVoice(Enemy.uniqueExpressionVoice);
            yield return Talk(Enemy.uniqueExpressionLine, null);

            while (true)
            {
                yield return WaitForExpression();
                ShowFullScreen(Player, Player.expressionSprites[(int)choice], ExpressionNames[(int)choice]);
                yield return new WaitForSeconds(closeUpTime);

                var outcome = Battle.PlayFinisher(choice);
                sound.Play(outcome == Outcome.Win ? Sfx.CounterSuccess : outcome == Outcome.Lose ? Sfx.CounterFail : Sfx.FinisherDraw);
                if (outcome == Outcome.Win) sound.PlayPlayerVoice(Player.counterSuccessVoice);
                if (outcome == Outcome.Lose)
                {
                    sound.PlayPlayerVoice(Player.counterFailVoice);
                    ShowDamage();
                    yield return Animate(moveTime, t => SetCamera(1, 0.3f * (1 - t)));
                }
                if (Battle.Phase != BattlePhase.Finisher) yield break;

                ShowUniqueExpression();
                yield return Talk(outcome == Outcome.Draw ? Enemy.finisherDrawLine : Enemy.finisherFailLine, Battle.JustReachedHalfHp ? Player.halfHpLine : null);
            }
        }

        /// <summary>적의 필살기 표정이 유리처럼 깨지고 그 뒤에서 패배 표정이 드러난다.</summary>
        IEnumerator PlayFinish()
        {
            yield return new WaitForSeconds(finishStopTime);
            fade.color = Color.black;
            fade.gameObject.SetActive(true);
            yield return new WaitForSeconds(blackoutTime);

            ShowUniqueExpression();
            glass.Build(fullScreen.Image, screenSize);
            glass.gameObject.SetActive(true);
            ShowFlash(0);
            sound.Play(Sfx.GlassCrack);
            yield return Animate(crackTime, glass.Crack);

            ShowDefeat(Enemy);
            focusLines.gameObject.SetActive(true);
            sound.Play(Sfx.GlassShatter);
            sound.PlayEnemyVoice(Enemy.defeatVoice);
            yield return Animate(screamTime, t =>
            {
                glass.Fly(t * screamTime);
                focusLines.Strength = 1 - t;
                SetCamera(Mathf.Lerp(finishZoom, 1, 1 - (1 - t) * (1 - t)), finishShake * (1 - t));
            });
            glass.gameObject.SetActive(false);
            focusLines.gameObject.SetActive(false);
            yield return new WaitForSeconds(closeUpTime);
        }

        IEnumerator PlayEnding()
        {
            turnGuide.text = "피니시";
            uniquePanel.SetActive(true);
            sound.Play(Sfx.UniqueUnlock);
            yield return WaitForClick();
            progress.UseUniqueExpression();
            uniquePanel.SetActive(false);

            sound.Play(Sfx.UniqueUse);
            sound.PlayPlayerVoice(Player.uniqueExpressionVoice);
            ShowFullScreen(Player, Player.uniqueExpressionSprite, $"{Player.uniqueExpressionName} 컷인");
            yield return Talk(null, Player.uniqueExpressionLine);
            yield return PlayFinish();
            yield return Fade(1);
            battleUI.SetActive(false);
            // 암전 속에서 왕관을 쓰고, 폭발과 함께 왕좌가 드러난다.
            sound.PlayMusic(Bgm.Ending);
            sound.Play(Sfx.Crown);
            yield return new WaitForSeconds(closeUpTime);
            fullScreen.Show(endingSprite, "엔딩\n새로운 천하제일미의 탄생");
            sound.Play(Sfx.Explosion);
            // 엔딩을 보면 처음 시작할 때처럼 타이틀의 이어하기가 꺼진다.
            StageProgress.ClearSave();
            yield return Fade(0);

            yield return new WaitForSeconds(titleButtonDelay);
            titleButton.gameObject.SetActive(true);
            yield return WaitForClick();
            yield return Fade(1);
            SceneManager.LoadScene("Title");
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
            // 클릭한 프레임에 음량 창이 열렸으면 닫힌 뒤에 진행한다.
            while (!clicked || Time.timeScale == 0) yield return null;
            pointer.Locked = true;
        }

        static IEnumerator Animate(float duration, Action<float> apply)
        {
            for (var time = 0f; time < duration; time += Time.deltaTime)
            {
                apply(time / duration);
                // 일시정지 중에는 흔들림처럼 매번 달라지는 연출도 멈춘다.
                do yield return null;
                while (Time.timeScale == 0);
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
        IEnumerator PlayCutIn(Sprite sprite, Sfx? sfx)
        {
            var width = ((RectTransform)cutIn.canvas.transform).rect.width;
            var rect = cutIn.rectTransform;
            rect.localScale = Vector3.one * (width / rect.rect.width);
            cutIn.sprite = sprite;
            cutIn.gameObject.SetActive(true);
            yield return Animate(moveTime, t => rect.anchoredPosition = new Vector2(Mathf.Lerp(-width, 0, t), 0));
            if (sfx.HasValue) sound.Play(sfx.Value);
            yield return new WaitForSeconds(closeUpTime);
            yield return Animate(moveTime, t => rect.anchoredPosition = new Vector2(Mathf.Lerp(0, width, t), 0));
            cutIn.gameObject.SetActive(false);
        }

        void MoveSplitLine(float x)
        {
            var half = screenSize.x / 2;
            var limit = Mathf.Max(0, half - minFaceWidth);
            x = Mathf.Clamp(x, -limit, limit);
            splitLine.localPosition = new Vector3(x, 0);
            enemyFace.transform.localPosition = new Vector3((x - half) / 2, 0);
            playerFace.transform.localPosition = new Vector3((x + half) / 2, 0);
            enemyFace.Resize(new Vector2(half + x, screenSize.y));
            playerFace.Resize(new Vector2(half - x, screenSize.y));
        }

        void ShowUniqueExpression() => ShowFullScreen(Enemy, Enemy.uniqueExpressionSprite, $"{Enemy.uniqueExpressionName} 컷인");

        void ShowDefeat(CharacterData character) => ShowFullScreen(character, character.defeatSprite, "패배 전용 표정");

        void ShowFullScreen(CharacterData character, Sprite sprite, string imageName)
        {
            ShowStanding(false);
            fullScreen.Show(sprite, $"{character.displayName}\n{imageName}");
        }

        void HideFullScreen()
        {
            fullScreen.Hide();
            ShowStanding(true);
        }

        /// <summary>얼굴을 크게 보여 주는 동안에는 대치 이미지를 숨겨 뒤에 대결 장소 배경만 보이게 한다.</summary>
        void ShowStanding(bool visible)
        {
            enemyStanding.gameObject.SetActive(visible);
            playerStanding.gameObject.SetActive(visible);
        }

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

        void ShowDamage()
        {
            ShowHp();
            sound.Play(Sfx.HpDecrease);
            if (Battle.Phase == BattlePhase.Lost) sound.Play(Sfx.Defeat);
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

        /// <summary>한 명씩 말하고 클릭하면 다음으로 넘어간다. 글자가 나오는 중에 클릭하면 전체를 바로 보여준다.</summary>
        IEnumerator Talk(params DialogueLine[] lines)
        {
            dialogue.gameObject.SetActive(true);
            foreach (var line in lines)
                if (line.text != null) yield return Say((line.isPlayer ? Player : Enemy).displayName, line.text);
            dialogue.gameObject.SetActive(false);
        }

        IEnumerator Say(string speaker, string line)
        {
            speakerName.text = speaker;
            dialogueLine.text = line;
            yield return TypeLine();
            yield return WaitForClick();
            sound.Play(Sfx.DialogueNext);
        }

        IEnumerator TypeLine()
        {
            clicked = false;
            pointer.Locked = false;
            var length = dialogueLine.text.Length;
            sound.StartTyping();
            // 마지막 글자는 기다리지 않고 보여줘야 직후의 클릭을 놓치지 않는다.
            for (var i = 1; i < length && !clicked; i++)
            {
                dialogueLine.maxVisibleCharacters = i;
                yield return new WaitForSeconds(typeTime);
            }
            dialogueLine.maxVisibleCharacters = length;
            sound.StopTyping();
        }
    }
}
