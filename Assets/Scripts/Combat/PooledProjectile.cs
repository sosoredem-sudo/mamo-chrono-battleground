using MAMO.Chrono;
using MAMO.Pooling;
using UnityEngine;

namespace MAMO.Combat
{
    /// <summary>
    /// Pooled energy projectile used by both MAMO and enemy Chrono-Bots.
    /// Enemy projectiles slow down visibly inside MAMO's Chrono Power field!
    /// </summary>
    public sealed class PooledProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private float defaultSpeed = 62f;
        [SerializeField] private float maxLifetime = 2.4f;
        [SerializeField] private string hitVfxPoolKey = "HitSpark";

        private Vector3 _direction = Vector3.forward;
        private float _speed;
        private float _damage;
        private float _lifeTimer;
        private string _ownerId;
        private ActorTeam _ownerTeam;
        private LayerMask _hitMask = ~0;
        private bool _active;

        public void Launch(
            Vector3 direction,
            float speed,
            float damage,
            string ownerId,
            ActorTeam ownerTeam,
            LayerMask hitMask,
            Color tint)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _speed = speed > 0f ? speed : defaultSpeed;
            _damage = damage;
            _ownerId = ownerId;
            _ownerTeam = ownerTeam;
            _hitMask = hitMask;
            _lifeTimer = maxLifetime;
            _active = true;

            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);

            Renderer r = GetComponentInChildren<Renderer>();
            if (r != null)
            {
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", tint);
                mpb.SetColor("_EmissionColor", tint * 2.2f);
                r.SetPropertyBlock(mpb);
            }
        }

        public void OnSpawnedFromPool()
        {
            _lifeTimer = maxLifetime;
            _active = false;
        }

        public void OnReturnedToPool()
        {
            _active = false;
        }

        private void Update()
        {
            if (!_active) return;

            float timeScale = 1f;
            if (_ownerTeam == ActorTeam.EnemyBot && ChronoPowerController.Instance != null)
            {
                timeScale = ChronoPowerController.Instance.GetEnemyTimeScale(transform.position);
            }

            float dt = Time.deltaTime * timeScale;
            _lifeTimer -= dt;
            if (_lifeTimer <= 0f)
            {
                DespawnSelf();
                return;
            }

            float step = _speed * dt;
            Vector3 origin = transform.position;
            if (Physics.Raycast(origin, _direction, out RaycastHit hit, step, _hitMask, QueryTriggerInteraction.Ignore))
            {
                HandleHit(hit);
                DespawnSelf();
                return;
            }

            transform.position = origin + _direction * step;
        }

        private void HandleHit(RaycastHit hit)
        {
            DamageableActor target = hit.collider.GetComponentInParent<DamageableActor>();
            if (target != null && target.IsAlive && target.ActorId != _ownerId)
            {
                // Bots fight player AND rival bots (true Battle Royale!).
                bool allowHit = _ownerTeam != ActorTeam.Player || target.Team != ActorTeam.Player;
                if (allowHit)
                {
                    bool isHead = hit.collider.name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    float finalDamage = isHead ? _damage * 1.55f : _damage;
                    bool damaged = target.TakeDamage(finalDamage, _ownerId);
                    if (damaged && _ownerTeam == ActorTeam.Player)
                    {
                        WeaponController.NotifyPlayerHitConfirmed(target.Logic != null && target.Logic.IsDead);
                    }
                }
            }

            if (ObjectPoolManager.Instance != null && !string.IsNullOrEmpty(hitVfxPoolKey))
            {
                Quaternion rot = Quaternion.LookRotation(hit.normal);
                ObjectPoolManager.Instance.Spawn(hitVfxPoolKey, hit.point + hit.normal * 0.04f, rot);
            }
        }

        private void DespawnSelf()
        {
            _active = false;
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
