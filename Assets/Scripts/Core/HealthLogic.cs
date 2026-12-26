using System;

namespace MAMO.Core
{
    /// <summary>
    /// Pure C# health and damage state machine shared by player and AI bots.
    /// </summary>
    public sealed class HealthLogic
    {
        public float MaxHealth { get; }
        public float CurrentHealth { get; private set; }
        public float InvulnerabilityDuration { get; set; }
        public bool IsDead => CurrentHealth <= 0f;
        public float Normalized => MaxHealth > 0f ? Math.Clamp(CurrentHealth / MaxHealth, 0f, 1f) : 0f;

        private float _invulnerabilityRemaining;

        public event Action<float, float> OnHealthChanged; // current, max
        public event Action<float, string> OnDamaged;       // amount, attackerId
        public event Action<float> OnHealed;                // amount
        public event Action<string> OnDied;                 // attackerId

        public HealthLogic(float maxHealth, float invulnerabilityDuration = 0f)
        {
            if (maxHealth <= 0f) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
            InvulnerabilityDuration = Math.Max(0f, invulnerabilityDuration);
        }

        public void Tick(float deltaTime)
        {
            if (_invulnerabilityRemaining > 0f)
            {
                _invulnerabilityRemaining = Math.Max(0f, _invulnerabilityRemaining - Math.Max(0f, deltaTime));
            }
        }

        public void Reset()
        {
            CurrentHealth = MaxHealth;
            _invulnerabilityRemaining = 0f;
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        public bool ApplyDamage(float amount, string attackerId = null)
        {
            if (IsDead || amount <= 0f || _invulnerabilityRemaining > 0f)
            {
                return false;
            }

            float previous = CurrentHealth;
            CurrentHealth = Math.Max(0f, CurrentHealth - amount);
            float applied = previous - CurrentHealth;

            if (applied <= 0f) return false;

            if (InvulnerabilityDuration > 0f)
            {
                _invulnerabilityRemaining = InvulnerabilityDuration;
            }

            OnDamaged?.Invoke(applied, attackerId);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (IsDead)
            {
                OnDied?.Invoke(attackerId);
            }

            return true;
        }

        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f) return 0f;

            float previous = CurrentHealth;
            CurrentHealth = Math.Min(MaxHealth, CurrentHealth + amount);
            float healed = CurrentHealth - previous;

            if (healed > 0f)
            {
                OnHealed?.Invoke(healed);
                OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            }

            return healed;
        }
    }
}
