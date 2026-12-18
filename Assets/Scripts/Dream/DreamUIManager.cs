using System;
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
        [SerializeField] private GameObject reviveScreen;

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
            (settingsScreen != null && settingsScreen.activeSelf) ||
            (reviveScreen != null && reviveScreen.activeSelf);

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
        private Coroutine _reviveTimerCoroutine;

        // Runtime-built Revive UI references
        private Image _reviveTimerFill;
        private TMP_Text _reviveTimerText;
        private Button _reviveAdButton;
        private Button _reviveCoinButton;
        private TMP_Text _reviveCoinCostText;
        private Button _reviveSkipButton;
        private CanvasGroup _reviveCoinCanvasGroup;
        private Action _onReviveAd;
        private Action _onReviveCoins;
        private Action _onReviveExpired;

        private static readonly Color SpeedNormalColor = Color.white;
        private static readonly Color SpeedNitroColor = new Color(1f, 0.58f, 0.14f);

        private void Awake()
        {
            EnsureMissingUpgradeRows();
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
            if (shopButton != null) shopButton.onClick.AddListener(OpenShop);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);

            if (pauseHomeButton != null) pauseHomeButton.onClick.AddListener(OnHomeClicked);
            if (resumeButton != null) resumeButton.onClick.AddListener(OnPauseClicked);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(OnRestartClicked);
            if (pauseHomeButton != null) pauseHomeButton.onClick.AddListener(OnRestartClicked);
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(OpenSettings);

            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
            if (homeButton != null) homeButton.onClick.AddListener(OnHomeClicked);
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
        private void EnsureMissingUpgradeRows()
        {
            if (shopScreen == null) return;

            if (dodgeLevelText == null || dodgeCostText == null || upgradeDodgeButton == null)
                CreateRuntimeUpgradeRow("DodgeRow", 0.38f, ref dodgeLevelText, ref dodgeCostText, ref upgradeDodgeButton);
            if (coinBonusLevelText == null || coinBonusCostText == null || upgradeCoinBonusButton == null)
                CreateRuntimeUpgradeRow("CoinBonusRow", 0.30f, ref coinBonusLevelText, ref coinBonusCostText, ref upgradeCoinBonusButton);
            if (powerUpLevelText == null || powerUpCostText == null || upgradePowerUpButton == null)
                CreateRuntimeUpgradeRow("PowerUpRow", 0.22f, ref powerUpLevelText, ref powerUpCostText, ref upgradePowerUpButton);
            if (startShieldLevelText == null || startShieldCostText == null || upgradeStartShieldButton == null)
                CreateRuntimeUpgradeRow("StartShieldRow", 0.14f, ref startShieldLevelText, ref startShieldCostText, ref upgradeStartShieldButton);

            if (shopCloseButton != null)
            {
                RectTransform closeRect = shopCloseButton.GetComponent<RectTransform>();
                closeRect.anchorMin = new Vector2(0.5f, 0.065f);
                closeRect.anchorMax = new Vector2(0.5f, 0.065f);
                closeRect.anchoredPosition = Vector2.zero;
            }
        }

        private void CreateRuntimeUpgradeRow(
            string rowName,
            float anchorY,
            ref TMP_Text levelText,
            ref TMP_Text costText,
            ref Button button)
        {
            Transform existing = shopScreen.transform.Find(rowName);
            if (existing != null)
            {
                levelText = existing.GetComponentInChildren<TMP_Text>(true);
                button = existing.GetComponentInChildren<Button>(true);
                if (button != null)
                    costText = button.GetComponentInChildren<TMP_Text>(true);
                return;
            }

            var row = new GameObject(rowName, typeof(RectTransform), typeof(Image));
            row.transform.SetParent(shopScreen.transform, false);
            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, anchorY);
            rowRect.anchorMax = new Vector2(0.5f, anchorY);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = Vector2.zero;
            rowRect.sizeDelta = new Vector2(840f, 95f);
            row.GetComponent<Image>().color = new Color(0.14f, 0.17f, 0.24f, 0.95f);

            var levelGo = new GameObject("LevelText", typeof(RectTransform), typeof(TextMeshProUGUI));
            levelGo.transform.SetParent(row.transform, false);
            levelText = levelGo.GetComponent<TMP_Text>();
            levelText.text = "LV 1/5";
            levelText.fontSize = 32f;
            levelText.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform levelRect = levelGo.GetComponent<RectTransform>();
            levelRect.anchorMin = new Vector2(0f, 0f);
            levelRect.anchorMax = new Vector2(0.6f, 1f);
            levelRect.offsetMin = new Vector2(25f, 0f);
            levelRect.offsetMax = new Vector2(-30f, 0f);

            var buttonGo = new GameObject("UpgradeBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(row.transform, false);
            RectTransform buttonRect = buttonGo.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.65f, 0.15f);
            buttonRect.anchorMax = new Vector2(0.97f, 0.85f);
            buttonRect.offsetMin = Vector2.zero;
            buttonRect.offsetMax = Vector2.zero;
            buttonGo.GetComponent<Image>().color = new Color(0.15f, 0.72f, 0.35f);
            button = buttonGo.GetComponent<Button>();
            button.targetGraphic = buttonGo.GetComponent<Image>();

            var costGo = new GameObject("CostText", typeof(RectTransform), typeof(TextMeshProUGUI));
            costGo.transform.SetParent(buttonGo.transform, false);
            costText = costGo.GetComponent<TMP_Text>();
            costText.text = "25 XU";
            costText.fontSize = 28f;
            costText.alignment = TextAlignmentOptions.Center;
            RectTransform costRect = costGo.GetComponent<RectTransform>();
            costRect.anchorMin = Vector2.zero;
            costRect.anchorMax = Vector2.one;
            costRect.offsetMin = Vector2.zero;
            costRect.offsetMax = Vector2.zero;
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
            if (reviveScreen != null && state != GameState.RevivePrompt) reviveScreen.SetActive(false);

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
        private void OnHomeClicked()
        {
            if (DreamGameManager.Instance != null) DreamGameManager.Instance.GoToStartScreen();
        }
        // ================= Revive Prompt UX/UI =================
        public void ShowRevivePrompt(
            int coinCost,
            bool canAffordCoins,
            float countdownSeconds,
            Action onWatchAd,
            Action onPayCoins,
            Action onSkipOrExpire)
        {
            EnsureReviveScreen();
            _onReviveAd = onWatchAd;
            _onReviveCoins = onPayCoins;
            _onReviveExpired = onSkipOrExpire;

            if (_reviveCoinCostText != null)
            {
                _reviveCoinCostText.text = $"{coinCost} XU";
            }
            if (_reviveCoinButton != null)
            {
                _reviveCoinButton.interactable = canAffordCoins;
            }
            if (_reviveCoinCanvasGroup != null)
            {
                _reviveCoinCanvasGroup.alpha = canAffordCoins ? 1f : 0.45f;
            }

            if (reviveScreen != null) reviveScreen.SetActive(true);

            if (_reviveTimerCoroutine != null) StopCoroutine(_reviveTimerCoroutine);
            _reviveTimerCoroutine = StartCoroutine(ReviveCountdownCoroutine(countdownSeconds));
        }

        public void HideRevivePrompt()
        {
            if (_reviveTimerCoroutine != null)
            {
                StopCoroutine(_reviveTimerCoroutine);
                _reviveTimerCoroutine = null;
            }
            if (reviveScreen != null) reviveScreen.SetActive(false);
        }

        private IEnumerator ReviveCountdownCoroutine(float duration)
        {
            float remaining = Mathf.Max(1f, duration);
            float total = remaining;

            while (remaining > 0f)
            {
                remaining -= Time.unscaledDeltaTime;
                float norm = Mathf.Clamp01(remaining / total);
                if (_reviveTimerFill != null) _reviveTimerFill.fillAmount = norm;
                if (_reviveTimerText != null) _reviveTimerText.text = Mathf.CeilToInt(Mathf.Max(0f, remaining)).ToString();
                yield return null;
            }

            HideRevivePrompt();
            _onReviveExpired?.Invoke();
        }

        private void EnsureReviveScreen()
        {
            if (reviveScreen != null) return;

            Transform canvasParent = transform;
            if (gameOverScreen != null && gameOverScreen.transform.parent != null)
                canvasParent = gameOverScreen.transform.parent;

            Sprite roundedRect = CreateRoundedRectSprite(64, 64, 14);
            Sprite circleSprite = CreateCircleSprite(96);
            Sprite heartSprite = CreateHeartSprite(96);

            // Root overlay (no dark blocker so player still sees bike & character on the road)
            reviveScreen = new GameObject("RevivePromptScreen", typeof(RectTransform));
            reviveScreen.transform.SetParent(canvasParent, false);
            var rootRt = reviveScreen.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Top Title
            var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(reviveScreen.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(0f, 230f);
            titleRt.sizeDelta = new Vector2(600f, 54f);
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "HỒI SINH NGAY?";
            titleTmp.fontSize = 36f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = Color.white;
            ApplyTextOutline(titleTmp);

            // Top Center Circular Countdown Timer
            var timerBgGo = new GameObject("CountdownRing", typeof(RectTransform), typeof(Image));
            timerBgGo.transform.SetParent(reviveScreen.transform, false);
            var timerBgRt = timerBgGo.GetComponent<RectTransform>();
            timerBgRt.anchorMin = new Vector2(0.5f, 0.5f);
            timerBgRt.anchorMax = new Vector2(0.5f, 0.5f);
            timerBgRt.anchoredPosition = new Vector2(0f, 155f);
            timerBgRt.sizeDelta = new Vector2(88f, 88f);
            var timerBgImg = timerBgGo.GetComponent<Image>();
            timerBgImg.sprite = circleSprite;
            timerBgImg.color = new Color(0.12f, 0.12f, 0.14f, 0.72f);

            var timerFillGo = new GameObject("CountdownFill", typeof(RectTransform), typeof(Image));
            timerFillGo.transform.SetParent(timerBgGo.transform, false);
            var timerFillRt = timerFillGo.GetComponent<RectTransform>();
            timerFillRt.anchorMin = Vector2.zero;
            timerFillRt.anchorMax = Vector2.one;
            timerFillRt.offsetMin = new Vector2(5f, 5f);
            timerFillRt.offsetMax = new Vector2(-5f, -5f);
            _reviveTimerFill = timerFillGo.GetComponent<Image>();
            _reviveTimerFill.sprite = circleSprite;
            _reviveTimerFill.type = Image.Type.Filled;
            _reviveTimerFill.fillMethod = Image.FillMethod.Radial360;
            _reviveTimerFill.fillOrigin = (int)Image.Origin360.Top;
            _reviveTimerFill.fillClockwise = false;
            _reviveTimerFill.color = new Color(0.95f, 0.95f, 0.98f, 0.9f);

            var timerNumGo = new GameObject("CountdownNumber", typeof(RectTransform), typeof(TextMeshProUGUI));
            timerNumGo.transform.SetParent(timerBgGo.transform, false);
            var timerNumRt = timerNumGo.GetComponent<RectTransform>();
            timerNumRt.anchorMin = Vector2.zero;
            timerNumRt.anchorMax = Vector2.one;
            timerNumRt.offsetMin = Vector2.zero;
            timerNumRt.offsetMax = Vector2.zero;
            _reviveTimerText = timerNumGo.GetComponent<TextMeshProUGUI>();
            _reviveTimerText.text = "5";
            _reviveTimerText.fontSize = 32f;
            _reviveTimerText.fontStyle = FontStyles.Bold;
            _reviveTimerText.alignment = TextAlignmentOptions.Center;
            _reviveTimerText.color = new Color(0.15f, 0.15f, 0.18f, 1f);

            // Cards Container (2 side-by-side cards like reference)
            var cardsRow = new GameObject("ReviveCardsRow", typeof(RectTransform));
            cardsRow.transform.SetParent(reviveScreen.transform, false);
            var rowRt = cardsRow.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowRt.anchoredPosition = new Vector2(0f, -10f);
            rowRt.sizeDelta = new Vector2(520f, 220f);

            // Left Card: Watch Ad
            _reviveAdButton = CreateReviveCard(
                cardsRow.transform,
                "WatchAdCard",
                new Vector2(-132f, 0f),
                roundedRect,
                heartSprite,
                "XEM QUẢNG CÁO",
                Color.white,
                out _
            );
            _reviveAdButton.onClick.AddListener(() => _onReviveAd?.Invoke());

            // Right Card: Pay Coins
            _reviveCoinButton = CreateReviveCard(
                cardsRow.transform,
                "CoinReviveCard",
                new Vector2(132f, 0f),
                roundedRect,
                heartSprite,
                "50 XU",
                new Color(1f, 0.85f, 0.2f),
                out _reviveCoinCostText
            );
            _reviveCoinCanvasGroup = _reviveCoinButton.gameObject.AddComponent<CanvasGroup>();
            _reviveCoinButton.onClick.AddListener(() => _onReviveCoins?.Invoke());

            // Bottom Skip Button
            var skipGo = new GameObject("SkipReviveButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(reviveScreen.transform, false);
            var skipRt = skipGo.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(0.5f, 0.5f);
            skipRt.anchorMax = new Vector2(0.5f, 0.5f);
            skipRt.anchoredPosition = new Vector2(0f, -165f);
            skipRt.sizeDelta = new Vector2(180f, 46f);
            var skipImg = skipGo.GetComponent<Image>();
            skipImg.sprite = roundedRect;
            skipImg.type = Image.Type.Sliced;
            skipImg.color = new Color(0.12f, 0.12f, 0.14f, 0.72f);

            var skipLabelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            skipLabelGo.transform.SetParent(skipGo.transform, false);
            var skipLabelRt = skipLabelGo.GetComponent<RectTransform>();
            skipLabelRt.anchorMin = Vector2.zero;
            skipLabelRt.anchorMax = Vector2.one;
            skipLabelRt.offsetMin = Vector2.zero;
            skipLabelRt.offsetMax = Vector2.zero;
            var skipTmp = skipLabelGo.GetComponent<TextMeshProUGUI>();
            skipTmp.text = "BỎ QUA";
            skipTmp.fontSize = 22f;
            skipTmp.fontStyle = FontStyles.Bold;
            skipTmp.alignment = TextAlignmentOptions.Center;
            skipTmp.color = new Color(0.92f, 0.92f, 0.92f);

            _reviveSkipButton = skipGo.GetComponent<Button>();
            _reviveSkipButton.onClick.AddListener(() =>
            {
                HideRevivePrompt();
                _onReviveExpired?.Invoke();
            });

            reviveScreen.SetActive(false);
        }

        private Button CreateReviveCard(
            Transform parent,
            string name,
            Vector2 anchoredPos,
            Sprite bgSprite,
            Sprite heartSprite,
            string labelText,
            Color labelColor,
            out TMP_Text labelTmp)
        {
            var cardGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(parent, false);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = anchoredPos;
            cardRt.sizeDelta = new Vector2(228f, 210f);

            var bgImg = cardGo.GetComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.18f, 0.18f, 0.2f, 0.65f);

            var heartGo = new GameObject("HeartIcon", typeof(RectTransform), typeof(Image));
            heartGo.transform.SetParent(cardGo.transform, false);
            var heartRt = heartGo.GetComponent<RectTransform>();
            heartRt.anchorMin = new Vector2(0.5f, 0.5f);
            heartRt.anchorMax = new Vector2(0.5f, 0.5f);
            heartRt.anchoredPosition = new Vector2(0f, 22f);
            heartRt.sizeDelta = new Vector2(124f, 114f);
            var heartImg = heartGo.GetComponent<Image>();
            heartImg.sprite = heartSprite;
            heartImg.color = new Color(0.92f, 0.1f, 0.14f, 1f);
            heartImg.raycastTarget = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(cardGo.transform, false);
            var lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(1f, 0f);
            lblRt.pivot = new Vector2(0.5f, 0f);
            lblRt.anchoredPosition = new Vector2(0f, 14f);
            lblRt.sizeDelta = new Vector2(-16f, 44f);
            labelTmp = lblGo.GetComponent<TextMeshProUGUI>();
            labelTmp.text = labelText;
            labelTmp.fontSize = 23f;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.color = labelColor;
            labelTmp.raycastTarget = false;
            ApplyTextOutline(labelTmp);

            return cardGo.GetComponent<Button>();
        }

        private static void ApplyTextOutline(TMP_Text tmp)
        {
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(15, 15, 18, 235);
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color clear = new Color(1f, 1f, 1f, 0f);
            Color white = Color.white;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int dx = Mathf.Max(0, radius - Mathf.Min(x, width - 1 - x));
                    int dy = Mathf.Max(0, radius - Mathf.Min(y, height - 1 - y));
                    bool inside = (dx * dx + dy * dy) <= radius * radius;
                    tex.SetPixel(x, y, inside ? white : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f - 1f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateHeartSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Implicit heart curve: (x^2 + y^2 - 1)^3 - x^2 * y^3 <= 0
                    float nx = (x / (float)(size - 1)) * 2.5f - 1.25f;
                    float ny = (y / (float)(size - 1)) * 2.5f - 1.1f;
                    float a = nx * nx + ny * ny - 1f;
                    float val = a * a * a - (nx * nx * ny * ny * ny);
                    float alpha = Mathf.Clamp01(-val * 8f + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
