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

    [Header("Quit System")]
    public GameObject popupQuit;
    public Button btnQuitTopLeft; public Button btnQuitYes; public Button btnQuitNo;

    void Start()
    {
        ShowPanelPlayerCount();
        if (popupQuit) popupQuit.SetActive(false);

        // Register button listeners with juicy bounce animations
        AddJuice(btn2P, ShowPanelPlayerCount); // Initialize state
        AddJuice(btn2P, ShowPanel2Player);
        AddJuice(btn3P, ShowPanel3Player);
        AddJuice(btn4P, Start4PlayerGame);

        AddJuice(btnRedVsYellow, Select2Player_RedVsYellow);
        AddJuice(btnGreenVsBlue, Select2Player_GreenVsBlue);
        AddJuice(btnBackFrom2P, ShowPanelPlayerCount);

        AddJuice(btnStart3Player, Start3PlayerGame);
        AddJuice(btnBackFrom3P, ShowPanelPlayerCount);

        AddJuice(btnQuitTopLeft, ShowQuitPopup);
        AddJuice(btnQuitNo, HideQuitPopup);
        AddJuice(btnQuitYes, ConfirmQuit);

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
        Check3PlayerSelection();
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
        gameCanvas.SetActive(true);
        if (btnQuitTopLeft) btnQuitTopLeft.gameObject.SetActive(true);
        if (GameManager.Instance != null) GameManager.Instance.InitializeGame(activeColors);
    }

    private void ShowQuitPopup() { if (popupQuit) popupQuit.SetActive(true); }
    private void HideQuitPopup() { if (popupQuit) popupQuit.SetActive(false); }
    private void ConfirmQuit() { HideQuitPopup(); if (gameCanvas) gameCanvas.SetActive(false); if (menuRoot) menuRoot.SetActive(true); ShowPanelPlayerCount(); }
}
