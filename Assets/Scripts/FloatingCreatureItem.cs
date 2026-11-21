using System;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Individual pooled zero-gravity creature entity inside the observation sanctuary.
    /// Simulates smooth non-linear harmonic floating, elastic boundary bouncing,
    /// click shockwave physics, and tractor-beam harvest launches with zero GC allocations.
    /// </summary>
    public class FloatingCreatureItem : MonoBehaviour
    {
        public enum State
        {
            Inactive,
            Floating,
            BeamingOut,
            WarpStampede
        }

        [Header("Component References")]
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image creatureGraphic;

        // Physics parameters
        private Vector2 position;
        private Vector2 velocity;
        private float angle;
        private float angularVelocity;
        private float wobblePhase;
        private float naturalFrequency;
        private float cruiseSpeed = 28f;
        private float steerSeed;
        private float steerTime;
        private float steerRate = 0.45f;
        private float pulse;
        private float pulseVelocity;

        // Boundary bounds
        private Vector2 minBounds;
        private Vector2 maxBounds;

        // Animation / Beam State
        private State currentState = State.Inactive;
        private float beamTimer = 0f;
        private float beamDuration = 0.38f;
        private Vector3 baseScale = Vector3.one;
        private Action<FloatingCreatureItem> onBeamComplete;
        private int speciesIndex = 0;

        private void Awake()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (creatureGraphic == null) creatureGraphic = GetComponent<Image>();
        }

        /// <summary>
        /// Spawns / resets the creature at a given position inside the sanctuary bounds.
        /// </summary>
        public void Initialize(
            Vector2 spawnPos,
            Vector2 minB,
            Vector2 maxB,
            Sprite sprite,
            Color tint,
            float visualScale,
            int species)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (creatureGraphic == null) creatureGraphic = GetComponent<Image>();

            speciesIndex = species;
            
            // Guarantee valid boundary dimensions (min < max)
            if (minB.x >= maxB.x || minB.y >= maxB.y)
            {
                minBounds = new Vector2(-420f, -140f);
                maxBounds = new Vector2(420f, 140f);
            }
            else
            {
                minBounds = minB;
                maxBounds = maxB;
            }

            position = spawnPos;
            rectTransform.anchoredPosition = position;

            // Random subtle drift velocity and gentle spin
            velocity = new Vector2(UnityEngine.Random.Range(-18f, 18f), UnityEngine.Random.Range(-14f, 14f));
            angularVelocity = UnityEngine.Random.Range(-25f, 25f);
            angle = UnityEngine.Random.Range(-12f, 12f);
            wobblePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            naturalFrequency = UnityEngine.Random.Range(2.2f, 3.4f);
            cruiseSpeed = UnityEngine.Random.Range(22f, 36f);
            steerSeed = UnityEngine.Random.Range(0f, 100f);
            steerTime = UnityEngine.Random.Range(0f, 50f);
            steerRate = UnityEngine.Random.Range(0.35f, 0.6f);
            pulse = 0f;
            pulseVelocity = 0f;

            baseScale = new Vector3(visualScale, visualScale, 1f);
            rectTransform.localScale = baseScale;
            rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);

            if (creatureGraphic != null)
            {
                creatureGraphic.sprite = sprite;
                creatureGraphic.color = tint;
                creatureGraphic.raycastTarget = false;
            }

            currentState = State.Floating;
            beamTimer = 0f;
            gameObject.SetActive(true);
        }

        public void UpdatePhysics(float dt)
        {
            if (currentState == State.Inactive) return;

            if (currentState == State.BeamingOut)
            {
                UpdateBeamOut(dt);
                return;
            }

            if (currentState == State.WarpStampede)
            {
                UpdateWarpStampede(dt);
                return;
            }

            // 1. Continuous meandering: the heading slowly rotates via smooth noise so motion never stops
            wobblePhase += dt * naturalFrequency;
            steerTime += dt * steerRate;
            float turn = (Mathf.PerlinNoise(steerTime, steerSeed) - 0.5f) * 2f * (55f * Mathf.Deg2Rad) * dt;
            float cs = Mathf.Cos(turn);
            float sn = Mathf.Sin(turn);
            velocity = new Vector2(velocity.x * cs - velocity.y * sn, velocity.x * sn + velocity.y * cs);
            velocity.x += Mathf.Sin(wobblePhase) * 14f * dt;
            velocity.y += Mathf.Cos(wobblePhase * 0.85f) * 12f * dt;
            angularVelocity += Mathf.Sin(wobblePhase * 0.7f) * 9f * dt;

            // 2. Elliptical centering buoyancy: only active once a creature drifts toward the walls
            Vector2 center = (minBounds + maxBounds) * 0.5f;
            Vector2 half = (maxBounds - minBounds) * 0.5f;
            float nx = (position.x - center.x) / Mathf.Max(1f, half.x * 0.82f);
            float ny = (position.y - center.y) / Mathf.Max(1f, half.y * 0.82f);
            if ((nx * nx) + (ny * ny) > 1f)
            {
                Vector2 toCenter = center - position;
                velocity += toCenter.normalized * (26f * dt);
            }

            // 3. Cruise-speed governor: never stall, never run away after impulses
            float speed = velocity.magnitude;
            if (speed < cruiseSpeed)
            {
                Vector2 dir = speed > 0.5f
                    ? velocity / speed
                    : new Vector2(Mathf.Cos(wobblePhase), Mathf.Sin(wobblePhase));
                velocity += dir * ((cruiseSpeed - speed) * Mathf.Min(1f, dt * 2f));
            }
            else if (speed > cruiseSpeed * 1.25f)
            {
                velocity *= Mathf.Clamp01(1f - (0.6f * dt));
                if (speed > 240f) velocity *= 240f / speed;
            }

            angularVelocity *= Mathf.Clamp01(1f - (0.95f * dt));

            position += velocity * dt;
            angle += angularVelocity * dt;

            // Elastic squash & stretch spring (beam contact reaction)
            pulseVelocity += ((-420f * pulse) - (14f * pulseVelocity)) * dt;
            pulse += pulseVelocity * dt;
            rectTransform.localScale = new Vector3(
                baseScale.x * (1f + (pulse * 0.25f)),
                baseScale.y * (1f - (pulse * 0.25f)),
                1f);

            // 3. Soft elastic boundary containment with safe dimensions
            float radiusX = 26f * baseScale.x;
            float radiusY = 22f * baseScale.y;

            float safeMinX = Mathf.Min(minBounds.x, maxBounds.x - 50f);
            float safeMaxX = Mathf.Max(maxBounds.x, minBounds.x + 50f);
            float safeMinY = Mathf.Min(minBounds.y, maxBounds.y - 40f);
            float safeMaxY = Mathf.Max(maxBounds.y, minBounds.y + 40f);

            if (position.x < safeMinX + radiusX)
            {
                position.x = safeMinX + radiusX;
                velocity.x = Mathf.Abs(velocity.x) * 0.72f;
                angularVelocity += UnityEngine.Random.Range(-25f, 25f);
            }
            else if (position.x > safeMaxX - radiusX)
            {
                position.x = safeMaxX - radiusX;
                velocity.x = -Mathf.Abs(velocity.x) * 0.72f;
                angularVelocity += UnityEngine.Random.Range(-25f, 25f);
            }

            if (position.y < safeMinY + radiusY)
            {
                position.y = safeMinY + radiusY;
                velocity.y = Mathf.Abs(velocity.y) * 0.72f;
            }
            else if (position.y > safeMaxY - radiusY)
            {
                position.y = safeMaxY - radiusY;
                velocity.y = -Mathf.Abs(velocity.y) * 0.72f;
            }

            rectTransform.anchoredPosition = position;
            rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        /// <summary>
        /// Applies physical impulse shockwave from user click.
        /// </summary>
        public void ApplyImpulse(Vector2 clickAnchoredPos, float maxForce)
        {
            if (currentState != State.Floating) return;

            Vector2 diff = position - clickAnchoredPos;
            float distSqr = diff.sqrMagnitude;
            if (distSqr < 0.001f) diff = new Vector2(0f, 1f);

            float dist = Mathf.Sqrt(distSqr);
            float factor = Mathf.Clamp01(1f - (dist / 450f));
            float impulseMagnitude = factor * maxForce;

            Vector2 dir = diff / dist;
            velocity += dir * impulseMagnitude + new Vector2(0f, factor * 40f);
            angularVelocity += (dir.x > 0 ? -1f : 1f) * (impulseMagnitude * 1.8f);
        }

        /// <summary>
        /// Direct tractor-beam strike: kicks the creature upward and triggers an elastic squash spring.
        /// </summary>
        public void OnBeamContact(float strength)
        {
            if (currentState != State.Floating) return;

            velocity.y += 120f * strength;
            pulseVelocity += 9f * strength;
            angularVelocity += UnityEngine.Random.Range(-70f, 70f) * strength;
        }

        /// <summary>
        /// Beam column collision: shoves creatures inside the beam radius sideways, out of the column.
        /// </summary>
        public void OnBeamPassNearby(float beamX, float beamRadius, float pushForce)
        {
            if (currentState != State.Floating) return;

            float dx = position.x - beamX;
            float ad = Mathf.Abs(dx);
            if (ad >= beamRadius) return;

            float side = dx >= 0f ? 1f : -1f;
            velocity.x += side * pushForce * (1f - (ad / beamRadius));
            angularVelocity += -side * pushForce * 0.4f;
        }

        /// <summary>
        /// Applies reciprocal personal-space push force away from neighboring creatures.
        /// Prevents stacking and clumping.
        /// </summary>
        public void ApplyRepulsion(Vector2 otherPos, float minDistance, float pushStrength)
        {
            if (currentState != State.Floating) return;

            Vector2 diff = position - otherPos;
            float distSqr = diff.sqrMagnitude;
            if (distSqr < minDistance * minDistance && distSqr > 0.001f)
            {
                float dist = Mathf.Sqrt(distSqr);
                float overlap = (minDistance - dist) / minDistance;
                Vector2 push = (diff / dist) * (overlap * pushStrength);
                velocity += push;
            }
        }

        /// <summary>
        /// Triggers celebratory tractor-beam rescue launch.
        /// </summary>
        public void TriggerBeamOut(Action<FloatingCreatureItem> onComplete)
        {
            if (currentState == State.BeamingOut || currentState == State.Inactive) return;

            currentState = State.BeamingOut;
            beamTimer = 0f;
            onBeamComplete = onComplete;
            angularVelocity += UnityEngine.Random.Range(-180f, 180f);
        }

        /// <summary>
        /// Triggers high-speed celebratory warp stampede on tier shatter.
        /// </summary>
        public void TriggerWarpStampede(Action<FloatingCreatureItem> onComplete)
        {
            if (currentState == State.Inactive) return;

            currentState = State.WarpStampede;
            beamTimer = 0f;
            onBeamComplete = onComplete;
            velocity = new Vector2(UnityEngine.Random.Range(-80f, 80f), UnityEngine.Random.Range(450f, 750f));
        }

        private void UpdateBeamOut(float dt)
        {
            beamTimer += dt;
            float progress = Mathf.Clamp01(beamTimer / beamDuration);

            // Upward beam ascension with squash & stretch
            position.y += 340f * dt;
            angle += angularVelocity * dt * 1.6f;

            float stretchY = Mathf.Lerp(baseScale.y, baseScale.y * 1.45f, progress);
            float squashX = Mathf.Lerp(baseScale.x, baseScale.x * 0.45f, progress);
            rectTransform.localScale = new Vector3(squashX, stretchY, 1f);

            // Alpha fade
            if (creatureGraphic != null)
            {
                Color c = creatureGraphic.color;
                c.a = Mathf.Clamp01(1f - progress);
                creatureGraphic.color = c;
            }

            rectTransform.anchoredPosition = position;
            rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);

            if (beamTimer >= beamDuration)
            {
                currentState = State.Inactive;
                gameObject.SetActive(false);
                onBeamComplete?.Invoke(this);
            }
        }

        private void UpdateWarpStampede(float dt)
        {
            beamTimer += dt;
            float progress = Mathf.Clamp01(beamTimer / 0.32f);

            position += velocity * dt;
            rectTransform.anchoredPosition = position;

            if (creatureGraphic != null)
            {
                Color c = creatureGraphic.color;
                c.a = Mathf.Clamp01(1f - progress * 1.2f);
                creatureGraphic.color = c;
            }

            if (beamTimer >= 0.32f)
            {
                currentState = State.Inactive;
                gameObject.SetActive(false);
                onBeamComplete?.Invoke(this);
            }
        }

        public State CurrentState => currentState;
        public Vector2 Position => position;
        public int SpeciesIndex => speciesIndex;
    }
}

