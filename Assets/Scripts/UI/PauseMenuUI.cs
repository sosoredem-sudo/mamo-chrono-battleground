using MAMO.Audio;
using MAMO.Bootstrap;
using MAMO.Core;
using MAMO.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace MAMO.UI
{
    /// <summary>
    /// Controls both the Pause Menu overlay and the End-of-Match Victory/Defeat summary panel.
    /// </summary>
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [Header("Pause Overlay")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button cycleGraphicsButton;
        [SerializeField] private Text graphicsButtonLabel;

        [Header("Match Result Overlay")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultStatsText;
        [SerializeField] private Button resultPlayAgainButton;
        [SerializeField] private Button resultMenuButton;

        public void Configure(
            GameObject pPanel,
            Button resumeBtn,
            Button restartBtn,
            Button menuBtn,
            Button gfxBtn,
            Text gfxLabel,
            GameObject rPanel,
            Text rTitle,
            Text rStats,
            Button rAgainBtn,
            Button rMenuBtn)
        {
            pausePanel = pPanel;
            resumeButton = resumeBtn;
            restartButton = restartBtn;
            mainMenuButton = menuBtn;
            cycleGraphicsButton = gfxBtn;
            graphicsButtonLabel = gfxLabel;
            resultPanel = rPanel;
            resultTitleText = rTitle;
            resultStatsText = rStats;
            resultPlayAgainButton = rAgainBtn;
            resultMenuButton = rMenuBtn;
        }

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (resultPanel != null) resultPanel.SetActive(false);

            if (resumeButton != null) resumeButton.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); MatchManager.Instance?.SetPaused(false); });
            if (restartButton != null) restartButton.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); MatchManager.Instance?.RestartScene(); });
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); MatchManager.Instance?.ReturnToMainMenu(); });
            if (cycleGraphicsButton != null) cycleGraphicsButton.onClick.AddListener(OnCycleGraphics);

            if (resultPlayAgainButton != null) resultPlayAgainButton.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); MatchManager.Instance?.RestartScene(); });
            if (resultMenuButton != null) resultMenuButton.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); MatchManager.Instance?.ReturnToMainMenu(); });

            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            }
            UpdateGraphicsLabel();
        }

        private void OnDestroy()
        {
            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (pausePanel != null) pausePanel.SetActive(phase == MatchPhase.Paused);

            bool finished = phase == MatchPhase.Victory || phase == MatchPhase.Defeat;
            if (resultPanel != null) resultPanel.SetActive(finished);

            if (finished && MatchManager.Instance != null && MatchManager.Instance.Logic != null)
            {
                MatchLogic logic = MatchManager.Instance.Logic;
                if (resultTitleText != null)
                {
                    resultTitleText.text = phase == MatchPhase.Victory ? "VICTORY — #1" : "DEFEATED — #" + logic.PlayerPlacement;
                    resultTitleText.color = phase == MatchPhase.Victory
                        ? new Color(0.25f, 0.96f, 1f, 1f)
                        : new Color(1f, 0.35f, 0.28f, 1f);
                }
                if (resultStatsText != null)
                {
                    resultStatsText.text =
                        "KILLS: " + logic.PlayerKills +
                        "\nSURVIVED: " + Mathf.RoundToInt(logic.ElapsedSeconds) + "s" +
                        "\nENEMIES LEFT: " + logic.AliveBots;
                }
            }
        }

        private void OnCycleGraphics()
        {
            ProceduralAudioManager.Instance?.PlayUiClick();
            if (MobileGraphicsSettings.Instance == null) return;
            int next = ((int)MobileGraphicsSettings.Instance.CurrentPreset + 1) % 3;
            MobileGraphicsSettings.Instance.ApplyPreset((GraphicsQualityPreset)next, saveToDisk: true);
            UpdateGraphicsLabel();
        }

        private void UpdateGraphicsLabel()
        {
            if (graphicsButtonLabel == null) return;
            var preset = MobileGraphicsSettings.Instance != null
                ? MobileGraphicsSettings.Instance.CurrentPreset
                : GraphicsQualityPreset.Balanced;
            graphicsButtonLabel.text = "GRAPHICS: " + preset.ToString().ToUpperInvariant();
        }
    }
}
