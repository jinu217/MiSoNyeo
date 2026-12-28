using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MiSoNyeo.Tests
{
    public class BattleDataTests
    {
        BattleConfig config;

        [SetUp]
        public void SetUp() => config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Data/BattleConfig.asset");

        [Test]
        public void Player_MatchesDesign()
        {
            Assert.That(config.player.maxHp, Is.EqualTo(6));
            Assert.That(config.player.uniqueExpressionName, Is.EqualTo("경멸"));
        }

        [Test]
        public void Damage_MatchesDesign()
        {
            Assert.That(config.normalDamage, Is.EqualTo(1));
            Assert.That(config.uniqueDamage, Is.EqualTo(2));
        }

        // 결과 문자열: 상대가 미소, 분노, 냉소, 울상, 무표정일 때 (W 승리, L 패배, D 무승부)
        [Test]
        public void BasicMatchups_MatchDesign()
        {
            Assert.That(config.basicMatchups.Select(Results),
                Is.EqualTo(new[] { "DWWLL", "LDWWL", "LLDWW", "WLLDW", "WWLLD" }));
        }

        [Test]
        public void Stages_MatchDesign()
        {
            Assert.That(config.stages.Select(e => $"{e.uniqueExpressionName} {e.maxHp} {Results(e.uniqueMatchup)}"),
                Is.EqualTo(new[] { "광소 3 LWDLW", "격노 4 WDWLL", "조소 4 DLWWL", "절망 5 WLLWD", "군림 6 LWLDW" }));
        }

        [Test]
        public void UniqueExpressionLines_MatchDesign()
        {
            Assert.That(config.stages.Append(config.player).Select(c => c.uniqueExpressionLine), Is.EqualTo(new[]
            {
                "아하하하! 웃어봐! 아니면 울기라도 하던가!",
                "울든 입을 다물든 상관없어!",
                "아가, 화라도 내보렴. 아니면 그 무뚝뚝한 얼굴로 끝까지 버텨보겠니?",
                "차라리 화를 내든가… 비웃기라도 해줘.",
                "미소와 비웃음, 그 뒤에 숨겨진 네 오만함을 보여봐.",
                "…시시하네.",
            }));
        }

        // 무승부, 카운터 실패 순서
        [Test]
        public void FinisherRepeatLines_MatchDesign()
        {
            Assert.That(config.stages.Select(e => new[] { e.finisherDrawLine, e.finisherFailLine }), Is.EqualTo(new[]
            {
                new[] { "어라? 아직 안 끝났네!", "아하하! 같이 웃거나 울어보라니까!" },
                new[] { "뭐야, 너도 화났냐?!", "울든가, 아예 입을 다물든가 해!" },
                new[] { "어머, 따라서 웃는 건 별로 재미없는데?", "아가, 화라도 내보렴. 아니면 차라리 무시해 보겠니?" },
                new[] { "…아무런 반응도 없는 거야?", "차라리 화를 내거나… 나를 비웃어 줘." },
                new[] { "눈물로 왕관을 얻을 수는 없네.", "미소조차 지을 수 없는 건가? 나를 비웃어 보아도 좋네." },
            }));
        }

        [Test]
        public void BossName_MatchesDesign() => Assert.That(config.stages[^1].displayName, Is.EqualTo("챔피언"));

        [Test]
        public void SituationLines_MatchDesign()
        {
            Assert.That(config.stages.Prepend(config.player).Select(c => new[] { c.startLine, c.halfHpLine, c.winLine, c.loseLine }), Is.EqualTo(new[]
            {
                new[] { "쓸데없는 말은 됐어. 시작하지.", "…방심했군.", "예상대로네.", "…판단을 잘못했어." },
                new[] { "표정 대결? 재밌겠다! 잘 부탁해!", "어라? 나 질지도 모르겠네!", "앗, 내가 이겼다!", "에에… 벌써 끝이야?" },
                new[] { "뭘 쳐다봐? 자신 있냐?", "이 자식이… 아직 안 끝났어!", "거봐. 상대가 안 되잖아.", "…씨, 한 번만 더 해." },
                new[] { "어머, 우리 아가. 언니랑 놀고 싶었어?", "어머나… 예쁘게 봐줬더니 버릇이 없어졌네?", "착하지? 다음부터는 자기 분수를 아는 거야.", "후후… 다 큰 줄 알았더니, 나도 아직 멀었네." },
                new[] { "저기… 꼭 싸워야 하는 거야?", "나… 조금 무서워졌어.", "내가… 이긴 거야?", "역시 나는 안 되는구나…" },
                new[] { "자, 마지막 무대를 시작해 볼까?", "훌륭해. 이제야 즐거워지는군.", "아직 네게는 무대가 좁군.", "…완벽한 막내림이군." },
            }));
        }

        // 스테이지마다 전투 전, 전투 후 순서다. 모두 적이 먼저 말하고 번갈아 이어진다.
        [Test]
        public void StageDialogues_MatchDesign()
        {
            var scenes = config.stages.SelectMany(e => new[] { e.beforeBattle, e.afterBattle }).ToArray();

            Assert.That(scenes.Select(s => s.Select(l => l.text).ToArray()), Is.EqualTo(new[]
            {
                new[] { "있지, 너도 긴장돼? 난 아까부터 심장이 두근거려!", "긴장할 시간에 이길 생각이나 하는 게 어때?", "헤헤, 그렇지? 나도 최선을 다할게!" },
                new[] { "아하하! 졌는데 이렇게 재밌는 건 처음이야!", "지고도 그렇게 웃을 수 있다니, 신기하네.", "헤헤! 있지, 우리 한 판만 더 하면 안 돼?" },
                new[] { "딱 봐도 재수 없게 생겼네.", "거울 보고 하는 말이야?", "…너 오늘 제대로 걸렸다." },
                new[] { "아, 존나 분하네…", "입만큼 실력도 좋았으면 이겼을 텐데.", "꺼져, 씨발." },
                new[] { "어머, 우리 아가도 천하제일미가 되고 싶었니?", "그 나이에도 참가할 수 있나 보네.", "……후후. 버릇없어라." },
                new[] { "후후… 우리 아가가 언니를 이겨버렸네?", "나잇값 좀 하지 그래.", "끝까지 얄미운 아이구나, 정말." },
                new[] { "저기… 나처럼 평범한 애한테 지면 부끄럽지 않을까…?", "그건 걱정해 주는 거야, 도발하는 거야?", "아, 아니야! 그런 뜻은 아니었는데…" },
                new[] { "역시 나는 천하제일미가 될 수 없는 거구나…", "다음에는 시작하기도 전에 포기하지 마.", "…응. 고마워." },
                new[] { "그 유명한 전대 천하제일미의 딸인가. 그 명성에 걸맞은 모습을 보여주게.", "응. 그 왕관을 되찾으러 왔어.", "후후. 새로운 주인이 될 자격이 있는지 확인해 보도록 하지." },
                new[] { "훌륭하군. 하지만 자네만의 아름다움은 아직 보지 못했어.", "그래? 그럼 마지막으로 보여줄게." },
            }));
            Assert.That(scenes.SelectMany(s => s.Select((l, i) => l.isPlayer == (i % 2 == 1))), Is.All.True);
        }

        // 아직 받지 못한 음성은 파일과 칸이 모두 비어 있어야 한다. 파일을 넣고 연결하지 않으면 실패한다.
        [Test]
        public void Voices_AreInDesignNumberOrder()
        {
            var player = config.player;
            AssertVoices("P", player.startVoice, player.revealVoice, player.turnWinVoice, player.hitVoice,
                player.counterSuccessVoice, player.counterFailVoice, player.defeatVoice, player.uniqueExpressionVoice);

            for (var i = 0; i < config.stages.Length; i++)
            {
                var enemy = config.stages[i];
                AssertVoices($"E{i + 1}", enemy.beforeBattleVoice, enemy.startVoice, enemy.turnWinVoice, enemy.hitVoice,
                    enemy.halfHpVoice, enemy.uniqueExpressionVoice, enemy.defeatVoice, enemy.afterBattleVoice);
            }

            var mother = config.tutorial;
            AssertVoices("M", mother.beforeBattleVoice, mother.guideVoice, mother.wrongVoice, mother.correctVoice,
                mother.hitVoice, mother.afterBattleVoice);
        }

        static void AssertVoices(string character, params AudioClip[] voices)
        {
            for (var i = 0; i < voices.Length; i++)
            {
                var path = $"Assets/voice_sfx_pack/VOICE_{character}_{i + 1:00}.mp3";
                Assert.That(voices[i], Is.EqualTo(AssetDatabase.LoadAssetAtPath<AudioClip>(path)), path);
            }
        }

        [Test]
        public void Tendencies_MatchDesign()
        {
            Assert.That(config.stages.Select(e => (e.tendency, e.tendencyChance)), Is.EqualTo(new[]
            {
                (AiTendency.RepeatAfterWin, 0.5f),
                (AiTendency.ChangeAfterLoss, 0.6f),
                (AiTendency.CounterLastExpression, 0.65f),
                (AiTendency.AvoidRecentLosses, 0.7f),
                (AiTendency.CounterHabit, 0.75f),
            }));
        }

        static string Results(Matchup matchup) =>
            string.Concat(Enumerable.Range(0, 5).Select(i => "LDW"[(int)ExpressionJudge.Judge(matchup, (Expression)i)]));
    }
}
