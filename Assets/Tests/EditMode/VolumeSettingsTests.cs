using NUnit.Framework;
using UnityEngine;

namespace MiSoNyeo.Tests
{
    [TestFixture(VolumeChannel.Voice, 0.8f)]
    [TestFixture(VolumeChannel.Music, 0.6f)]
    public class VolumeSettingsTests
    {
        readonly VolumeChannel channel;
        readonly float initial;
        float? originalLevel;
        int? originalMute;

        public VolumeSettingsTests(VolumeChannel channel, float initial)
        {
            this.channel = channel;
            this.initial = initial;
        }

        [SetUp]
        public void SetUp()
        {
            var key = VolumeSettings.Key(channel);
            var muteKey = VolumeSettings.MuteKey(channel);
            originalLevel = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetFloat(key) : null;
            originalMute = PlayerPrefs.HasKey(muteKey) ? PlayerPrefs.GetInt(muteKey) : null;
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(muteKey);
        }

        // 테스트가 에디터에 저장된 실제 설정을 바꾸지 않게 되돌린다.
        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(VolumeSettings.Key(channel));
            PlayerPrefs.DeleteKey(VolumeSettings.MuteKey(channel));
            if (originalLevel.HasValue) PlayerPrefs.SetFloat(VolumeSettings.Key(channel), originalLevel.Value);
            if (originalMute.HasValue) PlayerPrefs.SetInt(VolumeSettings.MuteKey(channel), originalMute.Value);
            PlayerPrefs.Save();
        }

        [Test]
        public void Volume_StartsAtDefault() => Assert.That(VolumeSettings.GetVolume(channel), Is.EqualTo(initial));

        [Test]
        public void Mute_SilencesAndKeepsLevel()
        {
            VolumeSettings.SetLevel(channel, 0.3f);

            VolumeSettings.SetMuted(channel, true);
            Assert.That((VolumeSettings.GetVolume(channel), VolumeSettings.GetLevel(channel)), Is.EqualTo((0f, 0.3f)));

            VolumeSettings.SetMuted(channel, false);
            Assert.That(VolumeSettings.GetVolume(channel), Is.EqualTo(0.3f));
        }
    }
}
