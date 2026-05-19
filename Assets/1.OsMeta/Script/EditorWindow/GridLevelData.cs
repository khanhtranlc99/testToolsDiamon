using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GridLevelData", menuName = "Jewel Coloring/Grid Level Data")]
public class GridLevelData : ScriptableObject
{
    public Sprite thumb;
    public List<OpenBlockTargetData> openBlockTargetDatas = new List<OpenBlockTargetData>();
    public List<OpenTargetId> openTargetIds = new List<OpenTargetId>();
    public int gridWidth = 12;
    public int gridHeight = 12;
    public float cellSize = 0.1f;
    [Tooltip("Luôn nối 8 hướng khi spawn level (LevelController). Giữ field để không vỡ asset cũ.")]
    public bool connectBlockNeighborsDiagonally = true;
    public bool centerGrid = true;
    public List<GameObject> prefabPalette = new List<GameObject>();
    public List<GridLevelCellData> cells = new List<GridLevelCellData>();
    public List<GridLevelSpawnCellData> spawnCells = new List<GridLevelSpawnCellData>();
}

[Serializable]
public class GridLevelCellData
{
    public int x;
    public int y;
    public int prefabIndex;
}

[Serializable]
public class GridLevelSpawnCellData
{
    public int x;
    public int y;
    public GameObject basePrefab;
    public GameObject dotPrefab;
}
[Serializable]
public class OpenBlockTargetData
{
 
   public float percent;
   public int numb;
}

[Serializable]
public class OpenTargetId
{
    public string name;
    public int id;
    public int numb;

}