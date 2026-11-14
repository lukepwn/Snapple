using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Spawns radiant particle bursts upon tactile button clicks.
    /// Includes runtime procedural ParticleSystem generation if unassigned.
    /// </summary>
    public class JuicyParticleController : MonoBehaviour
    {
        public static JuicyParticleController Instance { get; private set; }

        [SerializeField] private ParticleSystem burstParticleSystem;
        [SerializeField] private int particlesPerClick = 16;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (burstParticleSystem == null)
            {
                burstParticleSystem = CreateProceduralParticleSystem();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayBurst(Vector3 worldPosition)
        {
            if (burstParticleSystem == null) return;

            burstParticleSystem.transform.position = worldPosition;
            burstParticleSystem.Emit(particlesPerClick);
        }

        private ParticleSystem CreateProceduralParticleSystem()
        {
            GameObject psObj = new GameObject("ProceduralBurstParticles");
            psObj.transform.SetParent(transform);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(250f, 650f);
            main.startSize = new ParticleSystem.MinMaxCurve(12f, 26f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.85f, 0.2f, 1f), 
                new Color(1f, 0.45f, 0.1f, 1f)
            );
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false; // Emitted manually per click

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 40f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 1f);
            curve.AddKey(1f, 0f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var renderer = psObj.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 10;

            return ps;
        }
    }
}

