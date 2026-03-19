using UnityEngine;

public class UI_BoardGenerator : MonoBehaviour
{
    public Transform boardParent;
    public float tileSize;
    public GameObject tilePrefab;

    public void GenerateBoard()
    {
        for (int x = 0; x < 15; x++)
        {
            for (int y = 0; y < 15; y++)
            {
                GameObject tile;
                if (tilePrefab != null) {
                    tile = Instantiate(tilePrefab, boardParent);
                } else {
                    tile = new GameObject($"Tile_{x}_{y}", typeof(RectTransform));
                    tile.transform.SetParent(boardParent, false);
                }
                
                tile.name = $"Tile_{x}_{y}";
                RectTransform rt = tile.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(x * tileSize, -y * tileSize);
                rt.sizeDelta = new Vector2(tileSize, tileSize);
                
                // Keep them purely logical for pathfinding (invisible)
            }
        }
    }
}
