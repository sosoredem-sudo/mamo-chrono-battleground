using System;

namespace MAMO.Core
{
    /// <summary>
    /// Pure C# weapon magazine, fire-rate, reload, and damage falloff state machine.
    /// </summary>
    public sealed class WeaponLogic
    {
        public int MagazineCapacity { get; }
        public int CurrentAmmo { get; private set; }
        public int ReserveAmmo { get; private set; }
        public int MaxReserveAmmo { get; }
        public float FireIntervalSeconds { get; }
        public float ReloadDurationSeconds { get; }
        public float BaseDamage { get; }
        public float OptimalRange { get; }
        public float MaxRange { get; }
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading && ReloadDurationSeconds > 0f
            ? Math.Clamp(1f - (_reloadTimer / ReloadDurationSeconds), 0f, 1f)
            : 0f;

        private float _fireCooldown;
        private float _reloadTimer;

        public event Action<int, int> OnAmmoChanged;   // current, reserve
        public event Action OnReloadStarted;
        public event Action OnReloadCompleted;
        public event Action OnShotFired;
        public event Action OnEmptyTrigger;

        public WeaponLogic(
            int magazineCapacity = 30,
            int startingReserve = 120,
            int maxReserve = 240,
            float roundsPerSecond = 8.5f,
            float reloadDurationSeconds = 1.45f,
            float baseDamage = 24f,
            float optimalRange = 28f,
            float maxRange = 75f)
        {
            if (magazineCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(magazineCapacity));
            if (roundsPerSecond <= 0f) throw new ArgumentOutOfRangeException(nameof(roundsPerSecond));
            if (reloadDurationSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(reloadDurationSeconds));

            MagazineCapacity = magazineCapacity;
            MaxReserveAmmo = Math.Max(magazineCapacity, maxReserve);
            CurrentAmmo = magazineCapacity;
            ReserveAmmo = Math.Clamp(startingReserve, 0, MaxReserveAmmo);
            FireIntervalSeconds = 1f / roundsPerSecond;
            ReloadDurationSeconds = reloadDurationSeconds;
            BaseDamage = Math.Max(1f, baseDamage);
            OptimalRange = Math.Max(1f, optimalRange);
            MaxRange = Math.Max(OptimalRange + 1f, maxRange);
        }

        public void Reset(int startingReserve = -1)
        {
            CurrentAmmo = MagazineCapacity;
            if (startingReserve >= 0)
            {
                ReserveAmmo = Math.Clamp(startingReserve, 0, MaxReserveAmmo);
            }
            IsReloading = false;
            _reloadTimer = 0f;
            _fireCooldown = 0f;
            OnAmmoChanged?.Invoke(CurrentAmmo, ReserveAmmo);
        }

        public void Tick(float deltaTime)
        {
            float dt = Math.Max(0f, deltaTime);
            if (_fireCooldown > 0f)
            {
                _fireCooldown = Math.Max(0f, _fireCooldown - dt);
            }

            if (IsReloading)
            {
                _reloadTimer -= dt;
                if (_reloadTimer <= 0f)
                {
                    CompleteReload();
                }
            }
        }

        public bool CanFire()
        {
            return !IsReloading && _fireCooldown <= 0f && CurrentAmmo > 0;
        }

        public bool TryFire()
        {
            if (IsReloading || _fireCooldown > 0f)
            {
                return false;
            }

            if (CurrentAmmo <= 0)
            {
                OnEmptyTrigger?.Invoke();
                TryStartReload();
                return false;
            }

            CurrentAmmo--;
            _fireCooldown = FireIntervalSeconds;
            OnShotFired?.Invoke();
            OnAmmoChanged?.Invoke(CurrentAmmo, ReserveAmmo);

            if (CurrentAmmo == 0 && ReserveAmmo > 0)
            {
                TryStartReload();
            }

            return true;
        }

        public bool TryStartReload()
        {
            if (IsReloading || CurrentAmmo >= MagazineCapacity || ReserveAmmo <= 0)
            {
                return false;
            }

            IsReloading = true;
            _reloadTimer = ReloadDurationSeconds;
            OnReloadStarted?.Invoke();
            return true;
        }

        public void CancelReload()
        {
            if (!IsReloading) return;
            IsReloading = false;
            _reloadTimer = 0f;
        }

        public int AddReserveAmmo(int amount)
        {
            if (amount <= 0) return 0;
            int prev = ReserveAmmo;
            ReserveAmmo = Math.Min(MaxReserveAmmo, ReserveAmmo + amount);
            int added = ReserveAmmo - prev;
            if (added > 0)
            {
                OnAmmoChanged?.Invoke(CurrentAmmo, ReserveAmmo);
            }
            return added;
        }

        public float ComputeDamageAtDistance(float distance, bool isHeadshot = false)
        {
            float dist = Math.Max(0f, distance);
            float factor;
            if (dist <= OptimalRange)
            {
                factor = 1f;
            }
            else if (dist >= MaxRange)
            {
                factor = 0.45f;
            }
            else
            {
                float t = (dist - OptimalRange) / (MaxRange - OptimalRange);
                factor = 1f - (0.55f * t);
            }

            return BaseDamage * factor * (isHeadshot ? 1.65f : 1f);
        }

        public float ComputeSpreadAngle(bool isAiming, bool isMoving)
        {
            float spread = isAiming ? 0.65f : 2.1f;
            if (isMoving) spread += isAiming ? 0.45f : 1.25f;
            return spread;
        }

        private void CompleteReload()
        {
            IsReloading = false;
            _reloadTimer = 0f;
            int needed = MagazineCapacity - CurrentAmmo;
            int loaded = Math.Min(needed, ReserveAmmo);
            CurrentAmmo += loaded;
            ReserveAmmo -= loaded;
            OnReloadCompleted?.Invoke();
            OnAmmoChanged?.Invoke(CurrentAmmo, ReserveAmmo);
        }
    }
}
