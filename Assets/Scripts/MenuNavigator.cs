using UnityEngine;
using UnityEngine.UI;

public class MenuNavigator : MonoBehaviour
{
    public GameObject startScreen;
    public GameObject modeScreen;
    public GameObject[] tabs;
    public Button legacyStartButton;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    public void OnStartPressed()
    {
        startScreen.SetActive(false);
        modeScreen.SetActive(true);
    }
    public void OnEndlessPressed()
    {
        modeScreen.SetActive(false);
        legacyStartButton.onClick.Invoke();
    }
    public void OnStoryPressed()
    {

    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
