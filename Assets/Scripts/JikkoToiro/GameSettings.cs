using UnityEngine;

namespace JikkoToiro
{
    /// <summary>
    /// プレイヤーが変えられる設定(マウス感度・上下反転・視野角・音量・画面の揺れ・歩くときの揺れ・タイム表示・全画面)。PlayerPrefs に保存する。
    /// 値を変えたら Apply() で反映し、設定画面を閉じる時に Save() する。
    /// </summary>
    public static class GameSettings
    {
        public const float DefaultSensitivity = 1f, DefaultFov = 70f, DefaultMaster = 0.8f, DefaultSfx = 1f, DefaultAmbient = 1f;
        const float BaseSfx = 0.8f, BaseAmbient = 0.25f; // Juice の元の音量(設定の 100% がこの値)

        public static float Sensitivity = DefaultSensitivity; // 0.25〜3 倍
        public static bool InvertY;
        public static float Fov = DefaultFov;                 // 60〜100 度
        public static float MasterVolume = DefaultMaster;     // 0〜1
        public static float SfxVolume = DefaultSfx;           // 0〜1(効果音)
        public static float AmbientVolume = DefaultAmbient;   // 0〜1(環境音)
        public static bool ShowTimer = true;
        public static float EffectStrength = 1f;               // 0〜1(画面の揺れ・フラッシュ・止め)
        public static bool HeadBob = true;                     // 歩くときのカメラと手元の揺れ(酔いやすい人は切る)

        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Sensitivity = PlayerPrefs.GetFloat("jikko_set_sens", DefaultSensitivity);
            InvertY = PlayerPrefs.GetInt("jikko_set_invert", 0) == 1;
            Fov = PlayerPrefs.GetFloat("jikko_set_fov", DefaultFov);
            MasterVolume = PlayerPrefs.GetFloat("jikko_set_master", DefaultMaster);
            SfxVolume = PlayerPrefs.GetFloat("jikko_set_sfx", DefaultSfx);
            AmbientVolume = PlayerPrefs.GetFloat("jikko_set_ambient", DefaultAmbient);
            ShowTimer = PlayerPrefs.GetInt("jikko_set_timer", 1) == 1;
            EffectStrength = PlayerPrefs.GetFloat("jikko_set_effect", 1f);
            HeadBob = PlayerPrefs.GetInt("jikko_set_bob", 1) == 1;
            Apply();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("jikko_set_sens", Sensitivity);
            PlayerPrefs.SetInt("jikko_set_invert", InvertY ? 1 : 0);
            PlayerPrefs.SetFloat("jikko_set_fov", Fov);
            PlayerPrefs.SetFloat("jikko_set_master", MasterVolume);
            PlayerPrefs.SetFloat("jikko_set_sfx", SfxVolume);
            PlayerPrefs.SetFloat("jikko_set_ambient", AmbientVolume);
            PlayerPrefs.SetInt("jikko_set_timer", ShowTimer ? 1 : 0);
            PlayerPrefs.SetFloat("jikko_set_effect", EffectStrength);
            PlayerPrefs.SetInt("jikko_set_bob", HeadBob ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ResetToDefault()
        {
            Sensitivity = DefaultSensitivity;
            InvertY = false;
            Fov = DefaultFov;
            MasterVolume = DefaultMaster;
            SfxVolume = DefaultSfx;
            AmbientVolume = DefaultAmbient;
            ShowTimer = true;
            EffectStrength = 1f;
            HeadBob = true;
            Apply();
        }

        /// <summary>音量を反映する(感度・視野角は PlayerController が毎フレーム読む)。</summary>
        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            var j = Juice.I;
            if (j != null)
            {
                j.sfxVolume = BaseSfx * SfxVolume;
                j.ambientVolume = BaseAmbient * AmbientVolume;
            }
        }
    }
}
