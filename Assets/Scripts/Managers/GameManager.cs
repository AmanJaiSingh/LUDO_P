using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game State")]
    public string playerTurn = "NONE";
    private int consecutiveSixes = 0;
    private int diceResult;

    [Header("Board Paths")]
    public List<GameObject> redMovementBlocks   = new List<GameObject>();
    public List<GameObject> greenMovementBlocks = new List<GameObject>();
    public List<GameObject> yellowMovementBlocks= new List<GameObject>();
    public List<GameObject> blueMovementBlocks  = new List<GameObject>();

    [Header("Tokens")]
    public GameObject redI; public GameObject redII; public GameObject redIII; public GameObject redIV;
    public GameObject greenI; public GameObject greenII; public GameObject greenIII; public GameObject greenIV;
    public GameObject yellI; public GameObject yellII; public GameObject yellIII; public GameObject yellIV;
    public GameObject blueI; public GameObject blueII; public GameObject blueIII; public GameObject blueIV;

    [HideInInspector] public int r1, r2, r3, r4, g1, g2, g3, g4, y1, y2, y3, y4, b1, b2, b3, b4;
    private Vector2 ri1,ri2,ri3,ri4, gi1,gi2,gi3,gi4, yi1,yi2,yi3,yi4, bi1,bi2,bi3,bi4;
    private int totalRedHome, totalGreenHome, totalYellHome, totalBlueHome;

    static readonly HashSet<(int,int)> SafeTiles = new HashSet<(int,int)> { (1,6),(13,8),(8,1),(6,13),(2,6),(6,2),(12,8),(8,12) };

    [Header("UI References")]
    public Button fullScreenRollButton;
    public Image[] profilePanels;
    public Image[] homeBaseOverlays;  // 0=Red, 1=Green, 2=Yellow, 3=Blue
    public DiceController[] diceControllers; // 4 dice
    public TMPro.TextMeshProUGUI[] profileNameLabels; // 0=Red,1=Green,2=Yellow,3=Blue

    public bool isVsComputerMode = false;
    public string computerColor = "";

    public string[] activePlayers = { "RED", "YELLOW" };
    private bool waitingForTokenClick = false;
    private List<Coroutine> activeGlows = new List<Coroutine>();
    private List<Coroutine> activeTokenBlinks = new List<Coroutine>();

    private bool hasCachedPositions = false;

    void Awake() 
    { 
        Instance = this; 
        CachePositions();
    }

    void CachePositions()
    {
        if (hasCachedPositions) return;
        hasCachedPositions = true;

        if (redI && redI.GetComponent<RectTransform>()) ri1 = redI.GetComponent<RectTransform>().anchoredPosition;
        if (redII && redII.GetComponent<RectTransform>()) ri2 = redII.GetComponent<RectTransform>().anchoredPosition;
        if (redIII && redIII.GetComponent<RectTransform>()) ri3 = redIII.GetComponent<RectTransform>().anchoredPosition;
        if (redIV && redIV.GetComponent<RectTransform>()) ri4 = redIV.GetComponent<RectTransform>().anchoredPosition;

        if (greenI && greenI.GetComponent<RectTransform>()) gi1 = greenI.GetComponent<RectTransform>().anchoredPosition;
        if (greenII && greenII.GetComponent<RectTransform>()) gi2 = greenII.GetComponent<RectTransform>().anchoredPosition;
        if (greenIII && greenIII.GetComponent<RectTransform>()) gi3 = greenIII.GetComponent<RectTransform>().anchoredPosition;
        if (greenIV && greenIV.GetComponent<RectTransform>()) gi4 = greenIV.GetComponent<RectTransform>().anchoredPosition;

        if (yellI && yellI.GetComponent<RectTransform>()) yi1 = yellI.GetComponent<RectTransform>().anchoredPosition;
        if (yellII && yellII.GetComponent<RectTransform>()) yi2 = yellII.GetComponent<RectTransform>().anchoredPosition;
        if (yellIII && yellIII.GetComponent<RectTransform>()) yi3 = yellIII.GetComponent<RectTransform>().anchoredPosition;
        if (yellIV && yellIV.GetComponent<RectTransform>()) yi4 = yellIV.GetComponent<RectTransform>().anchoredPosition;

        if (blueI && blueI.GetComponent<RectTransform>()) bi1 = blueI.GetComponent<RectTransform>().anchoredPosition;
        if (blueII && blueII.GetComponent<RectTransform>()) bi2 = blueII.GetComponent<RectTransform>().anchoredPosition;
        if (blueIII && blueIII.GetComponent<RectTransform>()) bi3 = blueIII.GetComponent<RectTransform>().anchoredPosition;
        if (blueIV && blueIV.GetComponent<RectTransform>()) bi4 = blueIV.GetComponent<RectTransform>().anchoredPosition;
    }

    void Start()
    {
        CachePositions();
        if(fullScreenRollButton) fullScreenRollButton.onClick.AddListener(OnClickToRoll);
        if(diceControllers != null) foreach(var d in diceControllers) if(d) d.ShowFace(1);
    }

    public void InitializeGame(string[] selectedPlayers)
    {
        CachePositions();
        ResetGame();
        activePlayers = selectedPlayers;
        if (activePlayers != null && activePlayers.Length > 0)
        {
            playerTurn = activePlayers[0];
        }
        else
        {
            playerTurn = "NONE";
        }

        // Hide inactive players
        string[] allColors = { "RED", "GREEN", "YELLOW", "BLUE" };
        foreach (var c in allColors)
        {
            bool isActive = activePlayers.Contains(c);
            foreach (var t in GetAllTokenObjects(c)) if (t) t.SetActive(isActive);
            
            int idx = GetColorIndex(c);
            if (idx >= 0 && profilePanels != null && idx < profilePanels.Length && profilePanels[idx] != null)
            {
                // Hide the whole card root (parent of the Body image), not just the body
                var cardRoot = profilePanels[idx].transform.parent;
                var target = (cardRoot != null) ? cardRoot.gameObject : profilePanels[idx].gameObject;
                target.SetActive(isActive);
            }
            // Also hide/show the name label
            if (idx >= 0 && profileNameLabels != null && idx < profileNameLabels.Length && profileNameLabels[idx] != null)
            {
                profileNameLabels[idx].gameObject.SetActive(isActive);
            }
            // Also show/hide the dice for this player
            if (idx >= 0 && diceControllers != null && idx < diceControllers.Length && diceControllers[idx] != null)
            {
                // Hide the DiceContainer parent (contains both the slot backdrop + the dice)
                var diceParent = diceControllers[idx].transform.parent;
                if (diceParent != null) diceParent.gameObject.SetActive(isActive);
                else diceControllers[idx].gameObject.SetActive(isActive);
            }
        }

        // Set player name labels (Player 1..4, or You/AI in Vs Computer)
        int slotNum = 1;
        string[] colorOrder = { "RED", "GREEN", "YELLOW", "BLUE" };
        for (int ci = 0; ci < colorOrder.Length; ci++)
        {
            bool active = activePlayers.Contains(colorOrder[ci]);
            if (profileNameLabels != null && ci < profileNameLabels.Length && profileNameLabels[ci] != null)
            {
                if (!active) { slotNum++; continue; }
                if (isVsComputerMode && colorOrder[ci] == computerColor)
                    profileNameLabels[ci].text = "AI";
                else if (isVsComputerMode)
                    profileNameLabels[ci].text = "You";
                else
                    profileNameLabels[ci].text = "Player " + slotNum;
            }
            if (active) slotNum++;
        }

        UpdateUI();
    }

    int GetColorIndex(string c) => c=="RED"?0: c=="GREEN"?1: c=="YELLOW"?2: c=="BLUE"?3: -1;
    string GetColorFromIndex(int i) => i switch {0=>"RED", 1=>"GREEN", 2=>"YELLOW", 3=>"BLUE", _=>""};

    public void OnClickToRoll()
    {
        // Don't allow manual rolling if it's the computer's turn
        if (isVsComputerMode && playerTurn == computerColor) return;
        
        if (waitingForTokenClick || playerTurn == "NONE" || diceControllers == null) return;
        int idx = GetColorIndex(playerTurn);
        if (idx < 0 || idx >= diceControllers.Length || !diceControllers[idx]) return;

        if (fullScreenRollButton) fullScreenRollButton.interactable = false;
        StartCoroutine(diceControllers[idx].RollDiceAnimation(OnRollDone));
    }

    void OnRollDone(int roll)
    {
        diceResult = roll;
        consecutiveSixes = (roll == 6) ? consecutiveSixes + 1 : 0;
        
        if (consecutiveSixes == 3) { 
            consecutiveSixes = 0; Invoke(nameof(NextTurn), 1.2f); return; 
        }
        
        if (!AnyValidMove(playerTurn, roll)) { 
            Invoke(nameof(NextTurn), 1.2f); return; 
        }

        // Find all valid moves
        var p = GetPath(playerTurn);
        List<int> validTokens = new List<int>();
        for(int i=0; i<4; i++) {
            if(CanMove(p, GetStepVal(playerTurn, i), roll)) validTokens.Add(i);
        }

        // AUTO-MOVE LOGIC: if there is only exactly 1 valid token you can possibly move, do it automatically!
        if (validTokens.Count == 1) {
            StartCoroutine(AutoClickSingleToken(playerTurn, validTokens[0]));
            return;
        }

        // Player must now tap a token from multiple choices
        waitingForTokenClick = true;
        if(fullScreenRollButton) fullScreenRollButton.GetComponent<Image>().raycastTarget = false;
        
        // Highlight valid tokens
        foreach(var idx in validTokens) {
            var tok = GetToken(playerTurn, idx);
            if(tok) activeTokenBlinks.Add(StartCoroutine(BlinkToken(tok)));
        }
    }

    IEnumerator AutoClickSingleToken(string color, int tokenNum)
    {
        // Wait just a split second so the player registers what they rolled before the piece flies away
        yield return new WaitForSeconds(0.4f);
        waitingForTokenClick = true; 
        OnTokenClicked(color, tokenNum);
    }

    IEnumerator BlinkToken(GameObject token)
    {
        var rt = token.GetComponent<RectTransform>();
        if(!rt) yield break;
        Vector3 orig = rt.localScale;
        float t = 0;
        while(true)
        {
            t += Time.deltaTime * 6f; // pulse speed
            float s = 1f + (Mathf.Sin(t) * 0.5f + 0.5f) * 0.18f; // scale between 1.0 and 1.18
            rt.localScale = orig * s;
            yield return null;
        }
    }

    public void OnTokenClicked(string color, int tokenNum)
    {
        if (!waitingForTokenClick || color != playerTurn) return;
        var path = GetPath(color); int step = GetStepVal(color, tokenNum); int resolved = -1;
        
        if (CanMove(path, step, diceResult)) resolved = tokenNum;
        else {
            for(int i=0;i<4;i++) if(i!=tokenNum && GetStepVal(color,i)==step && CanMove(path,GetStepVal(color,i),diceResult)) {resolved=i; break;}
            if(resolved<0) for(int i=0;i<4;i++) if(CanMove(path,GetStepVal(color,i),diceResult)) {resolved=i; break;}
        }
        if (resolved < 0) return;

        // If it's a computer click, we don't need to check raycasting/waiting
        // But for safety, standard rules apply.
        StopTokenBlinks();
        waitingForTokenClick = false;
        ref int steps = ref GetSteps(color, resolved); var token = GetToken(color, resolved);
        int count = (steps==0 && diceResult==6) ? 1 : diceResult;
        int dStart = (steps==0 && diceResult==6) ? 0 : steps;
        var way = new Vector3[count]; 
        for(int i=0;i<count;i++) way[i] = path[dStart+i].transform.position;
        steps = dStart + count;
        
        StartCoroutine(MoveAlongPath(token, way, color, resolved));
    }

    IEnumerator MoveAlongPath(GameObject token, Vector3[] way, string color, int num)
    {
        foreach(var w in way) {
            float e=0,d=0.14f; Vector3 f=token.transform.position;
            while(e<d) { token.transform.position=Vector3.Lerp(f,w,e/d); e+=Time.deltaTime; yield return null; }
            token.transform.position=w;
        }
        OnMoveDone(color, num);
    }

    void OnMoveDone(string c, int n)
    {
        if(GetSteps(c,n) >= GetPath(c).Count){ 
            if(c=="RED")totalRedHome++; else if(c=="GREEN")totalGreenHome++; else if(c=="YELLOW")totalYellHome++; else totalBlueHome++; CheckWin(c); 
        }
        CheckCaptures(c); ApplyStackingOffsets();

        if(diceResult==6 && playerTurn!="NONE") { 
            UpdateUI(); if(fullScreenRollButton) fullScreenRollButton.interactable=true; 
        } else {
            NextTurn();
        }
    }

    void NextTurn()
    {
        if(playerTurn=="NONE") return;
        int currentIdx = System.Array.IndexOf(activePlayers, playerTurn);
        playerTurn = activePlayers[(currentIdx + 1) % activePlayers.Length];
        consecutiveSixes = 0; UpdateUI(); 
        if(fullScreenRollButton) fullScreenRollButton.interactable = true;
    }

    void UpdateUI()
    {
        waitingForTokenClick = false;
        if(fullScreenRollButton) fullScreenRollButton.GetComponent<Image>().raycastTarget = true;

        // Stop all previous glow/blink coroutines
        foreach(var c in activeGlows) if(c != null) StopCoroutine(c);
        activeGlows.Clear();
        StopTokenBlinks();

        // Profile panel highlight
        if(profilePanels != null)
            for(int i=0; i<profilePanels.Length; i++)
                if(profilePanels[i] && profilePanels[i].gameObject.activeSelf)
                    profilePanels[i].color = new Color(1,1,1, playerTurn == GetColorFromIndex(i) ? 0.45f : 0.05f);

        // Dice containers: only the current player's dice is visible
        if(diceControllers != null)
            for(int i=0; i<diceControllers.Length; i++)
                if(diceControllers[i] != null)
                {
                    bool isMyTurn = playerTurn == GetColorFromIndex(i);
                    // target the DiceContainer parent if it exists
                    var diceParent = diceControllers[i].transform.parent;
                    var target = (diceParent != null) ? diceParent.gameObject : diceControllers[i].gameObject;
                    // only touch containers that belong to active players (already SetActive'd during InitializeGame)
                    if(target.activeSelf || isMyTurn)
                        target.SetActive(isMyTurn && activePlayers.Contains(GetColorFromIndex(i)));
                }

        // Home base slow blink — only the active player's home glows
        if(homeBaseOverlays != null)
            for(int i=0; i<homeBaseOverlays.Length; i++)
                if(homeBaseOverlays[i] && homeBaseOverlays[i].gameObject.activeSelf) {
                    bool mine = playerTurn == GetColorFromIndex(i);
                    var c = homeBaseOverlays[i].color;
                    homeBaseOverlays[i].color = new Color(c.r, c.g, c.b, 0); // start transparent
                    if(mine) activeGlows.Add(StartCoroutine(BlinkHomeBase(homeBaseOverlays[i])));
                }
                
        // If it's the computer's turn, trigger the AI logic
        if(isVsComputerMode && playerTurn == computerColor)
        {
            if (fullScreenRollButton) {
                fullScreenRollButton.interactable = false;
                fullScreenRollButton.GetComponent<Image>().raycastTarget = false;
            }
            StartCoroutine(PlayComputerTurn());
        }
    }

    IEnumerator PlayComputerTurn()
    {
        // Add a slight thinking delay before rolling
        yield return new WaitForSeconds(1.0f);
        
        // Auto-Roll
        int idx = GetColorIndex(playerTurn);
        if (idx >= 0 && idx < diceControllers.Length && diceControllers[idx])
        {
            StartCoroutine(diceControllers[idx].RollDiceAnimation(OnRollDone));
        }
        else yield break;

        // Wait until OnRollDone finishes and sets waitingForTokenClick
        yield return new WaitUntil(() => waitingForTokenClick || playerTurn != computerColor);

        // If we lost our turn (e.g., rolled 3 sixes or had no valid moves), exit.
        if (playerTurn != computerColor || !waitingForTokenClick) yield break;

        // Give a realistic delay before picking a token
        yield return new WaitForSeconds(1.0f);

        // Simple AI: Find all valid moves.
        var p = GetPath(playerTurn);
        List<int> validTokens = new List<int>();
        for (int i = 0; i < 4; i++) {
            if (CanMove(p, GetStepVal(playerTurn, i), diceResult)) validTokens.Add(i);
        }

        if (validTokens.Count > 0)
        {
            // Pick a token automatically. Simple approach: pick the first valid one.
            // (You can enhance this later to prioritize scoring or killing)
            int chosenToken = validTokens[0];
            
            // Prioritize pawns that are already out of the base, unless this roll is a 6 and we have no pawns out
            bool hasPawnsOut = false;
            foreach(var t in validTokens) if (GetStepVal(playerTurn, t) > 0) hasPawnsOut = true;

            if (diceResult == 6 && !hasPawnsOut) {
                // all pawns are at 0, validTokens[0] is fine
            } else if (hasPawnsOut) {
                // Try to move a pawn that's already on the board to avoid leaving them all near start
                foreach(var t in validTokens) {
                    if (GetStepVal(playerTurn, t) > 0) { chosenToken = t; break; }
                }
            }

            // Simulate the click
            OnTokenClicked(playerTurn, chosenToken);
        }
    }

    IEnumerator BlinkHomeBase(Image img)
    {
        float t = 0;
        var c = img.color;
        while(true){
            t += Time.deltaTime * 4f;  // fast pulse speed
            // Pulse between 0.15 and 0.5 alpha
            float a = 0.15f + (Mathf.Sin(t) * 0.5f + 0.5f) * 0.35f;
            img.color = new Color(c.r, c.g, c.b, a);
            yield return null;
        }
    }

    void CheckCaptures(string mover)
    {
        var mPath = GetPath(mover); var mSteps = GetAllSteps(mover);
        var opponents = activePlayers.Where(c => c != mover);

        foreach (var opp in opponents) {
            var oPath = GetPath(opp); var oSteps = GetAllSteps(opp);
            for(int m=0;m<4;m++) {
                if(mSteps[m]<=0 || mSteps[m]>mPath.Count) continue;
                var tile = mPath[mSteps[m]-1]; if(SafeTiles.Contains(TileCoord(tile))) continue;
                for(int o=0;o<4;o++) {
                    if(oSteps[o]>0 && oSteps[o]<=oPath.Count && Vector3.Distance(tile.transform.position, oPath[oSteps[o]-1].transform.position)<0.05f) {
                        ResetToken(opp, o); diceResult=6;
                    }
                }
            }
        }
    }

    (int,int) TileCoord(GameObject t) { 
        var p=t.name.Split('_'); 
        if(p.Length==3 && int.TryParse(p[1],out int x) && int.TryParse(p[2],out int y)) return (x,y);
        return (-1,-1); 
    }

    void ApplyStackingOffsets()
    {
        // Tighter offsets for 90x90 pawns on 70x70 tiles
        Vector3[][] stackLayouts = {
            new Vector3[]{ Vector3.zero },                                                                       
            new Vector3[]{ new Vector3(-12, 10, 0),  new Vector3(12, -10, 0) },                                  
            new Vector3[]{ new Vector3(-14, 12, 0), new Vector3(14, 12, 0),  new Vector3(0, -14, 0) },         
            new Vector3[]{ new Vector3(-14, 14, 0),  new Vector3(14, 14, 0),   new Vector3(-14,-14,0), new Vector3(14,-14,0) },
        };

        var groups = new Dictionary<Vector3, List<(string,int)>>();
        foreach(var c in activePlayers) {
            var path=GetPath(c); var steps=GetAllSteps(c);
            for(int t=0;t<4;t++) {
                if(steps[t]>0 && steps[t]<=path.Count) {
                    var p = path[steps[t]-1].transform.position; 
                    if(!groups.ContainsKey(p)) groups[p]=new List<(string,int)>();
                    groups[p].Add((c,t));
                }
            }
        }
        
        foreach(var g in groups) {
            int count = Mathf.Min(g.Value.Count, 4);
            var offsets = stackLayouts[count - 1];
            for(int i=0;i<g.Value.Count;i++) {
                var (c,idx) = g.Value[i]; var tok = GetToken(c,idx);
                if (tok) {
                    var rt = tok.GetComponent<RectTransform>();
                    if (count > 1) {
                        float scl = count == 2 ? 0.6f : 0.45f;
                        rt.localScale = Vector3.one * scl;
                        tok.transform.position = GetPath(c)[GetStepVal(c,idx)-1].transform.position + offsets[Mathf.Min(i, offsets.Length-1)];
                        tok.transform.SetAsLastSibling();
                    } else {
                        rt.localScale = Vector3.one;
                        tok.transform.position = GetPath(c)[GetStepVal(c,idx)-1].transform.position;
                    }
                }
            }
        }
    }

    public void ResetGame()
    {
        totalRedHome = totalGreenHome = totalYellHome = totalBlueHome = 0;
        string[] allColors = { "RED", "GREEN", "YELLOW", "BLUE" };
        foreach(var c in allColors) for(int i=0;i<4;i++) ResetToken(c, i);
    }

    /// <summary>
    /// Full wipe: cancels all pending coroutines/invokes, resets dice faces, clears turn state.
    /// Call this when the player quits to the main menu so the next game starts 100% fresh.
    /// </summary>
    public void FullReset()
    {
        // Cancel everything in-flight
        StopAllCoroutines();
        CancelInvoke();

        // Clear game-flow state
        diceResult        = 0;
        consecutiveSixes  = 0;
        waitingForTokenClick = false;
        playerTurn        = "NONE";
        activePlayers     = new string[0];

        foreach(var co in activeGlows) if(co != null) StopCoroutine(co);
        activeGlows.Clear();
        StopTokenBlinks();

        // Reset dice faces to 1 and hide all dice containers
        if(diceControllers != null)
            foreach(var d in diceControllers)
                if(d != null) {
                    d.ShowFace(1);
                    var diceParent = d.transform.parent;
                    var target = (diceParent != null) ? diceParent.gameObject : d.gameObject;
                    target.SetActive(false);
                }

        // Restore roll button
        if(fullScreenRollButton) { fullScreenRollButton.interactable = true; fullScreenRollButton.GetComponent<Image>().raycastTarget = false; }

        ResetGame();
    }

    void ResetToken(string c, int i)
    {
        var t=GetToken(c,i); if(!t)return;
        var rt = t.GetComponent<RectTransform>();
        if(!rt) return;
        if(c=="RED")   { rt.anchoredPosition=i switch{0=>ri1,1=>ri2,2=>ri3,_=>ri4}; if(i==0)r1=0; else if(i==1)r2=0; else if(i==2)r3=0; else r4=0; }
        if(c=="GREEN") { rt.anchoredPosition=i switch{0=>gi1,1=>gi2,2=>gi3,_=>gi4}; if(i==0)g1=0; else if(i==1)g2=0; else if(i==2)g3=0; else g4=0; }
        if(c=="YELLOW"){ rt.anchoredPosition=i switch{0=>yi1,1=>yi2,2=>yi3,_=>yi4}; if(i==0)y1=0; else if(i==1)y2=0; else if(i==2)y3=0; else y4=0; }
        if(c=="BLUE")  { rt.anchoredPosition=i switch{0=>bi1,1=>bi2,2=>bi3,_=>bi4}; if(i==0)b1=0; else if(i==1)b2=0; else if(i==2)b3=0; else b4=0; }
    }

    void CheckWin(string c) { 
        int score = c=="RED"?totalRedHome : c=="GREEN"?totalGreenHome : c=="YELLOW"?totalYellHome : totalBlueHome;
        if(score>=4 && playerTurn != "NONE"){ 
            playerTurn="NONE"; 
            ShowWinPopup(c);
        } 
    }

    void ShowWinPopup(string winnerColor)
    {
        // Stop background interactions
        if(fullScreenRollButton) { fullScreenRollButton.interactable=false; fullScreenRollButton.GetComponent<Image>().raycastTarget=false; }
        
        var canvas = GameObject.Find("LudoCanvas");
        if(canvas == null) return;
        
        var popup = new GameObject("WinPopup", typeof(RectTransform));
        popup.transform.SetParent(canvas.transform, false);
        var rt = popup.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        
        var bg = popup.AddComponent<Image>();
        bg.color = new Color(0,0,0,0.85f);
        
        var txtGO = new GameObject("WinText", typeof(RectTransform));
        txtGO.transform.SetParent(popup.transform, false);
        var txtRt = txtGO.GetComponent<RectTransform>();
        txtRt.anchoredPosition = new Vector2(0, 80);
        txtRt.sizeDelta = new Vector2(900, 200);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        
        string pName = winnerColor;
        int idx = GetColorIndex(winnerColor);
        if (profileNameLabels != null && idx >= 0 && idx < profileNameLabels.Length && profileNameLabels[idx] != null) 
            pName = profileNameLabels[idx].text;
            
        txt.text = $"{pName} Wins!";
        txt.fontSize = 90;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        
        // Match winner's physical color
        Color cCol = winnerColor=="RED"?new Color(0.9f,0.2f,0.2f): winnerColor=="GREEN"?new Color(0.2f,0.8f,0.2f): winnerColor=="YELLOW"?new Color(0.9f,0.8f,0.1f): new Color(0.2f,0.5f,0.9f);
        txt.color = cCol;
        
        // Main Menu Button
        var btnGO = new GameObject("BtnMenu", typeof(RectTransform));
        btnGO.transform.SetParent(popup.transform, false);
        var btnRt = btnGO.GetComponent<RectTransform>();
        btnRt.anchoredPosition = new Vector2(0, -100);
        btnRt.sizeDelta = new Vector2(350, 90);
        var btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.2f, 0.2f);
        var btn = btnGO.AddComponent<Button>();
        
        btn.onClick.AddListener(() => {
            Object.Destroy(popup);
            var mmm = Object.FindObjectOfType<MainMenuManager>(true);
            if(mmm) mmm.ReturnToMenu();
        });
        
        var btnTxtGO = new GameObject("Text", typeof(RectTransform));
        btnTxtGO.transform.SetParent(btnGO.transform, false);
        var btnTxtRt = btnTxtGO.GetComponent<RectTransform>();
        btnTxtRt.anchorMin = Vector2.zero; btnTxtRt.anchorMax = Vector2.one; btnTxtRt.sizeDelta = Vector2.zero;
        var btnTxt = btnTxtGO.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "Return to Main Menu";
        btnTxt.fontSize = 32;
        btnTxt.fontStyle = FontStyles.Bold;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = Color.white;
        
        // Simple bounce animation
        popup.AddComponent<PopupBouncer>();
    }

    List<GameObject> GetPath(string c) => c=="RED"? redMovementBlocks : c=="GREEN"? greenMovementBlocks : c=="YELLOW"? yellowMovementBlocks : blueMovementBlocks;
    
    ref int GetSteps(string c, int i) {
        if(c=="RED") { if(i==0)return ref r1; if(i==1)return ref r2; if(i==2)return ref r3; return ref r4; }
        if(c=="GREEN"){ if(i==0)return ref g1; if(i==1)return ref g2; if(i==2)return ref g3; return ref g4; }
        if(c=="BLUE") { if(i==0)return ref b1; if(i==1)return ref b2; if(i==2)return ref b3; return ref b4; }
        if(i==0)return ref y1; if(i==1)return ref y2; if(i==2)return ref y3; return ref y4;
    }
    
    int GetStepVal(string c, int i) {
        if(c=="RED") return i switch{0=>r1,1=>r2,2=>r3,_=>r4};
        if(c=="GREEN") return i switch{0=>g1,1=>g2,2=>g3,_=>g4};
        if(c=="BLUE") return i switch{0=>b1,1=>b2,2=>b3,_=>b4};
        return i switch{0=>y1,1=>y2,2=>y3,_=>y4};
    }
    
    int[] GetAllSteps(string c) => c=="RED"?new[]{r1,r2,r3,r4} : c=="GREEN"?new[]{g1,g2,g3,g4} : c=="BLUE"?new[]{b1,b2,b3,b4} : new[]{y1,y2,y3,y4};
    
    GameObject GetToken(string c, int i) => c=="RED"? (i switch{0=>redI,1=>redII,2=>redIII,_=>redIV}) : c=="GREEN"? (i switch{0=>greenI,1=>greenII,2=>greenIII,_=>greenIV}) : c=="BLUE"? (i switch{0=>blueI,1=>blueII,2=>blueIII,_=>blueIV}) : (i switch{0=>yellI,1=>yellII,2=>yellIII,_=>yellIV});

    List<GameObject> GetAllTokenObjects(string c) => c=="RED"?new List<GameObject>{redI,redII,redIII,redIV}:c=="GREEN"?new List<GameObject>{greenI,greenII,greenIII,greenIV}:c=="BLUE"?new List<GameObject>{blueI,blueII,blueIII,blueIV}:new List<GameObject>{yellI,yellII,yellIII,yellIV};
        
    bool CanMove(List<GameObject> p, int s, int r) => s==0?r==6:(s+r)<=p.Count;
    
    bool AnyValidMove(string c, int r) { 
        var p=GetPath(c); 
        for(int i=0;i<4;i++) if(CanMove(p,GetStepVal(c,i),r)) return true; 
        return false; 
    }

    void StopTokenBlinks()
    {
        foreach(var c in activeTokenBlinks) if(c != null) StopCoroutine(c);
        activeTokenBlinks.Clear();
        // Reset scale of all tokens to Vector3.one to be safe
        string[] allColors = { "RED", "GREEN", "YELLOW", "BLUE" };
        foreach(var c in allColors) 
            foreach(var t in GetAllTokenObjects(c)) 
                if(t && t.GetComponent<RectTransform>()) 
                    t.GetComponent<RectTransform>().localScale = Vector3.one;
    }
}

public class PopupBouncer : MonoBehaviour {
    System.Collections.IEnumerator Start() {
        Vector3 orig = transform.localScale;
        transform.localScale = Vector3.zero;
        float t=0, d=0.3f;
        while(t<d) { transform.localScale = Vector3.Lerp(Vector3.zero, orig * 1.1f, t/d); t+=Time.deltaTime; yield return null; }
        t=0; d=0.15f;
        while(t<d) { transform.localScale = Vector3.Lerp(orig * 1.1f, orig, t/d); t+=Time.deltaTime; yield return null; }
        transform.localScale = orig;
    }
}
