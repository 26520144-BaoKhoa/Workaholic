using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Workaholic.Dream
{
    public class DreamUIManager : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private GameObject startScreen;
        [SerializeField] private GameObject hudScreen;
        [SerializeField] private GameObject pauseScreen;
        [SerializeField] private GameObject gameOverScreen;
        [SerializeField] private GameObject shopScreen;
        [SerializeField] private GameObject settingsScreen;

        [Header("HUD Elements")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinText;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private TMP_Text multiplierText;
        [SerializeField] private TMP_Text bannerText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject shieldBadge;
        [SerializeField] private GameObject nitroBadge;
        [SerializeField] private GameObject magnetBadge;
        [SerializeField] private Image nitroFillBar;
        [SerializeField] private Image magnetFillBar;

        [Header("Start Screen Elements")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private TMP_Text startTotalCoinsText;
        [SerializeField] private TMP_Text startHighScoreText;

        [Header("Pause Screen Elements")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseHomeButton;
        [SerializeField] private Button pauseSettingsButton;

        [Header("Game Over Elements")]
        [SerializeField] private TMP_Text gameOverTitleText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text finalCoinsText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button gameOverShopButton;

        [Header("Shop Elements")]
        [SerializeField] private TMP_Text shopTotalCoinsText;
        [SerializeField] private TMP_Text magnetLevelText;
        [SerializeField] private TMP_Text magnetCostText;
        [SerializeField] private Button upgradeMagnetButton;
        [SerializeField] private TMP_Text nitroLevelText;
        [SerializeField] private TMP_Text nitroCostText;
        [SerializeField] private Button upgradeNitroButton;
        [SerializeField] private TMP_Text multiplierLevelText;
        [SerializeField] private TMP_Text multiplierCostText;
        [SerializeField] private Button upgradeMultiplierButton;
        [SerializeField] private Button shopCloseButton;

        [Header("Settings Elements")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button settingsCloseButton;

        public bool IsModalOpen =>
            (shopScreen != null && shopScreen.activeSelf) ||
            (settingsScreen != null && settingsScreen.activeSelf);

        private DreamPlayerController _player;
        private float _nitroMaxDuration = 6f;
        private float _magnetMaxDuration = 8f;
        private float _nitroCurrentTimer = 0f;
        private float _magnetCurrentTimer = 0f;
        private Coroutine _bannerCoroutine;

        private void Awake()
        {
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
            if (shopButton != null) shopButton.onClick.AddListener(OpenShop);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);

            if (pauseButton != null) pauseButton.onClick.AddListener(OnPauseClicked);
            if (resumeButton != null) resumeButton.onClick.AddListener(OnPauseClicked);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(OnRestartClicked);
            if (pauseHomeButton != null) pauseHomeButton.onClick.AddListener(OnRestartClicked);
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(OpenSettings);

            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
            if (homeButton != null) homeButton.onClick.AddListener(OnRestartClicked);
            if (gameOverShopButton != null) gameOverShopButton.onClick.AddListener(OpenShop);

            if (upgradeMagnetButton != null) upgradeMagnetButton.onClick.AddListener(OnUpgradeMagnet);
            if (upgradeNitroButton != null) upgradeNitroButton.onClick.AddListener(OnUpgradeNitro);
            if (upgradeMultiplierButton != null) upgradeMultiplierButton.onClick.AddListener(OnUpgradeMultiplier);
            if (shopCloseButton != null) shopCloseButton.onClick.AddListener(CloseShop);

            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            if (settingsCloseButton != null) settingsCloseButton.onClick.AddListener(CloseSettings);
        }

        private void Start()
        {
            _player = FindFirstObjectByType<DreamPlayerController>();
            if (_player != null)
            {
                _player.OnPowerUpActivated += OnPowerUpActivated;
            }

            var gm = DreamGameManager.Instance;
            if (gm != null)
            {
                gm.OnScoreUpdated += UpdateScore;
                gm.OnCoinUpdated += UpdateCoins;
                gm.OnMilestoneReached += OnMilestoneReached;
                RefreshStartStats();
            }

            if (shieldBadge != null) shieldBadge.SetActive(false);
            if (nitroBadge != null) nitroBadge.SetActive(false);
            if (magnetBadge != null) magnetBadge.SetActive(false);
            if (bannerText != null) bannerText.gameObject.SetActive(false);
            if (shopScreen != null) shopScreen.SetActive(false);
            if (settingsScreen != null) settingsScreen.SetActive(false);
            if (pauseScreen != null) pauseScreen.SetActive(false);

            if (startScreen != null)
            {
                var ctrlText = startScreen.transform.Find("Controls")?.GetComponent<TMP_Text>();
                if (ctrlText != null)
                {
                    ctrlText.text = "A / D hoặc Mũi tên (hoặc Vuốt trái / phải): Chuyển làn né xe";
                }
            }
        }

        private void Update()
        {
            if (_nitroCurrentTimer > 0)
            {
                _nitroCurrentTimer -= Time.deltaTime;
                if (nitroFillBar != null) nitroFillBar.fillAmount = Mathf.Clamp01(_nitroCurrentTimer / _nitroMaxDuration);
                if (_nitroCurrentTimer <= 0 && nitroBadge != null) nitroBadge.SetActive(false);
            }

            if (_magnetCurrentTimer > 0)
            {
                _magnetCurrentTimer -= Time.deltaTime;
                if (magnetFillBar != null) magnetFillBar.fillAmount = Mathf.Clamp01(_magnetCurrentTimer / _magnetMaxDuration);
                if (_magnetCurrentTimer <= 0 && magnetBadge != null) magnetBadge.SetActive(false);
            }

            if (_player != null)
            {
                if (shieldBadge != null) shieldBadge.SetActive(_player.HasShield);
                if (speedText != null) speedText.text = $"{Mathf.RoundToInt(_player.CurrentSpeed * 3.6f)} km/h";
            }
        }

        public void OnGameStateChanged(GameState state)
        {
            if (startScreen != null) startScreen.SetActive(state == GameState.StartScreen);
            if (hudScreen != null) hudScreen.SetActive(state == GameState.Playing);
            if (pauseScreen != null) pauseScreen.SetActive(state == GameState.Paused);
            if (gameOverScreen != null) gameOverScreen.SetActive(state == GameState.GameOver);

            if (state == GameState.StartScreen) RefreshStartStats();
            if (state == GameState.Playing && multiplierText != null && DreamGameManager.Instance != null)
            {
                multiplierText.text = $"x{DreamGameManager.Instance.GetScoreMultiplier()}";
            }
        }

        private void RefreshStartStats()
        {
            var gm = DreamGameManager.Instance;
            if (gm == null) return;
            if (startTotalCoinsText != null) startTotalCoinsText.text = $"XU: {gm.TotalCoins}";
            if (startHighScoreText != null) startHighScoreText.text = $"KỶ LỤC: {gm.HighScore} M";
        }

        public void UpdateScore(int score)
        {
            if (scoreText != null) scoreText.text = $"{score} m";
        }

        public void UpdateCoins(int coins)
        {
            if (coinText != null) coinText.text = coins.ToString();
        }

        public void OnPowerUpActivated(string powerUpName, float duration)
        {
            if (powerUpName == "Magnet")
            {
                _magnetMaxDuration = duration;
                _magnetCurrentTimer = duration;
                if (magnetBadge != null) magnetBadge.SetActive(true);
                ShowBanner("NAM CHÂM HÚT XU!", new Color(1f, 0.85f, 0.2f));
            }
            else if (powerUpName == "Nitro")
            {
                _nitroMaxDuration = duration;
                _nitroCurrentTimer = duration;
                if (nitroBadge != null) nitroBadge.SetActive(true);
                ShowBanner("NITRO TĂNG TỐC!", new Color(1f, 0.45f, 0.15f));
            }
            else if (powerUpName == "Shield")
            {
                if (shieldBadge != null) shieldBadge.SetActive(true);
                ShowBanner("KHIÊN BẢO VỆ!", new Color(0.25f, 0.88f, 1f));
            }
        }

        private void OnMilestoneReached(int meters)
        {
            ShowBanner($"CÁN MỐC {meters}M! 🔥", new Color(0.35f, 1f, 0.55f));
        }

        public void ShowBanner(string message, Color color)
        {
            if (bannerText == null) return;
            if (_bannerCoroutine != null) StopCoroutine(_bannerCoroutine);
            _bannerCoroutine = StartCoroutine(AnimateBanner(message, color));
        }

        private IEnumerator AnimateBanner(string message, Color color)
        {
            bannerText.gameObject.SetActive(true);
            bannerText.text = message;
            bannerText.color = color;
            Transform t = bannerText.transform;

            // OutBack pop-in (unscaled)
            for (float elapsed = 0f; elapsed < 0.25f; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / 0.25f);
                float s = 1f + 1.70158f * Mathf.Pow(p - 1f, 3f) + 0.70158f * Mathf.Pow(p - 1f, 2f);
                t.localScale = Vector3.one * Mathf.Max(0.01f, s);
                yield return null;
            }
            t.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.0f);

            // Fade/scale out
            for (float elapsed = 0f; elapsed < 0.2f; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / 0.2f);
                t.localScale = Vector3.one * (1f - p);
                yield return null;
            }
            t.localScale = Vector3.one;
            bannerText.gameObject.SetActive(false);
        }

        public void ShowGameOver(int score, int coins, int highScore)
        {
            var gm = DreamGameManager.Instance;
            if (gameOverTitleText != null)
            {
                gameOverTitleText.text = (gm != null && gm.IsNewHighScore) ? "KỶ LỤC MỚI! 🏆" : "TRỄ GIỜ LÀM RỒI! 😱";
                gameOverTitleText.color = (gm != null && gm.IsNewHighScore) ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.35f, 0.35f);
            }
            if (finalScoreText != null) finalScoreText.text = $"ĐIỂM SỐ: {score} M";
            if (finalCoinsText != null) finalCoinsText.text = $"XU NHẶT ĐƯỢC: +{coins} (TỔNG: {(gm != null ? gm.TotalCoins : coins)})";
            if (highScoreText != null) highScoreText.text = $"KỶ LỤC: {highScore} M";
            if (gameOverScreen != null) gameOverScreen.SetActive(true);
        }

        public void OpenShop()
        {
            if (shopScreen != null) shopScreen.SetActive(true);
            RefreshShopUI();
        }

        public void CloseShop()
        {
            if (shopScreen != null) shopScreen.SetActive(false);
            RefreshStartStats();
        }

        private void RefreshShopUI()
        {
            var gm = DreamGameManager.Instance;
            if (gm == null) return;

            if (shopTotalCoinsText != null) shopTotalCoinsText.text = $"TỔNG XU: {gm.TotalCoins}";

            UpdateUpgradeRow(magnetLevelText, magnetCostText, upgradeMagnetButton, "NAM CHÂM", gm.MagnetLevel, gm.GetUpgradeCost(gm.MagnetLevel), gm.TotalCoins);
            UpdateUpgradeRow(nitroLevelText, nitroCostText, upgradeNitroButton, "NITRO", gm.NitroLevel, gm.GetUpgradeCost(gm.NitroLevel), gm.TotalCoins);
            UpdateUpgradeRow(multiplierLevelText, multiplierCostText, upgradeMultiplierButton, "HỆ SỐ ĐIỂM", gm.MultiplierLevel, gm.GetUpgradeCost(gm.MultiplierLevel), gm.TotalCoins);
        }

        private void UpdateUpgradeRow(TMP_Text lvlText, TMP_Text costText, Button btn, string label, int level, int cost, int coins)
        {
            if (lvlText != null) lvlText.text = $"{label} (LV {level}/5)";
            if (costText != null) costText.text = cost > 0 ? $"{cost} XU" : "TỐI ĐA";
            if (btn != null) btn.interactable = cost > 0 && coins >= cost;
        }

        private void OnUpgradeMagnet()
        {
            if (DreamGameManager.Instance != null && DreamGameManager.Instance.TryUpgradeMagnet()) RefreshShopUI();
        }

        private void OnUpgradeNitro()
        {
            if (DreamGameManager.Instance != null && DreamGameManager.Instance.TryUpgradeNitro()) RefreshShopUI();
        }

        private void OnUpgradeMultiplier()
        {
            if (DreamGameManager.Instance != null && DreamGameManager.Instance.TryUpgradeMultiplier()) RefreshShopUI();
        }

        public void OpenSettings()
        {
            if (settingsScreen != null) settingsScreen.SetActive(true);
            var gm = DreamGameManager.Instance;
            if (gm != null)
            {
                if (musicSlider != null) musicSlider.SetValueWithoutNotify(gm.MusicVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(gm.SfxVolume);
            }
        }

        public void CloseSettings()
        {
            if (settingsScreen != null) settingsScreen.SetActive(false);
        }

        private void OnMusicVolumeChanged(float val)
        {
            if (DreamGameManager.Instance != null) DreamGameManager.Instance.SetMusicVolume(val);
        }

        private void OnSfxVolumeChanged(float val)
        {
            if (DreamGameManager.Instance != null) DreamGameManager.Instance.SetSfxVolume(val);
        }

        private void OnStartClicked()
        {
            if (DreamGameManager.Instance != null) DreamGameManager.Instance.StartGame();
        }

        private void OnPauseClicked()
        {
            if (DreamGameManager.Instance != null) DreamGameManager.Instance.TogglePause();
        }

        private void OnRestartClicked()
        {
            if (DreamGameManager.Instance != null) DreamGameManager.Instance.RestartGame();
        }
    }
}
