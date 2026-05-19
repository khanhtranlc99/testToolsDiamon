using UnityEngine;

public class GridLevelLoader : MonoBehaviour
{
    public GridLevelData levelData;
    public bool loadOnStart = true;
    public bool clearChildrenBeforeLoad = true;

    private void Start()
    {
        if (loadOnStart)
        {
            LoadLevel();
        }
    }

    [ContextMenu("Load Level")]
    public void LoadLevel()
    {
        if (levelData == null)
        {
            Debug.LogError("GridLevelLoader thiếu levelData.");
            return;
        }

        if (clearChildrenBeforeLoad)
        {
            ClearChildren();
        }

        Vector3 offset = levelData.centerGrid
            ? new Vector3((levelData.gridWidth - 1) / 2f, (levelData.gridHeight - 1) / 2f, 0f)
            : Vector3.zero;

        for (int i = 0; i < levelData.cells.Count; i++)
        {
            GridLevelCellData cell = levelData.cells[i];
            if (cell.prefabIndex < 0 || cell.prefabIndex >= levelData.prefabPalette.Count)
                continue;

            GameObject prefab = levelData.prefabPalette[cell.prefabIndex];
            if (prefab == null)
                continue;

            Vector3 pos = (new Vector3(cell.x, cell.y, 0f) - offset) * levelData.cellSize;
            GameObject instance = Instantiate(prefab, transform);
            instance.transform.localPosition = pos;
        }
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            Destroy(child.gameObject);
        }
    }
}
