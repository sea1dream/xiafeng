using UnityEngine;

namespace GalgameFramework
{
    public sealed class GalgameAudioService : MonoBehaviour
    {
        public AudioSource bgmSource;
        public AudioSource sfxSource;

        private GalgameConfig config;
        private string currentBgmKey;

        public void Initialize(GalgameConfig runtimeConfig)
        {
            config = runtimeConfig;
            EnsureSources();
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
                sfxSource.PlayOneShot(clip);
            }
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
