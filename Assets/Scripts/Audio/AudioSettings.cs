using System;
using UnityEngine;

namespace Audio
{
    public static class AudioSettings
    {
        private const string MasterKey = "Settings_MasterVolume";
        private const string EngineKey = "Settings_EngineVolume";
        private const string SkillKey = "Settings_SkillVolume";
        private const string MuteKey = "Settings_IsMuted";
        private const string SpeedUnitKey = "Settings_SpeedUnitKmh";

        private static bool _loaded;
        private static float _masterVolume = 1f;
        private static float _engineVolume = 1f;
        private static float _skillVolume = 1f;
        private static bool _isMuted;
        private static bool _speedUnitKmh = true;

        public static event Action OnSettingsChanged;

        public static float MasterVolume
        {
            get { EnsureLoaded(); return _masterVolume; }
            set
            {
                EnsureLoaded();
                _masterVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MasterKey, _masterVolume);
                ApplyMasterVolume();
                OnSettingsChanged?.Invoke();
            }
        }

        public static float EngineVolume
        {
            get { EnsureLoaded(); return _engineVolume; }
            set
            {
                EnsureLoaded();
                _engineVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(EngineKey, _engineVolume);
                OnSettingsChanged?.Invoke();
            }
        }

        public static float SkillVolume
        {
            get { EnsureLoaded(); return _skillVolume; }
            set
            {
                EnsureLoaded();
                _skillVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SkillKey, _skillVolume);
                OnSettingsChanged?.Invoke();
            }
        }

        public static bool IsMuted
        {
            get { EnsureLoaded(); return _isMuted; }
            set
            {
                EnsureLoaded();
                _isMuted = value;
                PlayerPrefs.SetInt(MuteKey, _isMuted ? 1 : 0);
                ApplyMasterVolume();
                OnSettingsChanged?.Invoke();
            }
        }

        public static bool SpeedUnitKmh
        {
            get { EnsureLoaded(); return _speedUnitKmh; }
            set
            {
                EnsureLoaded();
                _speedUnitKmh = value;
                PlayerPrefs.SetInt(SpeedUnitKey, _speedUnitKmh ? 1 : 0);
                OnSettingsChanged?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
            _engineVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EngineKey, 1f));
            _skillVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SkillKey, 1f));
            _isMuted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            _speedUnitKmh = PlayerPrefs.GetInt(SpeedUnitKey, 1) == 1;

            ApplyMasterVolume();
        }

        public static void ResetDefaults()
        {
            EnsureLoaded();
            _masterVolume = 1f;
            _engineVolume = 1f;
            _skillVolume = 1f;
            _isMuted = false;
            _speedUnitKmh = true;

            PlayerPrefs.SetFloat(MasterKey, _masterVolume);
            PlayerPrefs.SetFloat(EngineKey, _engineVolume);
            PlayerPrefs.SetFloat(SkillKey, _skillVolume);
            PlayerPrefs.SetInt(MuteKey, 0);
            PlayerPrefs.SetInt(SpeedUnitKey, 1);
            Save();

            ApplyMasterVolume();
            OnSettingsChanged?.Invoke();
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }

        private static void ApplyMasterVolume()
        {
            AudioListener.volume = _isMuted ? 0f : _masterVolume;
        }
    }
}
