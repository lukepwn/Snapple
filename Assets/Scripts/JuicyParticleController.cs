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
        [SerializeField] private ParticleSystem shatterParticleSystem;
        [SerializeField] private int particlesPerClick = 16;
        [SerializeField] private int shardsPerShatter = 32;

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

            if (shatterParticleSystem == null)
            {
                shatterParticleSystem = CreateProceduralShatterSystem();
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

        /// <summary>Retints the per-click burst particles (used by the skin system).</summary>
        public void SetBurstColors(Color colorA, Color colorB)
        {
            if (burstParticleSystem == null) return;

            var main = burstParticleSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        }

        public void PlayShatterBurst(Vector3 worldPosition, Color shardColor)
        {
            if (shatterParticleSystem == null) return;

            var main = shatterParticleSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                shardColor,
                new Color(1f, 0.95f, 0.5f, 1f)
            );

            shatterParticleSystem.transform.position = worldPosition;
            shatterParticleSystem.Emit(shardsPerShatter);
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

        private ParticleSystem CreateProceduralShatterSystem()
        {
            GameObject psObj = new GameObject("ProceduralShatterParticles");
            psObj.transform.SetParent(transform);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(450f, 1050f);
            main.startSize = new ParticleSystem.MinMaxCurve(18f, 38f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 20f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 1.2f);
            curve.AddKey(0.8f, 0.9f);
            curve.AddKey(1f, 0f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var rotationOverLifetime = ps.rotationOverLifetime;
            rotationOverLifetime.enabled = true;
            rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-360f, 360f);

            var renderer = psObj.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 15;

            return ps;
        }
    }
}

