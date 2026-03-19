using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Realistic dice roll animation:
///   - Fast random flicker that decelerates (like a real die slowing down)
///   - Scale punch on each face change
///   - Continuous rotation wobble during roll
///   - Final bounce + color flash on landing
/// </summary>
public class DiceController : MonoBehaviour
{
    [Header("Dot Images")]
    public Image[] dotImages; // 0=TL,1=TR,2=ML,3=MR,4=BL,5=BR,6=C

    [Header("Dice Visual Root")]
    public RectTransform diceRect; // assigned automatically in Start if null

    // ── Internal ────────────────────────────────────────────────────
    private Vector3  _baseScale    = Vector3.one;
    private Coroutine _wobble;

    void Start()
    {
        if (diceRect == null) diceRect = GetComponent<RectTransform>();
        _baseScale = diceRect ? diceRect.localScale : Vector3.one;
    }

    // ── Public API ──────────────────────────────────────────────────
    public IEnumerator RollDiceAnimation(System.Action<int> onRollComplete)
    {
        // Try to grab the dice's RectTransform from this component's GO
        if (diceRect == null)
        {
            // Fallback: look for a child called "Dice"
            var found = GameObject.Find("Dice");
            if (found) diceRect = found.GetComponent<RectTransform>();
        }
        _baseScale = diceRect ? diceRect.localScale : Vector3.one;

        // Start continuous wobble coroutine
        _wobble = StartCoroutine(WobbleRoutine());

        // ── Face-flicker with deceleration ──────────────────────────
        // Total roll time ~1.4 s. Start with very fast flips, slow down towards end.
        float rollDuration = 1.4f;
        float elapsed      = 0f;

        while (elapsed < rollDuration)
        {
            // Interval grows from 0.04 s → 0.22 s using ease-out curve
            float t        = elapsed / rollDuration;           // 0→1
            float interval = Mathf.Lerp(0.04f, 0.22f, t * t); // ease-out

            ShowFace(Random.Range(1, 7));
            PunchScale(0.12f);

            yield return new WaitForSeconds(interval);
            elapsed += interval;
        }

        // ── Stop wobble ─────────────────────────────────────────────
        StopCoroutine(_wobble);

        // Reset to original position and rotation once roll concludes
        if (diceRect)
        {
            diceRect.localRotation = Quaternion.identity;
            // Retrieve startPos from previous WobbleRoutine logic if possible or manually reset (0,30)
            diceRect.anchoredPosition = new Vector2(0, 30);
        }

        // ── Final result ─────────────────────────────────────────────
        int finalRoll = Random.Range(1, 7);
        ShowFace(finalRoll);

        // Landing bounce
        yield return StartCoroutine(BounceIn());

        // Short pause so player can read the result
        yield return new WaitForSeconds(0.35f);

        onRollComplete?.Invoke(finalRoll);
    }

    // ── Show a face ─────────────────────────────────────────────────
    public void ShowFace(int number)
    {
        if (dotImages == null || dotImages.Length < 7) return;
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

    void En(int i) { if (i < dotImages.Length && dotImages[i]) dotImages[i].enabled = true; }

    // ── Continuous rotation wobble while rolling ──────────────────
    IEnumerator WobbleRoutine()
    {
        float t = 0f;
        Vector2 startPos = diceRect.anchoredPosition;
        while (true)
        {
            t += Time.deltaTime * 20f;
            
            // Tumbling 3D-like rotation on all axes
            float xAngle = Mathf.Sin(t * 0.7f) * 35f;
            float yAngle = Mathf.Cos(t * 0.8f) * 35f;
            float zAngle = Mathf.Sin(t * 1.1f) * 45f;
            
            if (diceRect) 
            {
                diceRect.localRotation = Quaternion.Euler(xAngle, yAngle, zAngle);
                
                // Jittery bounce-in-place
                float xOff = Mathf.Sin(t * 2.1f) * 12f;
                float yOff = Mathf.Abs(Mathf.Cos(t * 1.8f)) * 12f;
                diceRect.anchoredPosition = startPos + new Vector2(xOff, yOff);
            }
            yield return null;
        }
    }

    // ── Quick scale punch on each face change ───────────────────────
    void PunchScale(float amount)
    {
        if (diceRect) StartCoroutine(PunchRoutine(amount));
    }

    IEnumerator PunchRoutine(float amount)
    {
        if (diceRect == null) yield break;
        float half = 0.04f;
        // Scale up
        float e = 0f;
        while (e < half)
        {
            diceRect.localScale = _baseScale * (1f + amount * (e / half));
            e += Time.deltaTime; yield return null;
        }
        // Scale back
        e = 0f;
        while (e < half)
        {
            diceRect.localScale = _baseScale * (1f + amount * (1f - e / half));
            e += Time.deltaTime; yield return null;
        }
        diceRect.localScale = _baseScale;
    }

    // ── Landing bounce (overshoot then settle) ──────────────────────
    IEnumerator BounceIn()
    {
        if (diceRect == null) yield break;

        float[] keyScales = { 0.5f, 1.18f, 0.92f, 1.07f, 0.97f, 1.0f };
        float   stepTime  = 0.07f;

        foreach (float s in keyScales)
        {
            float e = 0f;
            Vector3 from = diceRect.localScale;
            Vector3 to   = _baseScale * s;
            while (e < stepTime)
            {
                diceRect.localScale = Vector3.Lerp(from, to, e / stepTime);
                e += Time.deltaTime; yield return null;
            }
            diceRect.localScale = to;
        }
        diceRect.localScale = _baseScale;
    }
}
