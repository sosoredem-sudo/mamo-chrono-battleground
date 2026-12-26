using MAMO.Bootstrap;
using MAMO.CameraSystem;
using MAMO.Chrono;
using MAMO.Combat;
using MAMO.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MAMO.UI
{
    /// <summary>
    /// Complete Android landscape Battle Royale HUD:
    /// Health, Ammo, Chrono Energy, Kills, Remaining Enemies, Hitmarker, Feed Toast,
    /// Reload progress, and live wiring for all touch controls.
    /// </summary>
    public sealed class GameHudUI : MonoBehaviour
    {
        [Header("HUD Indicators")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text healthText;
        [SerializeField] private Slider chronoSlider;
        [SerializeField] private Text chronoText;
        [SerializeField] private Text ammoText;
        [SerializeField] private Text reloadText;
        [SerializeField] private Text killsText;
        [SerializeField] private Text remainingText;
        [SerializeField] private Text feedText;
        [SerializeField] private Text zoneText;
        [SerializeField] private Image hitmarkerImage;
        [SerializeField] private Image chronoVignette;

        [Header("Touch Controls")]
        [SerializeField] private MobileJoystick joystick;
        [SerializeField] private HoldButtonHandler fireButton;
        [SerializeField] private HoldButtonHandler aimButton;
        [SerializeField] private Button reloadButton;
        [SerializeField] private Button jumpButton;
        [SerializeField] private Button chronoButton;
        [SerializeField] private Button pauseButton;

        [Header("Gameplay Links")]
        [SerializeField] private ThirdPersonController playerController;
        [SerializeField] private DamageableActor playerActor;
        [SerializeField] private WeaponController playerWeapon;
        [SerializeField] private ChronoPowerController chronoController;
        [SerializeField] private SmoothFollowCamera followCamera;

        private float _hitmarkerTimer;
        private float _feedTimer;
        private bool _isAimToggle;

        public void ConfigureHud(
            Slider hpBar, Text hpLabel,
            Slider energyBar, Text energyLabel,
            Text ammoLabel, Text reloadLabel,
            Text killsLabel, Text aliveLabel,
            Text feedLabel, Text zoneLabel,
            Image hitmarker, Image vignette,
            MobileJoystick stick, HoldButtonHandler fireBtn, HoldButtonHandler aimBtn,
            Button reloadBtn, Button jumpBtn, Button chronoBtn, Button pauseBtn)
        {
            healthSlider = hpBar;
            healthText = hpLabel;
            chronoSlider = energyBar;
            chronoText = energyLabel;
            ammoText = ammoLabel;
            reloadText = reloadLabel;
            killsText = killsLabel;
            remainingText = aliveLabel;
            feedText = feedLabel;
            zoneText = zoneLabel;
            hitmarkerImage = hitmarker;
            chronoVignette = vignette;
            joystick = stick;
            fireButton = fireBtn;
            aimButton = aimBtn;
            reloadButton = reloadBtn;
            jumpButton = jumpBtn;
            chronoButton = chronoBtn;
            pauseButton = pauseBtn;
        }

        private void Start()
        {
            AutoBind();
            WireEvents();
            RefreshAllStatic();
        }

        private void AutoBind()
        {
            if (playerController == null) playerController = FindObjectOfType<ThirdPersonController>();
            if (playerActor == null && playerController != null) playerActor = playerController.GetComponent<DamageableActor>();
            if (playerWeapon == null && playerController != null) playerWeapon = playerController.GetComponent<WeaponController>();
            if (chronoController == null) chronoController = ChronoPowerController.Instance != null ? ChronoPowerController.Instance : FindObjectOfType<ChronoPowerController>();
            if (followCamera == null && UnityEngine.Camera.main != null) followCamera = UnityEngine.Camera.main.GetComponent<SmoothFollowCamera>();
        }

        private void WireEvents()
        {
            if (playerActor != null) playerActor.OnHealthChanged += UpdateHealth;
            if (playerWeapon != null)
            {
                playerWeapon.OnAmmoChanged += UpdateAmmo;
                playerWeapon.OnReloadStateChanged += UpdateReloadState;
            }
            if (chronoController != null)
            {
                chronoController.OnEnergyChanged += UpdateChronoEnergy;
                chronoController.OnChronoStateChanged += UpdateChronoActive;
            }
            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnCountsChanged += UpdateCounts;
                MatchManager.Instance.OnFeedMessage += ShowFeedMessage;
            }

            WeaponController.OnHitConfirmed += HandleHitConfirmed;

            if (fireButton != null)
            {
                fireButton.OnPressedChanged += pressed =>
                {
                    if (playerWeapon != null) playerWeapon.IsFiringInputHeld = pressed;
                };
            }

            if (aimButton != null)
            {
                aimButton.OnPressedChanged += pressed =>
                {
                    _isAimToggle = pressed;
                    if (playerWeapon != null) playerWeapon.IsAiming = _isAimToggle;
                    if (followCamera != null) followCamera.IsAiming = _isAimToggle;
                };
            }

            if (reloadButton != null) reloadButton.onClick.AddListener(() => playerWeapon?.TriggerReload());
            if (jumpButton != null) jumpButton.onClick.AddListener(() => playerController?.QueueJump());
            if (chronoButton != null) chronoButton.onClick.AddListener(() => chronoController?.ToggleChronoPower());
            if (pauseButton != null) pauseButton.onClick.AddListener(() => MatchManager.Instance?.TogglePause());
        }

        private void OnDestroy()
        {
            WeaponController.OnHitConfirmed -= HandleHitConfirmed;
            if (playerActor != null) playerActor.OnHealthChanged -= UpdateHealth;
            if (playerWeapon != null)
            {
                playerWeapon.OnAmmoChanged -= UpdateAmmo;
                playerWeapon.OnReloadStateChanged -= UpdateReloadState;
            }
            if (chronoController != null)
            {
                chronoController.OnEnergyChanged -= UpdateChronoEnergy;
                chronoController.OnChronoStateChanged -= UpdateChronoActive;
            }
            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnCountsChanged -= UpdateCounts;
                MatchManager.Instance.OnFeedMessage -= ShowFeedMessage;
            }
        }

        private void Update()
        {
            if (playerController != null && joystick != null)
            {
                playerController.MoveInput = joystick.Value;
            }

            if (hitmarkerImage != null && _hitmarkerTimer > 0f)
            {
                _hitmarkerTimer -= Time.unscaledDeltaTime;
                hitmarkerImage.enabled = _hitmarkerTimer > 0f;
            }

            if (feedText != null && _feedTimer > 0f)
            {
                _feedTimer -= Time.unscaledDeltaTime;
                if (_feedTimer <= 0f) feedText.text = "";
            }

            if (playerWeapon != null && playerWeapon.Logic != null && playerWeapon.Logic.IsReloading && reloadText != null)
            {
                int pct = Mathf.RoundToInt(playerWeapon.Logic.ReloadProgress * 100f);
                reloadText.text = "RELOADING " + pct + "%";
            }

            if (zoneText != null && MatchManager.Instance != null && MatchManager.Instance.Logic != null)
            {
                int radius = Mathf.RoundToInt(MatchManager.Instance.Logic.CurrentZoneRadius);
                zoneText.text = "ZONE: " + radius + "m";
            }
        }

        private void RefreshAllStatic()
        {
            if (playerActor != null && playerActor.Logic != null)
            {
                UpdateHealth(playerActor.Logic.CurrentHealth, playerActor.Logic.MaxHealth);
            }
            if (playerWeapon != null && playerWeapon.Logic != null)
            {
                UpdateAmmo(playerWeapon.Logic.CurrentAmmo, playerWeapon.Logic.ReserveAmmo);
                UpdateReloadState(playerWeapon.Logic.IsReloading);
            }
            if (chronoController != null && chronoController.Logic != null)
            {
                UpdateChronoEnergy(chronoController.Logic.Energy, chronoController.Logic.MaxEnergy);
                UpdateChronoActive(chronoController.IsActive);
            }
            if (MatchManager.Instance != null && MatchManager.Instance.Logic != null)
            {
                UpdateCounts(MatchManager.Instance.Logic.PlayerKills, MatchManager.Instance.Logic.AliveBots);
            }
            if (hitmarkerImage != null) hitmarkerImage.enabled = false;
            if (chronoVignette != null) chronoVignette.enabled = false;
            if (feedText != null) feedText.text = "";
        }

        private void UpdateHealth(float current, float max)
        {
            if (healthSlider != null)
            {
                healthSlider.minValue = 0f;
                healthSlider.maxValue = Mathf.Max(1f, max);
                healthSlider.value = current;
            }
            if (healthText != null)
            {
                healthText.text = "HP " + Mathf.CeilToInt(current) + "/" + Mathf.CeilToInt(max);
            }
        }

        private void UpdateChronoEnergy(float current, float max)
        {
            if (chronoSlider != null)
            {
                chronoSlider.minValue = 0f;
                chronoSlider.maxValue = Mathf.Max(1f, max);
                chronoSlider.value = current;
            }
            if (chronoText != null)
            {
                chronoText.text = "CHRONO " + Mathf.RoundToInt((current / Mathf.Max(1f, max)) * 100f) + "%";
            }
        }

        private void UpdateChronoActive(bool active)
        {
            if (chronoVignette != null)
            {
                chronoVignette.enabled = active;
            }
        }

        private void UpdateAmmo(int current, int reserve)
        {
            if (ammoText != null)
            {
                ammoText.text = current + " / " + reserve;
            }
        }

        private void UpdateReloadState(bool isReloading)
        {
            if (reloadText != null)
            {
                reloadText.gameObject.SetActive(isReloading);
                if (!isReloading) reloadText.text = "";
            }
        }

        private void UpdateCounts(int kills, int remaining)
        {
            if (killsText != null) killsText.text = "KILLS: " + kills;
            if (remainingText != null) remainingText.text = "ENEMIES: " + remaining;
        }

        private void HandleHitConfirmed(bool isKill)
        {
            if (hitmarkerImage == null) return;
            hitmarkerImage.color = isKill ? new Color(1f, 0.25f, 0.2f, 0.95f) : new Color(0.25f, 0.95f, 1f, 0.92f);
            hitmarkerImage.enabled = true;
            _hitmarkerTimer = isKill ? 0.26f : 0.14f;
        }

        private void ShowFeedMessage(string message)
        {
            if (feedText == null) return;
            feedText.text = message;
            _feedTimer = 3.0f;
        }
    }
}
