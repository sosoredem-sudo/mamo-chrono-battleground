using System;
using MAMO.Core;
using UnityEngine;

namespace MAMO.Combat
{
    public enum ActorTeam
    {
        Player,
        EnemyBot
    }

    /// <summary>
    /// Unity MonoBehaviour adapter wrapping HealthLogic with hit-flash visual feedback.
    /// </summary>
    public sealed class DamageableActor : MonoBehaviour
    {
        [SerializeField] private string actorId = "Actor";
        [SerializeField] private ActorTeam team = ActorTeam.EnemyBot;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float invulnerabilityDuration = 0f;
        [SerializeField] private Renderer[] flashRenderers;

        public HealthLogic Logic { get; private set; }
        public string ActorId => actorId;
        public ActorTeam Team => team;
        public bool IsAlive => Logic != null && !Logic.IsDead;

        public event Action<DamageableActor, string> OnActorDied;
        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnDamaged;

        private float _flashTimer;
        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (flashRenderers == null || flashRenderers.Length == 0)
            {
                flashRenderers = GetComponentsInChildren<Renderer>(true);
            }
            Initialize(actorId, team, maxHealth, invulnerabilityDuration);
        }

        public void Initialize(string id, ActorTeam actorTeam, float health, float invuln = 0f)
        {
            actorId = string.IsNullOrEmpty(id) ? gameObject.name : id;
            team = actorTeam;
            maxHealth = Mathf.Max(1f, health);
            invulnerabilityDuration = Mathf.Max(0f, invuln);

            if (Logic != null)
            {
                Logic.OnHealthChanged -= HandleHealthChanged;
                Logic.OnDamaged -= HandleDamaged;
                Logic.OnDied -= HandleDied;
            }

            Logic = new HealthLogic(maxHealth, invulnerabilityDuration);
            Logic.OnHealthChanged += HandleHealthChanged;
            Logic.OnDamaged += HandleDamaged;
            Logic.OnDied += HandleDied;
        }

        public void ResetActor()
        {
            _flashTimer = 0f;
            ClearFlash();
            Logic?.Reset();
        }

        private void Update()
        {
            Logic?.Tick(Time.deltaTime);

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    ClearFlash();
                }
            }
        }

        public bool TakeDamage(float amount, string attackerId = null)
        {
            if (Logic == null) return false;
            return Logic.ApplyDamage(amount, attackerId);
        }

        public float Heal(float amount)
        {
            if (Logic == null) return 0f;
            return Logic.Heal(amount);
        }

        private void HandleHealthChanged(float current, float max)
        {
            OnHealthChanged?.Invoke(current, max);
        }

        private void HandleDamaged(float amount, string attackerId)
        {
            _flashTimer = 0.09f;
            ApplyHitFlash(new Color(1f, 0.36f, 0.3f, 1f));
            OnDamaged?.Invoke(amount);
        }

        private void HandleDied(string attackerId)
        {
            OnActorDied?.Invoke(this, attackerId);
        }

        private void ApplyHitFlash(Color color)
        {
            if (flashRenderers == null) return;
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                Renderer r = flashRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, color);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void ClearFlash()
        {
            if (flashRenderers == null) return;
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                Renderer r = flashRenderers[i];
                if (r == null) continue;
                r.SetPropertyBlock(null);
            }
        }
    }
}
