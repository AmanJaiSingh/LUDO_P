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
    [Header("3D Dice Face Sprites (1 to 6)")]
    public Sprite[] diceFaces;

    [Header("References")]
    public RectTransform diceRect;
    private Image diceImage;

    private Vector3 _baseScale;
    private Vector2 _startPos;

    void Start()
    {
        if (!diceRect) diceRect = GetComponent<RectTransform>();
        diceImage = GetComponent<Image>();
        _baseScale = diceRect ? diceRect.localScale : Vector3.one;
        if (diceRect) _startPos = diceRect.anchoredPosition;
    }

    // ── Public roll routine ─────────────────────────────────────────
    public IEnumerator RollDiceAnimation(System.Action<int> onComplete)
    {
        if (!diceRect) diceRect = GetComponent<RectTransform>();
        _startPos = diceRect.anchoredPosition;

        float dur = 1.1f;
        var rollAnim = StartCoroutine(LevitateAndSpin3D(dur));

        // Fast → slow flickering (0.02s → 0.20s)
        float elapsed = 0;
        while (elapsed < dur)
        {
            float t = elapsed / dur;
            float interval = Mathf.Lerp(0.022f, 0.20f, t * t);
            ShowFace(Random.Range(1, 7));
            yield return new WaitForSeconds(interval);
            elapsed += interval;
        }

        // Snap back position & rotation when landing
        if (diceRect) { diceRect.localRotation = Quaternion.identity; diceRect.anchoredPosition = _startPos; }

        int result = Random.Range(1, 7);
        // Boost the probability of rolling a 6 to ~25%.
        // Base chance is 16.6%. If we didn't naturally roll a 6, a 10% force chance 
        // adds another ~8.4%, bringing the total probability to exactly 25%.
        if (result != 6 && Random.value < 0.1f) result = 6;
        
        ShowFace(result);
        yield return StartCoroutine(SnapBounce());
        yield return new WaitForSeconds(0.28f);
        onComplete?.Invoke(result);
    }

    // ── Show face ───────────────────────────────────────────────────
    public void ShowFace(int n)
    {
        if (diceFaces == null || diceFaces.Length < 6) return;
        if (!diceImage) diceImage = GetComponent<Image>();
        
        int idx = Mathf.Clamp(n - 1, 0, 5);
        if (diceImage && diceFaces[idx] != null)
        {
            diceImage.sprite = diceFaces[idx];
        }
    }

    // ── 3D Levitation, Spin and drop ───────────────
    IEnumerator LevitateAndSpin3D(float dur)
    {
        float elapsed = 0;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur; // 0 to 1

            // 1. Levitation (Sine curve: 0 -> 1 -> 0)
            // Peaks at t=0.5 (Scale up to 1.8x, move Y up by 160 pixels)
            float elevation = Mathf.Sin(t * Mathf.PI); 

            if (diceRect)
            {
                // Scale up as it lifts "closer" to the camera
                diceRect.localScale = _baseScale * Mathf.Lerp(1f, 1.8f, elevation);

                // Upwards lift + random rapid shaking 
                float shakeX = Random.Range(-8f, 8f) * elevation; // reduced shake
                float liftY = elevation * 160f; 
                diceRect.anchoredPosition = _startPos + new Vector2(shakeX, liftY);

                // CRITICAL: We NEVER rotate an isometric 3D Sprite on Z, X, or Y. 
                // Doing so immediately makes it look like a flat piece of paper spinning on a desk!
                // The true 3D "tumble" is handled by the rapid ShowFace(1..6) swaps occurring
                // in the `RollDiceAnimation` coroutine outside of this method.
                diceRect.localRotation = Quaternion.identity;
            }

            yield return null;
        }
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
