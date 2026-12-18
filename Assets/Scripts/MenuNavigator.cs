using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Workaholic.Dream;

public class MenuNavigator : MonoBehaviour
{
    public GameObject startScreen;
    public GameObject modeScreen;
    public GameObject[] tabs;
    public GameObject[] navHighlights;
    public Button legacyStartButton;

    private TMP_Text _storeCoinsText;
    private readonly List<Button> _skinButtons = new List<Button>();
    private readonly List<TMP_Text> _skinStatusTexts = new List<TMP_Text>();
    private readonly List<Image> _skinBgImages = new List<Image>();

    void Start()
    {
        EnsureStoreSkinTab();
    }
    public void OnStartPressed()
    {
        startScreen.SetActive(false);
        modeScreen.SetActive(true);
        SelectTab(0);
    }
    public void OnEndlessPressed()
    {
        modeScreen.SetActive(false);
        legacyStartButton.onClick.Invoke();
    }
    public void OnStoryPressed()
    {

    }
    public void SelectTab(int index)
    {
        if (index == 2) EnsureStoreSkinTab();

        for (int i = 0; i < tabs.Length; i++)
            if (tabs[i] != null)
                tabs[i].SetActive(i == index);
        for (int i = 0; i < navHighlights.Length; i++)
            if (navHighlights[i] != null)
                navHighlights[i].SetActive(i == index);

        if (index == 2) RefreshStoreSkins();
    }

    private void EnsureStoreSkinTab()
    {
        if (tabs == null || tabs.Length <= 2 || tabs[2] != null || modeScreen == null) return;

        Transform parent = modeScreen.transform;
        if (tabs[0] != null && tabs[0].transform.parent != null)
            parent = tabs[0].transform.parent;

        Sprite roundedRect = CreateRoundedRectSprite(64, 64, 16);
        Sprite circleSprite = CreateCircleSprite(64);

        var storeGo = new GameObject("StoreSkinTab", typeof(RectTransform), typeof(Image));
        storeGo.transform.SetParent(parent, false);
        // Place behind bottom nav bar so Play/Upgrade/Store/Setting remain clickable
        storeGo.transform.SetAsFirstSibling();

        var rootRt = storeGo.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.05f, 0.16f);
        rootRt.anchorMax = new Vector2(0.95f, 0.90f);
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        var rootImg = storeGo.GetComponent<Image>();
        rootImg.sprite = roundedRect;
        rootImg.type = Image.Type.Sliced;
        rootImg.color = new Color(0.07f, 0.10f, 0.18f, 0.88f);

        // Title
        var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(storeGo.transform, false);
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -22f);
        titleRt.sizeDelta = new Vector2(-40f, 64f);
        var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
        titleTmp.text = "TRANG PHỤC";
        titleTmp.fontSize = 44f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(1f, 0.86f, 0.22f);

        // Total Coins
        var coinsGo = new GameObject("CoinsText", typeof(RectTransform), typeof(TextMeshProUGUI));
        coinsGo.transform.SetParent(storeGo.transform, false);
        var coinsRt = coinsGo.GetComponent<RectTransform>();
        coinsRt.anchorMin = new Vector2(0f, 1f);
        coinsRt.anchorMax = new Vector2(1f, 1f);
        coinsRt.pivot = new Vector2(0.5f, 1f);
        coinsRt.anchoredPosition = new Vector2(0f, -86f);
        coinsRt.sizeDelta = new Vector2(-40f, 44f);
        _storeCoinsText = coinsGo.GetComponent<TextMeshProUGUI>();
        _storeCoinsText.fontSize = 30f;
        _storeCoinsText.fontStyle = FontStyles.Bold;
        _storeCoinsText.alignment = TextAlignmentOptions.Center;
        _storeCoinsText.color = Color.white;

        // Grid Container (2 columns x 3 rows)
        var gridGo = new GameObject("SkinGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGo.transform.SetParent(storeGo.transform, false);
        var gridRt = gridGo.GetComponent<RectTransform>();
        gridRt.anchorMin = new Vector2(0.06f, 0.05f);
        gridRt.anchorMax = new Vector2(0.94f, 0.82f);
        gridRt.offsetMin = Vector2.zero;
        gridRt.offsetMax = Vector2.zero;

        var grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(360f, 250f);
        grid.spacing = new Vector2(28f, 24f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.MiddleCenter;

        _skinButtons.Clear();
        _skinStatusTexts.Clear();
        _skinBgImages.Clear();

        var gm = DreamGameManager.Instance ?? FindFirstObjectByType<DreamGameManager>();
        int count = gm != null ? gm.GetSkinCount() : 0;

        for (int i = 0; i < count; i++)
        {
            var opt = gm.GetSkinOption(i);

            var cardGo = new GameObject($"SkinCard_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(gridGo.transform, false);

            var cardBg = cardGo.GetComponent<Image>();
            cardBg.sprite = roundedRect;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = new Color(0.15f, 0.20f, 0.30f, 1f);

            var badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(cardGo.transform, false);
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0f, -52f);
            badgeRt.sizeDelta = new Vector2(68f, 68f);
            var badgeImg = badgeGo.GetComponent<Image>();
            badgeImg.sprite = circleSprite;
            badgeImg.color = opt.accentColor;
            badgeImg.raycastTarget = false;

            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameGo.transform.SetParent(cardGo.transform, false);
            var nameRt = nameGo.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 0.5f);
            nameRt.anchorMax = new Vector2(1f, 0.5f);
            nameRt.anchoredPosition = new Vector2(0f, -12f);
            nameRt.sizeDelta = new Vector2(-24f, 52f);
            var nameTmp = nameGo.GetComponent<TextMeshProUGUI>();
            nameTmp.text = opt.displayName;
            nameTmp.fontSize = 28f;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.alignment = TextAlignmentOptions.Center;
            nameTmp.color = Color.white;
            nameTmp.raycastTarget = false;

            var statusGo = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusGo.transform.SetParent(cardGo.transform, false);
            var statusRt = statusGo.GetComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0f, 0f);
            statusRt.anchorMax = new Vector2(1f, 0f);
            statusRt.pivot = new Vector2(0.5f, 0f);
            statusRt.anchoredPosition = new Vector2(0f, 18f);
            statusRt.sizeDelta = new Vector2(-24f, 44f);
            var statusTmp = statusGo.GetComponent<TextMeshProUGUI>();
            statusTmp.fontSize = 26f;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.alignment = TextAlignmentOptions.Center;
            statusTmp.raycastTarget = false;

            int capturedIdx = i;
            var btn = cardGo.GetComponent<Button>();
            btn.onClick.AddListener(() => OnSkinSelected(capturedIdx));

            _skinButtons.Add(btn);
            _skinStatusTexts.Add(statusTmp);
            _skinBgImages.Add(cardBg);
        }

        tabs[2] = storeGo;
        storeGo.SetActive(false);
        RefreshStoreSkins();
    }

    private void OnSkinSelected(int index)
    {
        var gm = DreamGameManager.Instance ?? FindFirstObjectByType<DreamGameManager>();
        if (gm == null) return;
        if (gm.TrySelectOrBuySkin(index))
        {
            RefreshStoreSkins();
        }
    }

    private void RefreshStoreSkins()
    {
        var gm = DreamGameManager.Instance ?? FindFirstObjectByType<DreamGameManager>();
        if (gm == null) return;

        if (_storeCoinsText != null) _storeCoinsText.text = $"TỔNG XU: {gm.TotalCoins}";

        for (int i = 0; i < _skinButtons.Count; i++)
        {
            var opt = gm.GetSkinOption(i);
            bool unlocked = gm.IsSkinUnlocked(i);
            bool selected = gm.SelectedSkinIndex == i;
            bool canAfford = gm.TotalCoins >= opt.cost;

            if (selected)
            {
                _skinStatusTexts[i].text = "ĐANG DÙNG";
                _skinStatusTexts[i].color = new Color(0.3f, 0.95f, 0.5f);
                _skinBgImages[i].color = new Color(0.16f, 0.38f, 0.30f, 1f);
                _skinButtons[i].interactable = true;
            }
            else if (unlocked)
            {
                _skinStatusTexts[i].text = "CHỌN";
                _skinStatusTexts[i].color = new Color(0.38f, 0.85f, 1f);
                _skinBgImages[i].color = new Color(0.15f, 0.20f, 0.30f, 1f);
                _skinButtons[i].interactable = true;
            }
            else
            {
                _skinStatusTexts[i].text = $"{opt.cost} XU";
                _skinStatusTexts[i].color = canAfford ? new Color(1f, 0.85f, 0.2f) : new Color(0.6f, 0.6f, 0.65f);
                _skinBgImages[i].color = new Color(0.12f, 0.14f, 0.20f, 0.92f);
                _skinButtons[i].interactable = canAfford;
            }
        }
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
    // Update is called once per frame
    void Update()
    {
        
    }
}
