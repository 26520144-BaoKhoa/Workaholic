using UnityEngine;
using UnityEngine.UI;
using Workaholic.Dream;

public class GameOverNavBar : MonoBehaviour
{
    [SerializeField] private Button endlessButton;
    [SerializeField] private Button storyButton;
    [SerializeField] private GameObject closeButton;

    private static readonly string[] TabNames = { "PlayTab", "UpgradeTab", "StoreSkinTab", "SettingTab" };
    private static readonly string[] HighlightNames = { "HL_Play", "HL_Upgrade", "HL_Store", "HL_Setting" };
    private static readonly string[] HitNames = { "Hit_Play", "Hit_Upgrade", "Hit_Store", "Hit_Setting" };

    private readonly GameObject[] _tabs = new GameObject[4];
    private readonly GameObject[] _highlights = new GameObject[4];
    private bool _wired;
    private MenuNavigator _storeNav;

    private void Awake()
    {
        Wire();
    }

    private void OnEnable()
    {
        Wire();
        ShowDefault();
    }

    private void Wire()
    {
        if (_wired) return;
        _wired = true;

        for (int i = 0; i < 4; i++)
        {
            _tabs[i] = FindChild(TabNames[i]);
            _highlights[i] = FindChild(HighlightNames[i]);

            GameObject hit = FindChild(HitNames[i]);
            Button btn = hit != null ? hit.GetComponent<Button>() : null;
            if (btn == null) continue;

            int index = i;
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(() => SelectTab(index));
        }
        _storeNav = GetComponent<MenuNavigator>();
        if (_storeNav == null) _storeNav = gameObject.AddComponent<MenuNavigator>();
        _storeNav.modeScreen = gameObject;
        _storeNav.tabs = new GameObject[] { _tabs[0], _tabs[1], _tabs[2], _tabs[3] };
        _storeNav.navHighlights = new GameObject[0];

        if (endlessButton == null) endlessButton = FindButtonContaining("endless");
        if (storyButton == null) storyButton = FindButtonContaining("story");

        if (endlessButton != null)
        {
            endlessButton.onClick = new Button.ButtonClickedEvent();
            endlessButton.onClick.AddListener(OnEndlessPressed);
        }

        if (storyButton != null)
        {
            storyButton.onClick = new Button.ButtonClickedEvent();
            storyButton.onClick.AddListener(OnStoryPressed);
        }
        if (closeButton == null) closeButton = FindChild("CloseButton");
        if (closeButton != null)
        {
            Button cb = closeButton.GetComponent<Button>();
            if (cb != null)
            {
                cb.onClick = new Button.ButtonClickedEvent();
                cb.onClick.AddListener(ShowDefault);
            }
        }
    }

    public void ShowDefault()
    {
        for (int i = 0; i < 4; i++)
        {
            if (_tabs[i] != null) _tabs[i].SetActive(false);
            if (_highlights[i] != null) _highlights[i].SetActive(true);
        }
        if (closeButton != null) closeButton.SetActive(false);
    }

    public void SelectTab(int index)
    {
        if (index == 2 && _storeNav != null)
        {
            _storeNav.EnsureStoreSkinTab();
            _tabs[2] = _storeNav.tabs[2];
        }
        for (int i = 0; i < 4; i++)
        {
            if (_tabs[i] != null) _tabs[i].SetActive(i == index);
            if (_highlights[i] != null) _highlights[i].SetActive(i == index);
        }
        if (closeButton != null) closeButton.SetActive(true);
        if (index == 2 && _storeNav != null) _storeNav.RefreshStoreSkins();
    }

    private void OnEndlessPressed()
    {
        if (DreamGameManager.Instance != null) DreamGameManager.Instance.RestartGame();
    }

    private void OnStoryPressed()
    {
    }

    private GameObject FindChild(string childName)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == childName) return t.gameObject;
        return null;
    }

    private Button FindButtonContaining(string keyword)
    {
        foreach (Button b in GetComponentsInChildren<Button>(true))
            if (b.name.ToLowerInvariant().Contains(keyword)) return b;
        return null;
    }
}