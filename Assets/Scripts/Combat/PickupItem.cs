using MAMO.Audio;
using MAMO.Chrono;
using MAMO.Pooling;
using UnityEngine;

namespace MAMO.Combat
{
    public enum PickupKind
    {
        MedKit,
        AmmoCell,
        ChronoShard
    }

    /// <summary>
    /// Rotating floating Battle Arena pickup pod (health, ammo, or Chrono energy boost).
    /// </summary>
    public sealed class PickupItem : MonoBehaviour, IPoolable
    {
        [SerializeField] private PickupKind kind = PickupKind.MedKit;
        [SerializeField] private float value = 35f;
        [SerializeField] private float pickupRadius = 2.0f;
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private float spinSpeed = 75f;

        private Vector3 _basePosition;
        private float _phase;
        private Transform _playerTransform;

        public void Configure(PickupKind pickupKind, float amount)
        {
            kind = pickupKind;
            value = amount;
        }

        public void OnSpawnedFromPool()
        {
            _basePosition = transform.position;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        public void OnReturnedToPool()
        {
        }

        private void Start()
        {
            _basePosition = transform.position;
        }

        private void Update()
        {
            _phase += Time.deltaTime * bobSpeed;
            transform.position = _basePosition + Vector3.up * (Mathf.Sin(_phase) * 0.14f + 0.18f);
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            if (_playerTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _playerTransform = player.transform;
                return;
            }

            float distSqr = (_playerTransform.position - transform.position).sqrMagnitude;
            if (distSqr <= pickupRadius * pickupRadius)
            {
                TryApplyToPlayer(_playerTransform.gameObject);
            }
        }

        private void TryApplyToPlayer(GameObject player)
        {
            bool consumed = false;
            switch (kind)
            {
                case PickupKind.MedKit:
                {
                    DamageableActor actor = player.GetComponent<DamageableActor>();
                    if (actor != null && actor.IsAlive && actor.Logic.CurrentHealth < actor.Logic.MaxHealth)
                    {
                        consumed = actor.Heal(value) > 0f;
                    }
                    break;
                }
                case PickupKind.AmmoCell:
                {
                    WeaponController weapon = player.GetComponent<WeaponController>();
                    if (weapon != null && weapon.Logic != null && weapon.Logic.ReserveAmmo < weapon.Logic.MaxReserveAmmo)
                    {
                        consumed = weapon.AddReserveAmmo(Mathf.RoundToInt(value)) > 0;
                    }
                    break;
                }
                case PickupKind.ChronoShard:
                {
                    if (ChronoPowerController.Instance != null &&
                        ChronoPowerController.Instance.Logic.Energy < ChronoPowerController.Instance.Logic.MaxEnergy)
                    {
                        ChronoPowerController.Instance.AddEnergy(value);
                        consumed = true;
                    }
                    break;
                }
            }

            if (consumed)
            {
                ProceduralAudioManager.Instance?.PlayPickup();
                if (ObjectPoolManager.Instance != null)
                {
                    ObjectPoolManager.Instance.Despawn(gameObject);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
