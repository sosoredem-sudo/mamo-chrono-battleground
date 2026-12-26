using System;
using MAMO.Audio;
using MAMO.Core;
using UnityEngine;

namespace MAMO.Chrono
{
    /// <summary>
    /// Signature MAMO ability: emits a visible expanding Chrono Time-Dilation field
    /// that slows nearby AI enemy bots, their movement, fire rate, and projectiles.
    /// </summary>
    public sealed class ChronoPowerController : MonoBehaviour
    {
        public static ChronoPowerController Instance { get; private set; }

        [Header("Chrono Field Settings")]
        [SerializeField] private float maxEnergy = 100f;
        [SerializeField] private float drainPerSecond = 18f;
        [SerializeField] private float rechargePerSecond = 12f;
        [SerializeField] private float slowFactor = 0.26f;
        [SerializeField] private float effectRadius = 28f;
        [SerializeField] private Transform fieldVisualSphere;

        public ChronoPowerLogic Logic { get; private set; }
        public bool IsActive => Logic != null && Logic.IsActive;

        public event Action<bool> OnChronoStateChanged;
        public event Action<float, float> OnEnergyChanged;

        private float _currentVisualScale;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Logic = new ChronoPowerLogic(
                maxEnergy: maxEnergy,
                activationThreshold: 22f,
                drainPerSecond: drainPerSecond,
                rechargePerSecond: rechargePerSecond,
                slowFactor: slowFactor,
                effectRadius: effectRadius,
                cooldownDuration: 1.2f);

            Logic.OnActivated += HandleActivated;
            Logic.OnDeactivated += HandleDeactivated;
            Logic.OnEnergyChanged += (e, max) => OnEnergyChanged?.Invoke(e, max);

            if (fieldVisualSphere != null)
            {
                fieldVisualSphere.gameObject.SetActive(false);
                fieldVisualSphere.localScale = Vector3.zero;
            }
        }

        private void Start()
        {
            OnEnergyChanged?.Invoke(Logic.Energy, Logic.MaxEnergy);
        }

        public void SetFieldVisual(Transform visualSphere)
        {
            fieldVisualSphere = visualSphere;
            if (fieldVisualSphere != null)
            {
                fieldVisualSphere.gameObject.SetActive(false);
                fieldVisualSphere.localScale = Vector3.zero;
            }
        }

        public void ToggleChronoPower()
        {
            Logic?.TryToggle();
        }

        public void ResetChrono()
        {
            Logic?.Reset();
            _currentVisualScale = 0f;
            if (fieldVisualSphere != null)
            {
                fieldVisualSphere.localScale = Vector3.zero;
                fieldVisualSphere.gameObject.SetActive(false);
            }
        }

        public void AddEnergy(float amount)
        {
            Logic?.AddEnergyBonus(amount);
        }

        public float GetEnemyTimeScale(Vector3 enemyWorldPos)
        {
            if (Logic == null || !Logic.IsActive) return 1f;
            float dist = Vector3.Distance(transform.position, enemyWorldPos);
            return Logic.GetTargetTimeScale(dist);
        }

        private void Update()
        {
            if (Logic == null || Time.timeScale <= 0f) return;

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E))
            {
                ToggleChronoPower();
            }
#endif

            Logic.Tick(Time.deltaTime);

            if (fieldVisualSphere != null)
            {
                float targetScale = Logic.IsActive ? effectRadius * 2f : 0f;
                _currentVisualScale = Mathf.Lerp(_currentVisualScale, targetScale, Time.deltaTime * 6.5f);

                if (_currentVisualScale > 0.25f)
                {
                    if (!fieldVisualSphere.gameObject.activeSelf)
                    {
                        fieldVisualSphere.gameObject.SetActive(true);
                    }
                    fieldVisualSphere.localScale = Vector3.one * _currentVisualScale;
                    fieldVisualSphere.Rotate(0f, 18f * Time.deltaTime, 0f, Space.Self);
                }
                else if (fieldVisualSphere.gameObject.activeSelf)
                {
                    fieldVisualSphere.gameObject.SetActive(false);
                }
            }
        }

        private void HandleActivated()
        {
            ProceduralAudioManager.Instance?.PlayChronoActivate();
            OnChronoStateChanged?.Invoke(true);
        }

        private void HandleDeactivated()
        {
            ProceduralAudioManager.Instance?.PlayChronoDeactivate();
            OnChronoStateChanged?.Invoke(false);
        }
    }
}
