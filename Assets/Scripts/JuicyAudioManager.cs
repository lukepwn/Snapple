using System.Collections.Generic;
using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// High-performance audio player for rapid-fire juicy clicking.
    /// Features AudioSource pooling, pitch jitter, combo pitch escalation,
    /// and built-in procedural transient synthesis fallback.
    /// </summary>
    public class JuicyAudioManager : MonoBehaviour
    {
        public static JuicyAudioManager Instance { get; private set; }

        [Header("Audio Clips (Optional - auto-synthesized if empty)")]
        [SerializeField] private AudioClip highSnapClip;
        [SerializeField] private AudioClip bassThudClip;

        [Header("Juice Parameters")]
        [Range(0.01f, 0.2f)]
        [SerializeField] private float pitchJitter = 0.06f;
        [SerializeField] private float comboPitchStep = 0.015f;
        [SerializeField] private float maxComboPitch = 1.35f;
        [SerializeField] private float comboCooldown = 0.45f;
        [SerializeField] private int poolSize = 16;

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

            if (highSnapClip == null)
            {
                highSnapClip = GenerateProceduralSnapClip();
            }
            if (bassThudClip == null)
            {
                bassThudClip = GenerateProceduralThudClip();
            }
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

            // Layer 1: High crisp snap
            if (highSnapClip != null)
            {
                AudioSource highSource = GetAvailableSource();
                highSource.pitch = randomizedPitch;
                highSource.volume = 0.9f;
                highSource.PlayOneShot(highSnapClip);
            }

            // Layer 2: Bass tactile thud for mechanical weight
            if (bassThudClip != null)
            {
                AudioSource bassSource = GetAvailableSource();
                bassSource.pitch = randomizedPitch * 0.92f;
                bassSource.volume = 0.65f;
                bassSource.PlayOneShot(bassThudClip);
            }
        }

        /// <summary>
        /// Synthesizes a crisp, punchy metallic snap waveform on-the-fly.
        /// </summary>
        private AudioClip GenerateProceduralSnapClip()
        {
            int sampleRate = 44100;
            float duration = 0.055f; // 55ms snappy transient
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            float freq = 1200f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                
                // Exponential decay envelope
                float env = Mathf.Exp(-progress * 18f);
                
                // Frequency sweep downwards for punch
                float curFreq = Mathf.Lerp(freq, 350f, progress * progress);
                float wave = Mathf.Sin(2f * Mathf.PI * curFreq * t);
                
                // Subtle noise attack for tactile crunch
                float noise = (Random.value * 2f - 1f) * Mathf.Exp(-progress * 35f) * 0.4f;
                samples[i] = Mathf.Clamp(wave * env + noise, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("ProceduralSnap", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Synthesizes a low-end acoustic thud waveform for tactile button depression weight.
        /// </summary>
        private AudioClip GenerateProceduralThudClip()
        {
            int sampleRate = 44100;
            float duration = 0.08f; // 80ms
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
    }
}

