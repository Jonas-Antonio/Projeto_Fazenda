using UnityEngine;

namespace FarmGame.Terrain.Editing
{
    /// <summary>Disposable audiovisual adapter; domain editing never depends on it.</summary>
    [DisallowMultipleComponent]
    public sealed class TerrainEditFeedback : MonoBehaviour
    {
        [SerializeField] private AudioClip miningClip;
        [SerializeField] private AudioClip placementClip;
        private WorldEditService edits;
        private ParticleSystem particles;
        private AudioSource audioSource;
        private SpriteRenderer impact;
        private AudioClip generatedMiningClip;
        private AudioClip generatedPlacementClip;
        private float nextMiningEffectTime;
        private float impactUntil;

        public void Initialize(WorldEditService service)
        {
            if (edits != null) edits.EffectRequested -= OnEffectRequested;
            edits = service;
            edits.EffectRequested += OnEffectRequested;
            EnsureComponents();
        }

        private void OnDestroy()
        {
            if (edits != null) edits.EffectRequested -= OnEffectRequested;
            if (generatedMiningClip != null) Destroy(generatedMiningClip);
            if (generatedPlacementClip != null) Destroy(generatedPlacementClip);
        }

        private void Update()
        {
            if (impact == null || !impact.enabled) return;
            float remaining = impactUntil - Time.unscaledTime;
            if (remaining <= 0f) { impact.enabled = false; return; }
            float t = remaining / 0.12f;
            impact.color = new Color(1f, 1f, 1f, t * 0.32f);
            impact.transform.localScale = Vector3.one * Mathf.Lerp(1.12f, 0.82f, t);
        }

        private void OnEffectRequested(EditEffectEvent effect)
        {
            if (effect.Kind == EditEffectKind.MiningHit && Time.unscaledTime < nextMiningEffectTime) return;
            if (effect.Kind == EditEffectKind.MiningHit) nextMiningEffectTime = Time.unscaledTime + 0.08f;
            ParticleSystem.EmitParams emission = new()
            {
                position = new Vector3(effect.Position.X + 0.5f, effect.Position.Y + 0.5f),
                startColor = effect.Kind == EditEffectKind.TilePlaced ? new Color(0.85f, 0.75f, 0.45f) : new Color(0.72f, 0.72f, 0.72f),
                startSize = effect.Kind == EditEffectKind.MiningHit ? 0.09f : 0.15f,
                startLifetime = 0.28f
            };
            particles.Emit(emission, effect.Kind == EditEffectKind.MiningHit ? 1 : 5);
            impact.transform.position = new Vector3(effect.Position.X + 0.5f, effect.Position.Y + 0.5f, -0.25f);
            impact.enabled = true;
            impactUntil = Time.unscaledTime + 0.12f;
            AudioClip clip = effect.Kind == EditEffectKind.TilePlaced ? placementClip : miningClip;
            if (clip != null) audioSource.PlayOneShot(clip, 0.35f);
        }

        private void EnsureComponents()
        {
            particles = GetComponent<ParticleSystem>();
            if (particles == null) particles = gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.4f;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f;
            generatedMiningClip = CreateImpactClip("Generated Mining Impact", 145f, 0.055f);
            generatedPlacementClip = CreateImpactClip("Generated Placement Impact", 95f, 0.075f);
            if (miningClip == null) miningClip = generatedMiningClip;
            if (placementClip == null) placementClip = generatedPlacementClip;
            GameObject flash = new("Terrain Impact Flash");
            flash.transform.SetParent(transform, false);
            impact = flash.AddComponent<SpriteRenderer>();
            impact.sprite = Rendering.TerrainRuntimeVisuals.CreateSolidSprite("Terrain Impact");
            impact.sortingOrder = 45;
            impact.enabled = false;
        }

        private static AudioClip CreateImpactClip(string clipName, float frequency, float duration)
        {
            const int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = 1f - i / (float)count;
                float noise = ((StableNoise.Hash(i * 7919, i) & 255u) / 127.5f - 1f) * 0.22f;
                samples[i] = (Mathf.Sin(t * frequency * Mathf.PI * 2f) + noise) * envelope * 0.24f;
            }
            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
