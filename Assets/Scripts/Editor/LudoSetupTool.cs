using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class LudoSetupTool : EditorWindow
{
    // [MenuItem("Ludo/Magic One-Click Setup (RESETS GAME)")]
    public static void ShowWindow() => SetupGame();

    // ─── SAFE TARGETED TOOLS ────────────────────────────────────────────────
    // These NEVER reset the whole scene. They only touch the specific element.

    [MenuItem("Ludo/Safe - Upgrade All Other Panels (2P / Vs AI)")]
    public static void UpgradePanels()
    {
        knob  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        uiSpr = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Color[] pc = { Red(), Green(), Yellow(), Blue() };

        var mmm = Object.FindObjectOfType<MainMenuManager>(true);
        if(!mmm) return;

        // --- 1. Upgrade Vs Computer Options ---
        if (mmm.panelVsCompColor) {
            var p = mmm.panelVsCompColor.transform;
            if(p.Find("Btn_C_R")) Object.DestroyImmediate(p.Find("Btn_C_R").gameObject);
            if(p.Find("Btn_C_G")) Object.DestroyImmediate(p.Find("Btn_C_G").gameObject);
            if(p.Find("Btn_C_Y")) Object.DestroyImmediate(p.Find("Btn_C_Y").gameObject);
            if(p.Find("Btn_C_B")) Object.DestroyImmediate(p.Find("Btn_C_B").gameObject);
            
            mmm.btnCompRed    = MakePawnSquareBtn("Btn_C_R", p, new Vector2(-160,  60), pc[0]);
            mmm.btnCompGreen  = MakePawnSquareBtn("Btn_C_G", p, new Vector2( 160,  60), pc[1]);
            mmm.btnCompYellow = MakePawnSquareBtn("Btn_C_Y", p, new Vector2(-160, -280), pc[2]);
            mmm.btnCompBlue   = MakePawnSquareBtn("Btn_C_B", p, new Vector2( 160, -280), pc[3]);
        }

        // --- 2. Upgrade 2-Player Options ---
        if (mmm.panel2PlayerOptions) {
            var p = mmm.panel2PlayerOptions.transform;
            if(p.Find("Btn_RY")) Object.DestroyImmediate(p.Find("Btn_RY").gameObject);
            if(p.Find("Btn_GB")) Object.DestroyImmediate(p.Find("Btn_GB").gameObject);
            var back = p.Find("Btn_Back2P");
            if (back) back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -320); // shift back down

            mmm.btnRedVsYellow = MakeVersusBtn("Btn_RY", p, "VS", new Vector2(0, 120), pc[0], pc[2]);
            mmm.btnGreenVsBlue = MakeVersusBtn("Btn_GB", p, "VS", new Vector2(0, -80), pc[1], pc[3]);
        }
        
        // --- 3. Fix 3-Player Spacing ---
        if (mmm.panel3PlayerOptions) {
            var pT = mmm.panel3PlayerOptions.transform;
            var txt = pT.Find("Txt"); if(txt) txt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 260); // shift title up
            var togY = pT.Find("Tog_Y"); if(togY) togY.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180, -200); // separate rows
            var togB = pT.Find("Tog_B"); if(togB) togB.GetComponent<RectTransform>().anchoredPosition = new Vector2( 180, -200);
            var stBtn = pT.Find("Btn_Start3"); if(stBtn) stBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -400); // push buttons down
            var bkBtn = pT.Find("Btn_Back3P"); if(bkBtn) bkBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -560);
        }

        EditorUtility.SetDirty(mmm.gameObject);
        Debug.Log("✅ Upgraded 2P and Vs AI panels to use 3D Pawns! Fixed 3P overlap issue.");
    }

    [MenuItem("Ludo/Safe - Redesign Pawns")]
    public static void RedesignPawns()
    {
        knob  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        Color[] pc = { Red(), Green(), Yellow(), Blue() };

        // Find token root — must search inactive objects because LudoCanvas is inactive in editor
        Transform tokensTrans = null;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "Tokens" && go.scene.IsValid()) { tokensTrans = go.transform; break; }
        }
        if (tokensTrans == null) { Debug.LogError("'Tokens' GameObject not found in scene! Run Magic Setup first."); return; }
        var tokensGO = tokensTrans.gameObject;

        int rebuilt = 0;
        for (int p = 0; p < 4; p++)
        for (int t = 0; t < 4; t++)
        {
            var tokT = tokensGO.transform.Find($"Tok_{p}_{t}");
            if (tokT == null) continue;
            var tok = tokT.gameObject;

            // ── Clear ALL existing child visuals (keep only TokenController & RectTransform) ──
            for (int ci = tok.transform.childCount - 1; ci >= 0; ci--)
                Object.DestroyImmediate(tok.transform.GetChild(ci).gameObject);

            // Remove old Shadow on root
            var oldSdw = tok.GetComponent<Shadow>(); if (oldSdw) Object.DestroyImmediate(oldSdw);

            // TokenController uses IPointerClickHandler on this root — so the ROOT needs
            // a raycastTarget=true Image. We reuse/add one here, fully transparent.
            var rootImg = tok.GetComponent<Image>() ?? tok.AddComponent<Image>();
            rootImg.sprite = knob;
            rootImg.color  = Color.clear;       // invisible but hittable
            rootImg.raycastTarget = true;

            // Make root a bare RectTransform container
            var tokRt = tok.GetComponent<RectTransform>();
            tokRt.sizeDelta = new Vector2(90, 90);


            Color col = pc[p];
            Color dark  = new Color(col.r * 0.32f, col.g * 0.32f, col.b * 0.32f, 1f);
            Color mid   = new Color(col.r * 0.75f, col.g * 0.75f, col.b * 0.75f, 1f);
            Color bright= new Color(
                Mathf.Min(col.r * 1.35f + 0.1f, 1f),
                Mathf.Min(col.g * 1.35f + 0.1f, 1f),
                Mathf.Min(col.b * 1.35f + 0.1f, 1f), 1f);

            // ── Layer 1: Drop shadow ellipse (dark, slightly larger, offset down) ──
            MakePawnLayer(tok.transform, "Shadow",  knob, new Vector2(0, -7), new Vector2(82, 32), new Color(0,0,0,0.45f));

            // ── Layer 2: Base ring (dark colour ring = bottom "rim" of dome) ──
            MakePawnLayer(tok.transform, "BaseRing", knob, new Vector2(0, 0),  new Vector2(82, 82), dark);

            // ── Layer 3: Dome body (player colour) ──
            MakePawnLayer(tok.transform, "Dome",     knob, new Vector2(0, 5),  new Vector2(72, 72), col);

            // ── Layer 4: Inner highlight (lighter, offset up-left to fake lighting) ──
            MakePawnLayer(tok.transform, "HiInner",  knob, new Vector2(-6, 10), new Vector2(48, 48), mid);

            // ── Layer 5: Bright highlight small circle (top-left specular glint) ──
            MakePawnLayer(tok.transform, "Glint",    knob, new Vector2(-14, 18), new Vector2(22, 22), new Color(1,1,1,0.75f));

            rebuilt++;
            EditorUtility.SetDirty(tok);

        }
        Debug.Log($"✅ Redesigned {rebuilt} pawns to premium 3D dome look!");
    }

    // Helper: make a child Image layer on a token
    static GameObject MakePawnLayer(Transform parent, string name, Sprite spr, Vector2 offset, Vector2 size, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = spr;
        img.color = col;
        img.raycastTarget = false;
        return go;
    }

    [MenuItem("Ludo/Safe - Redesign Player Profiles")]
    public static void RedesignPlayerProfiles()
    {
        knob  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        uiSpr = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var ludoCan = GameObject.Find("LudoCanvas");
        if (ludoCan == null) { Debug.LogError("LudoCanvas not found!"); return; }

        var gm = Object.FindObjectOfType<GameManager>();

        Color[] pc = { Red(), Green(), Yellow(), Blue() };
        // Profile names match the index: 0=Red,1=Green,2=Yellow,3=Blue
        string[] hudNames = { "P1_HUD", "P2_HUD", "P3_HUD", "P4_HUD" };

        var newLabels = new TMPro.TextMeshProUGUI[4];

        for (int i = 0; i < 4; i++)
        {
            // Find and WIPE the old profile panel
            var oldHud = ludoCan.transform.Find(hudNames[i]);
            if (oldHud) Object.DestroyImmediate(oldHud.gameObject);

            // ── Card root ───────────────────────────────────────────────────
            var card = new GameObject(hudNames[i], typeof(RectTransform));
            card.transform.SetParent(ludoCan.transform, false);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(210, 92);

            // Restore position to match original layout (same as SetupGame positions)
            Vector2[] positions = {
                new Vector2(-370, 760),    // P1 Red   — top-left
                new Vector2( 370, 760),    // P2 Green — top-right
                new Vector2( 370, -575),   // P3 Yellow— bottom-right
                new Vector2(-370, -575),   // P4 Blue  — bottom-left
            };
            cardRt.anchoredPosition = positions[i];

            // ── Coloured glow rim (outermost) ───────────────────────────────
            var rim = new GameObject("Rim", typeof(RectTransform));
            rim.transform.SetParent(card.transform, false);
            var rimRt = rim.GetComponent<RectTransform>(); Stretch(rimRt);
            rimRt.offsetMin = new Vector2(-3, -3); rimRt.offsetMax = new Vector2(3, 3);
            var rimImg = rim.AddComponent<Image>(); rimImg.sprite = uiSpr;
            rimImg.type = Image.Type.Sliced;
            rimImg.color = new Color(pc[i].r, pc[i].g, pc[i].b, 0.9f);
            rim.transform.SetAsFirstSibling();

            // ── Dark glass body ─────────────────────────────────────────────
            var body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(card.transform, false);
            var bodyRt = body.GetComponent<RectTransform>(); Stretch(bodyRt);
            var bodyImg = body.AddComponent<Image>(); bodyImg.sprite = uiSpr;
            bodyImg.type = Image.Type.Sliced;
            bodyImg.color = new Color(0.04f, 0.06f, 0.12f, 0.92f);
            var sdw = body.AddComponent<Shadow>();
            sdw.effectDistance = new Vector2(0, -5); sdw.effectColor = new Color(0, 0, 0, 0.5f);

            // ── Inner highlight strip (subtle top edge) ──────────────────────
            var hi = new GameObject("Highlight", typeof(RectTransform));
            hi.transform.SetParent(card.transform, false);
            var hiRt = hi.GetComponent<RectTransform>();
            hiRt.anchorMin = new Vector2(0, 1); hiRt.anchorMax = new Vector2(1, 1);
            hiRt.pivot = new Vector2(0.5f, 1); hiRt.sizeDelta = new Vector2(0, 2);
            hiRt.offsetMin = new Vector2(6, -2); hiRt.offsetMax = new Vector2(-6, 0);
            hi.AddComponent<Image>().color = new Color(1, 1, 1, 0.12f);

            // ── Avatar circle ────────────────────────────────────────────────
            var av = new GameObject("Avatar", typeof(RectTransform));
            av.transform.SetParent(card.transform, false);
            var avRt = av.GetComponent<RectTransform>();
            avRt.anchorMin = avRt.anchorMax = new Vector2(0, 0.5f);
            avRt.pivot = new Vector2(0.5f, 0.5f);
            avRt.anchoredPosition = new Vector2(36, 0);
            avRt.sizeDelta = new Vector2(58, 58);
            // Outer ring
            var avRingImg = av.AddComponent<Image>(); avRingImg.sprite = knob;
            avRingImg.color = new Color(pc[i].r, pc[i].g, pc[i].b, 1f);
            av.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            // Inner fill (slightly smaller, darker shade of color)
            var avInner = new GameObject("Fill", typeof(RectTransform));
            avInner.transform.SetParent(av.transform, false);
            var avInRt = avInner.GetComponent<RectTransform>();
            avInRt.anchorMin = avInRt.anchorMax = new Vector2(0.5f, 0.5f);
            avInRt.pivot = new Vector2(0.5f, 0.5f);
            avInRt.sizeDelta = new Vector2(44, 44);
            var avInImg = avInner.AddComponent<Image>(); avInImg.sprite = knob;
            avInImg.color = new Color(pc[i].r * 0.55f, pc[i].g * 0.55f, pc[i].b * 0.55f, 1f);

            // ── Player name label ────────────────────────────────────────────
            var lbl = new GameObject("NameLabel", typeof(RectTransform));
            lbl.transform.SetParent(card.transform, false);
            var lblRt = lbl.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0, 0); lblRt.anchorMax = new Vector2(1, 1);
            lblRt.offsetMin = new Vector2(72, 0); lblRt.offsetMax = new Vector2(-6, 0);
            var lblT = lbl.AddComponent<TMPro.TextMeshProUGUI>();
            lblT.text = "Player " + (i + 1);
            lblT.fontSize = 36;
            lblT.fontStyle = TMPro.FontStyles.Bold;
            lblT.color = Color.white;
            lblT.alignment = TMPro.TextAlignmentOptions.Left;
            lbl.AddComponent<Shadow>().effectDistance = new Vector2(1, -1);

            newLabels[i] = lblT;

            // ── Wire to GameManager.profilePanels ────────────────────────────
            if (gm != null)
            {
                if (gm.profilePanels != null && i < gm.profilePanels.Length)
                    gm.profilePanels[i] = bodyImg;
            }

            EditorUtility.SetDirty(card);
        }

        // Wire labels into GameManager
        if (gm != null)
        {
            gm.profileNameLabels = newLabels;
            EditorUtility.SetDirty(gm);
        }

        Debug.Log("✅ Player profiles redesigned (premium glass+avatar)! Labels wired to GameManager.");
    }

    // [MenuItem("Ludo/Safe - Update Game Background Only")]
    public static void UpdateGameBgOnly()
    {
        var bgArt = TryLoadSprite("Assets/Art/bgb-img.png");
        var ludoCan = GameObject.Find("LudoCanvas");
        if (ludoCan == null) { Debug.LogError("LudoCanvas not found!"); return; }

        var bgLayer = ludoCan.transform.Find("BGLayer");
        if (bgLayer == null) bgLayer = MakeRT("BGLayer", ludoCan.transform).transform;

        var bgGO = bgLayer.Find("BG");
        if (bgGO == null) bgGO = MakeRT("BG", bgLayer).transform;

        // Stretch to fill
        Stretch(bgGO.GetComponent<RectTransform>());
        bgLayer.SetAsFirstSibling();

        var img = bgGO.GetComponent<Image>() ?? bgGO.gameObject.AddComponent<Image>();
        img.sprite = bgArt;

        // Remove old, add correct ARF
        var oldArf = bgGO.GetComponent<AspectRatioFitter>();
        if (oldArf) Object.DestroyImmediate(oldArf);
        var arf = bgGO.gameObject.AddComponent<AspectRatioFitter>();
        arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (bgArt != null) arf.aspectRatio = (float)bgArt.texture.width / bgArt.texture.height;

        Debug.Log("✅ Game background updated to bgb-img (EnvelopeParent) safely!");
    }

    // [MenuItem("Ludo/Safe - Update Menu Background Only")]
    public static void UpdateMenuBgOnly()
    {
        var menuArt = TryLoadSprite("Assets/Art/menu-bg.png");
        var menuCan = GameObject.Find("MenuCanvas");
        if (menuCan == null) { Debug.LogError("MenuCanvas not found!"); return; }

        var menuRoot = menuCan.transform.Find("MenuRoot");
        if (menuRoot == null) { Debug.LogError("MenuRoot not found!"); return; }

        var bgLayer = menuRoot.Find("BGLayer");
        if (bgLayer == null) bgLayer = MakeRT("BGLayer", menuRoot).transform;

        var bgGO = bgLayer.Find("BG");
        if (bgGO == null) bgGO = MakeRT("BG", bgLayer).transform;

        Stretch(bgGO.GetComponent<RectTransform>());
        bgLayer.SetAsFirstSibling();

        var img = bgGO.GetComponent<Image>() ?? bgGO.gameObject.AddComponent<Image>();
        img.sprite = menuArt;

        var oldArf = bgGO.GetComponent<AspectRatioFitter>();
        if (oldArf) Object.DestroyImmediate(oldArf);
        var arf = bgGO.gameObject.AddComponent<AspectRatioFitter>();
        arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (menuArt != null) arf.aspectRatio = (float)menuArt.texture.width / menuArt.texture.height;

        Debug.Log("✅ Menu background updated (EnvelopeParent) safely!");
    }

    // [MenuItem("Ludo/Add Zooming Backgrounds (Safe)")]
    public static void AddZoomingBackgroundsOnly()
    {
        var menuArt = TryLoadSprite("Assets/Art/menu-bg.png");
        var boardBgArt = TryLoadSprite("Assets/Art/bgb-img.png");

        // 1. Menu Canvas
        var menuCan = GameObject.Find("MenuCanvas");
        if (menuCan != null && menuArt != null)
        {
            var menuRoot = menuCan.transform.Find("MenuRoot");
            if (menuRoot != null) {
                var oldBg = menuRoot.Find("BGLayer"); if (oldBg) DestroyImmediate(oldBg.gameObject);
                
                var bgLayer = MakeRT("BGLayer", menuRoot); bgLayer.transform.SetAsFirstSibling();
                Stretch(bgLayer.GetComponent<RectTransform>());
                
                var bgImg = bgLayer.AddComponent<Image>(); bgImg.sprite = menuArt;
                var arf = bgLayer.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = (float)menuArt.texture.width / menuArt.texture.height;
            }
        }

        // 2. Ludo (Game) Canvas
        var ludoCan = GameObject.Find("LudoCanvas");
        if (ludoCan != null && boardBgArt != null)
        {
            var board = ludoCan.transform.Find("Board");
            if (board != null) {
                var oldBg = ludoCan.transform.Find("BGLayer"); if (oldBg) DestroyImmediate(oldBg.gameObject);
                
                var bgLayer = MakeRT("BGLayer", ludoCan.transform);
                // Move it behind the Board
                bgLayer.transform.SetSiblingIndex(board.GetSiblingIndex());
                Stretch(bgLayer.GetComponent<RectTransform>());
                
                var bgImg = bgLayer.AddComponent<Image>(); bgImg.sprite = boardBgArt;
                var arf = bgLayer.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = (float)boardBgArt.texture.width / boardBgArt.texture.height;
            }
        }

        Debug.Log("✅ Added zooming backgrounds (Envelope Parent) safely to both Menus!");
    }

    // [MenuItem("Ludo/Apply 3D Dice (Safe)")]
    public static void Apply3DDiceOnly()
    {
        var diceArts = new Sprite[6];
        for (int i = 0; i < 6; i++) diceArts[i] = TryLoadSprite($"Assets/Art/dice_{i+1}.png");

        var allDice = Resources.FindObjectsOfTypeAll<DiceController>();
        int count = 0;
        foreach (var dc in allDice)
        {
            // Ignore prefabs, only touch scene objects
            if (dc.gameObject.scene.rootCount == 0) continue;

            // Remove old procedural 3D elements
            var h = dc.transform.Find("Highlight"); if (h) DestroyImmediate(h.gameObject);
            var ss = dc.transform.Find("ShadeSide"); if (ss) DestroyImmediate(ss.gameObject);
            var sh = dc.transform.Find("Shade"); if (sh) DestroyImmediate(sh.gameObject);
            for (int i = 0; i < 7; i++) {
                var dot = dc.transform.Find("D" + i); if (dot) DestroyImmediate(dot.gameObject);
            }

            // Setup new Image properly
            var img = dc.GetComponent<Image>();
            if (img) {
                img.sprite = diceArts[5];
                img.color = Color.white;
                img.preserveAspect = true;
                // remove the sliced type if it was sliced
                img.type = Image.Type.Simple; 
            }

            dc.diceFaces = diceArts;
            count++;
        }

        Debug.Log($"✅ Successfully upgraded {count} Dice to true 3D Sprites!");
    }

    static float CELL = 70f;
    // Safe area top padding (phone notch ~ 80px in 1920 reference)
    const float NOTCH_PAD = 90f;
    static Sprite knob, uiSpr, boardArt, menuArt, gameBgArt;
    static Sprite[] diceArts;

    static void SetupGame()
    {
        knob   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        uiSpr  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        boardArt = TryLoadSprite("Assets/Art/ludo-board.jpg");
        menuArt  = TryLoadSprite("Assets/Art/menu-bg.png");
        gameBgArt = TryLoadSprite("Assets/Art/bgb-img.png");
        
        diceArts = new Sprite[6];
        for (int i = 0; i < 6; i++) diceArts[i] = TryLoadSprite($"Assets/Art/dice_{i+1}.png");

        // --- Clean scene ---
        Destroy("LudoCanvas"); Destroy("MenuCanvas"); Destroy("GameManager"); Destroy("EventSystem");

        // --- GameManager ---
        var gm = new GameObject("GameManager").AddComponent<GameManager>();

        // --- EventSystem ---
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        // ═══════════════════════════════════════════════════
        //  BOARD CANVAS
        // ═══════════════════════════════════════════════════
        var canGO = MakeCanvas("LudoCanvas", 0); canGO.SetActive(false);

        // --- Game Background ---
        var gBgLayer = MakeRT("BGLayer", canGO.transform); Stretch(gBgLayer.GetComponent<RectTransform>());
        gBgLayer.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f); // solid dark underlay
        
        var gBg = MakeRT("BG", gBgLayer.transform); Stretch(gBg.GetComponent<RectTransform>());
        var gBgImg = gBg.AddComponent<Image>();
        gBgImg.sprite = gameBgArt;
        
        var garf = gBg.AddComponent<AspectRatioFitter>();
        garf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (gameBgArt != null && gameBgArt.texture != null)
            garf.aspectRatio = (float)gameBgArt.texture.width / gameBgArt.texture.height;

        // Board (centered, board rises up a bit to leave HUD room)
        var boardGO = MakeRT("Board", canGO.transform);
        var brd = boardGO.GetComponent<RectTransform>();
        brd.anchorMin = brd.anchorMax = brd.pivot = new Vector2(0.5f, 0.5f);
        brd.sizeDelta = new Vector2(15 * CELL, 15 * CELL);
        brd.anchoredPosition = new Vector2(0, 80); // shift board up a bit
        boardGO.AddComponent<Image>().sprite = boardArt;

        // Tiles
        var tiles = new GameObject[15, 15];
        for (int x = 0; x < 15; x++) for (int y = 0; y < 15; y++)
        {
            var tile = MakeRT($"T{x}_{y}", boardGO.transform);
            var rt   = tile.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x * CELL + CELL * 0.5f, -(y * CELL + CELL * 0.5f));
            rt.sizeDelta = new Vector2(CELL, CELL);
            tiles[x, y] = tile;
        }

        gm.redMovementBlocks    = BuildRedPath(tiles);
        gm.greenMovementBlocks  = BuildGreenPath(tiles);
        gm.yellowMovementBlocks = BuildYellowPath(tiles);
        gm.blueMovementBlocks   = BuildBluePath(tiles);

        // Tokens
        var tokenRoot = MakeRT("Tokens", boardGO.transform);
        Stretch(tokenRoot.GetComponent<RectTransform>());

        Color[] pc = { Red(), Green(), Yellow(), Blue() };
        int[,] bx  = { {2,4,2,4},{11,13,11,13},{11,13,11,13},{2,4,2,4} };
        int[,] by  = { {2,2,4,4},{2,2,4,4},{11,11,13,13},{11,11,13,13} };

        for (int p = 0; p < 4; p++) for (int t = 0; t < 4; t++)
        {
            var tok = MakeRT($"Tok_{p}_{t}", tokenRoot.transform);
            var trt = tok.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0, 1);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(bx[p, t] * CELL, -(by[p, t] * CELL));
            trt.sizeDelta = new Vector2(CELL * 1.55f, CELL * 1.55f);
            tok.AddComponent<Image>().sprite = knob; tok.GetComponent<Image>().color = Color.white;
            tok.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
            var inner = new GameObject("C", typeof(RectTransform));
            inner.transform.SetParent(tok.transform, false);
            inner.AddComponent<Image>().sprite = knob; inner.GetComponent<Image>().color = pc[p];
            inner.GetComponent<RectTransform>().sizeDelta = new Vector2(CELL * 0.62f, CELL * 0.62f);
            var tc = tok.AddComponent<TokenController>(); tc.PlayerId = p; tc.TokenId = t;
            AssignToken(gm, p, t, tok);
        }

        // ── Home Base Blink Overlays (sit on top of the board, one per player) ──
        // boardGO uses anchor (0,1) for children. Cell = 70. 6-cell home = 420px.
        // Centers in boardGO local space: Red=(210,-210), Green=(840,-210), Yellow=(840,-840), Blue=(210,-840)
        gm.homeBaseOverlays = new Image[4];
        (Vector2 pos, Color col)[] bases = {
            (new Vector2(210, -210), pc[0]),   // P1 Red
            (new Vector2(840, -210), pc[1]),   // P2 Green
            (new Vector2(840, -840), pc[2]),   // P3 Yellow
            (new Vector2(210, -840), pc[3]),   // P4 Blue
        };
        for (int i = 0; i < 4; i++) {
            var ov = MakeRT($"HomeOverlay_{i}", boardGO.transform);
            var ovR = ov.GetComponent<RectTransform>();
            ovR.anchorMin = ovR.anchorMax = new Vector2(0, 1);
            ovR.pivot = new Vector2(0.5f, 0.5f);
            ovR.anchoredPosition = bases[i].pos;
            ovR.sizeDelta = new Vector2(420, 420);
            var ovI = ov.AddComponent<Image>();
            ovI.raycastTarget = false;
            ovI.color = new Color(bases[i].col.r, bases[i].col.g, bases[i].col.b, 0); // start invisible
            gm.homeBaseOverlays[i] = ovI;
        }

        // ── Player Panels & 3D Dice ──
        gm.profilePanels = new Image[4];
        gm.diceControllers = new DiceController[4];

        // ── Player Panels & 3D Dice ──────────────────────────────────────────
        // Canvas ref: 1080×1920. Board: 1050px wide centred at (0,80).
        // Horizontal space is almost nil, so Profile+Dice live above/below the board.
        // Left  side (P1 Red, P4 Blue) :  Profile | gap | DiceContainer
        //   Profile centre X = -370,  DiceContainer centre X = -155
        // Right side (P2 Green, P3 Yellow): DiceContainer | gap | Profile
        //   DiceContainer centre X = +155, Profile centre X = +370
        // Top  Y = 760  (board top  ≈ +605, margin ≈155px)
        // Bottom Y = -575 (board bottom ≈ -445, margin ≈130px)
        // DiceContainer is a wrapper that parents both DiceSlot + Dice;
        //   hiding the container automatically hides both.

        // Red (P1) — top-left: Profile | DiceContainer
        CreateProfile(canGO.transform, "P1", pc[0], new Vector2(-370, 760), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), out gm.profilePanels[0]);
        { var c = MakeDiceContainer(canGO.transform, "DC1", new Vector2(-155, 760)); MakeDiceSlot(c, "Slot", pc[0]); Make3DDice(c, "Dice1", out gm.diceControllers[0]); }

        // Green (P2) — top-right: DiceContainer | Profile
        { var c = MakeDiceContainer(canGO.transform, "DC2", new Vector2(155, 760));  MakeDiceSlot(c, "Slot", pc[1]); Make3DDice(c, "Dice2", out gm.diceControllers[1]); }
        CreateProfile(canGO.transform, "P2", pc[1], new Vector2(370, 760),  new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), out gm.profilePanels[1]);

        // Yellow (P3) — bottom-right: DiceContainer | Profile
        { var c = MakeDiceContainer(canGO.transform, "DC3", new Vector2(155, -575)); MakeDiceSlot(c, "Slot", pc[2]); Make3DDice(c, "Dice3", out gm.diceControllers[2]); }
        CreateProfile(canGO.transform, "P3", pc[2], new Vector2(370, -575), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), out gm.profilePanels[2]);

        // Blue (P4) — bottom-left: Profile | DiceContainer
        CreateProfile(canGO.transform, "P4", pc[3], new Vector2(-370, -575), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), out gm.profilePanels[3]);
        { var c = MakeDiceContainer(canGO.transform, "DC4", new Vector2(-155, -575)); MakeDiceSlot(c, "Slot", pc[3]); Make3DDice(c, "Dice4", out gm.diceControllers[3]); }

        // HUD overlay (invisible roll button covers full screen for tap-to-roll)
        var hud = MakeRT("HUD", canGO.transform); Stretch(hud.GetComponent<RectTransform>());

        var rb = new GameObject("Roll", typeof(RectTransform)); rb.transform.SetParent(hud.transform, false);
        Stretch(rb.GetComponent<RectTransform>()); rb.AddComponent<Image>().color = Color.clear;
        gm.fullScreenRollButton = rb.AddComponent<Button>();

        // ═══════════════════════════════════════════════════
        //  MENU CANVAS
        // ═══════════════════════════════════════════════════
        var menuCanGO = MakeCanvas("MenuCanvas", 10);
        var mmm = menuCanGO.AddComponent<MainMenuManager>();
        mmm.menuCanvas = menuCanGO; mmm.gameCanvas = canGO;

        var menuRoot = MakeRT("MenuRoot", menuCanGO.transform); Stretch(menuRoot.GetComponent<RectTransform>());
        mmm.menuRoot = menuRoot;

        var mBgLayer = MakeRT("BGLayer", menuRoot.transform); Stretch(mBgLayer.GetComponent<RectTransform>());
        mBgLayer.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f); // solid dark underlay

        var mBg = MakeRT("BG", mBgLayer.transform); Stretch(mBg.GetComponent<RectTransform>());
        var mBgImg = mBg.AddComponent<Image>();
        mBgImg.sprite = menuArt;
        
        var marf = mBg.AddComponent<AspectRatioFitter>();
        marf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (menuArt != null && menuArt.texture != null)
            marf.aspectRatio = (float)menuArt.texture.width / menuArt.texture.height;

        var title = MakeRT("Title", menuRoot.transform);
        var titR = title.GetComponent<RectTransform>();
        titR.anchorMin = titR.anchorMax = new Vector2(0.5f, 1);
        titR.anchoredPosition = new Vector2(0, -(NOTCH_PAD + 250)); titR.sizeDelta = new Vector2(1000, 260);
        var titT = title.AddComponent<TextMeshProUGUI>();
        titT.text = "LUDO PREMIUM"; titT.fontSize = 120; titT.alignment = TextAlignmentOptions.Center;
        titT.fontStyle = FontStyles.Bold; titT.color = new Color(1, 0.84f, 0);
        title.AddComponent<Shadow>().effectDistance = new Vector2(6, -6);

        // --- Mode Select Panel (New Landing Page) ---
        var pMode = MakeRT("Panel_ModeSelect", menuRoot.transform);
        var pMR = pMode.GetComponent<RectTransform>();
        pMR.anchorMin = pMR.anchorMax = pMR.pivot = new Vector2(0.5f, 0.5f);
        pMR.anchoredPosition = new Vector2(0, -50);
        mmm.panelModeSelect = pMode;

        mmm.btnVsComp = MakeGoldBtn("Btn_VsComp", pMode.transform, "VS COMPUTER", new Vector2(0, 120));
        mmm.btnPassPlay = MakeGoldBtn("Btn_PassPlay", pMode.transform, "PASS 'N PLAY", new Vector2(0, -60));
        mmm.btnMultiplayer = MakeGoldBtn("Btn_Multi", pMode.transform, "MULTIPLAYER (Soon)", new Vector2(0, -240));
        // Gray out multiplayer
        mmm.btnMultiplayer.interactable = false;
        mmm.btnMultiplayer.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        mmm.btnMultiplayer.transform.Find("Text").GetComponent<TextMeshProUGUI>().color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        mmm.btnMultiplayer.transform.Find("Rim").GetComponent<Image>().color = new Color(0.3f, 0.3f, 0.3f, 0.8f);

        // --- Vs Computer Color Select Panel ---
        var pComp = MakeRT("Panel_VsCompColor", menuRoot.transform);
        pComp.GetComponent<RectTransform>().anchorMin = pComp.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        pComp.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -50);
        mmm.panelVsCompColor = pComp;

        var txtComp = MakeRT("Txt", pComp.transform);
        txtComp.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240);
        txtComp.GetComponent<RectTransform>().sizeDelta = new Vector2(800, 100);
        var tComp = txtComp.AddComponent<TextMeshProUGUI>(); tComp.text = "CHOOSE YOUR COLOR";
        tComp.fontSize = 50; tComp.alignment = TextAlignmentOptions.Center; tComp.fontStyle = FontStyles.Bold; tComp.color = Color.white;

        // Big color squares for picking color
        mmm.btnCompRed    = MakePawnSquareBtn("Btn_C_R", pComp.transform, new Vector2(-160,  60),  pc[0]);
        mmm.btnCompGreen  = MakePawnSquareBtn("Btn_C_G", pComp.transform, new Vector2( 160,  60),  pc[1]);
        mmm.btnCompYellow = MakePawnSquareBtn("Btn_C_Y", pComp.transform, new Vector2(-160, -280), pc[2]);
        mmm.btnCompBlue   = MakePawnSquareBtn("Btn_C_B", pComp.transform, new Vector2( 160, -280), pc[3]);
        
        mmm.btnBackFromCompColor = MakeGoldBtn("Btn_BackComp", pComp.transform, "← BACK", new Vector2(0, -480));
        mmm.btnBackFromCompColor.GetComponent<RectTransform>().sizeDelta = new Vector2(680, 100);

        // --- Player Count Panel (Pass N Play) ---
        var pCount = MakeRT("Panel_Count", menuRoot.transform);
        var pCR = pCount.GetComponent<RectTransform>();
        pCR.anchorMin = pCR.anchorMax = pCR.pivot = new Vector2(0.5f, 0.5f);
        pCR.anchoredPosition = new Vector2(0, -50);
        mmm.panelPlayerCount = pCount;

        mmm.btn2P = MakeGoldBtn("Btn_2P", pCount.transform, "2 PLAYERS", new Vector2(0, 120));
        mmm.btn3P = MakeGoldBtn("Btn_3P", pCount.transform, "3 PLAYERS", new Vector2(0, -60));
        mmm.btn4P = MakeGoldBtn("Btn_4P", pCount.transform, "4 PLAYERS", new Vector2(0, -240));

        // --- 2P Panel ---
        var p2P = MakeRT("Panel_2P", menuRoot.transform);
        p2P.GetComponent<RectTransform>().anchorMin = p2P.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        p2P.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -50);
        mmm.panel2PlayerOptions = p2P;
        mmm.btnRedVsYellow = MakeVersusBtn("Btn_RY", p2P.transform, "VS", new Vector2(0, 120), pc[0], pc[2]);
        mmm.btnGreenVsBlue = MakeVersusBtn("Btn_GB", p2P.transform, "VS", new Vector2(0, -80), pc[1], pc[3]);
        mmm.btnBackFrom2P  = MakeGoldBtn("Btn_Back2P", p2P.transform, "← BACK", new Vector2(0, -320));

        // --- 3P Panel ---
        var p3P = MakeRT("Panel_3P", menuRoot.transform);
        p3P.GetComponent<RectTransform>().anchorMin = p3P.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        p3P.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -50);
        mmm.panel3PlayerOptions = p3P;

        var txt3 = MakeRT("Txt", p3P.transform);
        txt3.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240);
        txt3.GetComponent<RectTransform>().sizeDelta = new Vector2(800, 100);
        var t3 = txt3.AddComponent<TextMeshProUGUI>(); t3.text = "SELECT ANY 3 COLORS";
        t3.fontSize = 50; t3.alignment = TextAlignmentOptions.Center; t3.fontStyle = FontStyles.Bold; t3.color = Color.white;

        mmm.toggleRed    = MakeToggle("Tog_R", p3P.transform, "", new Vector2(-180,  60), pc[0]);
        mmm.toggleGreen  = MakeToggle("Tog_G", p3P.transform, "", new Vector2( 180,  60), pc[1]);
        mmm.toggleYellow = MakeToggle("Tog_Y", p3P.transform, "", new Vector2(-180, -200), pc[2]);
        mmm.toggleBlue   = MakeToggle("Tog_B", p3P.transform, "", new Vector2( 180, -200), pc[3]);
        mmm.btnStart3Player = MakeGoldBtn("Btn_Start3", p3P.transform, "START GAME ▶", new Vector2(0, -400));
        mmm.btnBackFrom3P   = MakeGoldBtn("Btn_Back3P", p3P.transform, "← BACK",       new Vector2(0, -560));

        pComp.SetActive(false); pCount.SetActive(false); p2P.SetActive(false); p3P.SetActive(false);

        // ── Quit Button → TOP RIGHT, notch-safe ──
        var qBtn = MakeRT("Btn_Quit", menuCanGO.transform);
        var qBR = qBtn.GetComponent<RectTransform>();
        qBR.anchorMin = qBR.anchorMax = new Vector2(1, 1);
        qBR.pivot = new Vector2(1, 1);
        qBR.anchoredPosition = new Vector2(-30, -NOTCH_PAD);
        qBR.sizeDelta = new Vector2(100, 100);
        qBtn.AddComponent<Image>().sprite = knob; qBtn.GetComponent<Image>().color = new Color(0.85f, 0.15f, 0.15f);
        qBtn.AddComponent<Shadow>().effectDistance = new Vector2(4, -4);
        var qT = MakeRT("X", qBtn.transform); Stretch(qT.GetComponent<RectTransform>());
        var qTC = qT.AddComponent<TextMeshProUGUI>(); qTC.text = "✕"; qTC.color = Color.white;
        qTC.fontSize = 58; qTC.alignment = TextAlignmentOptions.Center;
        mmm.btnQuitTopLeft = qBtn.AddComponent<Button>();

        // ── Quit Popup ──
        var qPop = MakeRT("QuitPopup", menuCanGO.transform); Stretch(qPop.GetComponent<RectTransform>());
        var fade = MakeRT("Fade", qPop.transform); Stretch(fade.GetComponent<RectTransform>());
        fade.AddComponent<Image>().color = new Color(0, 0, 0, 0.82f);

        var panel = MakeRT("Panel", qPop.transform);
        var pR = panel.GetComponent<RectTransform>(); pR.anchoredPosition = Vector2.zero; pR.sizeDelta = new Vector2(820, 420);
        panel.AddComponent<Image>().sprite = uiSpr; panel.GetComponent<Image>().type = Image.Type.Sliced;
        panel.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.22f, 0.96f);
        var rim = MakeRT("Rim", panel.transform); Stretch(rim.GetComponent<RectTransform>());
        var rimI = rim.AddComponent<Image>(); rimI.sprite = uiSpr; rimI.type = Image.Type.Sliced;
        rimI.color = new Color(1, 0.84f, 0, 0.45f);

        var pTxt = MakeRT("Prompt", panel.transform);
        pTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
        pTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(700, 110);
        var ptT = pTxt.AddComponent<TextMeshProUGUI>(); ptT.text = "Return to Main Menu?";
        ptT.fontSize = 58; ptT.alignment = TextAlignmentOptions.Center; ptT.fontStyle = FontStyles.Bold; ptT.color = Color.white;

        mmm.btnQuitYes = MakeColorBtn("Btn_Yes", panel.transform, "YES", new Vector2(-185, -80), new Color(0.85f, 0.15f, 0.15f));
        mmm.btnQuitNo  = MakeColorBtn("Btn_No",  panel.transform, "NO",  new Vector2( 185, -80), new Color(0.4f, 0.4f, 0.5f));
        mmm.btnQuitYes.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 115);
        mmm.btnQuitNo.GetComponent<RectTransform>().sizeDelta  = new Vector2(320, 115);

        mmm.popupQuit = qPop; qPop.SetActive(false);

        Debug.Log("✅ Ludo v5 HUD Setup Complete!");
    }

    // Build a gold-bordered dark button
    static Button MakeGoldBtn(string n, Transform p, string text, Vector2 pos)
    {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(680, 128);
        var bg = g.AddComponent<Image>(); bg.sprite = uiSpr; bg.type = Image.Type.Sliced; bg.color = new Color(0.08f, 0.12f, 0.2f);
        g.AddComponent<Shadow>().effectDistance = new Vector2(0, -6); g.GetComponent<Shadow>().effectColor = new Color(0,0,0,0.5f);
        
        var rim = MakeRT("Rim", g.transform); var rimR = rim.GetComponent<RectTransform>(); Stretch(rimR);
        rimR.offsetMin = new Vector2(-4, -4); rimR.offsetMax = new Vector2(4, 4);
        rim.AddComponent<Image>().sprite = uiSpr; rim.GetComponent<Image>().type = Image.Type.Sliced; rim.GetComponent<Image>().color = new Color(1, 0.84f, 0);
        rim.transform.SetAsFirstSibling();
        
        var t = MakeRT("Text", g.transform); Stretch(t.GetComponent<RectTransform>());
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = text; txt.fontSize = 52;
        txt.alignment = TextAlignmentOptions.Center; txt.fontStyle = FontStyles.Bold; txt.color = new Color(1, 0.92f, 0.5f);
        t.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
        return g.AddComponent<Button>();
    }

    static Button MakeColorBtn(string n, Transform p, string text, Vector2 pos, Color c)
    {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(680, 128);
        var bg = g.AddComponent<Image>(); bg.sprite = uiSpr; bg.type = Image.Type.Sliced; bg.color = c * 0.7f;
        g.AddComponent<Shadow>().effectDistance = new Vector2(0, -6); g.GetComponent<Shadow>().effectColor = new Color(0,0,0,0.5f);
        
        var rim = MakeRT("Rim", g.transform); Stretch(rim.GetComponent<RectTransform>());
        rim.GetComponent<RectTransform>().offsetMin = new Vector2(-4, -4); rim.GetComponent<RectTransform>().offsetMax = new Vector2(4, 4);
        rim.AddComponent<Image>().sprite = uiSpr; rim.GetComponent<Image>().type = Image.Type.Sliced; rim.GetComponent<Image>().color = c;
        rim.transform.SetAsFirstSibling();
        
        var t = MakeRT("Text", g.transform); Stretch(t.GetComponent<RectTransform>());
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = text; txt.fontSize = 52;
        txt.alignment = TextAlignmentOptions.Center; txt.fontStyle = FontStyles.Bold; txt.color = Color.white;
        t.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
        return g.AddComponent<Button>();
    }

    // For the Vs Computer panel
    static Button MakePawnSquareBtn(string n, Transform p, Vector2 pos, Color c)
    {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(250, 250);
        var bg = g.AddComponent<Image>(); bg.sprite = uiSpr; bg.type = Image.Type.Sliced; bg.color = new Color(0.08f, 0.12f, 0.22f, 0.8f);
        
        Color dark = new Color(c.r*0.32f, c.g*0.32f, c.b*0.32f, 1f);
        Color mid  = new Color(c.r*0.75f, c.g*0.75f, c.b*0.75f, 1f);
        MakePawnLayer(g.transform, "Shadow", knob, new Vector2(0, -12), new Vector2(170, 50), new Color(0,0,0,0.5f));
        MakePawnLayer(g.transform, "BaseRing", knob, new Vector2(0, -5), new Vector2(160, 160), dark);
        MakePawnLayer(g.transform, "Dome", knob, new Vector2(0, 5), new Vector2(140, 140), c);
        MakePawnLayer(g.transform, "HiInner", knob, new Vector2(-10, 15), new Vector2(90, 90), mid);
        MakePawnLayer(g.transform, "Glint", knob, new Vector2(-22, 28), new Vector2(40, 40), new Color(1,1,1,0.8f));

        return g.AddComponent<Button>();
    }

    // For the 2P Matchup panel (e.g., Red vs Yellow)
    static Button MakeVersusBtn(string n, Transform p, string text, Vector2 pos, Color c1, Color c2)
    {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(680, 180);
        var bg = g.AddComponent<Image>(); bg.sprite = uiSpr; bg.type = Image.Type.Sliced; bg.color = new Color(0.08f, 0.12f, 0.2f, 0.95f);
        g.AddComponent<Shadow>().effectDistance = new Vector2(0, -6); g.GetComponent<Shadow>().effectColor = new Color(0,0,0,0.5f);
        
        // Left pawn (c1)
        var left = MakeRT("LeftPawn", g.transform); left.GetComponent<RectTransform>().anchoredPosition = new Vector2(-200, 0);
        Color d1 = new Color(c1.r*0.32f, c1.g*0.32f, c1.b*0.32f, 1f); Color m1 = new Color(c1.r*0.75f, c1.g*0.75f, c1.b*0.75f, 1f);
        MakePawnLayer(left.transform, "Shadow", knob, new Vector2(0, -8), new Vector2(120, 35), new Color(0,0,0,0.5f));
        MakePawnLayer(left.transform, "Base", knob, new Vector2(0,-3), new Vector2(110,110), d1);
        MakePawnLayer(left.transform, "Dome", knob, new Vector2(0,3), new Vector2(95,95), c1);
        MakePawnLayer(left.transform, "Hi", knob, new Vector2(-8,10), new Vector2(60,60), m1);
        MakePawnLayer(left.transform, "Glint", knob, new Vector2(-15,20), new Vector2(25,25), Color.white);

        // Right pawn (c2)
        var right = MakeRT("RightPawn", g.transform); right.GetComponent<RectTransform>().anchoredPosition = new Vector2(200, 0);
        Color d2 = new Color(c2.r*0.32f, c2.g*0.32f, c2.b*0.32f, 1f); Color m2 = new Color(c2.r*0.75f, c2.g*0.75f, c2.b*0.75f, 1f);
        MakePawnLayer(right.transform, "Shadow", knob, new Vector2(0, -8), new Vector2(120, 35), new Color(0,0,0,0.5f));
        MakePawnLayer(right.transform, "Base", knob, new Vector2(0,-3), new Vector2(110,110), d2);
        MakePawnLayer(right.transform, "Dome", knob, new Vector2(0,3), new Vector2(95,95), c2);
        MakePawnLayer(right.transform, "Hi", knob, new Vector2(-8,10), new Vector2(60,60), m2);
        MakePawnLayer(right.transform, "Glint", knob, new Vector2(-15,20), new Vector2(25,25), Color.white);

        // VS Text
        var t = MakeRT("Text", g.transform); Stretch(t.GetComponent<RectTransform>());
        var txt = t.AddComponent<TextMeshProUGUI>(); txt.text = text; txt.fontSize = 80;
        txt.alignment = TextAlignmentOptions.Center; txt.fontStyle = FontStyles.Bold; txt.color = new Color(1, 0.84f, 0);
        t.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
        
        return g.AddComponent<Button>();
    }

    static Toggle MakeToggle(string n, Transform p, string text, Vector2 pos, Color c)
    {
        var g = MakeRT(n, p); var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = new Vector2(230, 230);
        g.AddComponent<Image>().sprite = uiSpr; g.GetComponent<Image>().type = Image.Type.Sliced; g.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.22f, 0.8f);
        var tog = g.AddComponent<Toggle>();
        
        // 3D Pawn visual inside button
        Color dark = new Color(c.r*0.32f, c.g*0.32f, c.b*0.32f, 1f);
        Color mid  = new Color(c.r*0.75f, c.g*0.75f, c.b*0.75f, 1f);
        MakePawnLayer(g.transform, "Shadow", knob, new Vector2(0, -12), new Vector2(160, 50), new Color(0,0,0,0.5f));
        MakePawnLayer(g.transform, "BaseRing", knob, new Vector2(0, -5), new Vector2(150, 150), dark);
        MakePawnLayer(g.transform, "Dome", knob, new Vector2(0, 5), new Vector2(130, 130), c);
        MakePawnLayer(g.transform, "HiInner", knob, new Vector2(-10, 15), new Vector2(85, 85), mid);
        MakePawnLayer(g.transform, "Glint", knob, new Vector2(-22, 28), new Vector2(35, 35), new Color(1,1,1,0.8f));

        // Green Selection Dot
        var ck = MakeRT("CheckBG", g.transform); var ckR = ck.GetComponent<RectTransform>();
        ckR.anchorMin = ckR.anchorMax = ckR.pivot = new Vector2(1, 1); ckR.anchoredPosition = new Vector2(20, 20); ckR.sizeDelta = new Vector2(65, 65);
        ck.AddComponent<Image>().sprite = knob; ck.GetComponent<Image>().color = new Color(0, 0, 0, 0.7f);
        
        var ckFill = MakeRT("CheckFill", ck.transform); Stretch(ckFill.GetComponent<RectTransform>());
        ckFill.GetComponent<RectTransform>().offsetMin = new Vector2(8,8); ckFill.GetComponent<RectTransform>().offsetMax = new Vector2(-8,-8);
        var cImg = ckFill.AddComponent<Image>(); cImg.sprite = knob; cImg.color = new Color(0.1f, 0.9f, 0.25f); // Bright Green dot
        tog.graphic = cImg;
        return tog;
    }

    // Player panel near their base: small, named P1/P2/P3/P4
    static void CreateProfile(Transform parent, string label, Color c, Vector2 pos, Vector2 anchor, Vector2 pivot, out Image panel)
    {
        var g = MakeRT(label + "_HUD", parent); var r = g.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
        r.anchoredPosition = pos; r.sizeDelta = new Vector2(190, 85);
        g.AddComponent<Image>().sprite = uiSpr; g.GetComponent<Image>().type = Image.Type.Sliced;
        g.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f); // dark glass
        panel = g.GetComponent<Image>();

        // Color dot
        var dot = MakeRT("Dot", g.transform); var dotR = dot.GetComponent<RectTransform>();
        dotR.anchorMin = dotR.anchorMax = dotR.pivot = new Vector2(0, 0.5f);
        dotR.anchoredPosition = new Vector2(20, 0); dotR.sizeDelta = new Vector2(52, 52);
        dot.AddComponent<Image>().sprite = knob; dot.GetComponent<Image>().color = c;
        dot.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);

        // Name label
        var lbl = MakeRT("Lbl", g.transform); var lblR = lbl.GetComponent<RectTransform>();
        lblR.anchorMin = new Vector2(0, 0); lblR.anchorMax = new Vector2(1, 1);
        lblR.offsetMin = new Vector2(82, 0); lblR.offsetMax = Vector2.zero;
        var lblT = lbl.AddComponent<TextMeshProUGUI>(); lblT.text = label;
        lblT.fontSize = 44; lblT.fontStyle = FontStyles.Bold; lblT.color = Color.white;
        lblT.alignment = TextAlignmentOptions.Left;
    }

    // ── Dice Container: wrapper parent for DiceSlot + Dice ──────────────────
    static Transform MakeDiceContainer(Transform parent, string name, Vector2 pos)
    {
        var go = MakeRT(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(200, 200);
        return go.transform;
    }

    // ── Decorative slot background (child of DiceContainer) ─────────────────
    static void MakeDiceSlot(Transform container, string name, Color playerColor)
    {
        var go = MakeRT(name, container);
        var rt = go.GetComponent<RectTransform>(); Stretch(rt);

        // Dark glass body
        var bg = go.AddComponent<Image>(); bg.sprite = uiSpr; bg.type = Image.Type.Sliced;
        bg.color = new Color(0.05f, 0.08f, 0.16f, 0.88f);
        go.AddComponent<Shadow>().effectDistance = new Vector2(6, -6);

        // Coloured border rim
        var rim = MakeRT("Rim", go.transform);
        var rimR = rim.GetComponent<RectTransform>(); Stretch(rimR);
        rimR.offsetMin = new Vector2(-4, -4); rimR.offsetMax = new Vector2(4, 4);
        var rimI = rim.AddComponent<Image>(); rimI.sprite = uiSpr; rimI.type = Image.Type.Sliced;
        rimI.color = new Color(playerColor.r, playerColor.g, playerColor.b, 0.7f);
        rim.transform.SetAsFirstSibling();

        // Subtle inner highlight
        var hi = MakeRT("SlotHi", go.transform);
        var hiR = hi.GetComponent<RectTransform>(); Stretch(hiR);
        hiR.offsetMin = new Vector2(5, 5); hiR.offsetMax = new Vector2(-5, -5);
        hi.AddComponent<Image>().color = new Color(1, 1, 1, 0.04f);
    }

    // ── 3D Dice (child of DiceContainer) ────────────────────────────────────
    static void Make3DDice(Transform container, string title, out DiceController dc)
    {
        var diceGO = MakeRT(title, container);
        var drt    = diceGO.GetComponent<RectTransform>();
        drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
        drt.sizeDelta = new Vector2(160, 160); drt.anchoredPosition = Vector2.zero;

        // 3D Dice Graphic
        var diceBody = diceGO.AddComponent<Image>(); 
        diceBody.sprite = diceArts[5]; // Default to showing face 6
        diceBody.preserveAspect = true;
        
        // Soft drop shadow to anchor it nicely
        var shadow = diceGO.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(6, -6);
        shadow.effectColor = new Color(0, 0, 0, 0.5f);

        dc = diceGO.AddComponent<DiceController>(); 
        dc.diceRect = drt;
        dc.diceFaces = diceArts;
    }


    // ── Canvas factory ──
    static GameObject MakeCanvas(string name, int sortOrder)
    {
        var g = new GameObject(name, typeof(RectTransform));
        var can = g.AddComponent<Canvas>(); can.renderMode = RenderMode.ScreenSpaceOverlay; can.sortingOrder = sortOrder;
        var cs = g.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1080, 1920); 
        // MatchWidthOrHeight = 0 means it will perfectly scale to fit the 1080 width on ANY device
        // This ensures the 1050px board never gets cut off on tall (18:9, 19:9) screens.
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cs.matchWidthOrHeight = 0f;
        g.AddComponent<GraphicRaycaster>();
        return g;
    }

    static void Destroy(string n) { var g = GameObject.Find(n); if (g) Object.DestroyImmediate(g); }
    static GameObject MakeRT(string n, Transform p) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); return g; }
    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    static Sprite TryLoadSprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
    }

    static void AssignToken(GameManager gm, int p, int t, GameObject tok)
    {
        if(p==0){if(t==0)gm.redI=tok;else if(t==1)gm.redII=tok;else if(t==2)gm.redIII=tok;else gm.redIV=tok;}
        else if(p==1){if(t==0)gm.greenI=tok;else if(t==1)gm.greenII=tok;else if(t==2)gm.greenIII=tok;else gm.greenIV=tok;}
        else if(p==2){if(t==0)gm.yellI=tok;else if(t==1)gm.yellII=tok;else if(t==2)gm.yellIII=tok;else gm.yellIV=tok;}
        else{if(t==0)gm.blueI=tok;else if(t==1)gm.blueII=tok;else if(t==2)gm.blueIII=tok;else gm.blueIV=tok;}
    }

    static Color Red()    => new Color(0.9f, 0.15f, 0.15f);
    static Color Green()  => new Color(0.15f, 0.72f, 0.2f);
    static Color Yellow() => new Color(1f,   0.8f,  0f);
    static Color Blue()   => new Color(0.2f, 0.5f,  1f);

    static List<GameObject> BuildRedPath(GameObject[,] t) {
        var p = new List<(int,int)>{(1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(8,0),(8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(14,8),(13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(6,14),(6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(1,7),(2,7),(3,7),(4,7),(5,7),(6,7)};
        return PathFromCoords(t, p); }
    static List<GameObject> BuildGreenPath(GameObject[,] t) {
        var p = new List<(int,int)>{(8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(14,8),(13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(6,14),(6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(0,6),(1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(7,1),(7,2),(7,3),(7,4),(7,5),(7,6)};
        return PathFromCoords(t, p); }
    static List<GameObject> BuildYellowPath(GameObject[,] t) {
        var p = new List<(int,int)>{(13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(6,14),(6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(0,6),(1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(8,0),(8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(13,7),(12,7),(11,7),(10,7),(9,7),(8,7)};
        return PathFromCoords(t, p); }
    static List<GameObject> BuildBluePath(GameObject[,] t) {
        var p = new List<(int,int)>{(6,13),(6,12),(6,11),(6,10),(6,9),(5,8),(4,8),(3,8),(2,8),(1,8),(0,8),(0,7),(0,6),(1,6),(2,6),(3,6),(4,6),(5,6),(6,5),(6,4),(6,3),(6,2),(6,1),(6,0),(7,0),(8,0),(8,1),(8,2),(8,3),(8,4),(8,5),(9,6),(10,6),(11,6),(12,6),(13,6),(14,6),(14,7),(14,8),(13,8),(12,8),(11,8),(10,8),(9,8),(8,9),(8,10),(8,11),(8,12),(8,13),(8,14),(7,14),(7,13),(7,12),(7,11),(7,10),(7,9),(7,8)};
        return PathFromCoords(t, p); }
    static List<GameObject> PathFromCoords(GameObject[,] t, List<(int,int)> c) { var r=new List<GameObject>(); foreach(var v in c) r.Add(t[v.Item1,v.Item2]); return r; }
}
