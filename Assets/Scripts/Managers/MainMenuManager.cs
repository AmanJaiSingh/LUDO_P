using UnityEngine;
using UnityEngine.UI;
using System.Collections;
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
    public Button btn2P; public Button btn3P; public Button btn4P;

    [Header("2 Player Options Buttons")]
    public Button btnRedVsYellow; public Button btnGreenVsBlue; public Button btnBackFrom2P;

    [Header("3 Player Options UI")]
    public Toggle toggleRed; public Toggle toggleGreen; public Toggle toggleYellow; public Toggle toggleBlue;
    public Button btnStart3Player; public Button btnBackFrom3P;

    [Header("Mode Selection Panels")]
    public GameObject panelModeSelect;
    public GameObject panelVsCompColor;

    [Header("Mode Selection Buttons")]
    public Button btnVsComp; public Button btnPassPlay; public Button btnMultiplayer;
    
    [Header("Vs Comp Option Buttons")]
    public Button btnCompRed; public Button btnCompGreen; public Button btnCompYellow; public Button btnCompBlue;
    public Button btnBackFromCompColor;

    [Header("Quit System")]
    public GameObject popupQuit;
    public Button btnQuitTopLeft; public Button btnQuitYes; public Button btnQuitNo;

    void Start()
    {
        ShowPanelModeSelect();
        if (popupQuit) popupQuit.SetActive(false);

        // --- Mode Select ---
        AddJuice(btnVsComp, ShowPanelVsCompColor);
        AddJuice(btnPassPlay, ShowPanelPlayerCount);
        // Multiplayer is disabled/coming soon, but we can animate it
        if(btnMultiplayer) AddJuice(btnMultiplayer, () => { /* doing nothing for now */ });

        // --- Vs Computer Color Select ---
        AddJuice(btnCompRed, () => StartVsComputer("RED"));
        AddJuice(btnCompGreen, () => StartVsComputer("GREEN"));
        AddJuice(btnCompYellow, () => StartVsComputer("YELLOW"));
        AddJuice(btnCompBlue, () => StartVsComputer("BLUE"));
        AddJuice(btnBackFromCompColor, ShowPanelModeSelect);

        // --- Pass n Play ---
        AddJuice(btn2P, ShowPanel2Player);
        AddJuice(btn3P, ShowPanel3Player);
        AddJuice(btn4P, Start4PlayerGame);

        AddJuice(btnRedVsYellow, Select2Player_RedVsYellow);
        AddJuice(btnGreenVsBlue, Select2Player_GreenVsBlue);
        AddJuice(btnBackFrom2P, ShowPanelPlayerCount);

        AddJuice(btnStart3Player, Start3PlayerGame);
        AddJuice(btnBackFrom3P, ShowPanelPlayerCount);

        // --- Quit ---
        AddJuice(btnQuitTopLeft, ShowQuitPopup);
        AddJuice(btnQuitNo, HideQuitPopup);
        AddJuice(btnQuitYes, ReturnToMenu);

        if (toggleRed) toggleRed.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
        if (toggleGreen) toggleGreen.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
        if (toggleYellow) toggleYellow.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
        if (toggleBlue) toggleBlue.onValueChanged.AddListener(delegate { Check3PlayerSelection(); });
    }

    void AddJuice(Button b, UnityEngine.Events.UnityAction action)
    {
        if (!b) return;
        b.onClick.AddListener(() => StartCoroutine(BounceButton(b, action)));
    }

    IEnumerator BounceButton(Button b, UnityEngine.Events.UnityAction action)
    {
        Vector3 orig = b.transform.localScale;
        float t = 0, d = 0.1f;
        while (t < d) { b.transform.localScale = Vector3.Lerp(orig, orig * 0.92f, t / d); t += Time.deltaTime; yield return null; }
        t = 0;
        while (t < d) { b.transform.localScale = Vector3.Lerp(orig * 0.92f, orig, t / d); t += Time.deltaTime; yield return null; }
        b.transform.localScale = orig;
        action.Invoke();
    }

    public void ShowPanelModeSelect()
    {
        if(panelModeSelect) panelModeSelect.SetActive(true);
        if(panelVsCompColor) panelVsCompColor.SetActive(false);
        if(panelPlayerCount) panelPlayerCount.SetActive(false);
        if(panel2PlayerOptions) panel2PlayerOptions.SetActive(false);
        if(panel3PlayerOptions) panel3PlayerOptions.SetActive(false);
        if(btnQuitTopLeft) btnQuitTopLeft.gameObject.SetActive(false);
    }

    public void ShowPanelVsCompColor()
    {
        if(panelModeSelect) panelModeSelect.SetActive(false);
        if(panelVsCompColor) panelVsCompColor.SetActive(true);
    }

    public void ShowPanelPlayerCount()
    {
        if(panelModeSelect) panelModeSelect.SetActive(false);
        if(panelPlayerCount) panelPlayerCount.SetActive(true);
        if(panel2PlayerOptions) panel2PlayerOptions.SetActive(false);
        if(panel3PlayerOptions) panel3PlayerOptions.SetActive(false);
    }

    public void ShowPanel2Player()
    {
        if(panelPlayerCount) panelPlayerCount.SetActive(false);
        if(panel2PlayerOptions) panel2PlayerOptions.SetActive(true);
    }

    public void ShowPanel3Player()
    {
        if(panelPlayerCount) panelPlayerCount.SetActive(false);
        if(panel3PlayerOptions) panel3PlayerOptions.SetActive(true);
        Check3PlayerSelection();
    }

    private void StartVsComputer(string playerColor)
    {
        string compColor = playerColor == "RED" ? "YELLOW" : playerColor == "YELLOW" ? "RED" : playerColor == "GREEN" ? "BLUE" : "GREEN";
        
        var gm = GameManager.Instance;
        if (gm == null) gm = FindObjectOfType<GameManager>(true);

        if (gm != null) {
            gm.isVsComputerMode = true;
            gm.computerColor = compColor;
        }
        StartGame(new string[] { playerColor, compColor });
    }

    public void Select2Player_RedVsYellow() { StartGame(new string[] { "RED", "YELLOW" }); }
    public void Select2Player_GreenVsBlue() { StartGame(new string[] { "GREEN", "BLUE" }); }

    public void Check3PlayerSelection()
    {
        if (btnStart3Player == null) return;
        int selectedCount = 0;
        if (toggleRed && toggleRed.isOn) selectedCount++;
        if (toggleGreen && toggleGreen.isOn) selectedCount++;
        if (toggleYellow && toggleYellow.isOn) selectedCount++;
        if (toggleBlue && toggleBlue.isOn) selectedCount++;
        btnStart3Player.interactable = (selectedCount == 3);
        btnStart3Player.GetComponent<Image>().color = (selectedCount == 3) ? new Color(1, 0.84f, 0) : new Color(0.5f, 0.5f, 0.5f, 0.5f);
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

    public void Start4PlayerGame() { StartGame(new string[] { "RED", "GREEN", "YELLOW", "BLUE" }); }

    private void StartGame(string[] activeColors)
    {
        if (menuRoot) menuRoot.SetActive(false); 
        if (gameCanvas) gameCanvas.SetActive(true);
        if (btnQuitTopLeft) btnQuitTopLeft.gameObject.SetActive(true);
        
        var gm = GameManager.Instance;
        if (gm == null) gm = FindObjectOfType<GameManager>(true);

        if (gm != null)
        {
            if (!gm.gameObject.activeSelf) gm.gameObject.SetActive(true);

            // If it's NOT a vs computer start call, ensure the flag is cleared
            if (activeColors.Length != 2 || (gm.activePlayers != null && !gm.isVsComputerMode)) {
                 if (UnityEngine.EventSystems.EventSystem.current != null) {
                     string caller = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name;
                     if (caller != null && !caller.StartsWith("Btn_C_")) {
                         gm.isVsComputerMode = false;
                     }
                 }
            }

            gm.InitializeGame(activeColors);
        }
        else
        {
            Debug.LogError("[MainMenuManager] GameManager.Instance is NULL! Cannot initialize game logic.");
        }
    }

    private void ShowQuitPopup() { if (popupQuit) popupQuit.SetActive(true); }
    private void HideQuitPopup() { if (popupQuit) popupQuit.SetActive(false); }
    public void ReturnToMenu()
    {
        HideQuitPopup();
        // Wipe ALL game state (dice, coroutines, tokens, turn) before returning to menu
        if (GameManager.Instance != null) {
            GameManager.Instance.isVsComputerMode = false;
            GameManager.Instance.FullReset();
        }
        if (gameCanvas) gameCanvas.SetActive(false);
        if (menuRoot) menuRoot.SetActive(true);
        ShowPanelModeSelect();
    }
}
