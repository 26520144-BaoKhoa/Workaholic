using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Workaholic.Dream
{
    /// <summary>
    /// Dữ liệu bảng xếp hạng (lưu trên máy bằng PlayerPrefs).
    /// - Mỗi ván kết thúc gọi DreamLeaderboard.Submit(điểm).
    /// - Tên người chơi = "test" + số lần chơi (test1, test2, ...).
    /// - Chỉ giữ top 3; ai bị đẩy ra khỏi top 3 sẽ bị xoá khỏi dữ liệu.
    /// </summary>
    public static class DreamLeaderboard
    {
        public const int MaxEntries = 3;
        private const string ENTRIES_KEY = "WORKAHOLIC_LB_ENTRIES";
        private const string RUNS_KEY = "WORKAHOLIC_LB_RUNS";

        public struct Entry
        {
            public string name;
            public int score;
        }

        /// <summary>Tăng lên mỗi khi dữ liệu thay đổi, để HUD biết cần vẽ lại.</summary>
        public static int Version { get; private set; }

        public static List<Entry> Load()
        {
            var list = new List<Entry>();
            string raw = PlayerPrefs.GetString(ENTRIES_KEY, "");
            if (string.IsNullOrEmpty(raw)) return list;

            foreach (string item in raw.Split(';'))
            {
                string[] parts = item.Split('|');
                if (parts.Length != 2) continue;
                if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int score)) continue;
                list.Add(new Entry { name = parts[0], score = score });
            }
            return list;
        }

        private static void Save(List<Entry> list)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(list[i].name).Append('|').Append(list[i].score.ToString(CultureInfo.InvariantCulture));
            }
            PlayerPrefs.SetString(ENTRIES_KEY, sb.ToString());
        }

        /// <summary>Gọi một lần khi kết thúc ván với điểm (số mét) của ván đó.</summary>
        public static void Submit(int score)
        {
            int runs = PlayerPrefs.GetInt(RUNS_KEY, 0) + 1;
            PlayerPrefs.SetInt(RUNS_KEY, runs);

            List<Entry> list = Load();
            list.Add(new Entry { name = "test" + runs, score = score });

            // Điểm cao xếp trước; bằng điểm thì ván cũ giữ thứ hạng (OrderBy là sắp xếp ổn định)
            list = list.OrderByDescending(e => e.score).ToList();

            // Ra khỏi top 3 thì xoá khỏi dữ liệu
            if (list.Count > MaxEntries) list.RemoveRange(MaxEntries, list.Count - MaxEntries);

            Save(list);
            PlayerPrefs.Save();
            Version++;
        }

        /// <summary>Xoá toàn bộ bảng xếp hạng và đếm lại từ test1 (dùng khi muốn thử lại).</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(ENTRIES_KEY);
            PlayerPrefs.DeleteKey(RUNS_KEY);
            PlayerPrefs.Save();
            Version++;
        }
    }

    /// <summary>
    /// Giao diện bảng xếp hạng trong lúc chơi: nằm ngay dưới ô số xu (CoinPanel) của HUD.
    /// Top 1 nhô ra nhất (to, rộng), top 2 thụt vào, top 3 nhỏ nhất và chỉ vừa đủ hiện tên.
    /// Tự tạo khi vào game, KHÔNG cần gắn vào GameObject nào.
    /// </summary>
    public class DreamLeaderboardHud : MonoBehaviour
    {
        private class Row
        {
            public GameObject root;
            public TextMeshProUGUI nameText;
            public TextMeshProUGUI scoreText;
        }

        // Kiểu hiển thị từng hạng (top 1, top 2, top 3)
        private static readonly float[] Widths = { 320f, 270f, 190f };
        private static readonly float[] Heights = { 64f, 54f, 46f };
        private static readonly float[] FontSizes = { 34f, 28f, 24f };
        private static readonly bool[] ShowScore = { true, true, false }; // top 3 chỉ hiện tên
        private static readonly Color[] RankColors =
        {
            new Color(1f, 0.84f, 0.20f),   // vàng
            new Color(0.85f, 0.88f, 0.95f), // bạc
            new Color(0.95f, 0.62f, 0.35f)  // đồng
        };
        private const float RowGap = 8f;      // khoảng cách giữa các dòng
        private const float PanelGap = 12f;   // khoảng cách giữa ô xu và bảng xếp hạng

        private readonly Row[] _rows = new Row[DreamLeaderboard.MaxEntries];
        private int _seenVersion = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // Mỗi lần tải lại scene (chơi lại) thì dựng lại bảng xếp hạng
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Build();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Build();
        }

        private static void Build()
        {
            RectTransform coinPanel = null;
            foreach (RectTransform rt in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rt.name == "CoinPanel" && rt.gameObject.scene.IsValid())
                {
                    coinPanel = rt;
                    break;
                }
            }

            if (coinPanel == null)
            {
                Debug.LogWarning("[Leaderboard] Không tìm thấy object 'CoinPanel' trong HUD nên không dựng bảng xếp hạng.");
                return;
            }

            if (coinPanel.parent.Find("LeaderboardHud") != null) return; // đã có rồi

            var go = new GameObject("LeaderboardHud", typeof(RectTransform));
            var hud = go.AddComponent<DreamLeaderboardHud>();
            hud.Init(coinPanel);
        }

        private void Init(RectTransform coinPanel)
        {
            var rt = (RectTransform)transform;
            rt.SetParent(coinPanel.parent, false);

            // Neo giống CoinPanel; góc phải trên của bảng nằm ngay dưới mép dưới của CoinPanel
            rt.anchorMin = coinPanel.anchorMin;
            rt.anchorMax = coinPanel.anchorMax;
            rt.pivot = new Vector2(1f, 1f);
            float right = coinPanel.anchoredPosition.x + (1f - coinPanel.pivot.x) * coinPanel.sizeDelta.x;
            float bottom = coinPanel.anchoredPosition.y - coinPanel.pivot.y * coinPanel.sizeDelta.y;
            rt.anchoredPosition = new Vector2(right, bottom - PanelGap);
            rt.sizeDelta = Vector2.zero;

            // Dùng cùng font với chữ số xu cho đồng bộ phong cách
            TMP_Text coinTmp = coinPanel.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset font = coinTmp != null ? coinTmp.font : null;

            float y = 0f;
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i] = CreateRow(rt, i, y, font);
                y += Heights[i] + RowGap;
            }

            Refresh();
        }

        private static Row CreateRow(RectTransform parent, int index, float yOffset, TMP_FontAsset font)
        {
            var rootGo = new GameObject("Row" + (index + 1), typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)rootGo.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(0f, -yOffset);
            rt.sizeDelta = new Vector2(Widths[index], Heights[index]);

            var bg = rootGo.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);
            bg.raycastTarget = false;

            var row = new Row { root = rootGo };
            row.nameText = CreateText("Name", rt, font, FontSizes[index], RankColors[index],
                TextAlignmentOptions.MidlineLeft, 14f, ShowScore[index] ? 110f : 8f);
            if (ShowScore[index])
            {
                row.scoreText = CreateText("Score", rt, font, FontSizes[index] * 0.85f, RankColors[index],
                    TextAlignmentOptions.MidlineRight, 120f, 14f);
            }
            return row;
        }

        private static TextMeshProUGUI CreateText(string objName, RectTransform parent, TMP_FontAsset font,
            float size, Color color, TextAlignmentOptions align, float padLeft, float padRight)
        {
            var go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padLeft, 0f);
            rt.offsetMax = new Vector2(-padRight, 0f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void Update()
        {
            if (_seenVersion != DreamLeaderboard.Version) Refresh();
        }

        private void Refresh()
        {
            List<DreamLeaderboard.Entry> list = DreamLeaderboard.Load();
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                if (row == null) continue;

                bool has = i < list.Count;
                row.root.SetActive(has); // chưa đủ 3 người thì ẩn dòng trống
                if (!has) continue;

                row.nameText.text = (i + 1) + ". " + list[i].name;
                if (row.scoreText != null) row.scoreText.text = list[i].score.ToString("N0") + " m";
            }
            _seenVersion = DreamLeaderboard.Version;
        }
    }
}
