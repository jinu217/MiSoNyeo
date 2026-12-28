using System.Collections.Generic;
using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>기획서의 효과음 목록. 값은 SFX 번호와 같다.</summary>
    public enum Sfx
    {
        ButtonHover = 1,
        ButtonSelect,
        Back,
        DialogueType,
        DialogueNext,
        WrongChoice,
        BattleStart,
        FaceReveal,
        ResultImpact,
        EnemyHit,
        PlayerHit,
        Draw,
        HpDecrease,
        FinisherStart,
        FinisherCutIn,
        CounterSuccess,
        CounterFail,
        FinisherDraw,
        Victory,
        Defeat,
        StageChange,
        UniqueUnlock,
        UniqueUse,
        Crown,
        Explosion,
        GlassCrack,
        GlassShatter,
    }

    /// <summary>효과음은 겹쳐서, 음성은 말하는 쪽마다 하나씩 재생한다.</summary>
    public class SoundPlayer : MonoBehaviour
    {
        [SerializeField] AudioSource source;
        [Tooltip("대사가 나오는 동안 SFX_004를 반복 재생한다.")]
        [SerializeField] AudioSource typing;
        [Tooltip("SFX_001부터 번호 순서")]
        [SerializeField] AudioClip[] clips;

        [SerializeField] AudioSource playerVoice;
        [SerializeField] AudioSource enemyVoice;
        [Tooltip("같은 음성을 다시 재생하기까지의 최소 간격(초)")]
        [SerializeField] float voiceInterval = 5f;

        readonly Dictionary<AudioClip, float> voiceTimes = new();

        public void Play(Sfx sfx) => source.PlayOneShot(clips[(int)sfx - 1]);

        public void StartTyping() => typing.Play();

        public void StopTyping() => typing.Stop();

        public void PlayPlayerVoice(AudioClip clip) => PlayVoice(playerVoice, clip);

        public void PlayEnemyVoice(AudioClip clip) => PlayVoice(enemyVoice, clip);

        public void StopVoices()
        {
            playerVoice.Stop();
            enemyVoice.Stop();
        }

        void PlayVoice(AudioSource speaker, AudioClip clip)
        {
            if (!clip || (voiceTimes.TryGetValue(clip, out var last) && Time.time - last < voiceInterval)) return;

            voiceTimes[clip] = Time.time;
            speaker.clip = clip;
            speaker.Play();
        }
    }
}
