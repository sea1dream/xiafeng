using UnityEngine;

namespace GalgameFramework
{
    /// <summary>Applies the same music preference to AudioSources authored in a scene.</summary>
    public sealed class GalgameSceneMusic : MonoBehaviour
    {
        private AudioSource source;
        private DataManager settings;

        public void Bind(AudioSource musicSource)
        {
            if (settings != null) settings.SoundVolumeChanged -= ApplyVolume;
            source = musicSource;
            settings = DataManager.Instance;
            settings.SoundVolumeChanged += ApplyVolume;
            ApplyVolume(settings.SoundVolume);
        }

        private void ApplyVolume(float volume)
        {
            if (source != null) source.volume = volume;
        }

        private void OnDestroy()
        {
            if (settings != null) settings.SoundVolumeChanged -= ApplyVolume;
        }
    }
}
