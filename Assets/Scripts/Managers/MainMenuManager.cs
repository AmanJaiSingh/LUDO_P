using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    public GameObject menuCanvas;
    public GameObject gameCanvas;
    public GameObject menuRoot;

    [Header("Panels")]
    public GameObject panelPlayerCount;
    public GameObject panel2PlayerOptions;
    public GameObject panel3PlayerOptions;

    [Header("Player Count Buttons")]
    public Button btn2P;
    public Button btn3P;
    public Button btn4P;

    [Header("2 Player Options Buttons")]
    public Button btnRedVsYellow;
    public Button btnGreenVsBlue;
    public Button btnBackFrom2P;

    [Header("3 Player Options UI")]
    public Toggle toggleRed;
    public Toggle toggleGreen;
    public Toggle toggleYellow;
    public Toggle toggleBlue;
    public Button btnStart3Player;
    public Button btnBackFrom3P;

    [Header("Quit System")]
    public GameObject popupQuit;
    public Button btnQuitTopLeft;
    public Button btnQuitYes;
    public Button btnQuitNo;

    void Start()
    {
        ShowPanelPlayerCount();
        if (popupQuit) popupQuit.SetActive(false);

        // Register button listeners dynamically at runtime
        if (btn2P) btn2P.onClick.AddListener(ShowPanel2Player);
        if (btn3P) btn3P.onClick.AddListener(ShowPanel3Player);
        if (btn4P) btn4P.onClick.AddListener(Start4PlayerGame);

        if (btnRedVsYellow) btnRedVsYellow.onClick.AddListener(Select2Player_RedVsYellow);
        if (btnGreenVsBlue) btnGreenVsBlue.onClick.AddListener(Select2Player_GreenVsBlue);
        if (btnBackFrom2P) btnBackFrom2P.onClick.AddListener(ShowPanelPlayerCount);

        if (btnStart3Player) btnStart3Player.onClick.AddListener(Start3PlayerGame);
        if (btnBackFrom3P) btnBackFrom3P.onClick.AddListener(ShowPanelPlayerCount);

        // Quit System listeners
        if (btnQuitTopLeft) btnQuitTopLeft.onClick.AddListener(ShowQuitPopup);
        if (btnQuitNo) btnQuitNo.onClick.AddListener(HideQuitPopup);
        if (btnQuitYes) btnQuitYes.onClick.AddListener(ConfirmQuit);

        // Register toggle listeners
        if (toggleRed) toggleRed.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
        if (toggleGreen) toggleGreen.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
        if (toggleYellow) toggleYellow.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
        if (toggleBlue) toggleBlue.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
    }

    public void ShowPanelPlayerCount()
    {
        panelPlayerCount.SetActive(true);
        if(panel2PlayerOptions) panel2PlayerOptions.SetActive(false);
        if(panel3PlayerOptions) panel3PlayerOptions.SetActive(false);
        if(btnQuitTopLeft) btnQuitTopLeft.gameObject.SetActive(false);
    }

    public void ShowPanel2Player()
    {
        panelPlayerCount.SetActive(false);
        if(panel2PlayerOptions) panel2PlayerOptions.SetActive(true);
    }

    public void ShowPanel3Player()
    {
        panelPlayerCount.SetActive(false);
        if(panel3PlayerOptions) panel3PlayerOptions.SetActive(true);
        Check3PlayerSelection(); // Ensure start button state is correct initially
    }

    public void Select2Player_RedVsYellow()
    {
        StartGame(new string[] { "RED", "YELLOW" });
    }

    public void Select2Player_GreenVsBlue()
    {
        StartGame(new string[] { "GREEN", "BLUE" });
    }

    public void Check3PlayerSelection()
    {
        if (btnStart3Player == null) return;

        int selectedCount = 0;
        if (toggleRed && toggleRed.isOn) selectedCount++;
        if (toggleGreen && toggleGreen.isOn) selectedCount++;
        if (toggleYellow && toggleYellow.isOn) selectedCount++;
        if (toggleBlue && toggleBlue.isOn) selectedCount++;

        btnStart3Player.interactable = (selectedCount == 3);
    }

    public void Start3PlayerGame()
    {
        List<string> selected = new List<string>();
        if (toggleRed.isOn) selected.Add("RED");
        if (toggleGreen.isOn) selected.Add("GREEN");
        if (toggleYellow.isOn) selected.Add("YELLOW");
        if (toggleBlue.isOn) selected.Add("BLUE");

        if (selected.Count == 3) StartGame(selected.ToArray());
    }

    public void Start4PlayerGame()
    {
        StartGame(new string[] { "RED", "GREEN", "YELLOW", "BLUE" });
    }

    private void StartGame(string[] activeColors)
    {
        if (menuRoot) menuRoot.SetActive(false); 
        gameCanvas.SetActive(true);
        if (btnQuitTopLeft) btnQuitTopLeft.gameObject.SetActive(true);
        
        if (GameManager.Instance != null) {
            GameManager.Instance.InitializeGame(activeColors);
        }
    }

    // Quit System
    private void ShowQuitPopup()
    {
        if (popupQuit) popupQuit.SetActive(true);
    }

    private void HideQuitPopup()
    {
        if (popupQuit) popupQuit.SetActive(false);
    }

    private void ConfirmQuit()
    {
        HideQuitPopup();
        if (gameCanvas) gameCanvas.SetActive(false);
        if (menuRoot) menuRoot.SetActive(true);
        ShowPanelPlayerCount();
    }
}
