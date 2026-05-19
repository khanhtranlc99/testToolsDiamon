using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;

public class ImageToGridWindow : EditorWindow
{
    private const string BasePrefabFolder = "Assets/1.OsMeta/Prefab/Base";
    private const string DotPrefabFolder = "Assets/1.OsMeta/Prefab/Dot";

    private enum PaintTool
    {
        Base,
        Dot,
        Eraser
    }

    private const int EmptyCell = -1;

    private readonly List<GameObject> basePalette = new List<GameObject>();
    private readonly List<GameObject> prefabPalette = new List<GameObject>();
    private readonly Dictionary<GameObject, Texture2D> prefabPreviewCache = new Dictionary<GameObject, Texture2D>();
    private Vector2 windowScroll;
    private Vector2 basePaletteScroll;
    private Vector2 paletteScroll;
    private Vector2 gridScroll;

    private int selectedBaseIndex = EmptyCell;
    private int selectedPaletteIndex = EmptyCell;
    private PaintTool selectedTool = PaintTool.Eraser;
    private bool isDragPainting;
    private PaintTool dragPaintTool = PaintTool.Eraser;
    private int dragPaintValue = EmptyCell;
    private GameObject dragBasePrefab;
    private int gridWidth = 12;
    private int gridHeight = 12;
    private float cellSize = 2.4f;
    private bool centerGrid = true;
    private int painterCellButtonSize = 28;
    private float gridViewportHeight = 360f;
    private int[] dotCells = Array.Empty<int>();
    private GameObject[] baseCells = Array.Empty<GameObject>();
    private GridLevelData editingLevelData;

    [MenuItem("Tools/Image To Grid")]
    public static void ShowWindow()
    {
        GetWindow<ImageToGridWindow>("Image To Grid");
    }

    private void OnGUI()
    {
        if (Event.current.rawType == EventType.MouseUp)
        {
            isDragPainting = false;
        }

        windowScroll = EditorGUILayout.BeginScrollView(windowScroll);
        float columnWidth = Mathf.Max(280f, (position.width - 48f) * 0.5f);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));
        DrawLevelDataSection();
        EditorGUILayout.EndVertical();

        EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));
        DrawGridSettings();
        EditorGUILayout.EndVertical();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));
        DrawBasePaletteSection();
        EditorGUILayout.EndVertical();

        EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));
        DrawDotPaletteSection();
        EditorGUILayout.EndVertical();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8);
        DrawGridSection();
        EditorGUILayout.Space(8);
        DrawExportButtons();
        EditorGUILayout.EndScrollView();
    }

    private void OnEnable()
    {
        EnsureGridInitialized();
        AutoLoadBasePalette();
        AutoLoadDotPalette();
    }

    private void DrawLevelDataSection()
    {
        GUILayout.Label("Level Asset", EditorStyles.boldLabel);
        var newData = (GridLevelData)EditorGUILayout.ObjectField(
            "Editing Asset",
            editingLevelData,
            typeof(GridLevelData),
            false
        );

        if (newData != editingLevelData)
        {
            editingLevelData = newData;
            if (editingLevelData != null)
            {
                ImportFromLevelData(editingLevelData);
            }
        }

        if (GUILayout.Button("Create New Empty Grid"))
        {
            ResetGrid();
        }
    }

    private void DrawGridSettings()
    {
        // GUILayout.Label("Region 3 - Grid Settings", EditorStyles.boldLabel);
        int newWidth = Mathf.Max(1, EditorGUILayout.IntField("Width", gridWidth));
        int newHeight = Mathf.Max(1, EditorGUILayout.IntField("Height", gridHeight));
        // cellSize = Mathf.Max(0.01f, EditorGUILayout.FloatField("Cell Size", cellSize));
        centerGrid = EditorGUILayout.Toggle("Center Grid", centerGrid);
        painterCellButtonSize = Mathf.Clamp(EditorGUILayout.IntSlider("Grid Zoom", painterCellButtonSize, 16, 44), 16, 44);
        gridViewportHeight = EditorGUILayout.Slider("Grid View Height", gridViewportHeight, 180f, 650f);

        if (newWidth != gridWidth || newHeight != gridHeight)
        {
            ResizeGrid(newWidth, newHeight);
        }
    }

    private void DrawBasePaletteSection()
    {
        // GUILayout.Label("Region 1 - Base Menu", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Auto Folder: {BasePrefabFolder}");
        if (GUILayout.Button("Reload Base", GUILayout.Width(110)))
        {
            AutoLoadBasePalette();
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(6);
        basePaletteScroll = EditorGUILayout.BeginScrollView(basePaletteScroll, GUILayout.Height(140));

        Dictionary<string, int> baseRequiredByColor = BuildBaseRequiredCounterByColorName();

        for (int i = 0; i < basePalette.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            bool isSelected = selectedTool == PaintTool.Base && selectedBaseIndex == i;
            GUI.backgroundColor = isSelected ? new Color(0.4f, 0.9f, 0.4f) : Color.white;
            if (GUILayout.Button(isSelected ? "Selected" : "Use", GUILayout.Width(70)))
            {
                selectedBaseIndex = i;
                selectedTool = PaintTool.Base;
            }
            GUI.backgroundColor = Color.white;

            string colorName = basePalette[i] != null ? NormalizeName(basePalette[i].name) : string.Empty;
            baseRequiredByColor.TryGetValue(colorName, out int baseCount);
            string displayName = $"{GetDisplayNameFromPrefab(basePalette[i])} ({baseCount})";
            basePalette[i] = (GameObject)EditorGUILayout.ObjectField(displayName, basePalette[i], typeof(GameObject), false);

            if (GUILayout.Button("X", GUILayout.Width(24)))
            {
                RemoveBasePaletteAt(i);
                EditorGUILayout.EndHorizontal();
                break;
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawDotPaletteSection()
    {
        // GUILayout.Label("Region 2 - Dot Menu", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Auto Folder: {DotPrefabFolder}");
        if (GUILayout.Button("Reload Dot", GUILayout.Width(110)))
        {
            AutoLoadDotPalette();
        }
        EditorGUILayout.EndHorizontal();

        GameObject selectedBase = GetSelectedBasePrefab();
        bool hasSelectedBase = selectedBase != null;
        if (!hasSelectedBase)
        {
            EditorGUILayout.HelpBox("Hãy chọn Base ở vùng 1 trước. Dot đang bị khóa.", MessageType.Info);
        }

        EditorGUI.BeginDisabledGroup(!hasSelectedBase);
        EditorGUILayout.Space(10);
        paletteScroll = EditorGUILayout.BeginScrollView(paletteScroll, GUILayout.Height(160));

        Dictionary<string, int> requiredByColor = BuildBaseRequiredCounterByColorName();
        Dictionary<string, int> usedByColor = BuildDotUsageCounterByColorName();
        for (int i = 0; i < prefabPalette.Count; i++)
        {
            string colorName = prefabPalette[i] != null ? NormalizeName(prefabPalette[i].name) : string.Empty;
            requiredByColor.TryGetValue(colorName, out int requiredCount);
            if (requiredCount <= 0)
                continue;

            EditorGUILayout.BeginHorizontal();
            bool isAvailable = IsDotSelectable(i, requiredByColor);
            bool isSelected = selectedTool == PaintTool.Dot && selectedPaletteIndex == i;
            EditorGUI.BeginDisabledGroup(!isAvailable);
            GUI.backgroundColor = isSelected ? new Color(0.4f, 0.9f, 0.4f) : Color.white;
            if (GUILayout.Button(isSelected ? "Selected" : "Use", GUILayout.Width(70)))
            {
                selectedPaletteIndex = i;
                selectedTool = PaintTool.Dot;
            }
            GUI.backgroundColor = Color.white;
            EditorGUI.EndDisabledGroup();

            usedByColor.TryGetValue(colorName, out int usedCount);
            string displayName = $"{GetDisplayNameFromPrefab(prefabPalette[i])} ({usedCount}/{requiredCount})";

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.ObjectField(
                displayName,
                prefabPalette[i],
                typeof(GameObject),
                false
            );
            EditorGUI.EndDisabledGroup();

            if (requiredCount > 0 && usedCount >= requiredCount)
            {
                GUILayout.Label("FULL", GUILayout.Width(38));
            }
            else
            {
                GUILayout.Label(string.Empty, GUILayout.Width(38));
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Eraser"))
        {
            selectedTool = PaintTool.Eraser;
        }
        EditorGUILayout.EndHorizontal();
        EditorGUI.EndDisabledGroup();
    }

    private void DrawBaseDropArea()
    {
        Rect dropRect = GUILayoutUtility.GetRect(0f, 42f, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "Drop Base Prefabs Here");

        Event evt = Event.current;
        if (!dropRect.Contains(evt.mousePosition))
            return;

        if (evt.type == EventType.DragUpdated)
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.Use();
        }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            int importedCount = 0;

            foreach (UnityEngine.Object dragged in DragAndDrop.objectReferences)
            {
                if (!(dragged is GameObject prefab))
                    continue;
                if (!PrefabUtility.IsPartOfPrefabAsset(prefab))
                    continue;
                if (basePalette.Contains(prefab))
                    continue;

                basePalette.Add(prefab);
                importedCount++;
            }

            if (importedCount > 0)
            {
                Repaint();
                Debug.Log($"Đã import {importedCount} base prefab vào palette.");
            }

            evt.Use();
        }
    }

    private void AutoLoadBasePalette()
    {
        GameObject previousSelected = GetSelectedBasePrefab();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { BasePrefabFolder });
        List<GameObject> loaded = new List<GameObject>();

        if (guids != null)
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    loaded.Add(prefab);
                }
            }
        }

        loaded.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        basePalette.Clear();
        basePalette.AddRange(loaded);

        if (previousSelected != null)
        {
            selectedBaseIndex = basePalette.IndexOf(previousSelected);
        }

        if (selectedBaseIndex < 0 || selectedBaseIndex >= basePalette.Count)
        {
            selectedBaseIndex = EmptyCell;
            if (selectedTool == PaintTool.Base)
            {
                selectedTool = PaintTool.Eraser;
            }
        }
    }

    private void AutoLoadDotPalette()
    {
        GameObject previousSelected = null;
        if (selectedPaletteIndex >= 0 && selectedPaletteIndex < prefabPalette.Count)
            previousSelected = prefabPalette[selectedPaletteIndex];

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { DotPrefabFolder });
        List<GameObject> loaded = new List<GameObject>();

        if (guids != null)
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    loaded.Add(prefab);
            }
        }

        loaded.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        prefabPalette.Clear();
        prefabPalette.AddRange(loaded);
        prefabPreviewCache.Clear();

        if (previousSelected != null)
            selectedPaletteIndex = prefabPalette.IndexOf(previousSelected);

        if (selectedPaletteIndex < 0 || selectedPaletteIndex >= prefabPalette.Count)
        {
            selectedPaletteIndex = EmptyCell;
            if (selectedTool == PaintTool.Dot)
                selectedTool = PaintTool.Eraser;
        }
    }

    private void DrawPaletteDropArea()
    {
        Rect dropRect = GUILayoutUtility.GetRect(0f, 42f, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "Drop Prefabs Here");

        Event evt = Event.current;
        if (!dropRect.Contains(evt.mousePosition))
            return;

        if (evt.type == EventType.DragUpdated)
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.Use();
        }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            int importedCount = 0;

            foreach (UnityEngine.Object dragged in DragAndDrop.objectReferences)
            {
                if (!(dragged is GameObject prefab))
                    continue;
                if (!PrefabUtility.IsPartOfPrefabAsset(prefab))
                    continue;
                if (prefabPalette.Contains(prefab))
                    continue;

                prefabPalette.Add(prefab);
                importedCount++;
            }

            if (importedCount > 0)
            {
                Repaint();
                Debug.Log($"Đã import {importedCount} prefab vào palette.");
            }

            evt.Use();
        }
    }

    private void DrawGridSection()
    {
        GUILayout.Label("Grid Painter", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Vẽ Base trước, Dot cùng màu mới được đặt. Dot không vượt quá số Base cùng màu.",
            MessageType.Info
        );

        gridScroll = EditorGUILayout.BeginScrollView(
            gridScroll,
            true,
            true,
            GUILayout.Height(gridViewportHeight)
        );
        float cellButtonWidth = painterCellButtonSize;
        float cellButtonHeight = painterCellButtonSize;
        float contentWidth = gridWidth * (cellButtonWidth + 4f) + 10f;
        float contentHeight = gridHeight * (cellButtonHeight + 4f) + 10f;
        float viewportWidth = Mathf.Max(100f, position.width - 40f);
        float drawAreaWidth = Mathf.Max(contentWidth, viewportWidth);
        Rect contentRect = GUILayoutUtility.GetRect(drawAreaWidth, contentHeight);
        float startX = contentRect.x + Mathf.Max(0f, (drawAreaWidth - contentWidth) * 0.5f);
        Event evt = Event.current;

        for (int y = gridHeight - 1; y >= 0; y--)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int index = GetCellIndex(x, y);
                int paletteIndex = dotCells[index];
                GameObject basePrefab = baseCells[index];
                float drawX = startX + x * (cellButtonWidth + 4f);
                float drawY = contentRect.y + (gridHeight - 1 - y) * (cellButtonHeight + 4f);
                Rect cellRect = new Rect(drawX, drawY, cellButtonWidth, cellButtonHeight);

                DrawCellVisual(cellRect, basePrefab, paletteIndex);
                HandleCellPaintInput(cellRect, index, evt);
            }
        }
        EditorGUILayout.EndScrollView();

        
    }

    private void HandleCellPaintInput(Rect cellRect, int cellIndex, Event evt)
    {
        if (!cellRect.Contains(evt.mousePosition))
            return;

        if (evt.rawType == EventType.MouseDown && evt.button == 0)
        {
            isDragPainting = true;
            dragPaintTool = selectedTool;
            dragPaintValue = selectedPaletteIndex;
            dragBasePrefab = GetSelectedBasePrefab();
            ApplyPaintToCell(cellIndex, dragPaintTool, dragPaintValue, dragBasePrefab);
            Repaint();
            evt.Use();
            return;
        }

        if (evt.rawType == EventType.MouseDown && evt.button == 1)
        {
            isDragPainting = true;
            dragPaintTool = PaintTool.Eraser;
            dragPaintValue = EmptyCell;
            dragBasePrefab = null;
            ApplyPaintToCell(cellIndex, dragPaintTool, dragPaintValue, dragBasePrefab);
            Repaint();
            evt.Use();
            return;
        }

        if (evt.rawType == EventType.MouseDrag && isDragPainting)
        {
            if (ApplyPaintToCell(cellIndex, dragPaintTool, dragPaintValue, dragBasePrefab))
                Repaint();
            evt.Use();
        }
    }

    private bool ApplyPaintToCell(int cellIndex, PaintTool tool, int dotPaletteIndex, GameObject basePrefab)
    {
        if (cellIndex < 0 || cellIndex >= dotCells.Length)
            return false;

        if (tool == PaintTool.Eraser)
        {
            bool changed = dotCells[cellIndex] != EmptyCell || baseCells[cellIndex] != null;
            dotCells[cellIndex] = EmptyCell;
            baseCells[cellIndex] = null;
            return changed;
        }

        if (tool == PaintTool.Base)
        {
            if (basePrefab == null)
                return false;
            bool changed = baseCells[cellIndex] != basePrefab;
            baseCells[cellIndex] = basePrefab;

            int currentDot = dotCells[cellIndex];
            if (!CanKeepDotOnCell(currentDot, cellIndex))
            {
                dotCells[cellIndex] = EmptyCell;
                changed = true;
            }
            return changed;
        }

        if (tool == PaintTool.Dot)
        {
            if (!CanPlaceDotWithinLimit(dotPaletteIndex, cellIndex))
                return false;
            if (dotCells[cellIndex] == dotPaletteIndex)
                return false;
            dotCells[cellIndex] = dotPaletteIndex;
            return true;
        }

        return false;
    }

    private GameObject GetSelectedBasePrefab()
    {
        if (selectedBaseIndex < 0 || selectedBaseIndex >= basePalette.Count)
            return null;
        return basePalette[selectedBaseIndex];
    }

    private void DrawExportButtons()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Export Level Asset"))
        {
            if (!ValidateBaseDotUsageBeforeOutput())
            {
                EditorGUILayout.EndHorizontal();
                return;
            }
            ExportLevelAsset();
        }

        if (GUILayout.Button("Preview In Scene"))
        {
            if (!ValidateBaseDotUsageBeforeOutput())
            {
                EditorGUILayout.EndHorizontal();
                return;
            }
            PreviewInScene();
        }
        EditorGUILayout.EndHorizontal();
    }

    private bool ValidateBaseDotUsageBeforeOutput()
    {
        Dictionary<string, int> requiredByColor = BuildBaseRequiredCounterByColorName();
        Dictionary<string, int> usedByColor = BuildDotUsageCounterByColorName();
        List<string> issues = new List<string>();

        if (requiredByColor.Count == 0)
        {
            string msg = "Không thể xuất/preview: chưa có Base nào trên grid.";
            Debug.LogWarning(msg);
            EditorUtility.DisplayDialog("Thiếu dữ liệu Base", msg, "OK");
            return false;
        }

        foreach (KeyValuePair<string, int> pair in requiredByColor)
        {
            usedByColor.TryGetValue(pair.Key, out int usedCount);
            if (usedCount != pair.Value)
            {
                issues.Add($"{ToDisplayName(pair.Key)}: Dot/Base = {usedCount}/{pair.Value}");
            }
        }

        foreach (KeyValuePair<string, int> pair in usedByColor)
        {
            if (!requiredByColor.ContainsKey(pair.Key))
            {
                issues.Add($"{ToDisplayName(pair.Key)}: Dot/Base = {pair.Value}/0");
            }
        }

        if (issues.Count == 0)
            return true;

        string message = "Không thể xuất/preview vì Base và Dot chưa dùng hết theo màu:\n- " + string.Join("\n- ", issues);
        Debug.LogWarning(message);
        EditorUtility.DisplayDialog("Chưa thể xuất / preview", message, "OK");
        return false;
    }

    private void PreviewInScene()
    {
        var root = new GameObject("Preview_Grid_Level");
        Undo.RegisterCreatedObjectUndo(root, "Create Grid Preview");
        SpawnCells(root.transform);
        Selection.activeGameObject = root;
    }

    private void ExportLevelAsset()
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "Save Grid Level",
            "GridLevelData",
            "asset",
            "Chọn nơi lưu level asset"
        );

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        var levelData = ScriptableObject.CreateInstance<GridLevelData>();
        WriteToLevelData(levelData);
        AssetDatabase.CreateAsset(levelData, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        editingLevelData = levelData;

        EditorGUIUtility.PingObject(levelData);
        string successLog = $"Đã export level: {path}";
        Debug.Log(successLog);
    }

    private void WriteToLevelData(GridLevelData levelData)
    {
        levelData.gridWidth = gridWidth;
        levelData.gridHeight = gridHeight;
        levelData.cellSize = cellSize;
        levelData.centerGrid = centerGrid;
        levelData.prefabPalette = new List<GameObject>(prefabPalette);
        levelData.cells.Clear();
        levelData.spawnCells.Clear();

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int cellIndex = GetCellIndex(x, y);
                int paletteIndex = dotCells[cellIndex];
                GameObject dotPrefab = null;
                if (paletteIndex >= 0 && paletteIndex < prefabPalette.Count)
                    dotPrefab = prefabPalette[paletteIndex];

                if (paletteIndex != EmptyCell)
                {
                    levelData.cells.Add(
                        new GridLevelCellData
                        {
                            x = x,
                            y = y,
                            prefabIndex = paletteIndex
                        }
                    );
                }

                GameObject basePrefab = baseCells[cellIndex];
                if (basePrefab == null && dotPrefab == null)
                    continue;

                levelData.spawnCells.Add(new GridLevelSpawnCellData
                {
                    x = x,
                    y = y,
                    basePrefab = basePrefab,
                    dotPrefab = dotPrefab
                });
            }
        }
        EditorUtility.SetDirty(levelData);
    }

    private void ImportFromLevelData(GridLevelData levelData)
    {
        gridWidth = Mathf.Max(1, levelData.gridWidth);
        gridHeight = Mathf.Max(1, levelData.gridHeight);
        cellSize = Mathf.Max(0.01f, levelData.cellSize);
        centerGrid = levelData.centerGrid;

        prefabPalette.Clear();
        prefabPalette.AddRange(levelData.prefabPalette);
        prefabPreviewCache.Clear();

        EnsureGridInitialized();

        for (int i = 0; i < dotCells.Length; i++)
        {
            dotCells[i] = EmptyCell;
            baseCells[i] = null;
        }

        for (int i = 0; i < levelData.spawnCells.Count; i++)
        {
            GridLevelSpawnCellData cellData = levelData.spawnCells[i];
            if (!IsInBounds(cellData.x, cellData.y))
                continue;
            int index = GetCellIndex(cellData.x, cellData.y);
            baseCells[index] = cellData.basePrefab;

            if (cellData.dotPrefab == null)
                continue;
            int paletteIndex = prefabPalette.IndexOf(cellData.dotPrefab);
            if (paletteIndex >= 0)
            {
                dotCells[index] = paletteIndex;
            }
        }

        if (levelData.spawnCells == null || levelData.spawnCells.Count == 0)
        {
            for (int i = 0; i < levelData.cells.Count; i++)
            {
                GridLevelCellData cellData = levelData.cells[i];
                if (!IsInBounds(cellData.x, cellData.y))
                    continue;
                if (cellData.prefabIndex < 0 || cellData.prefabIndex >= prefabPalette.Count)
                    continue;

                dotCells[GetCellIndex(cellData.x, cellData.y)] = cellData.prefabIndex;
            }
        }
    }

    private void SpawnCells(Transform parent)
    {
        Vector3 offset = centerGrid
            ? new Vector3((gridWidth - 1) / 2f, (gridHeight - 1) / 2f, 0f)
            : Vector3.zero;

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                Vector3 pos = (new Vector3(x, y, 0f) - offset) * cellSize;
                int cellIndex = GetCellIndex(x, y);
                GameObject basePrefab = baseCells[cellIndex];
                if (basePrefab != null)
                {
                    GameObject baseGo = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                    baseGo.transform.SetParent(parent, false);
                    baseGo.transform.localPosition = pos;
                }

                int dotIndex = dotCells[cellIndex];
                if (dotIndex < 0 || dotIndex >= prefabPalette.Count)
                    continue;
                GameObject dotPrefab = prefabPalette[dotIndex];
                if (dotPrefab == null)
                    continue;

                GameObject dotGo = (GameObject)PrefabUtility.InstantiatePrefab(dotPrefab);
                dotGo.transform.SetParent(parent, false);
                dotGo.transform.localPosition = pos;
            }
        }
    }

    private void ResetGrid()
    {
        gridWidth = 12;
        gridHeight = 12;
        EnsureGridInitialized();
        for (int i = 0; i < dotCells.Length; i++)
        {
            dotCells[i] = EmptyCell;
            baseCells[i] = null;
        }
    }

    private void ResizeGrid(int newWidth, int newHeight)
    {
        int[] oldDotCells = dotCells;
        GameObject[] oldBaseCells = baseCells;
        int oldWidth = gridWidth;
        int oldHeight = gridHeight;

        gridWidth = newWidth;
        gridHeight = newHeight;
        dotCells = new int[gridWidth * gridHeight];
        baseCells = new GameObject[gridWidth * gridHeight];
        for (int i = 0; i < dotCells.Length; i++)
        {
            dotCells[i] = EmptyCell;
            baseCells[i] = null;
        }

        int copyWidth = Mathf.Min(oldWidth, gridWidth);
        int copyHeight = Mathf.Min(oldHeight, gridHeight);
        for (int y = 0; y < copyHeight; y++)
        {
            for (int x = 0; x < copyWidth; x++)
            {
                int oldIndex = x + y * oldWidth;
                int newIndex = x + y * gridWidth;
                if (oldIndex < oldDotCells.Length && newIndex < dotCells.Length)
                {
                    dotCells[newIndex] = oldDotCells[oldIndex];
                    if (oldBaseCells != null && oldIndex < oldBaseCells.Length)
                        baseCells[newIndex] = oldBaseCells[oldIndex];
                }
            }
        }
    }

    private void EnsureGridInitialized()
    {
        int requiredSize = Mathf.Max(1, gridWidth * gridHeight);
        if (dotCells == null || dotCells.Length != requiredSize)
        {
            dotCells = new int[requiredSize];
            baseCells = new GameObject[requiredSize];
            for (int i = 0; i < dotCells.Length; i++)
            {
                dotCells[i] = EmptyCell;
                baseCells[i] = null;
            }
        }
    }

    private void RemovePaletteAt(int index)
    {
        prefabPalette.RemoveAt(index);
        if (selectedPaletteIndex == index)
        {
            selectedPaletteIndex = EmptyCell;
        }
        else if (selectedPaletteIndex > index)
        {
            selectedPaletteIndex--;
        }

        for (int i = 0; i < dotCells.Length; i++)
        {
            if (dotCells[i] == index)
            {
                dotCells[i] = EmptyCell;
            }
            else if (dotCells[i] > index)
            {
                dotCells[i]--;
            }
        }
    }

    private void RemoveBasePaletteAt(int index)
    {
        if (index < 0 || index >= basePalette.Count)
            return;

        GameObject removed = basePalette[index];
        basePalette.RemoveAt(index);
        if (selectedBaseIndex == index)
            selectedBaseIndex = EmptyCell;
        else if (selectedBaseIndex > index)
            selectedBaseIndex--;

        for (int i = 0; i < baseCells.Length; i++)
        {
            if (baseCells[i] == removed)
            {
                baseCells[i] = null;
                dotCells[i] = EmptyCell;
            }
        }
    }

    private int GetCellIndex(int x, int y)
    {
        return x + y * gridWidth;
    }

    private bool IsInBounds(int x, int y)
    {
        return x >= 0 && x < gridWidth && y >= 0 && y < gridHeight;
    }

    private void DrawCellVisual(Rect rect, GameObject basePrefab, int dotPaletteIndex)
    {
        GUI.Box(rect, GUIContent.none, EditorStyles.miniButton);
        DrawPrefabPreviewInRect(basePrefab, rect, 1f);
        if (dotPaletteIndex < 0 || dotPaletteIndex >= prefabPalette.Count)
            return;
        DrawPrefabPreviewInRect(prefabPalette[dotPaletteIndex], rect, 4f);
    }

    private void DrawPrefabPreviewInRect(GameObject prefab, Rect rect, float inset)
    {
        if (prefab == null)
            return;

        if (TryDrawPrefabSprite(prefab, rect, inset))
            return;

        Texture2D tex = GetPrefabPreview(prefab);
        if (tex == null)
        {
            GUI.Label(rect, GetDisplayNameFromPrefab(prefab), EditorStyles.centeredGreyMiniLabel);
            return;
        }

        Rect imageRect = new Rect(
            rect.x + inset,
            rect.y + inset,
            Mathf.Max(1f, rect.width - inset * 2f),
            Mathf.Max(1f, rect.height - inset * 2f)
        );
        GUI.DrawTexture(imageRect, tex, ScaleMode.ScaleToFit, true);
    }

    private bool TryDrawPrefabSprite(GameObject prefab, Rect rect, float inset)
    {
        SpriteRenderer spriteRenderer = prefab.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null || spriteRenderer.sprite == null || spriteRenderer.sprite.texture == null)
            return false;

        Sprite sprite = spriteRenderer.sprite;
        Texture2D texture = sprite.texture;
        Rect textureRect = sprite.textureRect;
        Rect uv = new Rect(
            textureRect.x / texture.width,
            textureRect.y / texture.height,
            textureRect.width / texture.width,
            textureRect.height / texture.height
        );

        Rect imageRect = new Rect(
            rect.x + inset,
            rect.y + inset,
            Mathf.Max(1f, rect.width - inset * 2f),
            Mathf.Max(1f, rect.height - inset * 2f)
        );
        GUI.DrawTextureWithTexCoords(imageRect, texture, uv, true);
        return true;
    }

    private Texture2D GetPrefabPreview(GameObject prefab)
    {
        if (prefab == null)
            return null;
        if (prefabPreviewCache.TryGetValue(prefab, out Texture2D cached) && cached != null)
            return cached;

        Texture2D preview = AssetPreview.GetAssetPreview(prefab);
        if (preview == null)
            preview = AssetPreview.GetMiniThumbnail(prefab);
        prefabPreviewCache[prefab] = preview;
        return preview;
    }

    private bool CanKeepDotOnCell(int dotPaletteIndex, int cellIndex)
    {
        if (dotPaletteIndex == EmptyCell)
            return true;
        if (cellIndex < 0 || cellIndex >= baseCells.Length)
            return false;
        if (dotPaletteIndex < 0 || dotPaletteIndex >= prefabPalette.Count)
            return false;
        GameObject basePrefab = baseCells[cellIndex];
        if (basePrefab == null)
            return false;
        GameObject dotPrefab = prefabPalette[dotPaletteIndex];
        if (dotPrefab == null)
            return false;
        return true;
    }

    private bool CanPlaceDotWithinLimit(int paletteIndex, int cellIndex)
    {
        if (paletteIndex == EmptyCell)
            return true;
        if (cellIndex < 0 || cellIndex >= dotCells.Length)
            return false;
        if (paletteIndex < 0 || paletteIndex >= prefabPalette.Count)
            return false;

        GameObject dotPrefab = prefabPalette[paletteIndex];
        GameObject basePrefab = baseCells[cellIndex];
        if (dotPrefab == null || basePrefab == null)
            return false;

        string targetColor = NormalizeName(dotPrefab.name);

        Dictionary<string, int> requiredByColor = BuildBaseRequiredCounterByColorName();
        Dictionary<string, int> usedByColor = BuildDotUsageCounterByColorName();
        requiredByColor.TryGetValue(targetColor, out int requiredCount);
        usedByColor.TryGetValue(targetColor, out int usedCount);

        int currentDotIndex = dotCells[cellIndex];
        if (currentDotIndex >= 0 && currentDotIndex < prefabPalette.Count)
        {
            GameObject currentDot = prefabPalette[currentDotIndex];
            if (currentDot != null && NormalizeName(currentDot.name) == targetColor)
                return true;
        }

        return usedCount < requiredCount;
    }

    private bool IsDotSelectable(int dotPaletteIndex, Dictionary<string, int> requiredByColor)
    {
        if (dotPaletteIndex < 0 || dotPaletteIndex >= prefabPalette.Count)
            return false;
        GameObject dotPrefab = prefabPalette[dotPaletteIndex];
        if (dotPrefab == null)
            return false;
        string color = NormalizeName(dotPrefab.name);
        requiredByColor.TryGetValue(color, out int requiredCount);
        return requiredCount > 0;
    }

    private string GetSelectedBaseColorName()
    {
        GameObject selectedBase = GetSelectedBasePrefab();
        if (selectedBase == null)
            return string.Empty;
        return NormalizeName(selectedBase.name);
    }

    private Dictionary<string, int> BuildBaseRequiredCounterByColorName()
    {
        Dictionary<string, int> counter = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < baseCells.Length; i++)
        {
            GameObject basePrefab = baseCells[i];
            if (basePrefab == null)
                continue;
            string colorName = NormalizeName(basePrefab.name);
            if (counter.TryGetValue(colorName, out int current))
                counter[colorName] = current + 1;
            else
                counter.Add(colorName, 1);
        }
        return counter;
    }

    private Dictionary<string, int> BuildDotUsageCounterByColorName()
    {
        Dictionary<string, int> counter = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < dotCells.Length; i++)
        {
            int paletteIndex = dotCells[i];
            if (paletteIndex < 0 || paletteIndex >= prefabPalette.Count)
                continue;
            GameObject dotPrefab = prefabPalette[paletteIndex];
            if (dotPrefab == null)
                continue;
            string colorName = NormalizeName(dotPrefab.name);
            if (counter.TryGetValue(colorName, out int current))
                counter[colorName] = current + 1;
            else
                counter.Add(colorName, 1);
        }
        return counter;
    }

    private static string NormalizeName(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        string normalized = input.Trim().ToLowerInvariant().Replace(" ", "_");
        if (normalized.EndsWith("_dot"))
            normalized = normalized.Substring(0, normalized.Length - 4);
        if (normalized.EndsWith("_base"))
            normalized = normalized.Substring(0, normalized.Length - 5);
        return normalized;
    }

    private static string GetDisplayNameFromPrefab(GameObject prefab)
    {
        if (prefab == null)
            return "None";
        return ToDisplayName(NormalizeName(prefab.name));
    }

    private static string ToDisplayName(string normalizedName)
    {
        if (string.IsNullOrWhiteSpace(normalizedName))
            return "Unknown";
        string[] parts = normalizedName.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return normalizedName;
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i];
            if (part.Length == 0)
                continue;
            parts[i] = char.ToUpperInvariant(part[0]) + (part.Length > 1 ? part.Substring(1) : string.Empty);
        }
        return string.Join(" ", parts);
    }
}