using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class DiceController : MonoBehaviour
{
    [Header("Dot Images")]
    public Image[] dotImages; // 0=TL,1=TR,2=ML,3=MR,4=BL,5=BR,6=C

    [Header("Dice Visual Root")]
    public RectTransform diceRect;

    private Vector3 _baseScale = Vector3.one;
    private Coroutine _wobble;
    private Vector2 _startPos;

    void Start()
    {
        if (diceRect == null) diceRect = GetComponent<RectTransform>();
        _baseScale = diceRect ? diceRect.localScale : Vector3.one;
        if(diceRect) _startPos = diceRect.anchoredPosition;
    }

    public IEnumerator RollDiceAnimation(System.Action<int> onRollComplete)
    {
        if (diceRect == null) diceRect = GetComponent<RectTransform>();
        _startPos = diceRect.anchoredPosition;

        // Start High-Velocity Wobble
        _wobble = StartCoroutine(PremiumWobble());

        float duration = 1.1f;
        float elapsed = 0;
        
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            // High speed flicker: 0.02s -> 0.18s
            float interval = Mathf.Lerp(0.022f, 0.18f, t * t); 
            
            ShowFace(Random.Range(1, 7));
            PunchScale(0.15f); // Slightly harder punch
            
            yield return new WaitForSeconds(interval);
            elapsed += interval;
        }

        StopCoroutine(_wobble);
        
        // Snap to center and final result
        if(diceRect) {
            diceRect.anchoredPosition = _startPos;
            diceRect.localRotation = Quaternion.identity;
        }

        int result = Random.Range(1, 7);
        ShowFace(result);

        // Premium Landing Snap
        yield return StartCoroutine(SnapBounce());

        yield return new WaitForSeconds(0.3f);
        onRollComplete?.Invoke(result);
    }

    public void ShowFace(int number)
    {
        if (dotImages == null) return;
        foreach (var d in dotImages) if (d) d.enabled = false;
        switch (number)
        {
            case 1: En(6); break;
            case 2: En(0); En(5); break;
            case 3: En(0); En(6); En(5); break;
            case 4: En(0); En(1); En(4); En(5); break;
            case 5: En(0); En(1); En(4); En(5); En(6); break;
            case 6: En(0); En(1); En(2); En(3); En(4); En(5); break;
        }
    }

    void En(int i) { if (i >= 0 && i < dotImages.Length && dotImages[i]) dotImages[i].enabled = true; }

    IEnumerator PremiumWobble()
    {
        float t = 0;
        while (true)
        {
            t += Time.deltaTime * 35f; // Faster rotation
            float x = Mathf.Sin(t * 0.9f) * 45f;
            float y = Mathf.Cos(t * 1.1f) * 45f;
            float z = Mathf.Sin(t * 1.4f) * 60f;
            
            if (diceRect) {
                diceRect.localRotation = Quaternion.Euler(x, y, z);
                // Random skipping motion
                float jumpX = Mathf.Sin(t * 2.5f) * 25f;
                float jumpY = Mathf.Abs(Mathf.Cos(t * 2.2f)) * 30f;
                diceRect.anchoredPosition = _startPos + new Vector2(jumpX, jumpY);
            }
            yield return null;
        }
    }

    void PunchScale(float amt) { if (diceRect) StartCoroutine(Punch(amt)); }
    IEnumerator Punch(float amt)
    {
        float d = 0.03f; float e = 0;
        while(e<d){ diceRect.localScale = _baseScale * (1+(amt*(e/d))); e+=Time.deltaTime; yield return null; }
        e=0;
        while(e<d){ diceRect.localScale = _baseScale * (1+(amt*(1-e/d))); e+=Time.deltaTime; yield return null; }
        diceRect.localScale = _baseScale;
    }

    IEnumerator SnapBounce()
    {
        float[] scales = { 0.4f, 1.35f, 0.85f, 1.15f, 0.95f, 1.0f };
        float step = 0.05f;
        foreach (float s in scales)
        {
            float e = 0; Vector3 f = diceRect.localScale; Vector3 t = _baseScale * s;
            while (e < step) { diceRect.localScale = Vector3.Lerp(f, t, e / step); e += Time.deltaTime; yield return null; }
            diceRect.localScale = t;
        }
    }
}
