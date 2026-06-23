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
        private float nextMiningEffectTime;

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
        }
    }
}
