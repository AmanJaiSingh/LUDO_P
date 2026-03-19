using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Attached to each token GameObject.
/// On click, forwards the event to the GameManager with this token's player color and id.
/// </summary>
public class TokenController : MonoBehaviour, IPointerClickHandler
{
    public int PlayerId; // 0=Red, 1=Green, 2=Yellow, 3=Blue
    public int TokenId;  // 0-3

    static readonly string[] ColorNames = { "RED", "GREEN", "YELLOW", "BLUE" };

    public void OnPointerClick(PointerEventData eventData)
    {
        if (GameManager.Instance == null) return;
        string color = (PlayerId >= 0 && PlayerId < ColorNames.Length) ? ColorNames[PlayerId] : "RED";
        GameManager.Instance.OnTokenClicked(color, TokenId);
    }
}
