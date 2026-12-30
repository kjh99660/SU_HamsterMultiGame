using UnityEngine;

namespace Assets.Scripts
{
    // 내 컴퓨터에 남는 설정(P-186)과 꾸민 모습(P-210). 처음 값은 DATA-04다.
    public static class GameSettings
    {
        public const float MinSensitivity = 0.2f, MaxSensitivity = 3f;

        public static float Music = 0.8f, Effects = 0.8f, Sensitivity = 1f;
        public static bool Calm;              // 화면 흔들림 줄이기. 켜면 화면이 떨리거나 기울지 않는다
        public static HamsterStyle Style;

        public static void Load()
        {
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat("hm_music", 0.8f));
            Effects = Mathf.Clamp01(PlayerPrefs.GetFloat("hm_effects", 0.8f));
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("hm_sensitivity", 1f), MinSensitivity, MaxSensitivity);
            Calm = PlayerPrefs.GetInt("hm_calm", 0) == 1;
            if (!HamsterStyle.TryParse(PlayerPrefs.GetString("hm_style", ""), out Style)) Style = new HamsterStyle { Vest = 1 };
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("hm_music", Music);
            PlayerPrefs.SetFloat("hm_effects", Effects);
            PlayerPrefs.SetFloat("hm_sensitivity", Sensitivity);
            PlayerPrefs.SetInt("hm_calm", Calm ? 1 : 0);
            PlayerPrefs.SetString("hm_style", Style.Key);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            Music = Effects = 0.8f;
            Sensitivity = 1f;
            Calm = false;
        }
    }
}
