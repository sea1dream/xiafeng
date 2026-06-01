using System.Collections;
using UnityEngine;

namespace GalgameFramework
{
    public sealed class GalgameAudioService : MonoBehaviour
    {
        public AudioSource bgmSource;
        public AudioSource sfxSource;
        [Min(0.1f)] public float pageTurnMaxSeconds = 1.1f;

        private GalgameConfig config;
        private string currentBgmKey;
        private Coroutine managedSfxStopCoroutine;
        private DataManager dataManager;

        public void Initialize(GalgameConfig runtimeConfig)
        {
            config = runtimeConfig;
            EnsureSources();
            BindDataManager();
        }

        private void OnDestroy()
        {
            if (dataManager == null)
            {
                return;
            }

            dataManager.SoundVolumeChanged -= HandleSoundVolumeChanged;
            dataManager.SfxVolumeChanged -= HandleSfxVolumeChanged;
        }

        public void PlayBgm(string resourceKey)
        {
            EnsureSources();
            if (string.IsNullOrWhiteSpace(resourceKey) || currentBgmKey == resourceKey)
            {
                return;
            }

            var clip = LoadClip(config.bgmResourcePath, resourceKey);
            if (clip == null)
            {
                return;
            }

            currentBgmKey = resourceKey;
            bgmSource.clip = clip;
            bgmSource.loop = true;
            bgmSource.Play();
        }

        public void StopBgm()
        {
            EnsureSources();
            currentBgmKey = string.Empty;
            bgmSource.Stop();
            bgmSource.clip = null;
        }

        public void PlaySfx(string resourceKey)
        {
            EnsureSources();
            var clip = LoadClip(config.sfxResourcePath, resourceKey);
            if (clip != null)
            {
                if (IsManagedShortSfx(resourceKey))
                {
                    PlayManagedSfx(clip, pageTurnMaxSeconds);
                    return;
                }

                ClearManagedSfx();
                sfxSource.PlayOneShot(clip);
            }
        }

        private void PlayManagedSfx(AudioClip clip, float maxSeconds)
        {
            ClearManagedSfx();
            sfxSource.clip = clip;
            sfxSource.loop = false;
            sfxSource.Play();
            managedSfxStopCoroutine = StartCoroutine(StopManagedSfxAfter(clip, maxSeconds));
        }

        private IEnumerator StopManagedSfxAfter(AudioClip expectedClip, float seconds)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, seconds));
            if (sfxSource != null && sfxSource.clip == expectedClip)
            {
                sfxSource.Stop();
                sfxSource.clip = null;
            }

            managedSfxStopCoroutine = null;
        }

        private void ClearManagedSfx()
        {
            if (managedSfxStopCoroutine != null)
            {
                StopCoroutine(managedSfxStopCoroutine);
                managedSfxStopCoroutine = null;
            }

            if (sfxSource != null && sfxSource.clip != null)
            {
                sfxSource.Stop();
                sfxSource.clip = null;
            }
        }

        private static bool IsManagedShortSfx(string resourceKey)
        {
            return string.Equals((resourceKey ?? string.Empty).Trim(), "page_turn", System.StringComparison.OrdinalIgnoreCase);
        }

        private void EnsureSources()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }

            bgmSource.playOnAwake = false;
            bgmSource.spatialBlend = 0f;

            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

            ApplyVolumes();
        }

        private void BindDataManager()
        {
            if (dataManager != null)
            {
                return;
            }

            dataManager = DataManager.Instance;
            dataManager.SoundVolumeChanged += HandleSoundVolumeChanged;
            dataManager.SfxVolumeChanged += HandleSfxVolumeChanged;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (dataManager == null)
            {
                dataManager = DataManager.Instance;
            }

            if (bgmSource != null)
            {
                bgmSource.volume = dataManager.SoundVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.volume = dataManager.SfxVolume;
            }
        }

        private void HandleSoundVolumeChanged(float volume)
        {
            if (bgmSource != null)
            {
                bgmSource.volume = volume;
            }
        }

        private void HandleSfxVolumeChanged(float volume)
        {
            if (sfxSource != null)
            {
                sfxSource.volume = volume;
            }
        }

        private AudioClip LoadClip(string root, string resourceKey)
        {
            if (string.IsNullOrWhiteSpace(resourceKey))
            {
                return null;
            }

            var path = string.IsNullOrWhiteSpace(root)
                ? resourceKey
                : $"{root.TrimEnd('/')}/{resourceKey.TrimStart('/')}";
            var clip = Resources.Load<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogWarning($"Missing galgame audio Resources/{path}.");
            }

            return clip;
        }
    }
}
