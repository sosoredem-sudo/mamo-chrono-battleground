using MAMO.Audio;
using MAMO.Core;
using MAMO.Save;
using MAMO.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MAMO.UI
{
    /// <summary>
    /// Main Menu controller with Play, Graphics Settings (Low/Balanced/High),
    /// audio/sensitivity sliders, and persisted career stats loaded from LocalSaveSystem.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject settingsPanel;

        [Header("Stats Labels")]
        [SerializeField] private Text statsText;
        [SerializeField] private Text graphicsStatusText;

        [Header("Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button lowPresetButton;
        [SerializeField] private Button balancedPresetButton;
        [SerializeField] private Button highPresetButton;
        [SerializeField] private Button resetStatsButton;
        [SerializeField] private Button quitButton;

        public void Configure(
            GameObject settingsObj,
            Text statsLbl,
            Text gfxLbl,
            Slider vol,
            Slider sens,
            Button playBtn,
            Button settingsBtn,
            Button closeBtn,
            Button lowBtn,
            Button balBtn,
            Button highBtn,
            Button resetBtn,
            Button quitBtn)
        {
            settingsPanel = settingsObj;
            statsText = statsLbl;
            graphicsStatusText = gfxLbl;
            volumeSlider = vol;
            sensitivitySlider = sens;
            playButton = playBtn;
            settingsButton = settingsBtn;
            closeSettingsButton = closeBtn;
            lowPresetButton = lowBtn;
            balancedPresetButton = balBtn;
            highPresetButton = highBtn;
            resetStatsButton = resetBtn;
            quitButton = quitBtn;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (settingsPanel != null) settingsPanel.SetActive(false);

            WireButtons();
            RefreshUI();
        }

        private void WireButtons()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => ToggleSettings(true));
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(() => ToggleSettings(false));
            if (lowPresetButton != null) lowPresetButton.onClick.AddListener(() => ApplyPreset(GraphicsQualityPreset.Low));
            if (balancedPresetButton != null) balancedPresetButton.onClick.AddListener(() => ApplyPreset(GraphicsQualityPreset.Balanced));
            if (highPresetButton != null) highPresetButton.onClick.AddListener(() => ApplyPreset(GraphicsQualityPreset.High));
            if (resetStatsButton != null) resetStatsButton.onClick.AddListener(OnResetStats);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);

            if (volumeSlider != null)
            {
                volumeSlider.onValueChanged.AddListener(v =>
                {
                    MobileGraphicsSettings.Instance?.SetMasterVolume(v);
                });
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.onValueChanged.AddListener(v =>
                {
                    MobileGraphicsSettings.Instance?.SetAimSensitivity(v);
                });
            }
        }

        private void RefreshUI()
        {
            SaveData save = LocalSaveSystem.Current;
            if (statsText != null)
            {
                statsText.text =
                    "MATCHES: " + save.matchesPlayed +
                    "  |  WINS: " + save.matchesWon +
                    "\nBEST KILLS: " + save.bestKills +
                    "  |  TOTAL KILLS: " + save.totalKills +
                    "\nBEST SURVIVAL: " + Mathf.RoundToInt(save.bestSurvivalSeconds) + "s";
            }

            GraphicsPresetProfile profile = GraphicsPresetConfig.GetProfile((GraphicsQualityPreset)save.graphicsPreset);
            if (graphicsStatusText != null)
            {
                graphicsStatusText.text = "GRAPHICS: " + profile.DisplayName.ToUpperInvariant() + " (" + profile.TargetFps + " FPS)";
            }

            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(save.masterVolume);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(save.aimSensitivity);
        }

        private void OnPlayClicked()
        {
            ProceduralAudioManager.Instance?.PlayUiClick();
            SceneManager.LoadScene("BattleArena");
        }

        private void ToggleSettings(bool show)
        {
            ProceduralAudioManager.Instance?.PlayUiClick();
            if (settingsPanel != null) settingsPanel.SetActive(show);
            RefreshUI();
        }

        private void ApplyPreset(GraphicsQualityPreset preset)
        {
            ProceduralAudioManager.Instance?.PlayUiClick();
            if (MobileGraphicsSettings.Instance != null)
            {
                MobileGraphicsSettings.Instance.ApplyPreset(preset, saveToDisk: true);
            }
            else
            {
                SaveData save = LocalSaveSystem.Current;
                save.graphicsPreset = (int)preset;
                LocalSaveSystem.Save(save);
            }
            RefreshUI();
        }

        private void OnResetStats()
        {
            ProceduralAudioManager.Instance?.PlayUiClick();
            LocalSaveSystem.ResetProgressKeepSettings();
            RefreshUI();
        }

        private void OnQuitClicked()
        {
            ProceduralAudioManager.Instance?.PlayUiClick();
            Application.Quit();
        }
    }
}
