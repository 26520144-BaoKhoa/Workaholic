using UnityEngine;
using UnityEngine.UI;

public class MenuNavigator : MonoBehaviour
{
    public GameObject startScreen;
    public GameObject modeScreen;
    public GameObject[] tabs;
    public GameObject[] navHighlights;
    public Button legacyStartButton;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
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
        for (int i = 0; i < tabs.Length; i++)
            if (tabs[i] != null)
                tabs[i].SetActive(i == index);
        for (int i = 0; i < navHighlights.Length; i++)
            if (navHighlights[i] != null)
                navHighlights[i].SetActive(i == index);
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
