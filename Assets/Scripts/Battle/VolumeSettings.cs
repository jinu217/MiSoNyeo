using UnityEngine;

namespace MiSoNyeo
{
    public enum VolumeChannel
    {
        Voice,
        Music,
    }

    /// <summary>음량 설정. 모든 씬에서 같은 값을 쓰도록 PlayerPrefs에 둔다.</summary>
    public static class VolumeSettings
    {
        public static string Key(VolumeChannel channel) => $"Misonyeo.Audio.{channel}";
        public static string MuteKey(VolumeChannel channel) => Key(channel) + ".Mute";

        public static float GetLevel(VolumeChannel channel) =>
            PlayerPrefs.GetFloat(Key(channel), channel == VolumeChannel.Voice ? 0.8f : 0.6f);

        public static void SetLevel(VolumeChannel channel, float level) => PlayerPrefs.SetFloat(Key(channel), level);

        public static bool IsMuted(VolumeChannel channel) => PlayerPrefs.GetInt(MuteKey(channel)) != 0;

        public static void SetMuted(VolumeChannel channel, bool muted) => PlayerPrefs.SetInt(MuteKey(channel), muted ? 1 : 0);

        /// <summary>실제로 들리는 음량. 음소거해도 슬라이더 값은 남는다.</summary>
        public static float GetVolume(VolumeChannel channel) => IsMuted(channel) ? 0 : GetLevel(channel);
    }
}
