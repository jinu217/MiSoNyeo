using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiSoNyeo
{
    /// <summary>타이틀 메뉴. 시작이나 이어하기를 누르면 전투 씬으로 넘어간다.</summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] SoundPlayer sound;
        [SerializeField] QuillPointer pointer;
        [SerializeField] Button startButton;
        [SerializeField] Button continueButton;
        [SerializeField] Button quitButton;
        [Tooltip("화면 전체를 덮는 검은 이미지")]
        [SerializeField] Image fade;
        [SerializeField] float fadeTime = 0.5f;

        void Awake()
        {
            continueButton.interactable = StageProgress.HasSave;

            startButton.onClick.AddListener(() => TryEnterBattle(true));
            continueButton.onClick.AddListener(() => TryEnterBattle(false));
            quitButton.onClick.AddListener(Quit);
#if UNITY_WEBGL && !UNITY_EDITOR
            // 브라우저에서 Application.Quit을 부르면 창은 닫히지 않고 화면만 멈춘다.
            quitButton.gameObject.SetActive(false);
#endif
        }

        void Start() => sound.PlayMusic(Bgm.Title);

        /// <summary>여러 손가락으로 동시에 눌러도 먼저 들어온 입력 하나만 처리한다. 음량 창이 열려 있으면 무시한다.</summary>
        void TryEnterBattle(bool startOver)
        {
            if (!pointer.Locked && Time.timeScale > 0) StartCoroutine(EnterBattle(startOver));
        }

        IEnumerator EnterBattle(bool startOver)
        {
            sound.Play(Sfx.ButtonSelect);
            pointer.Locked = true;
            fade.gameObject.SetActive(true);
            for (var time = 0f; time < fadeTime; time += Time.deltaTime)
            {
                fade.color = new Color(0, 0, 0, time / fadeTime);
                yield return null;
            }
            fade.color = Color.black;
            StageProgress.StartOver = startOver;
            SceneManager.LoadScene("Battle");
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
