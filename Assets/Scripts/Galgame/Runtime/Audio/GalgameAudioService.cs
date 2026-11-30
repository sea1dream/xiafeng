using System.Collections;
using UnityEngine;

namespace GalgameFramework
{
    public sealed class GalgameAudioService : MonoBehaviour
    {
        public AudioSource bgmSource;
        public AudioSource sfxSource;
        public AudioSource ambienceSource;
        [Min(0.1f)] public float pageTurnMaxSeconds = 1.1f;
        [Min(0f)] public float bgmFadeSeconds = 0.42f;
        [Min(0f)] public float ambienceFadeSeconds = 0.50f;
        [Range(0f, 1f)] public float ambienceGain = 0.34f;

        private GalgameConfig config;
        private string currentBgmKey;
        private string currentAmbienceKey;
        private Coroutine managedSfxStopCoroutine;
        private Coroutine bgmFadeCoroutine;
        private Coroutine ambienceFadeCoroutine;
        private float bgmFadeFactor = 1f;
        private float ambienceFadeFactor = 1f;
        private DataManager dataManager;

        public string CurrentBgmKey => currentBgmKey;
        public string CurrentAmbienceKey => currentAmbienceKey;

        public void Initialize(GalgameConfig runtimeConfig)
        {
            config = runtimeConfig;
            BindDataManager();
            EnsureSources();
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
            if (bgmFadeCoroutine != null)
            {
                StopCoroutine(bgmFadeCoroutine);
                bgmFadeCoroutine = null;
            }

            if (!Application.isPlaying || bgmFadeSeconds <= 0.01f)
            {
                bgmFadeFactor = 1f;
                bgmSource.clip = clip;
                bgmSource.loop = true;
                ApplyBgmVolume();
                bgmSource.Play();
                return;
            }

            bgmFadeCoroutine = StartCoroutine(FadeSwitchBgm(clip, bgmFadeSeconds));
        }

        public void StopBgm()
        {
            EnsureSources();
            currentBgmKey = string.Empty;
            if (bgmFadeCoroutine != null)
            {
                StopCoroutine(bgmFadeCoroutine);
                bgmFadeCoroutine = null;
            }

            if (!Application.isPlaying || !bgmSource.isPlaying || bgmFadeSeconds <= 0.01f)
            {
                bgmFadeFactor = 1f;
                bgmSource.Stop();
                bgmSource.clip = null;
                return;
            }

            bgmFadeCoroutine = StartCoroutine(FadeOutAndStopBgm(bgmFadeSeconds * 0.75f));
        }

        public void PlayAmbience(string resourceKey)
        {
            EnsureSources();
            if (string.IsNullOrWhiteSpace(resourceKey))
            {
                StopAmbience();
                return;
            }

            if (string.Equals(currentAmbienceKey, resourceKey, System.StringComparison.OrdinalIgnoreCase) && ambienceSource.isPlaying)
            {
                return;
            }

            var clip = LoadClip(config.sfxResourcePath, resourceKey);
            if (clip == null)
            {
                return;
            }

            currentAmbienceKey = resourceKey;
            if (ambienceFadeCoroutine != null)
            {
                StopCoroutine(ambienceFadeCoroutine);
                ambienceFadeCoroutine = null;
            }

            if (!Application.isPlaying || ambienceFadeSeconds <= 0.01f)
            {
                ambienceFadeFactor = 1f;
                ambienceSource.clip = clip;
                ambienceSource.loop = true;
                ApplyAmbienceVolume();
                ambienceSource.Play();
                return;
            }

            ambienceFadeCoroutine = StartCoroutine(FadeSwitchAmbience(clip, ambienceFadeSeconds));
        }

        public void StopAmbience()
        {
            EnsureSources();
            currentAmbienceKey = string.Empty;
            if (ambienceFadeCoroutine != null)
            {
                StopCoroutine(ambienceFadeCoroutine);
                ambienceFadeCoroutine = null;
            }

            if (!Application.isPlaying || !ambienceSource.isPlaying || ambienceFadeSeconds <= 0.01f)
            {
                ambienceFadeFactor = 1f;
                ambienceSource.Stop();
                ambienceSource.clip = null;
                return;
            }

            ambienceFadeCoroutine = StartCoroutine(FadeOutAndStopAmbience(ambienceFadeSeconds * 0.7f));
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

        private IEnumerator FadeSwitchBgm(AudioClip nextClip, float duration)
        {
            if (bgmSource.isPlaying && bgmSource.clip != null && bgmFadeFactor > 0.01f)
            {
                var startFactor = bgmFadeFactor;
                var elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    bgmFadeFactor = Mathf.Lerp(startFactor, 0f, Mathf.Clamp01(elapsed / duration));
                    ApplyBgmVolume();
                    yield return null;
                }
            }

            bgmSource.Stop();
            bgmSource.clip = nextClip;
            bgmSource.loop = true;
            bgmFadeFactor = 0f;
            ApplyBgmVolume();
            bgmSource.Play();

            var inElapsed = 0f;
            while (inElapsed < duration)
            {
                inElapsed += Time.unscaledDeltaTime;
                bgmFadeFactor = Mathf.Clamp01(inElapsed / duration);
                ApplyBgmVolume();
                yield return null;
            }

            bgmFadeFactor = 1f;
            ApplyBgmVolume();
            bgmFadeCoroutine = null;
        }

        private IEnumerator FadeOutAndStopBgm(float duration)
        {
            var startFactor = bgmFadeFactor;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                bgmFadeFactor = Mathf.Lerp(startFactor, 0f, Mathf.Clamp01(elapsed / duration));
                ApplyBgmVolume();
                yield return null;
            }

            bgmSource.Stop();
            bgmSource.clip = null;
            bgmFadeFactor = 1f;
            ApplyBgmVolume();
            bgmFadeCoroutine = null;
        }

        private IEnumerator FadeSwitchAmbience(AudioClip nextClip, float duration)
        {
            if (ambienceSource.isPlaying && ambienceSource.clip != null && ambienceFadeFactor > 0.01f)
            {
                var startFactor = ambienceFadeFactor;
                var elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    ambienceFadeFactor = Mathf.Lerp(startFactor, 0f, Mathf.Clamp01(elapsed / duration));
                    ApplyAmbienceVolume();
                    yield return null;
                }
            }

            ambienceSource.Stop();
            ambienceSource.clip = nextClip;
            ambienceSource.loop = true;
            ambienceFadeFactor = 0f;
            ApplyAmbienceVolume();
            ambienceSource.Play();

            var inElapsed = 0f;
            while (inElapsed < duration)
            {
                inElapsed += Time.unscaledDeltaTime;
                ambienceFadeFactor = Mathf.Clamp01(inElapsed / duration);
                ApplyAmbienceVolume();
                yield return null;
            }

            ambienceFadeFactor = 1f;
            ApplyAmbienceVolume();
            ambienceFadeCoroutine = null;
        }

        private IEnumerator FadeOutAndStopAmbience(float duration)
        {
            var startFactor = ambienceFadeFactor;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                ambienceFadeFactor = Mathf.Lerp(startFactor, 0f, Mathf.Clamp01(elapsed / duration));
                ApplyAmbienceVolume();
                yield return null;
            }

            ambienceSource.Stop();
            ambienceSource.clip = null;
            ambienceFadeFactor = 1f;
            ApplyAmbienceVolume();
            ambienceFadeCoroutine = null;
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

            if (ambienceSource == null)
            {
                ambienceSource = gameObject.AddComponent<AudioSource>();
            }

            bgmSource.playOnAwake = false;
            bgmSource.spatialBlend = 0f;

            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.spatialBlend = 0f;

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

            ApplyBgmVolume();
            ApplySfxVolume();
            ApplyAmbienceVolume();
        }

        private void ApplyBgmVolume()
        {
            if (bgmSource != null && dataManager != null)
            {
                bgmSource.volume = dataManager.SoundVolume * bgmFadeFactor;
            }
        }

        private void ApplySfxVolume()
        {
            if (sfxSource != null && dataManager != null)
            {
                sfxSource.volume = dataManager.SfxVolume;
            }
        }

        private void ApplyAmbienceVolume()
        {
            if (ambienceSource != null && dataManager != null)
            {
                ambienceSource.volume = dataManager.SfxVolume * ambienceGain * ambienceFadeFactor;
            }
        }

        private void HandleSoundVolumeChanged(float volume)
        {
            if (bgmSource != null)
            {
                bgmSource.volume = volume * bgmFadeFactor;
            }
        }

        private void HandleSfxVolumeChanged(float volume)
        {
            if (sfxSource != null)
            {
                sfxSource.volume = volume;
            }

            if (ambienceSource != null)
            {
                ambienceSource.volume = volume * ambienceGain * ambienceFadeFactor;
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
