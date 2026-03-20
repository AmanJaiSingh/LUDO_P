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
    static Sprite knob, uiSpr, boardArt, menuArt;

    static void SetupGame()
    {
        knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        uiSpr = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        
        boardArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/ludo-board.jpg");
        if (boardArt == null) {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ludo-board.jpg");
            if (tex != null) boardArt = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(0.5f,0.5f));
        }

        menuArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/menu-bg.png");
        if (menuArt == null) {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/menu-bg.png");
            if (tex != null) menuArt = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(0.5f,0.5f));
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
        canGO.SetActive(false); 

        var boardGO = MakeRT("Board", canGO.transform);
        var boardRT = boardGO.GetComponent<RectTransform>();
        boardRT.anchorMin = boardRT.anchorMax = boardRT.pivot = new Vector2(0.5f, 0.5f);
        boardRT.sizeDelta = new Vector2(15 * CELL, 15 * CELL); boardRT.anchoredPosition = Vector2.zero;
        
        var boardImg = boardGO.AddComponent<Image>();
        if (boardArt != null) boardImg.sprite = boardArt;
        else { boardImg.color = Color.white; }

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

        // CORNER HUD PROFILES
        gm.profilePanels = new Image[4];
        CreateProfile(canGO.transform, "RED", pc[0], new Vector2(20, -20), new Vector2(0,1), new Vector2(0,1), out gm.profilePanels[0]);
        CreateProfile(canGO.transform, "GREEN", pc[1], new Vector2(-20, -20), new Vector2(1,1), new Vector2(1,1), out gm.profilePanels[1]);
        CreateProfile(canGO.transform, "YELLOW", pc[2], new Vector2(-20, 20), new Vector2(1,0), new Vector2(1,0), out gm.profilePanels[2]);
        CreateProfile(canGO.transform, "BLUE", pc[3], new Vector2(20, 20), new Vector2(0,0), new Vector2(0,0), out gm.profilePanels[3]);

        // DICE AREA
        var dArea = MakeRT("DiceArea", canGO.transform);
        var dart = dArea.GetComponent<RectTransform>(); dart.anchorMin=dart.anchorMax=new Vector2(0.5f,0); dart.pivot=new Vector2(0.5f,0); dart.sizeDelta=new Vector2(1000, 320); dart.anchoredPosition=new Vector2(0, 50);

        var diceGO = MakeRT("Dice", dArea.transform);
        var drt = diceGO.GetComponent<RectTransform>();
        drt.anchorMin = drt.anchorMax = new Vector2(0.5f,0.5f); drt.sizeDelta = new Vector2(180,180); drt.anchoredPosition = new Vector2(0,20);
        diceGO.AddComponent<Image>().sprite = uiSpr; 
        diceGO.GetComponent<Image>().color = new Color(0.95f, 0.95f, 0.95f);
        diceGO.AddComponent<Shadow>().effectDistance = new Vector2(5,-5);
        var dc = diceGO.AddComponent<DiceController>(); dc.diceRect = drt; gm.diceController = dc;

        dc.dotImages = new Image[7];
        Vector2[] dp = {new(-45,45),new(45,45),new(-45,0),new(45,0),new(-45,-45),new(45,-45),new(0,0)};
        for (int i=0; i<7; i++) {
            var d = new GameObject("D"+i, typeof(RectTransform)); d.transform.SetParent(diceGO.transform, false);
            var di = d.AddComponent<Image>(); di.sprite = knob; di.color = new Color(0.1f,0.1f,0.15f);
            d.GetComponent<RectTransform>().sizeDelta = new Vector2(36,36); d.GetComponent<RectTransform>().anchoredPosition = dp[i];
            dc.dotImages[i] = di; di.enabled = false;
        }

        var hud = MakeRT("HUD", canGO.transform); Stretch(hud.GetComponent<RectTransform>());
        var st = new GameObject("Status", typeof(RectTransform)); st.transform.SetParent(hud.transform, false);
        var srt = st.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(0.5f,0.5f);
        srt.anchoredPosition = new Vector2(0, 550); srt.sizeDelta = new Vector2(900,120);
        gm.statusText = st.AddComponent<TextMeshProUGUI>(); gm.statusText.alignment = TextAlignmentOptions.Center; gm.statusText.fontSize = 72;
        gm.statusText.fontStyle = FontStyles.Bold; gm.statusText.color = new Color(1, 0.85f, 0.4f); // Golden text

        var inst = new GameObject("Inst", typeof(RectTransform)); inst.transform.SetParent(dArea.transform, false);
        var irt = inst.GetComponent<RectTransform>(); irt.anchorMin = irt.anchorMax = new Vector2(0.5f,0);
        irt.anchoredPosition = new Vector2(0, -10); irt.sizeDelta = new Vector2(800,80);
        gm.instructionText = inst.AddComponent<TextMeshProUGUI>(); gm.instructionText.alignment = TextAlignmentOptions.Center; gm.instructionText.fontSize = 32;
        gm.instructionText.color = Color.white; gm.instructionText.fontStyle = FontStyles.Italic;

        var rb = new GameObject("Roll", typeof(RectTransform)); rb.transform.SetParent(hud.transform, false);
        Stretch(rb.GetComponent<RectTransform>()); rb.AddComponent<Image>().color = Color.clear;
        gm.fullScreenRollButton = rb.AddComponent<Button>();

        // ----------- MENU CANVAS SETUP -----------
        var menuCanGO = new GameObject("MenuCanvas", typeof(RectTransform));
        var mcan = menuCanGO.AddComponent<Canvas>(); mcan.renderMode = RenderMode.ScreenSpaceOverlay; mcan.sortingOrder = 10;
        var mcs = menuCanGO.AddComponent<CanvasScaler>(); mcs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; mcs.referenceResolution = new Vector2(1080, 1920);
        menuCanGO.AddComponent<GraphicRaycaster>();

        var mmm = menuCanGO.AddComponent<MainMenuManager>();
        mmm.menuCanvas = menuCanGO; mmm.gameCanvas = canGO;
        
        var menuRoot = MakeRT("MenuRoot", menuCanGO.transform); Stretch(menuRoot.GetComponent<RectTransform>());
        mmm.menuRoot = menuRoot;

        var mBg = MakeRT("BG", menuRoot.transform); Stretch(mBg.GetComponent<RectTransform>());
        var mBgImg = mBg.AddComponent<Image>();
        if(menuArt != null) mBgImg.sprite = menuArt; else mBgImg.color = new Color(0.05f, 0.05f, 0.1f);

        var title = MakeRT("Title", menuRoot.transform);
        var titR = title.GetComponent<RectTransform>(); titR.anchorMin=titR.anchorMax=new Vector2(0.5f,1); titR.anchoredPosition=new Vector2(0,-350); titR.sizeDelta=new Vector2(1000,300);
        var titT = title.AddComponent<TextMeshProUGUI>(); titT.text = "LUDO PREMIUM"; titT.fontSize = 120; titT.alignment = TextAlignmentOptions.Center; titT.fontStyle = FontStyles.Bold;
        titT.color = new Color(1, 0.84f, 0); // Gold
        title.AddComponent<Shadow>().effectDistance = new Vector2(6,-6);

        // PANEL 1: PLAYER COUNT
        var pCount = MakeRT("Panel_Count", menuRoot.transform); 
        var pCountR = pCount.GetComponent<RectTransform>(); pCountR.anchorMin=pCountR.anchorMax=pCountR.pivot=new Vector2(0.5f,0.5f); pCountR.anchoredPosition=new Vector2(0, -50);
        mmm.panelPlayerCount = pCount;
        
        mmm.btn2P = MakePremiumBtn("Btn_2P", pCount.transform, "2 PLAYERS", new Vector2(0,120), new Color(1, 0.84f, 0));
        mmm.btn3P = MakePremiumBtn("Btn_3P", pCount.transform, "3 PLAYERS", new Vector2(0,-60), new Color(1, 0.84f, 0));
        mmm.btn4P = MakePremiumBtn("Btn_4P", pCount.transform, "4 PLAYERS", new Vector2(0,-240), new Color(1, 0.84f, 0));

        // PANEL 2: 2 PLAYER OPTIONS
        var p2P = MakeRT("Panel_2P", menuRoot.transform); 
        var p2PR = p2P.GetComponent<RectTransform>(); p2PR.anchorMin=p2PR.anchorMax=new Vector2(0.5f,0.5f); p2PR.anchoredPosition=new Vector2(0, -50);
        mmm.panel2PlayerOptions = p2P;
        
        mmm.btnRedVsYellow = MakePremiumBtn("Btn_RY", p2P.transform, "RED vs YELLOW", new Vector2(0,120), new Color(0.9f, 0.15f, 0.15f));
        mmm.btnGreenVsBlue = MakePremiumBtn("Btn_GB", p2P.transform, "GREEN vs BLUE", new Vector2(0,-60), new Color(0.15f, 0.72f, 0.2f));
        mmm.btnBackFrom2P = MakePremiumBtn("Btn_Back_2P", p2P.transform, "BACK", new Vector2(0,-240), new Color(0.5f, 0.5f, 0.6f));

        // PANEL 3: 3 PLAYER OPTIONS
        var p3P = MakeRT("Panel_3P", menuRoot.transform); 
        var p3PR = p3P.GetComponent<RectTransform>(); p3PR.anchorMin=p3PR.anchorMax=new Vector2(0.5f,0.5f); p3PR.anchoredPosition=new Vector2(0, -50);
        mmm.panel3PlayerOptions = p3P;

        var txt3P = MakeRT("Txt_3P", p3P.transform);
        var txt3PR = txt3P.GetComponent<RectTransform>(); txt3PR.anchoredPosition=new Vector2(0, 240); txt3PR.sizeDelta=new Vector2(800,100);
        var txt3PT = txt3P.AddComponent<TextMeshProUGUI>(); txt3PT.text = "SELECT 3 COLORS"; txt3PT.fontSize = 50; txt3PT.alignment = TextAlignmentOptions.Center;
        txt3PT.fontStyle = FontStyles.Bold; txt3PT.color = Color.white;

        mmm.toggleRed = MakePremiumToggle("Tog_RED", p3P.transform, "RED", new Vector2(-220, 80), pc[0]);
        mmm.toggleGreen = MakePremiumToggle("Tog_GREEN", p3P.transform, "GREEN", new Vector2(220, 80), pc[1]);
        mmm.toggleYellow = MakePremiumToggle("Tog_YELLOW", p3P.transform, "YELLOW", new Vector2(-220, -80), pc[2]);
        mmm.toggleBlue = MakePremiumToggle("Tog_BLUE", p3P.transform, "BLUE", new Vector2(220, -80), pc[3]);

        mmm.btnStart3Player = MakePremiumBtn("Btn_Start3", p3P.transform, "START GAME", new Vector2(0,-260), new Color(1, 0.84f, 0));
        mmm.btnBackFrom3P = MakePremiumBtn("Btn_Back_3P", p3P.transform, "BACK", new Vector2(0,-420), new Color(0.5f, 0.5f, 0.6f));
        
        p2P.SetActive(false); p3P.SetActive(false);

        // ----------- QUIT SYSTEM -----------
        var qBtn = MakeRT("Btn_QuitTopLeft", menuCanGO.transform);
        var qBtnR = qBtn.GetComponent<RectTransform>(); qBtnR.anchorMin=qBtnR.anchorMax=new Vector2(0.5f,1); qBtnR.anchoredPosition=new Vector2(0,-30); qBtnR.sizeDelta=new Vector2(110,110);
        qBtn.AddComponent<Image>().sprite = knob; qBtn.GetComponent<Image>().color = new Color(0.85f, 0.15f, 0.15f); // Gem like red
        var qTxt = MakeRT("X", qBtn.transform); Stretch(qTxt.GetComponent<RectTransform>());
        var qTxtC = qTxt.AddComponent<TextMeshProUGUI>(); qTxtC.text = "✖"; qTxtC.color = Color.white; qTxtC.fontSize = 60; qTxtC.alignment = TextAlignmentOptions.Center;
        mmm.btnQuitTopLeft = qBtn.AddComponent<Button>();

        var qPopup = MakeRT("QuitPopup", menuCanGO.transform); Stretch(qPopup.GetComponent<RectTransform>());
        var qBg = MakeRT("Fade", qPopup.transform); Stretch(qBg.GetComponent<RectTransform>()); qBg.AddComponent<Image>().color = new Color(0,0,0,0.85f);
        
        var qPanel = MakeRT("Panel", qPopup.transform); var qPanR = qPanel.GetComponent<RectTransform>(); qPanR.anchoredPosition=Vector2.zero; qPanR.sizeDelta=new Vector2(850,450);
        qPanel.AddComponent<Image>().sprite = uiSpr; qPanel.GetComponent<Image>().type = Image.Type.Sliced; qPanel.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.22f, 0.95f);
        var qOut = new GameObject("O", typeof(RectTransform)); qOut.transform.SetParent(qPanel.transform, false); Stretch(qOut.GetComponent<RectTransform>());
        var qOutI = qOut.AddComponent<Image>(); qOutI.sprite = uiSpr; qOutI.type = Image.Type.Sliced; qOutI.fillMethod=Image.FillMethod.Horizontal; qOutI.color = new Color(1, 0.84f, 0, 0.5f); // Gold ring

        var qPrompt = MakeRT("Prompt", qPanel.transform); var qPrmR = qPrompt.GetComponent<RectTransform>(); qPrmR.anchorMin=qPrmR.anchorMax=new Vector2(0.5f,1); qPrmR.anchoredPosition=new Vector2(0,-120); qPrmR.sizeDelta=new Vector2(750, 120);
        var qPrmT = qPrompt.AddComponent<TextMeshProUGUI>(); qPrmT.text = "Return to Main Menu?"; qPrmT.fontSize = 60; qPrmT.alignment = TextAlignmentOptions.Center; qPrmT.color = Color.white; qPrmT.fontStyle = FontStyles.Bold;
        
        mmm.btnQuitYes = MakePremiumBtn("Btn_Yes", qPanel.transform, "YES", new Vector2(-200, -80), new Color(0.85f, 0.15f, 0.15f));
        mmm.btnQuitNo = MakePremiumBtn("Btn_No", qPanel.transform, "NO", new Vector2(200, -80), new Color(0.5f, 0.5f, 0.6f));
        mmm.btnQuitYes.GetComponent<RectTransform>().sizeDelta = new Vector2(350, 120);
        mmm.btnQuitNo.GetComponent<RectTransform>().sizeDelta = new Vector2(350, 120);
        
        mmm.popupQuit = qPopup; qPopup.SetActive(false);

        Debug.Log("Royal Edition Ludo UI Setup Successfully!");
    }

    static Button MakePremiumBtn(string n, Transform p, string text, Vector2 pos, Color borderColor) {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(700, 130);
        var border = g.AddComponent<Image>(); border.sprite = uiSpr; border.type = Image.Type.Sliced; border.color = borderColor;
        
        var inner = MakeRT("Inner", g.transform); var ir = inner.GetComponent<RectTransform>(); Stretch(ir);
        ir.offsetMin = new Vector2(4,4); ir.offsetMax = new Vector2(-4,-4);
        var iImg = inner.AddComponent<Image>(); iImg.sprite = uiSpr; iImg.type = Image.Type.Sliced; iImg.color = new Color(0.08f, 0.12f, 0.2f);
        
        var t = MakeRT("Text", g.transform); var tr = t.GetComponent<RectTransform>(); Stretch(tr);
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = text; txt.color=Color.white; txt.fontSize = 55; txt.alignment = TextAlignmentOptions.Center; txt.fontStyle = FontStyles.Bold;
        txt.color = borderColor;
        
        return g.AddComponent<Button>();
    }

    static Toggle MakePremiumToggle(string n, Transform p, string text, Vector2 pos, Color c) {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(380, 120);
        var border = g.AddComponent<Image>(); border.sprite = uiSpr; border.type = Image.Type.Sliced; border.color = new Color(1,1,1,0.2f);
        var tog = g.AddComponent<Toggle>();
        
        var bg = MakeRT("BG", g.transform); var bgR = bg.GetComponent<RectTransform>(); Stretch(bgR); bgR.offsetMin = new Vector2(4,4); bgR.offsetMax = new Vector2(-4,-4);
        bg.AddComponent<Image>().sprite = uiSpr; bg.GetComponent<Image>().type = Image.Type.Sliced; bg.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.15f);

        var checkmark = MakeRT("Check", g.transform); var cr = checkmark.GetComponent<RectTransform>(); cr.anchorMin=cr.anchorMax=cr.pivot=new Vector2(0,0.5f); cr.anchoredPosition=new Vector2(60,0); cr.sizeDelta=new Vector2(65,65);
        var cImg = checkmark.AddComponent<Image>(); cImg.sprite = knob; cImg.color = c;
        tog.graphic = cImg;
        
        var t = MakeRT("Text", g.transform); var tr = t.GetComponent<RectTransform>(); Stretch(tr); tr.offsetMin = new Vector2(140,0);
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = text; txt.color=Color.white; txt.fontSize = 48; txt.alignment = TextAlignmentOptions.Left; txt.fontStyle = FontStyles.Bold;
        
        return tog;
    }

    static void CreateProfile(Transform p, string n, Color c, Vector2 pos, Vector2 anchor, Vector2 pivot, out Image pan) {
        var g = MakeRT(n + "_P", p); var r = g.GetComponent<RectTransform>(); 
        r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
        r.anchoredPosition = pos; r.sizeDelta = new Vector2(210,260);
        var border = g.AddComponent<Image>(); border.sprite = uiSpr; border.type = Image.Type.Sliced; border.color = new Color(1,1,1,0.15f); // White glass edge
        
        var inner = MakeRT("I", g.transform); var ir = inner.GetComponent<RectTransform>(); Stretch(ir); ir.offsetMin=new Vector2(5,5); ir.offsetMax=new Vector2(-5,-5);
        pan = inner.AddComponent<Image>(); pan.sprite = uiSpr; pan.type = Image.Type.Sliced; pan.color = new Color(1,1,1,0.1f); // Frosted look
        
        var icon = new GameObject("Icon", typeof(RectTransform)); icon.transform.SetParent(inner.transform, false);
        var icR = icon.GetComponent<RectTransform>(); icR.anchoredPosition = new Vector2(0,50); icR.sizeDelta = new Vector2(110,110);
        icon.AddComponent<Image>().sprite = knob; icon.GetComponent<Image>().color = c;
        icon.AddComponent<Shadow>().effectDistance = new Vector2(4,-4);

        var t = new GameObject("T", typeof(RectTransform)); t.transform.SetParent(inner.transform, false);
        t.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,-70); t.GetComponent<RectTransform>().sizeDelta = new Vector2(180,50);
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = n; txt.fontSize = 36; txt.alignment = TextAlignmentOptions.Center; txt.fontStyle = FontStyles.Bold;
        txt.color = Color.white;
    }

    static GameObject MakeRT(string n, Transform p) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); return g; }
    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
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
