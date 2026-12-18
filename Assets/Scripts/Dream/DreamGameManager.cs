using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Workaholic.Dream
{
    public enum GameState
    {
        StartScreen,
        Playing,
        Paused,
        RevivePrompt,
        GameOver
    }

    public class DreamGameManager : MonoBehaviour
    {
        public static DreamGameManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private DreamPlayerController player;
        [SerializeField] private DreamTrackSpawner trackSpawner;
        [SerializeField] private DreamUIManager uiManager;
        [SerializeField] private DreamCameraController cameraController;

        [Header("Audio")]
        [SerializeField] private AudioSource bgmAudio;
        [SerializeField] private AudioSource ambientAudio;
        [SerializeField] private AudioClip bgmClip;
        [SerializeField] private AudioClip ambientClip;

        public GameState CurrentState { get; private set; } = GameState.StartScreen;
        public int CurrentScore { get; private set; }
        public int CoinsCollected { get; private set; }
        public int HighScore { get; private set; }
        public int TotalCoins { get; private set; }
        public int MagnetLevel { get; private set; } = 1;
        public int NitroLevel { get; private set; } = 1;
        public int MultiplierLevel { get; private set; } = 1;
        public float MusicVolume { get; private set; } = 0.6f;
        public float SfxVolume { get; private set; } = 0.85f;
        public bool IsNewHighScore { get; private set; }

        [Header("Revive Settings")]
        [SerializeField] private int maxRevivesPerRun = 3;
        [SerializeField] private int baseReviveCoinCost = 50;
        [SerializeField] private float reviveCountdownSeconds = 5f;

        private float _startZ;
        private int _nextMilestone = 500;
        private int _revivesUsed;
        private bool _gameOverScheduled;
        private const int MAX_UPGRADE_LEVEL = 5;

        private const string HIGH_SCORE_KEY = "WORKAHOLIC_HIGHSCORE";
        private const string TOTAL_COINS_KEY = "WORKAHOLIC_TOTAL_COINS";
        private const string MAGNET_LVL_KEY = "WORKAHOLIC_MAGNET_LVL";
        private const string NITRO_LVL_KEY = "WORKAHOLIC_NITRO_LVL";
        private const string MULT_LVL_KEY = "WORKAHOLIC_MULT_LVL";
        private const string MUSIC_VOL_KEY = "WORKAHOLIC_MUSIC_VOL";
        private const string SFX_VOL_KEY = "WORKAHOLIC_SFX_VOL";
        private const string DODGE_LVL_KEY = "WORKAHOLIC_DODGE_LVL";
        private const string COINBONUS_LVL_KEY = "WORKAHOLIC_COINBONUS_LVL";
        private const string POWERUP_LVL_KEY = "WORKAHOLIC_POWERUP_LVL";
        private const string STARTSHIELD_LVL_KEY = "WORKAHOLIC_STARTSHIELD_LVL";
        private const string SELECTED_SKIN_KEY = "WORKAHOLIC_SELECTED_SKIN";
        private const string SKIN_UNLOCKED_PREFIX = "WORKAHOLIC_SKIN_UNLOCKED_";

        public int SelectedSkinIndex { get; private set; }

        private int _dodgeLevel = 1;
        private int _coinBonusLevel = 1;
        private int _powerUpLevel = 1;
        private int _startShieldLevel = 1;
        public int DodgeLevel => _dodgeLevel;
        public int CoinBonusLevel => _coinBonusLevel;
        public int PowerUpLevel => _powerUpLevel;
        public int StartShieldLevel => _startShieldLevel;

        public event Action<GameState> OnStateChanged;
        public event Action<int> OnScoreUpdated;
        public event Action<int> OnCoinUpdated;
        public event Action<int> OnMilestoneReached;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else
            {
                Destroy(gameObject);
                return;
            }

            LoadProgress();
        }

        private void LoadProgress()
        {
            HighScore = PlayerPrefs.GetInt(HIGH_SCORE_KEY, 0);
            TotalCoins = PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0);
            MagnetLevel = Mathf.Clamp(PlayerPrefs.GetInt(MAGNET_LVL_KEY, 1), 1, MAX_UPGRADE_LEVEL);
            NitroLevel = Mathf.Clamp(PlayerPrefs.GetInt(NITRO_LVL_KEY, 1), 1, MAX_UPGRADE_LEVEL);
            MultiplierLevel = Mathf.Clamp(PlayerPrefs.GetInt(MULT_LVL_KEY, 1), 1, MAX_UPGRADE_LEVEL);
            _dodgeLevel = Mathf.Clamp(PlayerPrefs.GetInt(DODGE_LVL_KEY, 1), 1, MAX_UPGRADE_LEVEL);
            _coinBonusLevel = Mathf.Clamp(PlayerPrefs.GetInt(COINBONUS_LVL_KEY, 1), 1, MAX_UPGRADE_LEVEL);
            _powerUpLevel = Mathf.Clamp(PlayerPrefs.GetInt(POWERUP_LVL_KEY, 1), 1, MAX_UPGRADE_LEVEL);
            _startShieldLevel = Mathf.Clamp(PlayerPrefs.GetInt(STARTSHIELD_LVL_KEY, 1), 1, MAX_UPGRADE_LEVEL);
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MUSIC_VOL_KEY, 0.6f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SFX_VOL_KEY, 0.85f));
            SelectedSkinIndex = Mathf.Max(0, PlayerPrefs.GetInt(SELECTED_SKIN_KEY, 0));
        }

        private DreamPlayerController ResolvePlayer()
        {
            if (player == null) player = FindFirstObjectByType<DreamPlayerController>();
            return player;
        }

        public int GetSkinCount()
        {
            var p = ResolvePlayer();
            return p != null ? p.GetSkinCount() : 0;
        }

        public DreamPlayerController.CharacterSkinOption GetSkinOption(int index)
        {
            var p = ResolvePlayer();
            return p != null ? p.GetSkinOption(index) : default;
        }

        public bool IsSkinUnlocked(int index)
        {
            if (index <= 0) return true;
            var opt = GetSkinOption(index);
            if (opt.cost <= 0) return true;
            string key = SKIN_UNLOCKED_PREFIX + (string.IsNullOrEmpty(opt.id) ? index.ToString() : opt.id);
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public bool TrySelectOrBuySkin(int index)
        {
            int count = GetSkinCount();
            if (index < 0 || index >= count) return false;

            var opt = GetSkinOption(index);
            if (!IsSkinUnlocked(index))
            {
                if (TotalCoins < opt.cost) return false;
                TotalCoins -= opt.cost;
                PlayerPrefs.SetInt(TOTAL_COINS_KEY, TotalCoins);
                string key = SKIN_UNLOCKED_PREFIX + (string.IsNullOrEmpty(opt.id) ? index.ToString() : opt.id);
                PlayerPrefs.SetInt(key, 1);
            }

            SelectedSkinIndex = index;
            PlayerPrefs.SetInt(SELECTED_SKIN_KEY, SelectedSkinIndex);
            PlayerPrefs.Save();

            var p = ResolvePlayer();
            if (p != null)
            {
                p.ApplySkin(SelectedSkinIndex);
            }
            return true;
        }

        public float GetMagnetDuration() => 8f + (MagnetLevel - 1) * 2f;
        public float GetNitroDuration() => 6f + (NitroLevel - 1) * 1.5f;
        public int GetScoreMultiplier() => MultiplierLevel;
        public int GetUpgradeCost(int currentLevel) => currentLevel >= MAX_UPGRADE_LEVEL ? 0 : currentLevel * 25;

        public bool TryUpgradeMagnet()
        {
            if (MagnetLevel >= MAX_UPGRADE_LEVEL) return false;
            int cost = GetUpgradeCost(MagnetLevel);
            if (TotalCoins < cost) return false;
            TotalCoins -= cost;
            MagnetLevel++;
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, TotalCoins);
            PlayerPrefs.SetInt(MAGNET_LVL_KEY, MagnetLevel);
            PlayerPrefs.Save();
            return true;
        }

        public bool TryUpgradeNitro()
        {
            if (NitroLevel >= MAX_UPGRADE_LEVEL) return false;
            int cost = GetUpgradeCost(NitroLevel);
            if (TotalCoins < cost) return false;
            TotalCoins -= cost;
            NitroLevel++;
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, TotalCoins);
            PlayerPrefs.SetInt(NITRO_LVL_KEY, NitroLevel);
            PlayerPrefs.Save();
            return true;
        }

        public bool TryUpgradeMultiplier()
        {
            if (MultiplierLevel >= MAX_UPGRADE_LEVEL) return false;
            int cost = GetUpgradeCost(MultiplierLevel);
            if (TotalCoins < cost) return false;
            TotalCoins -= cost;
            MultiplierLevel++;
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, TotalCoins);
            PlayerPrefs.SetInt(MULT_LVL_KEY, MultiplierLevel);
            PlayerPrefs.Save();
            return true;
        }
        public float GetDodgeChance() => (_dodgeLevel - 1) * 0.05f;           // tối đa 20%
        public float GetCoinBonus() => 1f + (_coinBonusLevel - 1) * 0.2f;     // x1.0 → x1.8
        public float GetPowerUpMultiplier() => 1f + (_powerUpLevel - 1) * 0.25f;
        public float GetStartShieldChance() => (_startShieldLevel - 1) * 0.2f; // tối đa 80%

        private bool TryUpgradeLevel(ref int level, string key)
        {
            if (level >= MAX_UPGRADE_LEVEL) return false;
            int cost = GetUpgradeCost(level);
            if (TotalCoins < cost) return false;
            TotalCoins -= cost;
            level++;
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, TotalCoins);
            PlayerPrefs.SetInt(key, level);
            PlayerPrefs.Save();
            return true;
        }

        public bool TryUpgradeDodge() => TryUpgradeLevel(ref _dodgeLevel, DODGE_LVL_KEY);
        public bool TryUpgradeCoinBonus() => TryUpgradeLevel(ref _coinBonusLevel, COINBONUS_LVL_KEY);
        public bool TryUpgradePowerUp() => TryUpgradeLevel(ref _powerUpLevel, POWERUP_LVL_KEY);
        public bool TryUpgradeStartShield() => TryUpgradeLevel(ref _startShieldLevel, STARTSHIELD_LVL_KEY);

        private System.Collections.IEnumerator GiveStartingShield()
        {
            yield return null; // chờ nhân vật chạy xong Start()
            if (player != null && UnityEngine.Random.value < GetStartShieldChance())
                player.ActivateShield();
        }
        public void SetMusicVolume(float vol)
        {
            MusicVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat(MUSIC_VOL_KEY, MusicVolume);
            PlayerPrefs.Save();
            ApplyAudioVolumes();
        }

        public void SetSfxVolume(float vol)
        {
            SfxVolume = Mathf.Clamp01(vol);
            PlayerPrefs.SetFloat(SFX_VOL_KEY, SfxVolume);
            PlayerPrefs.Save();
            ApplyAudioVolumes();
        }

        private void ApplyAudioVolumes()
        {
            float duck = (CurrentState == GameState.Paused) ? 0.45f : 1f;
            if (bgmAudio != null) bgmAudio.volume = MusicVolume * duck;
            if (ambientAudio != null) ambientAudio.volume = MusicVolume * 0.75f * duck;
            if (player != null)
            {
                var sources = player.GetComponents<AudioSource>();
                for (int i = 0; i < sources.Length; i++)
                {
                    sources[i].volume = (i == 0 ? 0.6f : 1f) * SfxVolume;
                }
            }
        }

        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<DreamPlayerController>();
            if (trackSpawner == null) trackSpawner = FindFirstObjectByType<DreamTrackSpawner>();
            if (uiManager == null) uiManager = FindFirstObjectByType<DreamUIManager>();
            if (cameraController == null) cameraController = FindFirstObjectByType<DreamCameraController>();

            if (player != null)
            {
                player.OnCoinCollected += AddCoins;
                player.OnPlayerCrashed += HandlePlayerCrashed;
                player.OnReviveShockwave += HandleReviveShockwave;
                player.ApplySkin(SelectedSkinIndex);
                _startZ = player.transform.position.z;
                player.enabled = false; // Freeze until Start
            }

            PlayBackgroundAudio();
            ApplyAudioVolumes();
            SetState(GameState.StartScreen);
        }

        private void Update()
        {
            if (CurrentState == GameState.StartScreen)
            {
                bool uiOpen = uiManager != null && uiManager.IsModalOpen;
                bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (uiOpen || pointerOverUi) return;

#if ENABLE_INPUT_SYSTEM
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    StartGame();
                }
#else
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    StartGame();
                }
#endif
            }
            else if (CurrentState == GameState.Playing)
            {
                if (player != null && !player.IsDead)
                {
                    float distance = player.DistanceTravelled;
                    int rawDist = Mathf.FloorToInt(distance);
                    if (rawDist >= _nextMilestone)
                    {
                        OnMilestoneReached?.Invoke(_nextMilestone);
                        _nextMilestone += 500;
                    }

                    int newScore = rawDist * GetScoreMultiplier();
                    if (newScore != CurrentScore)
                    {
                        CurrentScore = newScore;
                        OnScoreUpdated?.Invoke(CurrentScore);
                    }
                }

#if ENABLE_INPUT_SYSTEM
                var kb2 = UnityEngine.InputSystem.Keyboard.current;
                if (kb2 != null && kb2.escapeKey.wasPressedThisFrame)
                {
                    TogglePause();
                }
#else
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    TogglePause();
                }
#endif
            }
            else if (CurrentState == GameState.Paused)
            {
#if ENABLE_INPUT_SYSTEM
                var kb3 = UnityEngine.InputSystem.Keyboard.current;
                if (kb3 != null && kb3.escapeKey.wasPressedThisFrame)
                {
                    TogglePause();
                }
#else
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    TogglePause();
                }
#endif
            }
        }

        public void StartGame()
        {
            CurrentScore = 0;
            CoinsCollected = 0;
            IsNewHighScore = false;
            _gameOverScheduled = false;
            _revivesUsed = 0;
            _nextMilestone = 500;
            if (player != null)
            {
                player.enabled = true;
                _startZ = player.transform.position.z;
            }
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            StartCoroutine(GiveStartingShield());
            ApplyAudioVolumes();
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                Time.timeScale = 0f;
                SetState(GameState.Paused);
                ApplyAudioVolumes();
            }
            else if (CurrentState == GameState.Paused)
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
                ApplyAudioVolumes();
            }
        }

        public void AddCoins(int amount)
        {
            CoinsCollected += amount;
            OnCoinUpdated?.Invoke(CoinsCollected);
        }

        private void HandlePlayerCrashed()
        {
            if (CurrentState == GameState.GameOver || _gameOverScheduled) return;
            _gameOverScheduled = true;

            if (cameraController != null)
            {
                cameraController.Shake(0.55f, 0.45f);
            }

            StartCoroutine(DelayedGameOverCoroutine());
        }

        private void HandleReviveShockwave()
        {
            if (cameraController != null)
            {
                cameraController.Shake(0.42f, 0.42f);
            }
        }

        public int GetReviveCoinCost() => baseReviveCoinCost * (_revivesUsed + 1);

        public bool CanAffordReviveCoins() => (TotalCoins + CoinsCollected) >= GetReviveCoinCost();

        private bool TrySpendReviveCoins(int cost)
        {
            if (TotalCoins + CoinsCollected < cost) return false;

            int fromTotal = Mathf.Min(TotalCoins, cost);
            TotalCoins -= fromTotal;
            int remaining = cost - fromTotal;
            if (remaining > 0)
            {
                CoinsCollected = Mathf.Max(0, CoinsCollected - remaining);
                OnCoinUpdated?.Invoke(CoinsCollected);
            }

            PlayerPrefs.SetInt(TOTAL_COINS_KEY, TotalCoins);
            PlayerPrefs.Save();
            return true;
        }

        private System.Collections.IEnumerator DelayedGameOverCoroutine()
        {
            yield return new WaitForSeconds(1.1f);
            _gameOverScheduled = false;

            if (player != null && uiManager != null && _revivesUsed < maxRevivesPerRun)
            {
                SetState(GameState.RevivePrompt);
                uiManager.ShowRevivePrompt(
                    GetReviveCoinCost(),
                    CanAffordReviveCoins(),
                    reviveCountdownSeconds,
                    ReviveWithAd,
                    ReviveWithCoins,
                    TriggerGameOver
                );
            }
            else
            {
                TriggerGameOver();
            }
        }

        public void ReviveWithAd()
        {
            if (CurrentState != GameState.RevivePrompt || player == null || player.IsReviving) return;
            PerformRevive();
        }

        public void ReviveWithCoins()
        {
            if (CurrentState != GameState.RevivePrompt || player == null || player.IsReviving) return;
            if (!TrySpendReviveCoins(GetReviveCoinCost())) return;
            PerformRevive();
        }

        private void PerformRevive()
        {
            _revivesUsed++;
            if (uiManager != null) uiManager.HideRevivePrompt();
            SetState(GameState.Playing);
            player.Revive();
        }

        public void TriggerGameOver()
        {
            if (CurrentState == GameState.GameOver) return;
            SetState(GameState.GameOver);

            // Screen shake
            if (cameraController != null)
            {
                cameraController.Shake(0.5f, 0.45f);
            }

            // Save total coins & highscore
            CoinsCollected = Mathf.RoundToInt(CoinsCollected * GetCoinBonus());
            TotalCoins += CoinsCollected;
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, TotalCoins);

            if (CurrentScore > HighScore)
            {
                HighScore = CurrentScore;
                IsNewHighScore = true;
                PlayerPrefs.SetInt(HIGH_SCORE_KEY, HighScore);
            }
            PlayerPrefs.Save();

            if (uiManager != null)
            {
                uiManager.ShowGameOver(CurrentScore, CoinsCollected, HighScore);
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        public void GoToStartScreen()
        {
            Time.timeScale = 1f;
            CurrentScore = 0;
            CoinsCollected = 0;
            IsNewHighScore = false;
            _gameOverScheduled = false;
            _revivesUsed = 0;
            _nextMilestone = 500;

            if (player != null)
            {
                player.enabled = false;
                player.ResetPlayer(Vector3.zero);
            }
            if (trackSpawner != null)
            {
                trackSpawner.ResetSpawner();
            }

            SetState(GameState.StartScreen);
        }
        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnStateChanged?.Invoke(CurrentState);
            if (uiManager != null) uiManager.OnGameStateChanged(newState);
        }

        private void PlayBackgroundAudio()
        {
            if (ambientAudio != null && ambientClip != null)
            {
                ambientAudio.clip = ambientClip;
                ambientAudio.loop = true;
                ambientAudio.volume = 0.5f;
                ambientAudio.Play();
            }

            if (bgmAudio != null && bgmClip != null)
            {
                bgmAudio.clip = bgmClip;
                bgmAudio.loop = true;
                bgmAudio.volume = 0.6f;
                bgmAudio.Play();
            }
        }
    }
}
