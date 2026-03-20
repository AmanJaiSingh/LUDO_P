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
    public DiceController diceController;

    private string[] activePlayers = { "RED", "YELLOW" };
    private bool waitingForTokenClick = false;
    private List<Coroutine> activeGlows = new List<Coroutine>();

    void Awake() { Instance = this; }

    void Start()
    {
        // Cache base positions using UI AnchoredPosition which is immune to scaling/inactive bugs
        if(redI) { ri1=redI.GetComponent<RectTransform>().anchoredPosition; ri2=redII.GetComponent<RectTransform>().anchoredPosition; ri3=redIII.GetComponent<RectTransform>().anchoredPosition; ri4=redIV.GetComponent<RectTransform>().anchoredPosition; }
        if(greenI){ gi1=greenI.GetComponent<RectTransform>().anchoredPosition; gi2=greenII.GetComponent<RectTransform>().anchoredPosition; gi3=greenIII.GetComponent<RectTransform>().anchoredPosition; gi4=greenIV.GetComponent<RectTransform>().anchoredPosition; }
        if(yellI) { yi1=yellI.GetComponent<RectTransform>().anchoredPosition; yi2=yellII.GetComponent<RectTransform>().anchoredPosition; yi3=yellIII.GetComponent<RectTransform>().anchoredPosition; yi4=yellIV.GetComponent<RectTransform>().anchoredPosition; }
        if(blueI) { bi1=blueI.GetComponent<RectTransform>().anchoredPosition; bi2=blueII.GetComponent<RectTransform>().anchoredPosition; bi3=blueIII.GetComponent<RectTransform>().anchoredPosition; bi4=blueIV.GetComponent<RectTransform>().anchoredPosition; }

        if(fullScreenRollButton) fullScreenRollButton.onClick.AddListener(OnClickToRoll);
        if(diceController) diceController.ShowFace(1);
    }

    public void InitializeGame(string[] selectedPlayers)
    {
        ResetGame();
        activePlayers = selectedPlayers;
        playerTurn = activePlayers[0];

        // Hide inactive players
        string[] allColors = { "RED", "GREEN", "YELLOW", "BLUE" };
        foreach (var c in allColors)
        {
            bool isActive = activePlayers.Contains(c);
            foreach (var t in GetAllTokenObjects(c)) if (t) t.SetActive(isActive);
            
            int idx = GetColorIndex(c);
            if (idx >= 0 && profilePanels != null && idx < profilePanels.Length && profilePanels[idx] != null)
            {
                profilePanels[idx].gameObject.SetActive(isActive);
            }
        }

        UpdateUI();
    }

    int GetColorIndex(string c) => c=="RED"?0: c=="GREEN"?1: c=="YELLOW"?2: c=="BLUE"?3: -1;
    string GetColorFromIndex(int i) => i switch {0=>"RED", 1=>"GREEN", 2=>"YELLOW", 3=>"BLUE", _=>""};

    public void OnClickToRoll()
    {
        if (waitingForTokenClick || playerTurn == "NONE" || !diceController) return;
        fullScreenRollButton.interactable = false;
        StartCoroutine(diceController.RollDiceAnimation(OnRollDone));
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

        // Player must now tap a token
        waitingForTokenClick = true;
        if(fullScreenRollButton) fullScreenRollButton.GetComponent<Image>().raycastTarget = false;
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

        // Profile panel highlight
        if(profilePanels != null)
            for(int i=0; i<profilePanels.Length; i++)
                if(profilePanels[i] && profilePanels[i].gameObject.activeSelf)
                    profilePanels[i].color = new Color(1,1,1, playerTurn == GetColorFromIndex(i) ? 0.45f : 0.05f);

        // Home base slow blink — only the active player's home glows
        if(homeBaseOverlays != null)
            for(int i=0; i<homeBaseOverlays.Length; i++)
                if(homeBaseOverlays[i] && homeBaseOverlays[i].gameObject.activeSelf) {
                    bool mine = playerTurn == GetColorFromIndex(i);
                    var c = homeBaseOverlays[i].color;
                    homeBaseOverlays[i].color = new Color(c.r, c.g, c.b, 0); // start transparent
                    if(mine) activeGlows.Add(StartCoroutine(BlinkHomeBase(homeBaseOverlays[i])));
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
        
        Vector3[] offs = { Vector3.zero, new Vector3(18,18,0), new Vector3(-18,18,0), new Vector3(0,-18,0) };
        foreach(var g in groups) {
            for(int i=0;i<g.Value.Count;i++) {
                var (c,idx) = g.Value[i]; var tok = GetToken(c,idx);
                if (tok) tok.transform.position = GetPath(c)[GetStepVal(c,idx)-1].transform.position + offs[Mathf.Min(i, offs.Length-1)];
            }
        }
    }

    public void ResetGame()
    {
        totalRedHome = totalGreenHome = totalYellHome = totalBlueHome = 0;
        string[] allColors = { "RED", "GREEN", "YELLOW", "BLUE" };
        foreach(var c in allColors) for(int i=0;i<4;i++) ResetToken(c, i);
        // no text to reset
    }

    void ResetToken(string c, int i)
    {
        var t=GetToken(c,i); if(!t)return;
        var rt = t.GetComponent<RectTransform>();
        if(c=="RED")   { rt.anchoredPosition=i switch{0=>ri1,1=>ri2,2=>ri3,_=>ri4}; if(i==0)r1=0; else if(i==1)r2=0; else if(i==2)r3=0; else r4=0; }
        if(c=="GREEN") { rt.anchoredPosition=i switch{0=>gi1,1=>gi2,2=>gi3,_=>gi4}; if(i==0)g1=0; else if(i==1)g2=0; else if(i==2)g3=0; else g4=0; }
        if(c=="YELLOW"){ rt.anchoredPosition=i switch{0=>yi1,1=>yi2,2=>yi3,_=>yi4}; if(i==0)y1=0; else if(i==1)y2=0; else if(i==2)y3=0; else y4=0; }
        if(c=="BLUE")  { rt.anchoredPosition=i switch{0=>bi1,1=>bi2,2=>bi3,_=>bi4}; if(i==0)b1=0; else if(i==1)b2=0; else if(i==2)b3=0; else b4=0; }
    }

    void CheckWin(string c) { 
        int score = c=="RED"?totalRedHome : c=="GREEN"?totalGreenHome : c=="YELLOW"?totalYellHome : totalBlueHome;
        if(score>=4){ playerTurn="NONE"; } 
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
}
