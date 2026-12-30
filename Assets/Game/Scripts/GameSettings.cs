using UnityEngine;

namespace P67
{
    public static class GameSettings
    {
        public static float Volume
        {
            get => PlayerPrefs.GetFloat("p67_volume", 0.8f);
            set { PlayerPrefs.SetFloat("p67_volume", value); Apply(); }
        }
        public static float Mouse
        {
            get => PlayerPrefs.GetFloat("p67_mouse", 0.4f);
            set => PlayerPrefs.SetFloat("p67_mouse", value);
        }
        public static float Brightness
        {
            get => PlayerPrefs.GetFloat("p67_brightness", 0.45f);
            set => PlayerPrefs.SetFloat("p67_brightness", value);
        }
        public static void Apply() => AudioListener.volume = Volume;
    }
}
