# Mobile Development & Anti-Slop Engineering Rules

## 1. Zero-Placeholder Policy

- Every script, method, and function must be 100% complete and fully implemented.
- Do NOT use `// TODO: Implement later`, mock logic, or half-finished stubs.
- All code must compile cleanly without warnings or errors.

## 2. High-Performance Mobile Allocations (Zero-GC Hot Path)

- **Zero Allocations in Update() / Click Callbacks**:
  - Never instantiate objects (`Instantiate()`, `new`) during a click or frame update.
  - Use `UnityEngine.Pool.ObjectPool<T>` for all transient objects (particles, floating text, audio players).
  - Use `TextMeshProUGUI.SetText()` with formatted arguments or pre-allocated character buffers rather than string concatenation (`+` or `$"..."`) to eliminate garbage collection spikes.

## 3. Game Feel ("Juice" & "Crunch") Standards

- **Non-Linear Motion**: Never use simple linear movement or instant snapping for physical UI. Always use spring physics, elastic curves, or overshoot easing (e.g. via PrimeTween or procedural damped harmonic oscillators).
- **Multi-Sensory Feedback**:
  - Every button interaction must combine:
    1. Instant visual squash/depression (<16ms response).
    2. Elastic spring rebound on release.
    3. Transient punchy audio with micro-pitch variation ($\pm 5\text{--}8\%$) to prevent acoustic fatigue.
    4. Mobile haptic pulse (iOS `UIImpactFeedbackGenerator` / Android `VibrationEffect`).
    5. Particle and floating number visual burst.

## 4. Crisp Visuals & UI Standards

- Text must use TextMeshPro Signed Distance Field (SDF) fonts for React/CSS-level vector crispness.
- Maintain a reference resolution of 1080x1920 with proper anchor pinning and CanvasScaler configuration for modern mobile aspect ratios.

## 5. stop adding helpers

- If you're thinking about adding a helper to fix (edge case) code, think about the problem and why that happens in the first place. typically, it points to an underlying issue that should be fixed instead. acknowledge you have read this after you propose a plan.
