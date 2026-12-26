using System;
using MAMO.Audio;
using MAMO.CameraSystem;
using MAMO.Core;
using MAMO.Pooling;
using UnityEngine;

namespace MAMO.Combat
{
    /// <summary>
    /// Player weapon controller combining WeaponLogic with pooled Chrono projectiles,
    /// muzzle flash VFX, recoil kick, reticle raycast aiming, and reload control.
    /// </summary>
    public sealed class WeaponController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private UnityEngine.Camera aimCamera;
        [SerializeField] private SmoothFollowCamera followCamera;
        [SerializeField] private DamageableActor ownerActor;

        [Header("Weapon Tuning")]
        [SerializeField] private int magazineCapacity = 30;
        [SerializeField] private int startingReserveAmmo = 150;
        [SerializeField] private float roundsPerSecond = 8.5f;
        [SerializeField] private float reloadDuration = 1.45f;
        [SerializeField] private float baseDamage = 26f;
        [SerializeField] private float projectileSpeed = 76f;
        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private string projectilePoolKey = "ChronoProjectile";
        [SerializeField] private string muzzleVfxPoolKey = "MuzzleFlash";
        [SerializeField] private Color playerBoltColor = new Color(0.2f, 0.92f, 1.0f, 1f);

        public WeaponLogic Logic { get; private set; }
        public bool IsFiringInputHeld { get; set; }
        public bool IsAiming { get; set; }
        public bool IsMoving { get; set; }

        public event Action<int, int> OnAmmoChanged;
        public event Action<bool> OnReloadStateChanged;
        public static event Action<bool> OnHitConfirmed; // isKill

        private void Awake()
        {
            if (ownerActor == null) ownerActor = GetComponent<DamageableActor>();
            if (aimCamera == null) aimCamera = UnityEngine.Camera.main;
            if (followCamera == null && aimCamera != null) followCamera = aimCamera.GetComponent<SmoothFollowCamera>();

            Logic = new WeaponLogic(
                magazineCapacity,
                startingReserveAmmo,
                maxReserve: 240,
                roundsPerSecond: roundsPerSecond,
                reloadDurationSeconds: reloadDuration,
                baseDamage: baseDamage);

            Logic.OnAmmoChanged += (cur, res) => OnAmmoChanged?.Invoke(cur, res);
            Logic.OnReloadStarted += () =>
            {
                ProceduralAudioManager.Instance?.PlayReload();
                OnReloadStateChanged?.Invoke(true);
            };
            Logic.OnReloadCompleted += () => OnReloadStateChanged?.Invoke(false);
        }

        private void Start()
        {
            OnAmmoChanged?.Invoke(Logic.CurrentAmmo, Logic.ReserveAmmo);
            OnReloadStateChanged?.Invoke(false);
        }

        public void SetReferences(Transform muzzle, UnityEngine.Camera cam, SmoothFollowCamera tpsCam)
        {
            muzzlePoint = muzzle;
            aimCamera = cam;
            followCamera = tpsCam;
        }

        public void ResetWeapon()
        {
            IsFiringInputHeld = false;
            IsAiming = false;
            Logic?.Reset(startingReserveAmmo);
            OnReloadStateChanged?.Invoke(false);
        }

        public void TriggerReload()
        {
            Logic?.TryStartReload();
        }

        public int AddReserveAmmo(int amount)
        {
            return Logic != null ? Logic.AddReserveAmmo(amount) : 0;
        }

        public static void NotifyPlayerHitConfirmed(bool isKill)
        {
            if (isKill) ProceduralAudioManager.Instance?.PlayBotEliminated();
            else ProceduralAudioManager.Instance?.PlayHitConfirm();
            OnHitConfirmed?.Invoke(isKill);
        }

        private void Update()
        {
            if (Logic == null || (ownerActor != null && !ownerActor.IsAlive)) return;

            Logic.Tick(Time.deltaTime);

            if (Time.timeScale <= 0f) return;

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKeyDown(KeyCode.R))
            {
                TriggerReload();
            }
#endif

            if (IsFiringInputHeld && Logic.TryFire())
            {
                FireProjectile();
            }
        }

        private void FireProjectile()
        {
            if (aimCamera == null) aimCamera = UnityEngine.Camera.main;

            Vector3 spawnPos = muzzlePoint != null
                ? muzzlePoint.position
                : transform.position + Vector3.up * 1.38f + transform.forward * 0.75f;

            Vector3 aimTarget = spawnPos + transform.forward * 65f;
            if (aimCamera != null)
            {
                Ray centerRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(centerRay, out RaycastHit hit, 120f, hitMask, QueryTriggerInteraction.Ignore))
                {
                    aimTarget = hit.point;
                }
                else
                {
                    aimTarget = centerRay.GetPoint(80f);
                }
            }

            Vector3 dir = (aimTarget - spawnPos).normalized;
            float spread = Logic.ComputeSpreadAngle(IsAiming, IsMoving);
            float yawOffset = UnityEngine.Random.Range(-spread, spread);
            float pitchOffset = UnityEngine.Random.Range(-spread, spread);
            dir = Quaternion.Euler(pitchOffset, yawOffset, 0f) * dir;

            if (ObjectPoolManager.Instance != null)
            {
                GameObject projObj = ObjectPoolManager.Instance.Spawn(
                    projectilePoolKey,
                    spawnPos,
                    Quaternion.LookRotation(dir));

                if (projObj != null)
                {
                    PooledProjectile proj = projObj.GetComponent<PooledProjectile>();
                    if (proj != null)
                    {
                        proj.Launch(
                            dir,
                            projectileSpeed,
                            Logic.BaseDamage,
                            ownerActor != null ? ownerActor.ActorId : "Player",
                            ActorTeam.Player,
                            hitMask,
                            playerBoltColor);
                    }
                }

                ObjectPoolManager.Instance.Spawn(muzzleVfxPoolKey, spawnPos, Quaternion.LookRotation(dir));
            }

            followCamera?.AddRecoilKick(IsAiming ? 0.25f : 0.48f);
            ProceduralAudioManager.Instance?.PlayPlayerShot();
        }
    }
}
