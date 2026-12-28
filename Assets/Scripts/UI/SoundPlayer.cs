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

    /// <summary>효과음을 겹쳐서 재생한다.</summary>
    public class SoundPlayer : MonoBehaviour
    {
        [SerializeField] AudioSource source;
        [Tooltip("대사가 나오는 동안 SFX_004를 반복 재생한다.")]
        [SerializeField] AudioSource typing;
        [Tooltip("SFX_001부터 번호 순서")]
        [SerializeField] AudioClip[] clips;

        public void Play(Sfx sfx) => source.PlayOneShot(clips[(int)sfx - 1]);

        public void StartTyping() => typing.Play();

        public void StopTyping() => typing.Stop();
    }
}
