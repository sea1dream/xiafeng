using System;
using UnityEngine;

namespace GalgameFramework
{
    public sealed class DataManager : MonoBehaviour
    {
        private const string SoundVolumeKey = "Settings.SoundVolume";
        private const string SfxVolumeKey = "Settings.SfxVolume";
        private const float DefaultVolume = 0.8f;

        private static DataManager instance;

        [SerializeField, Range(0f, 1f)] private float soundVolume = DefaultVolume;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = DefaultVolume;

        public static DataManager Instance
        {
            get
            {
                if (instance != null)
                {
                    return instance;
                }

                instance = FindAnyObjectByType<DataManager>();
                if (instance != null)
                {
                    instance.Initialize();
                    return instance;
                }

                var gameObject = new GameObject(nameof(DataManager));
                instance = gameObject.AddComponent<DataManager>();
                instance.Initialize();
                return instance;
            }
        }

        public event Action<float> SoundVolumeChanged;
        public event Action<float> SfxVolumeChanged;

        public float SoundVolume
        {
            get => soundVolume;
            set => SetSoundVolume(value);
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set => SetSfxVolume(value);
        }

        public float MusicVolume
        {
            get => SoundVolume;
            set => SoundVolume = value;
        }

        public float EffectVolume
        {
            get => SfxVolume;
            set => SfxVolume = value;
        }

        private bool initialized;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            Initialize();
        }

        private void Initialize()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            DontDestroyOnLoad(gameObject);
            soundVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SoundVolumeKey, DefaultVolume));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, DefaultVolume));
        }

        private void SetSoundVolume(float value)
        {
            var clampedValue = Mathf.Clamp01(value);
            if (Mathf.Approximately(soundVolume, clampedValue))
            {
                return;
            }

            soundVolume = clampedValue;
            PlayerPrefs.SetFloat(SoundVolumeKey, soundVolume);
            PlayerPrefs.Save();
            SoundVolumeChanged?.Invoke(soundVolume);
        }

        private void SetSfxVolume(float value)
        {
            var clampedValue = Mathf.Clamp01(value);
            if (Mathf.Approximately(sfxVolume, clampedValue))
            {
                return;
            }

            sfxVolume = clampedValue;
            PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
            PlayerPrefs.Save();
            SfxVolumeChanged?.Invoke(sfxVolume);
        }
    }
}
