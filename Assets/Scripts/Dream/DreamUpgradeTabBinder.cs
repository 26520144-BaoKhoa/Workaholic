using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Workaholic.Dream
{
    /// <summary>
    /// Tự gắn các nút nâng cấp trong ModeScreen > UpgradeTab (UI mới) theo TÊN object,
    /// nên không phụ thuộc vào việc kéo thả tham chiếu trong Inspector (dễ bị mất khi merge scene).
    /// Tự chạy khi vào game, KHÔNG cần Add Component.
    ///
    /// Cấu trúc tên cần giữ nguyên:
    ///   UpgradeTab (cha tên bắt đầu bằng "ModeScreen")
    ///     ShopTotalCoins
    ///     NitroRow / MagnetRow / MultiplierRow / DodgeRow / CoinBonusRow / PowerUpRow / StartShieldRow
    ///       LevelText
    ///       UpgradeBtn > CostText
    ///
    /// Nếu một hàng đã được DreamUIManager gắn sẵn (kéo vào ô Upgrade ... Button), script sẽ bỏ qua hàng đó
    /// để tránh một lần bấm nâng cấp hai cấp.
    /// </summary>
    public class DreamUpgradeTabBinder : MonoBehaviour
    {
        private const int MaxLevel = 5;

        private class RowBinding
        {
            public Func<DreamGameManager, string> getName;
            public string uiManagerButtonField; // tên ô nút trong DreamUIManager
            public Func<DreamGameManager, int> getLevel;
            public Func<DreamGameManager, bool> tryUpgrade;
            public TMP_Text levelText;
            public TMP_Text costText;
            public Button button;
        }

        private readonly List<RowBinding> _rows = new List<RowBinding>();
        private TMP_Text _totalCoinsText;
        private bool _bound;

        // ---------- Tự gắn vào UpgradeTab khi vào game / khi chơi lại ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Attach();
        }

        private static void Attach()
        {
            foreach (RectTransform rt in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rt.name != "UpgradeTab" || !rt.gameObject.scene.IsValid()) continue;
                if (rt.parent == null || !rt.parent.name.StartsWith("ModeScreen")) continue;
                if (rt.GetComponent<DreamUpgradeTabBinder>() == null)
                    rt.gameObject.AddComponent<DreamUpgradeTabBinder>();
            }
        }

        // ---------- Hoạt động ----------

        private void OnEnable()
        {
            if (!_bound) Bind();
            Refresh(); // mỗi lần mở tab đều làm mới số xu, cấp độ, giá
        }

        private void Bind()
        {
            _bound = true;

            Transform coins = transform.Find("ShopTotalCoins");
            _totalCoinsText = coins != null ? coins.GetComponent<TMP_Text>() : null;

            AddRow("MagnetRow", "upgradeMagnetButton", gm => "NAM CHÂM", gm => gm.MagnetLevel, gm => gm.TryUpgradeMagnet());
            AddRow("NitroRow", "upgradeNitroButton", gm => "NITRO", gm => gm.NitroLevel, gm => gm.TryUpgradeNitro());
            AddRow("MultiplierRow", "upgradeMultiplierButton", gm => "HỆ SỐ ĐIỂM", gm => gm.MultiplierLevel, gm => gm.TryUpgradeMultiplier());
            AddRow("DodgeRow", "upgradeDodgeButton", gm => $"NÉ {gm.GetDodgeChance() * 100f:0}%", gm => gm.DodgeLevel, gm => gm.TryUpgradeDodge());
            AddRow("CoinBonusRow", "upgradeCoinBonusButton", gm => $"HỆ SỐ XU +{(gm.GetCoinBonus() - 1f) * 100f:0}%", gm => gm.CoinBonusLevel, gm => gm.TryUpgradeCoinBonus());
            AddRow("PowerUpRow", "upgradePowerUpButton", gm => $"VẬT PHẨM +{(gm.GetPowerUpMultiplier() - 1f) * 100f:0}%", gm => gm.PowerUpLevel, gm => gm.TryUpgradePowerUp());
            AddRow("StartShieldRow", "upgradeStartShieldButton", gm => $"KHIÊN ĐẦU VÁN {gm.GetStartShieldChance() * 100f:0}%", gm => gm.StartShieldLevel, gm => gm.TryUpgradeStartShield());
        }

        private void AddRow(string rowName, string uiManagerButtonField, Func<DreamGameManager, string> getName,
            Func<DreamGameManager, int> getLevel, Func<DreamGameManager, bool> tryUpgrade)
        {
            Transform row = transform.Find(rowName);
            if (row == null)
            {
                Debug.LogWarning("[UpgradeTab] Không tìm thấy hàng '" + rowName + "' trong UpgradeTab.");
                return;
            }

            Transform btnT = row.Find("UpgradeBtn");
            Button button = btnT != null ? btnT.GetComponent<Button>() : null;
            if (button == null)
            {
                Debug.LogWarning("[UpgradeTab] Hàng '" + rowName + "' không có UpgradeBtn (Button).");
                return;
            }

            // DreamUIManager đã gắn đúng nút này rồi thì để nó tự xử lý, tránh nâng cấp hai lần mỗi lần bấm
            if (IsHandledByUiManager(uiManagerButtonField, button)) return;

            Transform lv = row.Find("LevelText");
            Transform cost = btnT.Find("CostText");

            var binding = new RowBinding
            {
                getName = getName,
                uiManagerButtonField = uiManagerButtonField,
                getLevel = getLevel,
                tryUpgrade = tryUpgrade,
                levelText = lv != null ? lv.GetComponent<TMP_Text>() : null,
                costText = cost != null ? cost.GetComponent<TMP_Text>() : null,
                button = button
            };

            // Tên dài thì tự thu nhỏ chữ để không tràn hàng
            if (binding.levelText != null)
            {
                binding.levelText.fontSizeMax = binding.levelText.fontSize;
                binding.levelText.fontSizeMin = 12f;
                binding.levelText.enableAutoSizing = true;
            }

            button.onClick.AddListener(() => OnRowClicked(binding));
            _rows.Add(binding);
        }

        private static bool IsHandledByUiManager(string fieldName, Button button)
        {
            DreamUIManager ui = UnityEngine.Object.FindFirstObjectByType<DreamUIManager>(FindObjectsInactive.Include);
            if (ui == null) return false;

            FieldInfo field = typeof(DreamUIManager).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) return false;

            return ReferenceEquals(field.GetValue(ui), button) || (field.GetValue(ui) as Button) == button;
        }

        private void OnRowClicked(RowBinding row)
        {
            DreamGameManager gm = DreamGameManager.Instance;
            if (gm == null) return;
            if (row.tryUpgrade(gm)) Refresh();
        }

        private void Refresh()
        {
            DreamGameManager gm = DreamGameManager.Instance;
            if (gm == null) return;

            if (_totalCoinsText != null) _totalCoinsText.text = "TỔNG XU: " + gm.TotalCoins;

            foreach (RowBinding row in _rows)
            {
                int level = row.getLevel(gm);
                int cost = gm.GetUpgradeCost(level);

                if (row.levelText != null) row.levelText.text = row.getName(gm) + " (LV " + level + "/" + MaxLevel + ")";
                if (row.costText != null) row.costText.text = cost > 0 ? cost + " XU" : "TỐI ĐA";
                if (row.button != null) row.button.interactable = cost > 0 && gm.TotalCoins >= cost;
            }
        }
    }
}
