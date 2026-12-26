using UnityEngine;

namespace MAMO.Audio
{
    /// <summary>
    /// Synthesizes crisp runtime sound effects procedurally so the game has audio
    /// feedback out of the box on Android without requiring external audio asset packs.
    /// </summary>
    public sealed class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _chronoSource;

        private AudioClip _playerShotClip;
        private AudioClip _enemyShotClip;
        private AudioClip _reloadClip;
        private AudioClip _hitConfirmClip;
        private AudioClip _botEliminatedClip;
        private AudioClip _chronoActivateClip;
        private AudioClip _chronoDeactivateClip;
        private AudioClip _pickupClip;
        private AudioClip _victoryClip;
        private AudioClip _defeatClip;
        private AudioClip _uiClickClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _chronoSource = gameObject.AddComponent<AudioSource>();
            _chronoSource.playOnAwake = false;
            _chronoSource.spatialBlend = 0f;

            GenerateClips();
        }

        public void PlayPlayerShot() => PlayOneShot(_playerShotClip, 0.36f, Random.Range(0.95f, 1.07f));
        public void PlayEnemyShot() => PlayOneShot(_enemyShotClip, 0.16f, Random.Range(0.85f, 1.12f));
        public void PlayReload() => PlayOneShot(_reloadClip, 0.45f, 1f);
        public void PlayHitConfirm() => PlayOneShot(_hitConfirmClip, 0.42f, 1.05f);
        public void PlayBotEliminated() => PlayOneShot(_botEliminatedClip, 0.55f, 1f);
        public void PlayPickup() => PlayOneShot(_pickupClip, 0.42f, 1f);
        public void PlayVictory() => PlayOneShot(_victoryClip, 0.6f, 1f);
        public void PlayDefeat() => PlayOneShot(_defeatClip, 0.55f, 1f);
        public void PlayUiClick() => PlayOneShot(_uiClickClip, 0.3f, 1f);

        public void PlayChronoActivate()
        {
            if (_chronoActivateClip == null) return;
            _chronoSource.pitch = 1f;
            _chronoSource.PlayOneShot(_chronoActivateClip, 0.6f);
        }

        public void PlayChronoDeactivate()
        {
            if (_chronoDeactivateClip == null) return;
            _chronoSource.pitch = 1f;
            _chronoSource.PlayOneShot(_chronoDeactivateClip, 0.45f);
        }

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume);
        }

        private void GenerateClips()
        {
            _playerShotClip = BuildSweepClip("SFX_PlayerShot", 0.11f, 820f, 170f, 0.45f, noiseMix: 0.25f);
            _enemyShotClip = BuildSweepClip("SFX_EnemyShot", 0.09f, 440f, 110f, 0.35f, noiseMix: 0.35f);
            _reloadClip = BuildDualBlipClip("SFX_Reload", 0.28f, 320f, 610f);
            _hitConfirmClip = BuildSweepClip("SFX_HitConfirm", 0.06f, 1480f, 920f, 0.4f, noiseMix: 0f);
            _botEliminatedClip = BuildDualBlipClip("SFX_Kill", 0.32f, 540f, 880f);
            _chronoActivateClip = BuildSweepClip("SFX_ChronoOn", 0.55f, 520f, 65f, 0.65f, noiseMix: 0.08f);
            _chronoDeactivateClip = BuildSweepClip("SFX_ChronoOff", 0.4f, 85f, 420f, 0.45f, noiseMix: 0.05f);
            _pickupClip = BuildDualBlipClip("SFX_Pickup", 0.22f, 660f, 1040f);
            _victoryClip = BuildTriadClip("SFX_Victory", 0.72f, new[] { 440f, 554.37f, 659.25f, 880f });
            _defeatClip = BuildTriadClip("SFX_Defeat", 0.65f, new[] { 330f, 293.66f, 246.94f, 196f });
            _uiClickClip = BuildSweepClip("SFX_UiClick", 0.04f, 980f, 680f, 0.3f, noiseMix: 0f);
        }

        private static AudioClip BuildSweepClip(string name, float duration, float startHz, float endHz, float amp, float noiseMix)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(256, Mathf.CeilToInt(sampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float hz = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * hz / sampleRate;
                float env = Mathf.Pow(1f - t, 1.8f);
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * amp, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildDualBlipClip(string name, float duration, float hzA, float hzB)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(256, Mathf.CeilToInt(sampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float hz = t < 0.45f ? hzA : hzB;
                float localT = t < 0.45f ? (t / 0.45f) : ((t - 0.45f) / 0.55f);
                float env = Mathf.Sin(Mathf.Clamp01(localT) * Mathf.PI) * 0.45f;
                phase += 2f * Mathf.PI * hz / sampleRate;
                data[i] = Mathf.Sin(phase) * env;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildTriadClip(string name, float duration, float[] notes)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(512, Mathf.CeilToInt(sampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                int idx = Mathf.Clamp(Mathf.FloorToInt(t * notes.Length), 0, notes.Length - 1);
                float segT = (t * notes.Length) - idx;
                float env = (1f - segT * 0.55f) * (1f - t * 0.25f) * 0.4f;
                phase += 2f * Mathf.PI * notes[idx] / sampleRate;
                data[i] = Mathf.Sin(phase) * env;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
