using System.Collections.Generic;
using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// High-performance audio player for rapid-fire juicy clicking.
    /// Features AudioSource pooling, pitch jitter, combo pitch escalation,
    /// card navigation sounds, and built-in procedural transient synthesis fallback.
    /// </summary>
    public class JuicyAudioManager : MonoBehaviour
    {
        public static JuicyAudioManager Instance { get; private set; }

        [Header("Audio Clips (Optional - auto-synthesized if empty)")]
        [SerializeField] private AudioClip highSnapClip;
        [SerializeField] private AudioClip bassThudClip;
        [SerializeField] private AudioClip goldenChimeClip;
        [SerializeField] private AudioClip cardSnapClip;
        [SerializeField] private AudioClip slotUnlockClip;
        [SerializeField] private AudioClip shatterCrashClip;

        [Header("Juice Parameters")]
        [Range(0.01f, 0.2f)]
        [SerializeField] private float pitchJitter = 0.06f;
        [SerializeField] private float comboPitchStep = 0.02f;
        [SerializeField] private float maxComboPitch = 2.2f;
        [SerializeField] private float comboCooldown = 0.35f;
        [SerializeField] private int poolSize = 24;

        private readonly List<AudioSource> audioPool = new List<AudioSource>();
        private int currentPoolIndex = 0;
        private float currentComboPitch = 1.0f;
        private float lastClickTime = -1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializePool();

            if (highSnapClip == null) highSnapClip = GenerateProceduralSnapClip();
            if (bassThudClip == null) bassThudClip = GenerateProceduralThudClip();
            if (goldenChimeClip == null) goldenChimeClip = GenerateProceduralGoldenChimeClip();
            if (cardSnapClip == null) cardSnapClip = GenerateProceduralCardSnapClip();
            if (slotUnlockClip == null) slotUnlockClip = GenerateProceduralSlotUnlockClip();
            if (shatterCrashClip == null) shatterCrashClip = GenerateProceduralShatterClip();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializePool()
        {
            for (int i = 0; i < poolSize; i++)
            {
                GameObject sourceObj = new GameObject($"AudioSource_{i}");
                sourceObj.transform.SetParent(transform);
                AudioSource src = sourceObj.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f; // 2D crisp UI audio
                audioPool.Add(src);
            }
        }

        private AudioSource GetAvailableSource()
        {
            AudioSource src = audioPool[currentPoolIndex];
            currentPoolIndex = (currentPoolIndex + 1) % audioPool.Count;
            return src;
        }

        /// <summary>
        /// Plays layered click transient with pitch variation and combo progression.
        /// </summary>
        public void PlayJuicyClick()
        {
            float now = Time.unscaledTime;
            if (now - lastClickTime < comboCooldown)
            {
                currentComboPitch = Mathf.Min(currentComboPitch + comboPitchStep, maxComboPitch);
            }
            else
            {
                currentComboPitch = 1.0f;
            }
            lastClickTime = now;

            float randomizedPitch = currentComboPitch * (1.0f + Random.Range(-pitchJitter, pitchJitter));

            if (highSnapClip != null)
            {
                AudioSource highSource = GetAvailableSource();
                highSource.pitch = randomizedPitch;
                highSource.volume = 0.9f;
                highSource.PlayOneShot(highSnapClip);
            }

            if (bassThudClip != null)
            {
                AudioSource bassSource = GetAvailableSource();
                bassSource.pitch = randomizedPitch * 0.92f;
                bassSource.volume = 0.65f;
                bassSource.PlayOneShot(bassThudClip);
            }
        }

        /// <summary>
        /// Plays heavy dual-layer shatter explosion sound.
        /// </summary>
        public void PlayShatterExplosion()
        {
            if (shatterCrashClip != null)
            {
                AudioSource src = GetAvailableSource();
                src.pitch = 1.0f + Random.Range(-0.04f, 0.04f);
                src.volume = 1f;
                src.PlayOneShot(shatterCrashClip);
            }

            if (bassThudClip != null)
            {
                AudioSource bass = GetAvailableSource();
                bass.pitch = 0.65f; // Extra deep bass rumble
                bass.volume = 0.95f;
                bass.PlayOneShot(bassThudClip);
            }
        }

        /// <summary>
        /// High-speed rapid pitch ramp for spamming the dispenser.
        /// </summary>
        public void PlayRapidSpamClick()
        {
            float now = Time.unscaledTime;
            if (now - lastClickTime < comboCooldown)
            {
                currentComboPitch = Mathf.Min(currentComboPitch + 0.045f, maxComboPitch);
            }
            else
            {
                currentComboPitch = 1.0f;
            }
            lastClickTime = now;

            float randomizedPitch = currentComboPitch * (1.0f + Random.Range(-0.04f, 0.04f));

            if (highSnapClip != null)
            {
                AudioSource src = GetAvailableSource();
                src.pitch = randomizedPitch * 1.25f;
                src.volume = 0.85f;
                src.PlayOneShot(highSnapClip);
            }
        }

        /// <summary>
        /// Celebratory golden chime when a 5x boost is consumed or high value drop occurs.
        /// </summary>
        public void PlayGoldenHarvest()
        {
            if (goldenChimeClip != null)
            {
                AudioSource src = GetAvailableSource();
                src.pitch = 1.0f + Random.Range(-0.05f, 0.05f);
                src.volume = 0.95f;
                src.PlayOneShot(goldenChimeClip);
            }
        }

        /// <summary>
        /// Crisp card shuffle/elevation acoustic pop.
        /// </summary>
        public void PlayCardElevate()
        {
            if (cardSnapClip != null)
            {
                AudioSource src = GetAvailableSource();
                src.pitch = 1.15f + Random.Range(-0.03f, 0.03f);
                src.volume = 0.7f;
                src.PlayOneShot(cardSnapClip);
            }
        }

        /// <summary>
        /// Card returning to hand fan.
        /// </summary>
        public void PlayCardReturn()
        {
            if (cardSnapClip != null)
            {
                AudioSource src = GetAvailableSource();
                src.pitch = 0.85f + Random.Range(-0.03f, 0.03f);
                src.volume = 0.5f;
                src.PlayOneShot(cardSnapClip);
            }
        }

        /// <summary>
        /// Triumphant lock-in sound for slot unlocks.
        /// </summary>
        public void PlaySlotUnlock()
        {
            if (slotUnlockClip != null)
            {
                AudioSource src = GetAvailableSource();
                src.pitch = 1.0f;
                src.volume = 1f;
                src.PlayOneShot(slotUnlockClip);
            }
        }

        private AudioClip GenerateProceduralSnapClip()
        {
            int sampleRate = 44100;
            float duration = 0.055f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];
            float freq = 1200f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float env = Mathf.Exp(-progress * 18f);
                float curFreq = Mathf.Lerp(freq, 350f, progress * progress);
                float wave = Mathf.Sin(2f * Mathf.PI * curFreq * t);
                float noise = (Random.value * 2f - 1f) * Mathf.Exp(-progress * 35f) * 0.4f;
                samples[i] = Mathf.Clamp(wave * env + noise, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ProceduralSnap", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip GenerateProceduralThudClip()
        {
            int sampleRate = 44100;
            float duration = 0.08f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float env = Mathf.Exp(-progress * 14f);
                float curFreq = Mathf.Lerp(180f, 60f, progress);
                samples[i] = Mathf.Sin(2f * Mathf.PI * curFreq * t) * env;
            }

            AudioClip clip = AudioClip.Create("ProceduralThud", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip GenerateProceduralGoldenChimeClip()
        {
            int sampleRate = 44100;
            float duration = 0.22f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float env = Mathf.Exp(-progress * 8f);
                // Dual high-frequency harmonics (1046Hz & 2093Hz)
                float wave1 = Mathf.Sin(2f * Mathf.PI * 1046.5f * t);
                float wave2 = Mathf.Sin(2f * Mathf.PI * 1567.98f * t) * 0.5f;
                float wave3 = Mathf.Sin(2f * Mathf.PI * 2093.0f * t) * 0.25f;
                samples[i] = (wave1 + wave2 + wave3) * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create("ProceduralGoldenChime", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip GenerateProceduralCardSnapClip()
        {
            int sampleRate = 44100;
            float duration = 0.045f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float env = Mathf.Exp(-progress * 22f);
                float curFreq = Mathf.Lerp(800f, 220f, progress);
                samples[i] = Mathf.Sin(2f * Mathf.PI * curFreq * t) * env;
            }

            AudioClip clip = AudioClip.Create("ProceduralCardSnap", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip GenerateProceduralSlotUnlockClip()
        {
            int sampleRate = 44100;
            float duration = 0.35f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float env = Mathf.Exp(-progress * 6f);
                // Ascending major chord (C5, E5, G5, C6)
                float chordFreq = progress < 0.25f ? 523.25f : (progress < 0.5f ? 659.25f : (progress < 0.75f ? 783.99f : 1046.5f));
                samples[i] = Mathf.Sin(2f * Mathf.PI * chordFreq * t) * env * 0.6f;
            }

            AudioClip clip = AudioClip.Create("ProceduralSlotUnlock", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip GenerateProceduralShatterClip()
        {
            int sampleRate = 44100;
            float duration = 0.28f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float env = Mathf.Exp(-progress * 11f);

                // High-frequency noise crackle + descending resonant metal chime
                float noise = (Random.value * 2f - 1f) * 0.7f;
                float metalChime = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(2400f, 600f, progress) * t) * 0.45f;
                samples[i] = (noise + metalChime) * env;
            }

            AudioClip clip = AudioClip.Create("ProceduralShatter", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
