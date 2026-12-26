using System;

namespace MAMO.Core
{
    /// <summary>
    /// Pure C# controller for MAMO's signature Chrono Power (time dilation field).
    /// Slows enemy movement, fire cadence, and projectiles inside or affected by the pulse.
    /// </summary>
    public sealed class ChronoPowerLogic
    {
        public float MaxEnergy { get; }
        public float Energy { get; private set; }
        public float ActivationThreshold { get; }
        public float DrainPerSecond { get; }
        public float RechargePerSecond { get; }
        public float SlowFactor { get; }
        public float EffectRadius { get; }
        public float CooldownDuration { get; }
        public bool IsActive { get; private set; }
        public float CooldownRemaining { get; private set; }
        public float NormalizedEnergy => MaxEnergy > 0f ? Math.Clamp(Energy / MaxEnergy, 0f, 1f) : 0f;
        public bool CanActivate => !IsActive && CooldownRemaining <= 0f && Energy >= ActivationThreshold;

        public event Action OnActivated;
        public event Action OnDeactivated;
        public event Action<float, float> OnEnergyChanged; // energy, max

        public ChronoPowerLogic(
            float maxEnergy = 100f,
            float activationThreshold = 25f,
            float drainPerSecond = 20f,
            float rechargePerSecond = 11f,
            float slowFactor = 0.28f,
            float effectRadius = 26f,
            float cooldownDuration = 1.5f)
        {
            MaxEnergy = Math.Max(10f, maxEnergy);
            Energy = MaxEnergy;
            ActivationThreshold = Math.Clamp(activationThreshold, 1f, MaxEnergy);
            DrainPerSecond = Math.Max(1f, drainPerSecond);
            RechargePerSecond = Math.Max(0.5f, rechargePerSecond);
            SlowFactor = Math.Clamp(slowFactor, 0.1f, 0.9f);
            EffectRadius = Math.Max(2f, effectRadius);
            CooldownDuration = Math.Max(0f, cooldownDuration);
        }

        public void Reset()
        {
            bool wasActive = IsActive;
            IsActive = false;
            Energy = MaxEnergy;
            CooldownRemaining = 0f;
            if (wasActive) OnDeactivated?.Invoke();
            OnEnergyChanged?.Invoke(Energy, MaxEnergy);
        }

        public bool TryToggle()
        {
            if (IsActive)
            {
                Deactivate();
                return true;
            }
            return TryActivate();
        }

        public bool TryActivate()
        {
            if (!CanActivate) return false;
            IsActive = true;
            OnActivated?.Invoke();
            return true;
        }

        public void Deactivate()
        {
            if (!IsActive) return;
            IsActive = false;
            CooldownRemaining = CooldownDuration;
            OnDeactivated?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            float dt = Math.Max(0f, deltaTime);

            if (IsActive)
            {
                Energy = Math.Max(0f, Energy - DrainPerSecond * dt);
                OnEnergyChanged?.Invoke(Energy, MaxEnergy);
                if (Energy <= 0f)
                {
                    Deactivate();
                }
            }
            else
            {
                if (CooldownRemaining > 0f)
                {
                    CooldownRemaining = Math.Max(0f, CooldownRemaining - dt);
                }

                if (Energy < MaxEnergy)
                {
                    Energy = Math.Min(MaxEnergy, Energy + RechargePerSecond * dt);
                    OnEnergyChanged?.Invoke(Energy, MaxEnergy);
                }
            }
        }

        public float GetTargetTimeScale(float distanceFromPlayer)
        {
            if (!IsActive) return 1f;
            return distanceFromPlayer <= EffectRadius ? SlowFactor : 1f;
        }

        public void AddEnergyBonus(float amount)
        {
            if (amount <= 0f) return;
            float prev = Energy;
            Energy = Math.Min(MaxEnergy, Energy + amount);
            if (Energy > prev)
            {
                OnEnergyChanged?.Invoke(Energy, MaxEnergy);
            }
        }
    }
}
