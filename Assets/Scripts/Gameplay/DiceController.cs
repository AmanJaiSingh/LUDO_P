using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Simulates a 3D dice look in Unity 2D UI by:
/// - Tipping the RectTransform on all 3 axes with extreme angles during roll
/// - Dynamically shifting a highlight Image and shadow Image to mimic 3D lighting
/// - Fast face flicker with deceleration, ending in a satisfying physical "snap"
/// </summary>
public class DiceController : MonoBehaviour
{
    [Header("Dot Images (TL,TR,ML,MR,BL,BR,C)")]
    public Image[] dotImages;

    [Header("References")]
    public RectTransform diceRect;
    public Image highlight;    // the top white bar child  → auto-found by name
    public Image shadowSide;   // the right dark bar child → auto-found by name

    private Vector3 _baseScale;
    private Vector2 _startPos;

    void Start()
    {
        if (!diceRect) diceRect = GetComponent<RectTransform>();
        _baseScale = diceRect ? diceRect.localScale : Vector3.one;
        if (diceRect) _startPos = diceRect.anchoredPosition;

        // Auto-find shading children if not assigned in Inspector
        if (!highlight)   { var t = diceRect.Find("Highlight");  if (t) highlight   = t.GetComponent<Image>(); }
        if (!shadowSide)  { var t = diceRect.Find("ShadeSide");  if (t) shadowSide  = t.GetComponent<Image>(); }
    }

    // ── Public roll routine ─────────────────────────────────────────
    public IEnumerator RollDiceAnimation(System.Action<int> onComplete)
    {
        if (!diceRect) diceRect = GetComponent<RectTransform>();
        _startPos = diceRect.anchoredPosition;

        var wobble = StartCoroutine(Wobble3D());

        // Fast → slow flickering (0.02s → 0.20s)  total ≈ 1.1s
        float dur = 1.1f, elapsed = 0;
        while (elapsed < dur)
        {
            float t = elapsed / dur;
            float interval = Mathf.Lerp(0.022f, 0.20f, t * t);
            ShowFace(Random.Range(1, 7));
            PunchScale(0.14f);
            yield return new WaitForSeconds(interval);
            elapsed += interval;
        }

        StopCoroutine(wobble);

        // Snap back position & rotation
        if (diceRect) { diceRect.localRotation = Quaternion.identity; diceRect.anchoredPosition = _startPos; }
        ResetShading();

        int result = Random.Range(1, 7);
        ShowFace(result);
        yield return StartCoroutine(SnapBounce());
        yield return new WaitForSeconds(0.28f);
        onComplete?.Invoke(result);
    }

    // ── Show face ───────────────────────────────────────────────────
    public void ShowFace(int n)
    {
        if (dotImages == null) return;
        foreach (var d in dotImages) if (d) d.enabled = false;
        switch (n)
        {
            case 1: E(6); break;
            case 2: E(0); E(5); break;
            case 3: E(0); E(6); E(5); break;
            case 4: E(0); E(1); E(4); E(5); break;
            case 5: E(0); E(1); E(4); E(5); E(6); break;
            case 6: E(0); E(1); E(2); E(3); E(4); E(5); break;
        }
    }
    void E(int i) { if (i < dotImages.Length && dotImages[i]) dotImages[i].enabled = true; }

    // ── 3D Wobble with dynamic highlight/shadow shift ───────────────
    IEnumerator Wobble3D()
    {
        float t = 0;
        while (true)
        {
            t += Time.deltaTime * 38f;  // fast tumble speed

            float xA = Mathf.Sin(t * 0.85f) * 50f;
            float yA = Mathf.Cos(t * 1.1f)  * 55f;
            float zA = Mathf.Sin(t * 1.45f) * 65f;

            if (diceRect)
            {
                diceRect.localRotation = Quaternion.Euler(xA, yA, zA);
                // throw motion: skips around
                float jx = Mathf.Sin(t * 2.4f) * 28f;
                float jy = Mathf.Abs(Mathf.Cos(t * 2.1f)) * 32f;
                diceRect.anchoredPosition = _startPos + new Vector2(jx, jy);
            }

            // Shift highlight upward when yA is positive (light from top)
            // and shadow to the right when xA is positive
            if (highlight)
            {
                float hiAlpha = Mathf.Lerp(0.2f, 0.65f, (Mathf.Sin(t * 0.9f) + 1f) * 0.5f);
                highlight.color = new Color(1, 1, 1, hiAlpha);
                var hr = highlight.GetComponent<RectTransform>();
                float hiY = Mathf.Lerp(8, 60, (yA + 55) / 110);
                hr.anchoredPosition = new Vector2(0, -hiY);
            }
            if (shadowSide)
            {
                float shAlpha = Mathf.Lerp(0.1f, 0.38f, (Mathf.Cos(t * 0.95f) + 1f) * 0.5f);
                shadowSide.color = new Color(0, 0, 0, shAlpha);
            }

            yield return null;
        }
    }

    void ResetShading()
    {
        if (highlight)  highlight.color  = new Color(1, 1, 1, 0.45f);
        if (shadowSide) shadowSide.color = new Color(0, 0, 0, 0.18f);
    }

    void PunchScale(float amt) { if (diceRect) StartCoroutine(Punch(amt)); }
    IEnumerator Punch(float amt)
    {
        float d = 0.028f, e = 0;
        while(e < d) { diceRect.localScale = _baseScale*(1+amt*(e/d)); e+=Time.deltaTime; yield return null; }
        e = 0;
        while(e < d) { diceRect.localScale = _baseScale*(1+amt*(1-e/d)); e+=Time.deltaTime; yield return null; }
        diceRect.localScale = _baseScale;
    }

    IEnumerator SnapBounce()
    {
        float[] sc = { 0.35f, 1.4f, 0.82f, 1.2f, 0.93f, 1.0f };
        float step = 0.048f;
        foreach (float s in sc)
        {
            float e = 0; var from = diceRect.localScale; var to = _baseScale * s;
            while(e < step) { diceRect.localScale = Vector3.Lerp(from, to, e/step); e+=Time.deltaTime; yield return null; }
        }
        diceRect.localScale = _baseScale;
    }
}
