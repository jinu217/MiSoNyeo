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
        [SerializeField] Button volumeButton;
        [SerializeField] VolumePanel volumePanel;
        [Tooltip("화면 전체를 덮는 검은 이미지")]
        [SerializeField] Image fade;
        [SerializeField] float fadeTime = 0.5f;

        void Awake()
        {
            continueButton.interactable = StageProgress.HasSave;
            volumePanel.Refresh();

            startButton.onClick.AddListener(() => StartCoroutine(EnterBattle(true)));
            continueButton.onClick.AddListener(() => StartCoroutine(EnterBattle(false)));
            quitButton.onClick.AddListener(Quit);
            volumeButton.onClick.AddListener(() =>
            {
                sound.Play(Sfx.ButtonSelect);
                volumePanel.gameObject.SetActive(true);
            });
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
