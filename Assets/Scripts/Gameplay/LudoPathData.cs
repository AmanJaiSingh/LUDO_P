using UnityEngine;
using System.Collections.Generic;

public class LudoPathData : MonoBehaviour
{
    public static LudoPathData Instance { get; private set; }

    public List<Vector2Int> redPath = new List<Vector2Int>();
    public List<Vector2Int> bluePath = new List<Vector2Int>();
    public List<Vector2Int> yellowPath = new List<Vector2Int>();
    public List<Vector2Int> greenPath = new List<Vector2Int>();

    void Awake()
    {
        Instance = this;
        GeneratePaths();
    }

    void GeneratePaths()
    {
        // Complete mathematically robust master path for Ludo 15x15
        List<Vector2Int> masterTrack = new List<Vector2Int>() {
            new(1,6), new(2,6), new(3,6), new(4,6), new(5,6), // Red top half
            new(6,5), new(6,4), new(6,3), new(6,2), new(6,1), new(6,0), // Red vertical up
            new(7,0), new(8,0), // Top right corner
            new(8,1), new(8,2), new(8,3), new(8,4), new(8,5), // Green vertical down
            new(9,6), new(10,6), new(11,6), new(12,6), new(13,6), new(14,6), // Green right half
            new(14,7), new(14,8), // Right bottom corner
            new(13,8), new(12,8), new(11,8), new(10,8), new(9,8), // Yellow left half
            new(8,9), new(8,10), new(8,11), new(8,12), new(8,13), new(8,14), // Yellow vertical down
            new(7,14), new(6,14), // Bottom left corner
            new(6,13), new(6,12), new(6,11), new(6,10), new(6,9), // Blue vertical up
            new(5,8), new(4,8), new(3,8), new(2,8), new(1,8), new(0,8), // Blue left half
            new(0,7), new(0,6) // Left top corner
        };

        // Standard offsets
        redPath.AddRange(GetPathFromMaster(masterTrack, 0));
        redPath.AddRange(new List<Vector2Int> { new(1,7), new(2,7), new(3,7), new(4,7), new(5,7), new(6,7) }); // Home

        greenPath.AddRange(GetPathFromMaster(masterTrack, 13));
        greenPath.AddRange(new List<Vector2Int> { new(7,1), new(7,2), new(7,3), new(7,4), new(7,5), new(7,6) });

        yellowPath.AddRange(GetPathFromMaster(masterTrack, 26));
        yellowPath.AddRange(new List<Vector2Int> { new(13,7), new(12,7), new(11,7), new(10,7), new(9,7), new(8,7) });

        bluePath.AddRange(GetPathFromMaster(masterTrack, 39));
        bluePath.AddRange(new List<Vector2Int> { new(7,13), new(7,12), new(7,11), new(7,10), new(7,9), new(7,8) });
    }

    List<Vector2Int> GetPathFromMaster(List<Vector2Int> master, int offset)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        for (int i = 0; i < 51; i++) // 51 steps before turning home
        {
            path.Add(master[(i + offset) % master.Count]);
        }
        return path;
    }
}
