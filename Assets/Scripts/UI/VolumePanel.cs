using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MiSoNyeo
{
    /// <summary>모든 씬에서 같은 자리에 있는 스피커 버튼과 음량 설정 창. 바꾼 값은 바로 적용하고 창을 닫을 때 저장한다.</summary>
    public class VolumePanel : MonoBehaviour
    {
        [Serializable]
        struct Row
        {
            public Slider slider;
            public Image fill;
            public TMP_Text percent;
            public Toggle mute;
        }

        [SerializeField] SoundPlayer sound;
        [SerializeField] Button openButton;
        [Tooltip("스피커 버튼을 누르면 켜지는 설정 창")]
        [SerializeField] GameObject panel;
        [Tooltip("VolumeChannel 순서")]
        [SerializeField] Row[] rows;
        [SerializeField] Button closeButton;

        [Header("스피커 버튼 그림")]
        [SerializeField] Image speaker;
        [SerializeField] Sprite speakerOn;
        [Tooltip("모든 채널을 음소거했을 때")]
        [SerializeField] Sprite speakerMuted;

        void Awake()
        {
            for (var i = 0; i < rows.Length; i++)
            {
                var channel = (VolumeChannel)i;
                rows[i].slider.SetValueWithoutNotify(VolumeSettings.GetLevel(channel));
                rows[i].mute.SetIsOnWithoutNotify(VolumeSettings.IsMuted(channel));
                rows[i].slider.onValueChanged.AddListener(level =>
                {
                    VolumeSettings.SetLevel(channel, level);
                    Refresh();
                });
                rows[i].mute.onValueChanged.AddListener(muted =>
                {
                    sound.Play(Sfx.ButtonSelect);
                    VolumeSettings.SetMuted(channel, muted);
                    Refresh();
                });
            }
            openButton.onClick.AddListener(() =>
            {
                sound.Play(Sfx.ButtonSelect);
                panel.SetActive(true);
            });
            closeButton.onClick.AddListener(() =>
            {
                sound.Play(Sfx.Back);
                panel.SetActive(false);
                PlayerPrefs.Save();
            });
            Refresh();
        }

        /// <summary>저장된 설정을 소리와 화면에 적용한다.</summary>
        void Refresh()
        {
            sound.ApplyVolume();
            for (var i = 0; i < rows.Length; i++)
            {
                var channel = (VolumeChannel)i;
                var muted = VolumeSettings.IsMuted(channel);
                rows[i].percent.text = $"{Mathf.RoundToInt(VolumeSettings.GetLevel(channel) * 100)}%";
                rows[i].slider.interactable = !muted;
                rows[i].fill.color = muted ? Color.gray : Color.white;
            }
            speaker.sprite = rows.Select((_, i) => VolumeSettings.IsMuted((VolumeChannel)i)).All(muted => muted) ? speakerMuted : speakerOn;
        }
    }
}
