using UnityEngine;

/// <summary>
/// Simple data container for a player. Movement logic is handled by GameManager.
/// </summary>
[System.Serializable]
public class Player
{
    public int    PlayerId;
    public Color  PlayerColor;
    public string PlayerName;
    public bool   IsBot;
    public bool   IsActive;
}
