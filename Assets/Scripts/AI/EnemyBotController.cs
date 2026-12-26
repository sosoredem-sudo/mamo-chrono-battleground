using System.Collections.Generic;
using MAMO.Audio;
using MAMO.Chrono;
using MAMO.Combat;
using MAMO.Core;
using MAMO.Pooling;
using UnityEngine;
using UnityEngine.AI;

namespace MAMO.AI
{
    /// <summary>
    /// AI Battle Royale combatant using NavMeshAgent navigation, line-of-sight sensing,
    /// strafing, retreat when low HP, burst shooting, reload, and Chrono time-slow scaling.
    /// Bots engage both the player AND rival bots for authentic Battle Royale flow.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(DamageableActor))]
    public sealed class EnemyBotController : MonoBehaviour, IPoolable
    {
        public static readonly List<EnemyBotController> ActiveBots = new List<EnemyBotController>();

        [Header("Bot Stats")]
        [SerializeField] private float baseMoveSpeed = 4.5f;
        [SerializeField] private float detectionRange = 38f;
        [SerializeField] private float preferredCombatRange = 18f;
        [SerializeField] private float botDamage = 9f;
        [SerializeField] private float fireRate = 3.2f;
        [SerializeField] private float projectileSpeed = 44f;
        [SerializeField] private int magSize = 18;
        [SerializeField] private float reloadDuration = 1.9f;

        [Header("References")]
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private LayerMask visionMask = ~0;
        [SerializeField] private Color botBoltColor = new Color(1.0f, 0.34f, 0.2f, 1f);
        [SerializeField] private string projectilePoolKey = "ChronoProjectile";
        [SerializeField] private string medKitPoolKey = "MedKitPickup";
        [SerializeField] private string ammoPoolKey = "AmmoPickup";

        public DamageableActor Actor { get; private set; }
        public BotState CurrentState { get; private set; } = BotState.Patrol;

        private NavMeshAgent _agent;
        private WeaponLogic _weapon;
        private Transform _currentTarget;
        private Vector3 _patrolPoint;
        private float _repathTimer;
        private float _targetScanTimer;
        private float _strafeSign = 1f;
        private float _strafeFlipTimer;
        private float _burstCooldown;
        private int _burstShotsRemaining;
        private float _arenaRadius = 52f;
        private bool _initialized;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            Actor = GetComponent<DamageableActor>();
            _weapon = new WeaponLogic(magSize, startingReserve: 999, maxReserve: 999, roundsPerSecond: fireRate, reloadDurationSeconds: reloadDuration, baseDamage: botDamage);
            Actor.OnActorDied += HandleDied;
        }

        public void InitializeBot(string botId, float arenaRadius, Transform muzzle = null)
        {
            _arenaRadius = Mathf.Max(15f, arenaRadius);
            if (muzzle != null) muzzlePoint = muzzle;
            Actor.Initialize(botId, ActorTeam.EnemyBot, 85f);
            _weapon.Reset(999);
            _strafeSign = Random.value > 0.5f ? 1f : -1f;
            _patrolPoint = PickArenaPoint();
            _initialized = true;
            if (!ActiveBots.Contains(this)) ActiveBots.Add(this);
        }

        public void OnSpawnedFromPool()
        {
            if (!_initialized)
            {
                InitializeBot("ChronoBot_" + GetInstanceID(), _arenaRadius, muzzlePoint);
            }
            else
            {
                Actor.ResetActor();
                _weapon.Reset(999);
            }
            _currentTarget = null;
            _burstShotsRemaining = 0;
            _burstCooldown = 0.6f;
            _repathTimer = 0f;
            _targetScanTimer = Random.Range(0f, 0.35f);
            if (_agent != null)
            {
                _agent.enabled = true;
                _agent.ResetPath();
            }
            if (!ActiveBots.Contains(this)) ActiveBots.Add(this);
        }

        public void OnReturnedToPool()
        {
            ActiveBots.Remove(this);
            _currentTarget = null;
            if (_agent != null && _agent.enabled)
            {
                _agent.ResetPath();
            }
        }

        private void OnDisable()
        {
            ActiveBots.Remove(this);
        }

        private void Update()
        {
            if (Actor == null || !Actor.IsAlive || Time.timeScale <= 0f) return;

            float chronoScale = ChronoPowerController.Instance != null
                ? ChronoPowerController.Instance.GetEnemyTimeScale(transform.position)
                : 1f;

            float dt = Time.deltaTime * chronoScale;
            _weapon.Tick(dt);

            _targetScanTimer -= dt;
            if (_targetScanTimer <= 0f || _currentTarget == null || !_currentTarget.gameObject.activeInHierarchy)
            {
                _targetScanTimer = 0.45f;
                _currentTarget = FindBestTarget();
            }

            float distToTarget = float.MaxValue;
            bool hasLos = false;
            if (_currentTarget != null)
            {
                distToTarget = Vector3.Distance(transform.position, _currentTarget.position);
                hasLos = HasLineOfSight(_currentTarget);
            }

            CurrentState = BotTacticsLogic.EvaluateState(
                hasTarget: _currentTarget != null,
                hasLineOfSight: hasLos,
                distanceToTarget: distToTarget,
                healthNormalized: Actor.Logic.Normalized,
                isReloading: _weapon.IsReloading,
                preferredCombatRange: preferredCombatRange,
                detectionRange: detectionRange);

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.speed = BotTacticsLogic.ComputeEffectiveMoveSpeed(baseMoveSpeed, CurrentState, chronoScale);
                UpdateNavigation(dt);
            }

            UpdateCombat(dt, hasLos, distToTarget, chronoScale);
        }

        private void UpdateNavigation(float dt)
        {
            _repathTimer -= dt;
            _strafeFlipTimer -= dt;
            if (_strafeFlipTimer <= 0f)
            {
                _strafeFlipTimer = Random.Range(1.4f, 3.0f);
                _strafeSign *= -1f;
            }

            // Pull bots gently inward if they wander too close to arena perimeter.
            Vector2 flatPos = new Vector2(transform.position.x, transform.position.z);
            if (flatPos.magnitude > _arenaRadius * 0.88f)
            {
                _agent.SetDestination(PickArenaPoint(0.45f));
                return;
            }

            if (_repathTimer > 0f && _agent.hasPath && _agent.remainingDistance > 1.2f) return;
            _repathTimer = 0.35f;

            switch (CurrentState)
            {
                case BotState.Patrol:
                    if (!_agent.hasPath || _agent.remainingDistance < 2.2f)
                    {
                        _patrolPoint = PickArenaPoint();
                    }
                    _agent.SetDestination(_patrolPoint);
                    break;

                case BotState.Chase:
                    if (_currentTarget != null) _agent.SetDestination(_currentTarget.position);
                    break;

                case BotState.Strafe:
                case BotState.Combat:
                    if (_currentTarget != null)
                    {
                        Vector3 toTarget = (_currentTarget.position - transform.position);
                        toTarget.y = 0f;
                        if (toTarget.sqrMagnitude > 0.1f)
                        {
                            Vector3 right = Vector3.Cross(Vector3.up, toTarget.normalized);
                            Vector3 strafePos = transform.position + right * (_strafeSign * 5.0f);
                            if (NavMesh.SamplePosition(strafePos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                            {
                                _agent.SetDestination(hit.position);
                            }
                        }
                    }
                    break;

                case BotState.Retreat:
                case BotState.Reload:
                    if (_currentTarget != null)
                    {
                        Vector3 away = (transform.position - _currentTarget.position);
                        away.y = 0f;
                        if (away.sqrMagnitude > 0.01f)
                        {
                            Vector3 retreatPos = transform.position + away.normalized * 10f;
                            if (NavMesh.SamplePosition(retreatPos, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                            {
                                _agent.SetDestination(hit.position);
                            }
                        }
                    }
                    break;
            }
        }

        private void UpdateCombat(float dt, bool hasLos, float distToTarget, float chronoScale)
        {
            if (_currentTarget == null) return;

            if (CurrentState == BotState.Combat || CurrentState == BotState.Strafe || (hasLos && distToTarget < detectionRange * 0.85f))
            {
                Vector3 lookDir = _currentTarget.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.05f)
                {
                    Quaternion desired = Quaternion.LookRotation(lookDir.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, desired, dt * 8.5f);
                }
            }

            if (!hasLos || _weapon.IsReloading || distToTarget > detectionRange * 0.9f) return;

            _burstCooldown -= dt;
            if (_burstShotsRemaining <= 0)
            {
                if (_burstCooldown <= 0f)
                {
                    _burstShotsRemaining = Random.Range(2, 5);
                    _burstCooldown = Random.Range(0.75f, 1.45f);
                }
                else
                {
                    return;
                }
            }

            if (_weapon.TryFire())
            {
                _burstShotsRemaining--;
                FireAtTarget(_currentTarget, distToTarget, chronoScale);
            }
        }

        private void FireAtTarget(Transform target, float distance, float chronoScale)
        {
            Vector3 origin = muzzlePoint != null ? muzzlePoint.position : transform.position + Vector3.up * 1.38f + transform.forward * 0.6f;
            Vector3 aimPoint = target.position + Vector3.up * 1.15f;
            Vector3 dir = (aimPoint - origin).normalized;

            float accuracy = BotTacticsLogic.ComputeAccuracy(distance, chronoScale);
            float maxErrorDeg = Mathf.Lerp(11f, 1.6f, accuracy);
            dir = Quaternion.Euler(Random.Range(-maxErrorDeg, maxErrorDeg), Random.Range(-maxErrorDeg, maxErrorDeg), 0f) * dir;

            if (ObjectPoolManager.Instance != null)
            {
                GameObject projObj = ObjectPoolManager.Instance.Spawn(projectilePoolKey, origin, Quaternion.LookRotation(dir));
                if (projObj != null)
                {
                    PooledProjectile proj = projObj.GetComponent<PooledProjectile>();
                    if (proj != null)
                    {
                        proj.Launch(dir, projectileSpeed, botDamage, Actor.ActorId, ActorTeam.EnemyBot, visionMask, botBoltColor);
                    }
                }
            }

            ProceduralAudioManager.Instance?.PlayEnemyShot();
        }

        private Transform FindBestTarget()
        {
            Transform best = null;
            float bestScore = float.MaxValue;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                DamageableActor pActor = player.GetComponent<DamageableActor>();
                if (pActor != null && pActor.IsAlive)
                {
                    float d = Vector3.Distance(transform.position, player.transform.position);
                    // Slight preference toward engaging player when within detection radius
                    if (d <= detectionRange)
                    {
                        best = player.transform;
                        bestScore = d * 0.85f;
                    }
                }
            }

            for (int i = 0; i < ActiveBots.Count; i++)
            {
                EnemyBotController other = ActiveBots[i];
                if (other == null || other == this || other.Actor == null || !other.Actor.IsAlive) continue;
                float d = Vector3.Distance(transform.position, other.transform.position);
                if (d < bestScore && d <= detectionRange * 0.9f)
                {
                    bestScore = d;
                    best = other.transform;
                }
            }

            return best;
        }

        private bool HasLineOfSight(Transform target)
        {
            Vector3 start = transform.position + Vector3.up * 1.4f;
            Vector3 end = target.position + Vector3.up * 1.2f;
            Vector3 dir = end - start;
            float dist = dir.magnitude;
            if (dist < 0.5f) return true;

            if (Physics.Raycast(start, dir.normalized, out RaycastHit hit, dist, visionMask, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == target || hit.transform.IsChildOf(target);
            }
            return true;
        }

        private Vector3 PickArenaPoint(float radiusScale = 0.78f)
        {
            Vector2 rnd = Random.insideUnitCircle * (_arenaRadius * radiusScale);
            Vector3 candidate = new Vector3(rnd.x, 0f, rnd.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 12f, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return Vector3.zero;
        }

        private void HandleDied(DamageableActor deadActor, string attackerId)
        {
            ActiveBots.Remove(this);
            bool killedByPlayer = attackerId == "Player";
            Bootstrap.MatchManager.Instance?.NotifyBotEliminated(killedByPlayer, Actor.ActorId);

            // Drop random pooled loot pod on death
            if (ObjectPoolManager.Instance != null)
            {
                string dropKey = Random.value > 0.45f ? ammoPoolKey : medKitPoolKey;
                ObjectPoolManager.Instance.Spawn(dropKey, transform.position + Vector3.up * 0.25f, Quaternion.identity);
                ObjectPoolManager.Instance.Spawn("EliminationBurst", transform.position + Vector3.up * 1.0f, Quaternion.identity);
                ObjectPoolManager.Instance.Despawn(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
