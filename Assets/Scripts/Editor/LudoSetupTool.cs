using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class LudoSetupTool : EditorWindow
{
    [MenuItem("Ludo/Magic One-Click Setup")]
    public static void ShowWindow() => SetupGame();

    static float CELL = 60f;
    static Sprite knob, uiSpr, boardArt;

    static void SetupGame()
    {
        knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        uiSpr = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        
        boardArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/ludo-board.jpg");
        if (boardArt == null) {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ludo-board.jpg");
            if (tex != null) boardArt = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(0.5f,0.5f));
        }

        // Clean
        var root = GameObject.Find("LudoCanvas"); if(root) DestroyImmediate(root);
        var gmGO = GameObject.Find("GameManager"); if(gmGO) DestroyImmediate(gmGO);
        var menu = GameObject.Find("MainMenu"); if(menu) DestroyImmediate(menu);
        var mCan = GameObject.Find("MenuCanvas"); if(mCan) DestroyImmediate(mCan);
        var esGO = GameObject.Find("EventSystem"); if(esGO) DestroyImmediate(esGO);

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        // BOARD CANVAS
        var canGO = new GameObject("LudoCanvas", typeof(RectTransform));
        var can = canGO.AddComponent<Canvas>(); can.renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = canGO.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920);
        canGO.AddComponent<GraphicRaycaster>();
        canGO.SetActive(false); // Hide until Menu tells it to show.

        var boardGO = MakeRT("Board", canGO.transform);
        var boardRT = boardGO.GetComponent<RectTransform>();
        boardRT.anchorMin = boardRT.anchorMax = boardRT.pivot = new Vector2(0.5f, 0.5f);
        boardRT.sizeDelta = new Vector2(15 * CELL, 15 * CELL); boardRT.anchoredPosition = Vector2.zero;
        
        var boardImg = boardGO.AddComponent<Image>();
        if (boardArt != null) boardImg.sprite = boardArt;
        else { boardImg.color = Color.white; Debug.LogWarning("Board art not found, using white."); }

        GameObject[,] tiles = new GameObject[15,15];
        for(int x=0; x<15; x++) for(int y=0; y<15; y++) {
            var tile = MakeRT($"Tile_{x}_{y}", boardGO.transform);
            var rt = tile.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0,1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x*CELL + CELL*0.5f, -(y*CELL + CELL*0.5f));
            rt.sizeDelta = new Vector2(CELL, CELL);
            tiles[x,y] = tile;
        }

        gm.redMovementBlocks = BuildRedPath(tiles);
        gm.greenMovementBlocks = BuildGreenPath(tiles);
        gm.yellowMovementBlocks = BuildYellowPath(tiles);
        gm.blueMovementBlocks = BuildBluePath(tiles);

        var tokenRoot = MakeRT("Tokens", boardGO.transform); Stretch(tokenRoot.GetComponent<RectTransform>());
        Color[] pc = { new Color(0.9f,0.15f,0.15f), new Color(0.15f,0.72f,0.2f), new Color(1f,0.8f,0f), new Color(0.2f,0.5f,1f) };
        int[,] bx = { {2,4,2,4}, {11,13,11,13}, {11,13,11,13}, {2,4,2,4} };
        int[,] by = { {2,2,4,4}, {2,2,4,4}, {11,11,13,13}, {11,11,13,13} };

        for (int p=0; p<4; p++) for (int t=0; t<4; t++) {
            var tok = MakeRT($"Tok_{p}_{t}", tokenRoot.transform);
            var trt = tok.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0,1); trt.pivot = new Vector2(0.5f,0.5f);
            trt.anchoredPosition = new Vector2(bx[p,t]*CELL, -(by[p,t]*CELL));
            trt.sizeDelta = new Vector2(CELL*1.55f, CELL*1.55f);
            tok.AddComponent<Image>().sprite = knob; tok.GetComponent<Image>().color = Color.white;
            tok.AddComponent<Shadow>().effectDistance = new Vector2(3,-3);
            var inner = new GameObject("C", typeof(RectTransform)); inner.transform.SetParent(tok.transform, false);
            inner.AddComponent<Image>().sprite = knob; inner.GetComponent<Image>().color = pc[p];
            inner.GetComponent<RectTransform>().sizeDelta = new Vector2(CELL*0.62f, CELL*0.62f);
            var tc = tok.AddComponent<TokenController>(); tc.PlayerId = p; tc.TokenId = t;
            AssignToken(gm, p, t, tok);
        }

        var bar = MakeRT("Bar", canGO.transform);
        var brt = bar.GetComponent<RectTransform>(); brt.anchorMin = Vector2.zero; brt.anchorMax = new Vector2(1,0);
        brt.pivot = new Vector2(0.5f,0); brt.sizeDelta = new Vector2(0,300); brt.anchoredPosition = Vector2.zero;
        bar.AddComponent<Image>().color = new Color(0.04f, 0.12f, 0.3f);

        gm.profilePanels = new Image[4];
        CreateProfile(bar.transform, "RED", pc[0], new Vector2(-400, 150), out gm.profilePanels[0]);
        CreateProfile(bar.transform, "GREEN", pc[1], new Vector2(-150, 150), out gm.profilePanels[1]);
        CreateProfile(bar.transform, "YELLOW", pc[2], new Vector2(150, 150), out gm.profilePanels[2]);
        CreateProfile(bar.transform, "BLUE", pc[3], new Vector2(400, 150), out gm.profilePanels[3]);

        var diceGO = MakeRT("Dice", bar.transform);
        var drt = diceGO.GetComponent<RectTransform>();
        drt.anchorMin = drt.anchorMax = new Vector2(0.5f,0.5f); drt.sizeDelta = new Vector2(160,160); drt.anchoredPosition = new Vector2(0,30);
        diceGO.AddComponent<Image>().sprite = uiSpr; diceGO.AddComponent<Shadow>();
        var dc = diceGO.AddComponent<DiceController>(); dc.diceRect = drt;
        gm.diceController = dc;

        dc.dotImages = new Image[7];
        Vector2[] dp = {new(-42,42),new(42,42),new(-42,0),new(42,0),new(-42,-42),new(42,-42),new(0,0)};
        for (int i=0; i<7; i++) {
            var d = new GameObject("D"+i, typeof(RectTransform)); d.transform.SetParent(diceGO.transform, false);
            var di = d.AddComponent<Image>(); di.sprite = knob; di.color = new Color(0.1f,0.1f,0.1f);
            d.GetComponent<RectTransform>().sizeDelta = new Vector2(34,34); d.GetComponent<RectTransform>().anchoredPosition = dp[i];
            dc.dotImages[i] = di; di.enabled = false;
        }

        var hud = MakeRT("HUD", canGO.transform); Stretch(hud.GetComponent<RectTransform>());
        var st = new GameObject("Status", typeof(RectTransform)); st.transform.SetParent(hud.transform, false);
        var srt = st.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0.5f,1);
        srt.anchoredPosition = new Vector2(0,-120); srt.sizeDelta = new Vector2(800,100);
        gm.statusText = st.AddComponent<TextMeshProUGUI>(); gm.statusText.alignment = TextAlignmentOptions.Center; gm.statusText.fontSize = 64;

        var inst = new GameObject("Inst", typeof(RectTransform)); inst.transform.SetParent(hud.transform, false);
        var irt = inst.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = new Vector2(0.5f,0);
        irt.anchoredPosition = new Vector2(0,220); irt.sizeDelta = new Vector2(800,80);
        gm.instructionText = inst.AddComponent<TextMeshProUGUI>(); gm.instructionText.alignment = TextAlignmentOptions.Center; gm.instructionText.fontSize = 42;

        var rb = new GameObject("Roll", typeof(RectTransform)); rb.transform.SetParent(hud.transform, false);
        Stretch(rb.GetComponent<RectTransform>()); rb.AddComponent<Image>().color = Color.clear;
        gm.fullScreenRollButton = rb.AddComponent<Button>();

        // ----------- MENU CANVAS SETUP -----------
        var menuCanGO = new GameObject("MenuCanvas", typeof(RectTransform));
        var mcan = menuCanGO.AddComponent<Canvas>(); mcan.renderMode = RenderMode.ScreenSpaceOverlay; mcan.sortingOrder = 10;
        var mcs = menuCanGO.AddComponent<CanvasScaler>(); mcs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; mcs.referenceResolution = new Vector2(1080, 1920);
        menuCanGO.AddComponent<GraphicRaycaster>();

        var mmm = menuCanGO.AddComponent<MainMenuManager>();
        mmm.menuCanvas = menuCanGO;
        mmm.gameCanvas = canGO;
        
        var menuRoot = MakeRT("MenuRoot", menuCanGO.transform); Stretch(menuRoot.GetComponent<RectTransform>());
        mmm.menuRoot = menuRoot;

        var mBg = MakeRT("BG", menuRoot.transform); Stretch(mBg.GetComponent<RectTransform>());
        mBg.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.15f);

        var title = MakeRT("Title", menuRoot.transform);
        var titR = title.GetComponent<RectTransform>(); titR.anchorMin=titR.anchorMax=new Vector2(0.5f,1); titR.anchoredPosition=new Vector2(0,-300); titR.sizeDelta=new Vector2(900,200);
        var titT = title.AddComponent<TextMeshProUGUI>(); titT.text = "LUDO PREMIUM"; titT.fontSize = 100; titT.alignment = TextAlignmentOptions.Center; titT.fontStyle = FontStyles.Bold;

        // PANEL 1: PLAYER COUNT
        var pCount = MakeRT("Panel_Count", menuRoot.transform); 
        var pCountR = pCount.GetComponent<RectTransform>(); pCountR.anchorMin=pCountR.anchorMax=pCountR.pivot=new Vector2(0.5f,0.5f); pCountR.anchoredPosition=new Vector2(0, -100);
        mmm.panelPlayerCount = pCount;
        
        var b2 = MakeBtn("Btn_2P", pCount.transform, "2 PLAYERS", new Vector2(0,100), new Color(0.9f, 0.9f, 0.9f));
        var b3 = MakeBtn("Btn_3P", pCount.transform, "3 PLAYERS", new Vector2(0,-50), new Color(0.9f, 0.9f, 0.9f));
        var b4 = MakeBtn("Btn_4P", pCount.transform, "4 PLAYERS", new Vector2(0,-200), new Color(0.9f, 0.9f, 0.9f));
        mmm.btn2P = b2.GetComponent<Button>();
        mmm.btn3P = b3.GetComponent<Button>();
        mmm.btn4P = b4.GetComponent<Button>();

        // PANEL 2: 2 PLAYER OPTIONS
        var p2P = MakeRT("Panel_2P", menuRoot.transform); 
        var p2PR = p2P.GetComponent<RectTransform>(); p2PR.anchorMin=p2PR.anchorMax=new Vector2(0.5f,0.5f); p2PR.anchoredPosition=new Vector2(0, -100);
        mmm.panel2PlayerOptions = p2P;
        
        var bRY = MakeBtn("Btn_RY", p2P.transform, "RED vs YELLOW", new Vector2(0,100), new Color(1f, 0.6f, 0.2f));
        var bGB = MakeBtn("Btn_GB", p2P.transform, "GREEN vs BLUE", new Vector2(0,-50), new Color(0.2f, 0.8f, 0.6f));
        var bBack2 = MakeBtn("Btn_Back_2P", p2P.transform, "BACK", new Vector2(0,-200), new Color(0.5f, 0.5f, 0.5f));
        mmm.btnRedVsYellow = bRY.GetComponent<Button>();
        mmm.btnGreenVsBlue = bGB.GetComponent<Button>();
        mmm.btnBackFrom2P = bBack2.GetComponent<Button>();

        // PANEL 3: 3 PLAYER OPTIONS
        var p3P = MakeRT("Panel_3P", menuRoot.transform); 
        var p3PR = p3P.GetComponent<RectTransform>(); p3PR.anchorMin=p3PR.anchorMax=new Vector2(0.5f,0.5f); p3PR.anchoredPosition=new Vector2(0, -100);
        mmm.panel3PlayerOptions = p3P;

        var txt3P = MakeRT("Txt_3P", p3P.transform);
        var txt3PR = txt3P.GetComponent<RectTransform>(); txt3PR.anchoredPosition=new Vector2(0, 200); txt3PR.sizeDelta=new Vector2(800,100);
        var txt3PT = txt3P.AddComponent<TextMeshProUGUI>(); txt3PT.text = "SELECT ANY 3 COLORS"; txt3PT.fontSize = 50; txt3PT.alignment = TextAlignmentOptions.Center;

        mmm.toggleRed = MakeToggle("Tog_RED", p3P.transform, "RED", new Vector2(-200, 50), pc[0]);
        mmm.toggleGreen = MakeToggle("Tog_GREEN", p3P.transform, "GREEN", new Vector2(200, 50), pc[1]);
        mmm.toggleYellow = MakeToggle("Tog_YELLOW", p3P.transform, "YELLOW", new Vector2(-200, -100), pc[2]);
        mmm.toggleBlue = MakeToggle("Tog_BLUE", p3P.transform, "BLUE", new Vector2(200, -100), pc[3]);

        var bStart3 = MakeBtn("Btn_Start3", p3P.transform, "START GAME", new Vector2(0,-250), new Color(1f, 0.8f, 0.2f));
        mmm.btnStart3Player = bStart3.GetComponent<Button>();
        
        var bBack3 = MakeBtn("Btn_Back_3P", p3P.transform, "BACK", new Vector2(0,-400), new Color(0.5f, 0.5f, 0.5f));
        mmm.btnBackFrom3P = bBack3.GetComponent<Button>();
        
        // Hide panels
        p2P.SetActive(false);
        p3P.SetActive(false);

        // ----------- QUIT SYSTEM (Persistent over both Menu and Game) -----------
        var qBtn = MakeRT("Btn_QuitTopLeft", menuCanGO.transform); // Attached straight to menuCanGO outside MenuRoot
        var qBtnR = qBtn.GetComponent<RectTransform>(); qBtnR.anchorMin=qBtnR.anchorMax=new Vector2(0,1); qBtnR.anchoredPosition=new Vector2(80,-80); qBtnR.sizeDelta=new Vector2(100,100);
        qBtn.AddComponent<Image>().sprite = knob; qBtn.GetComponent<Image>().color = new Color(0.9f, 0.15f, 0.15f); // Red circle X
        var qTxt = MakeRT("X", qBtn.transform); Stretch(qTxt.GetComponent<RectTransform>());
        var qTxtC = qTxt.AddComponent<TextMeshProUGUI>(); qTxtC.text = "✖"; qTxtC.color = Color.white; qTxtC.fontSize = 65; qTxtC.alignment = TextAlignmentOptions.Center; qTxtC.fontStyle = FontStyles.Bold;
        mmm.btnQuitTopLeft = qBtn.AddComponent<Button>();

        var qPopup = MakeRT("QuitPopup", menuCanGO.transform); Stretch(qPopup.GetComponent<RectTransform>());
        var qBg = MakeRT("Fade", qPopup.transform); Stretch(qBg.GetComponent<RectTransform>()); qBg.AddComponent<Image>().color = new Color(0,0,0,0.8f);
        var qPanel = MakeRT("Panel", qPopup.transform); var qPanR = qPanel.GetComponent<RectTransform>(); qPanR.anchoredPosition=Vector2.zero; qPanR.sizeDelta=new Vector2(800,400);
        qPanel.AddComponent<Image>().sprite = uiSpr; qPanel.GetComponent<Image>().type = Image.Type.Sliced; qPanel.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.15f);
        var qPrompt = MakeRT("Prompt", qPanel.transform); var qPrmR = qPrompt.GetComponent<RectTransform>(); qPrmR.anchorMin=qPrmR.anchorMax=new Vector2(0.5f,1); qPrmR.anchoredPosition=new Vector2(0,-100); qPrmR.sizeDelta=new Vector2(700, 100);
        var qPrmT = qPrompt.AddComponent<TextMeshProUGUI>(); qPrmT.text = "Return to Main Menu?"; qPrmT.fontSize = 55; qPrmT.alignment = TextAlignmentOptions.Center; qPrmT.color = Color.white;
        
        var qYes = MakeBtn("Btn_Yes", qPanel.transform, "YES", new Vector2(-180, -50), new Color(0.9f, 0.15f, 0.15f));
        var qNo = MakeBtn("Btn_No", qPanel.transform, "NO", new Vector2(180, -50), new Color(0.5f, 0.5f, 0.5f));
        mmm.btnQuitYes = qYes.GetComponent<Button>();
        mmm.btnQuitNo = qNo.GetComponent<Button>();
        mmm.popupQuit = qPopup;
        qPopup.SetActive(false);

        Debug.Log("Dynamic Ludo Board with Quit Logic Setup Successfully!");
    }

    static GameObject MakeBtn(string n, Transform p, string text, Vector2 pos, Color c) {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(600, 120);
        var img = g.AddComponent<Image>(); img.sprite = uiSpr; img.type = Image.Type.Sliced; img.color = c;
        var btn = g.AddComponent<Button>();
        var t = MakeRT("Text", g.transform); var tr = t.GetComponent<RectTransform>(); Stretch(tr);
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = text; txt.color=Color.black; txt.fontSize = 55; txt.alignment = TextAlignmentOptions.Center; txt.fontStyle = FontStyles.Bold;
        return g;
    }

    static Toggle MakeToggle(string n, Transform p, string text, Vector2 pos, Color c) {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(300, 100);
        var img = g.AddComponent<Image>(); img.sprite = uiSpr; img.type = Image.Type.Sliced; img.color = new Color(0.1f, 0.1f, 0.1f);
        var tog = g.AddComponent<Toggle>();
        
        var checkmark = MakeRT("Check", g.transform); var cr = checkmark.GetComponent<RectTransform>(); cr.anchorMin=cr.anchorMax=cr.pivot=new Vector2(0,0.5f); cr.anchoredPosition=new Vector2(50,0); cr.sizeDelta=new Vector2(60,60);
        var cImg = checkmark.AddComponent<Image>(); cImg.sprite = knob; cImg.color = c;
        tog.graphic = cImg;
        
        var t = MakeRT("Text", g.transform); var tr = t.GetComponent<RectTransform>(); Stretch(tr); tr.offsetMin = new Vector2(120,0);
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = text; txt.color=Color.white; txt.fontSize = 45; txt.alignment = TextAlignmentOptions.Left; txt.fontStyle = FontStyles.Bold;
        
        return tog;
    }

    static GameObject MakeRT(string n, Transform p) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); return g; }
    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    static void CreateProfile(Transform p, string n, Color c, Vector2 pos, out Image pan) {
        var g = MakeRT(n + "_P", p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(180,220);
        pan = g.AddComponent<Image>(); pan.sprite = uiSpr; pan.type = Image.Type.Sliced; pan.color = new Color(1,1,1,0.2f);
        var icon = new GameObject("I", typeof(RectTransform)); icon.transform.SetParent(g.transform, false);
        icon.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,40); icon.GetComponent<RectTransform>().sizeDelta = new Vector2(100,100);
        icon.AddComponent<Image>().sprite = knob; icon.GetComponent<Image>().color = c;
        var t = new GameObject("T", typeof(RectTransform)); t.transform.SetParent(g.transform, false);
        t.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,-60); t.GetComponent<RectTransform>().sizeDelta = new Vector2(160,40);
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = n; txt.fontSize = 32; txt.alignment = TextAlignmentOptions.Center; txt.fontStyle = FontStyles.Bold;
    }

    static void AssignToken(GameManager gm, int p, int t, GameObject tok) {
        if(p==0){if(t==0)gm.redI=tok;else if(t==1)gm.redII=tok;else if(t==2)gm.redIII=tok;else gm.redIV=tok;}
        else if(p==1){if(t==0)gm.greenI=tok;else if(t==1)gm.greenII=tok;else if(t==2)gm.greenIII=tok;else gm.greenIV=tok;}
        else if(p==2){if(t==0)gm.yellI=tok;else if(t==1)gm.yellII=tok;else if(t==2)gm.yellIII=tok;else gm.yellIV=tok;}
        else {if(t==0)gm.blueI=tok;else if(t==1)gm.blueII=tok;else if(t==2)gm.blueIII=tok;else gm.blueIV=tok;}
    }

    static List<GameObject> BuildRedPath(GameObject[,] t) {
        var p = new List<(int,int)> { (1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(8,0),(8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(14,8),(13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(6,14),(6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(1,7),(2,7),(3,7),(4,7),(5,7),(6,7) };
        return PathFromCoords(t, p);
    }
    static List<GameObject> BuildYellowPath(GameObject[,] t) {
        var p = new List<(int,int)> { (13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(6,14),(6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(0,6),(1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(8,0),(8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(13,7),(12,7),(11,7),(10,7),(9,7),(8,7) };
        return PathFromCoords(t, p);
    }
    static List<GameObject> BuildGreenPath(GameObject[,] t) {
        var p = new List<(int,int)> { (8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(14,8),(13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(6,14),(6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(0,6),(1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(7,1),(7,2),(7,3),(7,4),(7,5),(7,6) };
        return PathFromCoords(t, p);
    }
    static List<GameObject> BuildBluePath(GameObject[,] t) {
        var p = new List<(int,int)> { (6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(0,6),(1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(8,0),(8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(14,8),(13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(7,13),(7,12),(7,11),(7,10),(7,9),(7,8) };
        return PathFromCoords(t, p);
    }
    static List<GameObject> PathFromCoords(GameObject[,] t, List<(int,int)> coords) { var res = new List<GameObject>(); foreach(var c in coords) res.Add(t[c.Item1,c.Item2]); return res; }
}
