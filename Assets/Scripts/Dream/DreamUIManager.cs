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
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private GameObject shieldBadge;
        [SerializeField] private GameObject nitroBadge;
        [SerializeField] private GameObject magnetBadge;
        [SerializeField] private UnityEngine.UI.Image nitroFillBar;
        [SerializeField] private UnityEngine.UI.Image magnetFillBar;

        [Header("Subway HUD Extras")]
        [SerializeField] private GameObject bannerContainer;
        [SerializeField] private UnityEngine.UI.Image bannerBorder;
        [SerializeField] private RectTransform coinIconTransform;
        [SerializeField] private RectTransform multiplierBadgeTransform;
        [SerializeField] private TMP_Text nitroTimerText;
        [SerializeField] private TMP_Text magnetTimerText;
        [SerializeField] private UnityEngine.UI.Image speedFillBar;
        [SerializeField] private TMP_Text bestScoreText;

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
        [SerializeField] private TMP_Text dodgeLevelText;
        [SerializeField] private TMP_Text dodgeCostText;
        [SerializeField] private Button upgradeDodgeButton;
        [SerializeField] private TMP_Text coinBonusLevelText;
        [SerializeField] private TMP_Text coinBonusCostText;
        [SerializeField] private Button upgradeCoinBonusButton;
        [SerializeField] private TMP_Text powerUpLevelText;
        [SerializeField] private TMP_Text powerUpCostText;
        [SerializeField] private Button upgradePowerUpButton;
        [SerializeField] private TMP_Text startShieldLevelText;
        [SerializeField] private TMP_Text startShieldCostText;
        [SerializeField] private Button upgradeStartShieldButton;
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
        private float _coinPopTimer = 0f;
        private int _lastCoins = -1;
        private int _previousHighScore = 0;
        private bool _announcedNewHighScore = false;
        private Coroutine _bannerCoroutine;

        private static readonly Color SpeedNormalColor = Color.white;
        private static readonly Color SpeedNitroColor = new Color(1f, 0.58f, 0.14f);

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
            if (upgradeDodgeButton != null) upgradeDodgeButton.onClick.AddListener(OnUpgradeDodge);
            if (upgradeCoinBonusButton != null) upgradeCoinBonusButton.onClick.AddListener(OnUpgradeCoinBonus);
            if (upgradePowerUpButton != null) upgradePowerUpButton.onClick.AddListener(OnUpgradePowerUp);
            if (upgradeStartShieldButton != null) upgradeStartShieldButton.onClick.AddListener(OnUpgradeStartShield);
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
                _previousHighScore = gm.HighScore;
                RefreshStartStats();
            }

            if (shieldBadge != null) shieldBadge.SetActive(false);
            if (nitroBadge != null) nitroBadge.SetActive(false);
            if (magnetBadge != null) magnetBadge.SetActive(false);
            if (bannerContainer != null) bannerContainer.SetActive(false);
            else if (bannerText != null) bannerText.gameObject.SetActive(false);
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
            UpdatePowerUpBadge(ref _nitroCurrentTimer, _nitroMaxDuration, nitroBadge, nitroFillBar, nitroTimerText);
            UpdatePowerUpBadge(ref _magnetCurrentTimer, _magnetMaxDuration, magnetBadge, magnetFillBar, magnetTimerText);

            if (_coinPopTimer > 0f)
            {
                _coinPopTimer = Mathf.Max(0f, _coinPopTimer - Time.unscaledDeltaTime * 5f);
                float popScale = 1f + 0.24f * Mathf.Sin(_coinPopTimer * Mathf.PI);
                if (coinIconTransform != null) coinIconTransform.localScale = Vector3.one * popScale;
                if (coinText != null) coinText.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(_coinPopTimer * Mathf.PI));
            }
            else
            {
                if (coinIconTransform != null && coinIconTransform.localScale != Vector3.one) coinIconTransform.localScale = Vector3.one;
                if (coinText != null && coinText.rectTransform.localScale != Vector3.one) coinText.rectTransform.localScale = Vector3.one;
            }

            if (_player != null)
            {
                if (shieldBadge != null) shieldBadge.SetActive(_player.HasShield);
                float displaySpeed = _player.IsNitroActive ? _player.CurrentSpeed * 1.7f : _player.CurrentSpeed;
                float kmh = displaySpeed * 3.6f;
                if (speedText != null)
                {
                    speedText.text = $"{Mathf.RoundToInt(kmh)} km/h";
                    speedText.color = _player.IsNitroActive ? SpeedNitroColor : SpeedNormalColor;
                }
                if (speedFillBar != null)
                {
                    speedFillBar.fillAmount = Mathf.Clamp01(kmh / 160f);
                    speedFillBar.color = _player.IsNitroActive ? SpeedNitroColor : new Color(0.15f, 0.78f, 1f);
                }
            }
        }

        private static void UpdatePowerUpBadge(ref float timer, float maxDuration, GameObject badge, UnityEngine.UI.Image fillBar, TMP_Text timerText)
        {
            if (timer <= 0f) return;

            timer -= Time.deltaTime;
            float ratio = maxDuration > 0f ? Mathf.Clamp01(timer / maxDuration) : 0f;
            if (fillBar != null) fillBar.fillAmount = ratio;
            if (timerText != null) timerText.text = $"{Mathf.Max(0f, timer):0.0}s";

            if (badge != null)
            {
                if (timer <= 0f)
                {
                    badge.transform.localScale = Vector3.one;
                    badge.SetActive(false);
                }
                else if (timer < 2.0f)
                {
                    float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 16f);
                    badge.transform.localScale = Vector3.one * pulse;
                }
                else if (badge.transform.localScale != Vector3.one)
                {
                    badge.transform.localScale = Vector3.one;
                }
            }
        }

        public void OnGameStateChanged(GameState state)
        {
            if (startScreen != null) startScreen.SetActive(state == GameState.StartScreen);
            if (hudScreen != null) hudScreen.SetActive(state == GameState.Playing);
            if (pauseScreen != null) pauseScreen.SetActive(state == GameState.Paused);
            if (gameOverScreen != null) gameOverScreen.SetActive(state == GameState.GameOver);

            if (state == GameState.StartScreen) RefreshStartStats();
            if (state == GameState.Playing && DreamGameManager.Instance != null)
            {
                var gm = DreamGameManager.Instance;
                _previousHighScore = gm.HighScore;
                _announcedNewHighScore = false;
                _lastCoins = gm.CoinsCollected;

                if (multiplierText != null)
                {
                    multiplierText.text = $"x{gm.GetScoreMultiplier()}";
                }
                if (bestScoreText != null)
                {
                    bestScoreText.gameObject.SetActive(gm.HighScore > 0);
                    bestScoreText.text = $"KỶ LỤC {gm.HighScore:N0} m";
                }
                UpdateScore(gm.CurrentScore);
                UpdateCoins(gm.CoinsCollected);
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
            if (scoreText != null) scoreText.text = $"{score:N0} m";
            if (!_announcedNewHighScore && _previousHighScore > 0 && score > _previousHighScore)
            {
                _announcedNewHighScore = true;
                ShowBanner("KỶ LỤC MỚI! 🏆", new Color(1f, 0.86f, 0.18f));
            }
        }

        public void UpdateCoins(int coins)
        {
            if (coinText != null) coinText.text = coins.ToString("N0");
            if (_lastCoins >= 0 && coins > _lastCoins)
            {
                _coinPopTimer = 1f;
            }
            _lastCoins = coins;
        }

        public void OnPowerUpActivated(string powerUpName, float duration)
        {
            if (powerUpName == "Magnet")
            {
                _magnetMaxDuration = duration;
                _magnetCurrentTimer = duration;
                if (magnetFillBar != null) magnetFillBar.fillAmount = 1f;
                if (magnetTimerText != null) SetTimerText(magnetTimerText, duration);
                if (magnetBadge != null) magnetBadge.SetActive(true);
                ShowBanner("NAM CHÂM HÚT XU!", new Color(1f, 0.85f, 0.2f));
            }
            else if (powerUpName == "Nitro")
            {
                _nitroMaxDuration = duration;
                _nitroCurrentTimer = duration;
                if (nitroFillBar != null) nitroFillBar.fillAmount = 1f;
                if (nitroTimerText != null) SetTimerText(nitroTimerText, duration);
                if (nitroBadge != null) nitroBadge.SetActive(true);
                ShowBanner("NITRO TĂNG TỐC!", new Color(1f, 0.48f, 0.14f));
            }
            else if (powerUpName == "Shield")
            {
                if (shieldBadge != null) shieldBadge.SetActive(true);
                ShowBanner("KHIÊN BẢO VỆ!", new Color(0.25f, 0.88f, 1f));
            }
        }

        private static void SetTimerText(TMP_Text txt, float duration)
        {
            txt.text = $"{duration:0.0}s";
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
            GameObject targetGo = bannerContainer != null ? bannerContainer : bannerText.gameObject;
            targetGo.SetActive(true);
            bannerText.gameObject.SetActive(true);
            bannerText.text = message;
            bannerText.color = color;
            if (bannerBorder != null) bannerBorder.color = color;
            Transform t = targetGo.transform;

            // OutBack pop-in (unscaled)
            for (float elapsed = 0f; elapsed < 0.25f; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / 0.25f);
                float s = 1f + 1.70158f * Mathf.Pow(p - 1f, 3f) + 0.70158f * Mathf.Pow(p - 1f, 2f);
                t.localScale = Vector3.one * Mathf.Max(0.01f, s);
                yield return null;
            }
            t.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.1f);

            // Fade/scale out
            for (float elapsed = 0f; elapsed < 0.2f; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / 0.2f);
                t.localScale = Vector3.one * (1f - p);
                yield return null;
            }
            t.localScale = Vector3.one;
            targetGo.SetActive(false);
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
            UpdateUpgradeRow(dodgeLevelText, dodgeCostText, upgradeDodgeButton, $"NÉ {gm.GetDodgeChance() * 100f:0}%", gm.DodgeLevel, gm.GetUpgradeCost(gm.DodgeLevel), gm.TotalCoins);
            UpdateUpgradeRow(coinBonusLevelText, coinBonusCostText, upgradeCoinBonusButton, $"HỆ SỐ XU +{(gm.GetCoinBonus() - 1f) * 100f:0}%", gm.CoinBonusLevel, gm.GetUpgradeCost(gm.CoinBonusLevel), gm.TotalCoins);
            UpdateUpgradeRow(powerUpLevelText, powerUpCostText, upgradePowerUpButton, $"VẬT PHẨM +{(gm.GetPowerUpMultiplier() - 1f) * 100f:0}%", gm.PowerUpLevel, gm.GetUpgradeCost(gm.PowerUpLevel), gm.TotalCoins);
            UpdateUpgradeRow(startShieldLevelText, startShieldCostText, upgradeStartShieldButton, $"KHIÊN ĐẦU VÁN {gm.GetStartShieldChance() * 100f:0}%", gm.StartShieldLevel, gm.GetUpgradeCost(gm.StartShieldLevel), gm.TotalCoins);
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
        private void OnUpgradeDodge()
        {
            if (DreamGameManager.Instance != null && DreamGameManager.Instance.TryUpgradeDodge()) RefreshShopUI();
        }
        private void OnUpgradeCoinBonus()
        {
            if (DreamGameManager.Instance != null && DreamGameManager.Instance.TryUpgradeCoinBonus()) RefreshShopUI();
        }
        private void OnUpgradePowerUp()
        {
            if (DreamGameManager.Instance != null && DreamGameManager.Instance.TryUpgradePowerUp()) RefreshShopUI();
        }
        private void OnUpgradeStartShield()
        {
            if (DreamGameManager.Instance != null && DreamGameManager.Instance.TryUpgradeStartShield()) RefreshShopUI();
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
