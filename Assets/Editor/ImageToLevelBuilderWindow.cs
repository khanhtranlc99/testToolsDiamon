using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ImageToLevelBuilderWindow : EditorWindow
{
    private const string BasePrefabFolder = "Assets/1.OsMeta/Prefab/Base";
    private const string DotPrefabFolder = "Assets/1.OsMeta/Prefab/Dot";

    [Serializable]
    private class ColorPrefabMap
    {
        public string hex = "FFFFFF";
        public GameObject prefab;
    }

    private const int EmptyCell = -1;

    private Sprite sourceSprite;
    private Texture2D sourceTexture;
    private bool ignoreTransparent = true;
    private int alphaThreshold = 153;
    private float colorTolerance = 60f;
    private bool alwaysPickClosest = false;
    private bool debugEachPixel;

    private int gridWidth = 1;
    private int gridHeight = 1;
    private int[] cells = Array.Empty<int>();
    private GameObject[] baseCells = Array.Empty<GameObject>();
    private string[] detectedPixelHexCells = Array.Empty<string>();
    private readonly List<GameObject> prefabPalette = new List<GameObject>();
    private readonly List<GameObject> basePrefabs = new List<GameObject>();
    private readonly List<ColorPrefabMap> mappings = new List<ColorPrefabMap>();
    private readonly Dictionary<GameObject, Texture2D> prefabPreviewCache = new Dictionary<GameObject, Texture2D>();

    private int selectedPaletteIndex = EmptyCell;
    private float cellSize = 2.4f;
    private bool centerGrid = true;

    private Vector2 mainScroll;
    private Vector2 mapScroll;
    private Vector2 gridScroll;
    private bool showPrefabPaletteList = true;
    private bool filterDotByDetectedBase = true;
    private int painterCellButtonSize = 28;
    private float gridViewportHeight = 360f;

    [MenuItem("Tools/Image To Level Builder")]
    public static void ShowWindow()
    {
        GetWindow<ImageToLevelBuilderWindow>("Image To Level Builder");
    }

    private void OnEnable()
    {
        EnsureGridInitialized();
        AutoLoadDotPalette();
        AutoLoadBasePrefabs();
        AutoSetupMappingsPreset();
    }

    private void OnGUI()
    {
        mainScroll = EditorGUILayout.BeginScrollView(mainScroll);

        float columnWidth = Mathf.Max(280f, (position.width - 48f) * 0.5f);
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));
        DrawImageInput();
        EditorGUILayout.Space(8);
        DrawColorMappingSection();
        EditorGUILayout.Space(8);
        DrawBuildButtons();
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(8);

        EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));
        DrawGridSettings();
        EditorGUILayout.Space(8);
        DrawPaletteSection();
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8);
        DrawGridSection();
        EditorGUILayout.Space(8);
        DrawExportButtons();

        EditorGUILayout.EndScrollView();
    }

    private void DrawImageInput()
    {
        GUILayout.Label("Image Input", EditorStyles.boldLabel);
        sourceSprite = (Sprite)EditorGUILayout.ObjectField("Source Sprite", sourceSprite, typeof(Sprite), false);
        sourceTexture = (Texture2D)EditorGUILayout.ObjectField("Source Texture", sourceTexture, typeof(Texture2D), false);
        debugEachPixel = EditorGUILayout.Toggle("Debug Each Pixel", debugEachPixel);
        // ignoreTransparent = EditorGUILayout.Toggle("Ignore Transparent", ignoreTransparent);
        // alphaThreshold = EditorGUILayout.IntSlider("Alpha Threshold", alphaThreshold, 0, 255);
    }

    private void DrawColorMappingSection()
    {
        // GUILayout.Label("Color -> Prefab Mapping", EditorStyles.boldLabel);
        // colorTolerance = EditorGUILayout.Slider("Color Tolerance", colorTolerance, 0f, 441.7f);
        // alwaysPickClosest = EditorGUILayout.Toggle("Always Pick Closest", alwaysPickClosest);
        // EditorGUILayout.HelpBox("Danh sach mapping da khoa theo preset 18 mau.", MessageType.Info);
        Dictionary<GameObject, int> baseUsage = BuildBaseUsageCounter();
        Dictionary<string, int> dotUsageByColor = BuildDotUsageCounterByColorName();
        int totalPaintableCells = GetTotalPaintableCellCount(baseUsage);
        int totalUsedDots = GetTotalUsageByColor(dotUsageByColor);
        // EditorGUILayout.LabelField($"Tong o co mau: {totalPaintableCells}");
        // EditorGUILayout.LabelField($"Tong Dot da dat: {totalUsedDots}/{totalPaintableCells}");

        mapScroll = EditorGUILayout.BeginScrollView(mapScroll, GUILayout.Height(160));
        for (int i = 0; i < mappings.Count; i++)
        {
            ColorPrefabMap map = mappings[i];
            int requiredCount = 0;
            int usedCount = 0;
            if (map != null && map.prefab != null)
            {
                baseUsage.TryGetValue(map.prefab, out requiredCount);
                string colorName = NormalizeName(map.prefab.name);
                dotUsageByColor.TryGetValue(colorName, out usedCount);
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.SelectableLabel(GetDisplayNameFromPrefab(mappings[i].prefab), GUILayout.Width(90), GUILayout.Height(EditorGUIUtility.singleLineHeight));
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.ObjectField(mappings[i].prefab, typeof(GameObject), false);
            EditorGUI.EndDisabledGroup();
            GUILayout.Space(65);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Reload Base"))
        {
            AutoLoadBasePrefabs();
            AutoSetupMappingsPreset();
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawBuildButtons()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Build Grid From Image"))
        {
            BuildFromImage();
        }
        if (GUILayout.Button("Clear Grid"))
        {
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = EmptyCell;
                baseCells[i] = null;
                detectedPixelHexCells[i] = null;
            }
        }
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("View All"))
        {
            FillDotsFromCurrentBaseGrid();
            Repaint();
        }
    }
    private void FillDotsFromCurrentBaseGrid()
    {
        if (cells == null || baseCells == null || prefabPalette == null || prefabPalette.Count == 0)
            return;

        Dictionary<string, int> paletteIndexByColor = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < prefabPalette.Count; i++)
        {
            GameObject dotPrefab = prefabPalette[i];
            if (dotPrefab == null)
                continue;

            string color = NormalizeName(dotPrefab.name);
            if (!paletteIndexByColor.ContainsKey(color))
            {
                paletteIndexByColor[color] = i;
            }
        }

        int max = Mathf.Min(cells.Length, baseCells.Length);
        int missing = 0;
        for (int i = 0; i < max; i++)
        {
            GameObject basePrefab = baseCells[i];
            if (basePrefab == null)
            {
                cells[i] = EmptyCell;
                continue;
            }

            string baseColor = NormalizeName(basePrefab.name);
            if (paletteIndexByColor.TryGetValue(baseColor, out int paletteIndex))
            {
                cells[i] = paletteIndex;
            }
            else
            {
                cells[i] = EmptyCell;
                missing++;
            }
        }

        if (missing > 0)
        {
            Debug.LogWarning($"View All: thiếu {missing} màu Dot tương ứng với Base.");
        }

        Repaint();
    }

    private void DrawGridSettings()
    {
        GUILayout.Label("Grid Settings", EditorStyles.boldLabel);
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

    private void DrawPaletteSection()
    {
        showPrefabPaletteList = EditorGUILayout.BeginFoldoutHeaderGroup(showPrefabPaletteList, "Prefab Palette");
        if (!showPrefabPaletteList)
        {
            EditorGUILayout.EndFoldoutHeaderGroup();
            return;
        }

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Auto Folder: {DotPrefabFolder}");
        if (GUILayout.Button("Reload Dot Prefabs", GUILayout.Width(150)))
        {
            AutoLoadDotPalette();
        }
        EditorGUILayout.EndHorizontal();

        HashSet<string> availableDotColors = BuildAvailableDotColorSetFromBaseGrid();
        int availableDotCount = CountAvailableDots(availableDotColors);
        Dictionary<string, int> requiredByColor = BuildBaseRequiredCounterByColorName();
        Dictionary<string, int> usedByColor = BuildDotUsageCounterByColorName();
        int totalRequiredDots = GetTotalUsageByColor(requiredByColor);
        int totalUsedDots = GetTotalUsageByColor(usedByColor);
        string overLimitWarning = BuildOverLimitWarningMessage(requiredByColor, usedByColor);
        // filterDotByDetectedBase = EditorGUILayout.ToggleLeft("Show only detected available Dots", filterDotByDetectedBase);
        if (filterDotByDetectedBase)
        {
            if (availableDotCount == 0)
                EditorGUILayout.HelpBox("Chưa detect được Base từ grid. Hãy Build Grid From Image hoặc gán Base trước.", MessageType.Info);
            else
                EditorGUILayout.HelpBox($"Detected available Dots: {availableDotCount}/{prefabPalette.Count}", MessageType.None);
        }
        if (!string.IsNullOrEmpty(overLimitWarning))
        {
            EditorGUILayout.HelpBox(overLimitWarning, MessageType.Warning);
        }

        for (int i = 0; i < prefabPalette.Count; i++)
        {
            if (filterDotByDetectedBase && !IsDotAvailableByDetectedBase(i, availableDotColors))
                continue;

            EditorGUILayout.BeginHorizontal();
            bool selected = selectedPaletteIndex == i;
            GUI.backgroundColor = selected ? new Color(0.4f, 0.9f, 0.4f) : Color.white;
            if (GUILayout.Button(selected ? "Selected" : "Use", GUILayout.Width(70)))
            {
                selectedPaletteIndex = i;
            }
            GUI.backgroundColor = Color.white;

            string colorName = prefabPalette[i] != null ? NormalizeName(prefabPalette[i].name) : string.Empty;
            int usedCount = 0;
            int requiredCount = 0;
            if (!string.IsNullOrEmpty(colorName))
            {
                usedByColor.TryGetValue(colorName, out usedCount);
                requiredByColor.TryGetValue(colorName, out requiredCount);
            }

            string displayName = $"{GetDisplayNameFromPrefab(prefabPalette[i])} ({usedCount}/{requiredCount})";
            prefabPalette[i] = (GameObject)EditorGUILayout.ObjectField(displayName, prefabPalette[i], typeof(GameObject), false);
            string limitStatus = string.Empty;
            if (usedCount > requiredCount)
                limitStatus = "OVER";
            else if (requiredCount > 0 && usedCount >= requiredCount)
                limitStatus = "FULL";

            if (!string.IsNullOrEmpty(limitStatus))
            {
                Color oldColor = GUI.contentColor;
                GUI.contentColor = limitStatus == "OVER" ? new Color(1f, 0.4f, 0.4f) : new Color(1f, 0.85f, 0.35f);
                GUILayout.Label(limitStatus, GUILayout.Width(38));
                GUI.contentColor = oldColor;
            }
            else
            {
                GUILayout.Label(string.Empty, GUILayout.Width(38));
            }

            if (GUILayout.Button("X", GUILayout.Width(24)))
            {
                RemovePaletteAt(i);
                EditorGUILayout.EndHorizontal();
                break;
            }
            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("Eraser"))
            selectedPaletteIndex = EmptyCell;

        EditorGUILayout.EndFoldoutHeaderGroup();
    }

    private void DrawGridSection()
    {
        GUILayout.Label("Grid Painter", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Grid hien thi preview Base realtime de canh Dot cho chinh xac.", MessageType.None);
        gridScroll = EditorGUILayout.BeginScrollView(gridScroll, true, true, GUILayout.Height(gridViewportHeight));

        float cellW = painterCellButtonSize;
        float cellH = painterCellButtonSize;
        float contentWidth = gridWidth * (cellW + 4f) + 10f;
        float contentHeight = gridHeight * (cellH + 4f) + 10f;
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
                if (!ShouldShowCellInGrid(index))
                    continue;

                float drawX = startX + x * (cellW + 4f);
                float drawY = contentRect.y + (gridHeight - 1 - y) * (cellH + 4f);
                Rect r = new Rect(drawX, drawY, cellW, cellH);
                DrawCellVisual(r, index);
                if (IsPaintableCell(index))
                    HandlePaintInput(r, index, evt);
            }
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawCellVisual(Rect rect, int cellIndex)
    {
        GameObject basePrefab = baseCells[cellIndex];
        string detectedHex = GetDetectedPixelHex(cellIndex);
        if (basePrefab == null && string.IsNullOrEmpty(detectedHex))
            return;

        GUI.Box(rect, GUIContent.none, EditorStyles.miniButton);

        if (basePrefab != null)
        {
            DrawPrefabPreviewInRect(basePrefab, rect, 1f);

            int dotPaletteIndex = cells[cellIndex];
            if (dotPaletteIndex >= 0 && dotPaletteIndex < prefabPalette.Count)
            {
                GameObject dotPrefab = prefabPalette[dotPaletteIndex];
                DrawPrefabPreviewInRect(dotPrefab, rect, 4f);
            }

            return;
        }

        DrawUnmatchedHexCell(rect, detectedHex);
    }

    private void DrawUnmatchedHexCell(Rect rect, string hex)
    {
        if (TryHexToColor32(hex, out Color32 color))
        {
            Color bg = new Color(color.r / 255f, color.g / 255f, color.b / 255f, 1f);
            float luminance = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
            Color textColor = luminance > 0.55f ? Color.black : Color.white;
            EditorGUI.DrawRect(rect, bg);

            GUIStyle style = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(6, Mathf.FloorToInt(rect.width * 0.22f)),
                normal = { textColor = textColor },
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            GUI.Label(rect, "#" + hex, style);
            return;
        }

        GUI.Label(rect, "#" + hex, EditorStyles.centeredGreyMiniLabel);
    }

    private void DrawPrefabPreviewInRect(GameObject prefab, Rect rect, float inset)
    {
        if (prefab == null)
            return;

        if (TryDrawPrefabSprite(prefab, rect, inset))
            return;

        Texture2D preview = GetPrefabPreview(prefab);
        if (preview != null)
        {
            Rect imageRect = new Rect(
                rect.x + inset,
                rect.y + inset,
                Mathf.Max(1f, rect.width - inset * 2f),
                Mathf.Max(1f, rect.height - inset * 2f)
            );
            GUI.DrawTexture(imageRect, preview, ScaleMode.ScaleToFit, true);
        }
        else
        {
            GUI.Label(rect, GetCellLabelByPrefab(prefab), EditorStyles.centeredGreyMiniLabel);
        }
    }

    private bool TryDrawPrefabSprite(GameObject prefab, Rect rect, float inset)
    {
        if (!TryResolvePreviewSprite(prefab, out Sprite sprite))
        {
            return false;
        }

        DrawSpriteInRect(sprite, rect, inset);
        return true;
    }

    /// <summary>Lấy sprite preview — ưu tiên SpriteRenderer trên prefab, sau đó atlas (giống Block/Circle.Test).</summary>
    private static bool TryResolvePreviewSprite(GameObject prefab, out Sprite sprite)
    {
        sprite = null;
        if (prefab == null)
        {
            return false;
        }

        SpriteRenderer sr = prefab.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            sprite = sr.sprite;
            return sprite.texture != null;
        }

        Block block = prefab.GetComponent<Block>();
        if (block != null && block.spriteAtlas != null && !string.IsNullOrEmpty(block.nameBlock))
        {
            sprite = block.spriteAtlas.GetSprite(block.nameBlock);
            if (sprite != null && sprite.texture != null)
            {
                return true;
            }
        }

        Circle circle = prefab.GetComponent<Circle>();
        if (circle != null && circle.spriteAtlas != null)
        {
            string spriteName = GetCircleDefaultSpriteName(circle);
            if (!string.IsNullOrEmpty(spriteName))
            {
                sprite = circle.spriteAtlas.GetSprite(spriteName);
                if (sprite != null && sprite.texture != null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string GetCircleDefaultSpriteName(Circle circle)
    {
        if (circle == null)
        {
            return null;
        }

        SerializedObject so = new SerializedObject(circle);
        SerializedProperty prop = so.FindProperty("nameCircleDefault");
        return prop != null ? prop.stringValue : null;
    }

    private static void DrawSpriteInRect(Sprite sprite, Rect rect, float inset)
    {
        if (sprite == null || sprite.texture == null)
        {
            return;
        }

        Texture2D tex = sprite.texture;
        Rect t = sprite.textureRect;
        Rect uv = new Rect(
            t.x / tex.width,
            t.y / tex.height,
            t.width / tex.width,
            t.height / tex.height
        );

        Rect imageRect = new Rect(
            rect.x + inset,
            rect.y + inset,
            Mathf.Max(1f, rect.width - inset * 2f),
            Mathf.Max(1f, rect.height - inset * 2f)
        );
        GUI.DrawTextureWithTexCoords(imageRect, tex, uv, true);
    }

    private void DrawExportButtons()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Export Level Asset"))
        {
            if (!ValidateBaseDotUsageBeforeOutput())
                return;
            ExportLevelAsset();
        }
        if (GUILayout.Button("Preview In Scene"))
        {
            if (!ValidateBaseDotUsageBeforeOutput())
                return;
            PreviewInScene();
        }
        EditorGUILayout.EndHorizontal();
    }

    private bool ValidateBaseDotUsageBeforeOutput()
    {
        if (!ValidateNoUnmatchedDetectedPixelsBeforeOutput())
            return false;

        Dictionary<string, int> requiredByColor = BuildBaseRequiredCounterByColorName();
        Dictionary<string, int> usedByColor = BuildDotUsageCounterByColorName();
        List<string> issues = new List<string>();

        if (requiredByColor.Count == 0)
        {
            const string noBaseMessage = "Không thể xuất/preview: chưa có Base nào trên grid.";
            Debug.LogWarning(noBaseMessage);
            EditorUtility.DisplayDialog("Thiếu dữ liệu Base", noBaseMessage, "OK");
            return false;
        }

        foreach (KeyValuePair<string, int> item in requiredByColor)
        {
            usedByColor.TryGetValue(item.Key, out int usedCount);
            if (usedCount != item.Value)
            {
                issues.Add($"{ToDisplayName(item.Key)}: Dot/Base = {usedCount}/{item.Value}");
            }
        }

        foreach (KeyValuePair<string, int> item in usedByColor)
        {
            if (!requiredByColor.ContainsKey(item.Key))
            {
                issues.Add($"{ToDisplayName(item.Key)}: Dot/Base = {item.Value}/0");
            }
        }

        if (issues.Count == 0)
            return true;

        string message = "Không thể xuất/preview vì Base và Dot chưa dùng hết theo màu:\n- " + string.Join("\n- ", issues);
        Debug.LogWarning(message);
        EditorUtility.DisplayDialog("Chưa thể xuất / preview", message, "OK");
        return false;
    }

    private bool ValidateNoUnmatchedDetectedPixelsBeforeOutput()
    {
        List<string> unmatchedSummary = BuildUnmatchedDetectedHexSummary();
        if (unmatchedSummary.Count == 0)
            return true;

        string message =
            "Không thể xuất/preview vì còn ô màu lệch chưa map được Base:\n- " +
            string.Join("\n- ", unmatchedSummary);
        Debug.LogWarning(message);
        EditorUtility.DisplayDialog("Màu lệch chưa map", message, "OK");
        return false;
    }

    private List<string> BuildUnmatchedDetectedHexSummary()
    {
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (detectedPixelHexCells == null)
            return new List<string>();

        for (int i = 0; i < detectedPixelHexCells.Length; i++)
        {
            string hex = detectedPixelHexCells[i];
            if (string.IsNullOrEmpty(hex))
                continue;

            if (counts.TryGetValue(hex, out int current))
                counts[hex] = current + 1;
            else
                counts.Add(hex, 1);
        }

        List<string> summary = new List<string>(counts.Count);
        foreach (KeyValuePair<string, int> item in counts)
            summary.Add($"#{item.Key}: {item.Value} ô");

        summary.Sort(StringComparer.OrdinalIgnoreCase);
        return summary;
    }

    private void BuildFromImage()
    {
        if (!TryGetSourceTexture(out Texture2D tex, out Rect rect))
        {
            Debug.LogError("Thiếu Source Sprite hoặc Source Texture.");
            return;
        }

        if (!tex.isReadable)
        {
            Debug.LogError("Texture chưa bật Read/Write Enabled.");
            return;
        }

        gridWidth = Mathf.Max(1, Mathf.RoundToInt(rect.width));
        gridHeight = Mathf.Max(1, Mathf.RoundToInt(rect.height));
        EnsureGridInitialized();

        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = EmptyCell; // dot layer
            baseCells[i] = null;  // base layer
            detectedPixelHexCells[i] = null;
        }

        Dictionary<string, int> detectedColorCounts = new Dictionary<string, int>();
        Dictionary<string, int> mappedColorCounts = new Dictionary<string, int>();

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int texX = Mathf.RoundToInt(rect.x) + x;
                int texY = Mathf.RoundToInt(rect.y) + y;
                Color32 pixel = tex.GetPixel(texX, texY);
                if (ignoreTransparent && pixel.a <= alphaThreshold)
                    continue;

                string pixelHex = ColorToHex(pixel);
                if (detectedColorCounts.TryGetValue(pixelHex, out int detectedCount))
                    detectedColorCounts[pixelHex] = detectedCount + 1;
                else
                    detectedColorCounts.Add(pixelHex, 1);

                bool mapped = TryMapPixel(pixel, out GameObject prefab, out string mappedHex, out float distance);
                if (debugEachPixel)
                {
                    string pixelHexLog = ColorToHex(pixel);
                    string mappedPrefabName = prefab != null ? prefab.name : "UNMAPPED";
                    string mappedHexLog = string.IsNullOrEmpty(mappedHex) ? "N/A" : mappedHex;
                    string status = mapped ? "MAPPED" : "SKIPPED";
                    Debug.Log(
                        $"Pixel [{x},{y}] Tex[{texX},{texY}] HEX=#{pixelHexLog} -> {status} " +
                        $"Nearest=#{mappedHexLog} Dist={distance:0.##} Prefab={mappedPrefabName}"
                    );
                }
                int cellIndex = GetCellIndex(x, y);
                if (mapped && prefab != null)
                {
                    if (mappedColorCounts.TryGetValue(pixelHex, out int mappedCount))
                        mappedColorCounts[pixelHex] = mappedCount + 1;
                    else
                        mappedColorCounts.Add(pixelHex, 1);

                    baseCells[cellIndex] = prefab;
                    detectedPixelHexCells[cellIndex] = null;
                }
                else
                {
                    baseCells[cellIndex] = null;
                    detectedPixelHexCells[cellIndex] = pixelHex;
                }
            }
        }

        LogDetectedColors("Detected pixel colors (HEX)", detectedColorCounts);
        LogDetectedColors("Mapped pixel colors (HEX)", mappedColorCounts);
        Repaint();
    }

    private bool TryMapPixel(Color32 pixel, out GameObject prefab, out string mappedHex, out float bestDistance)
    {
        bestDistance = float.MaxValue;
        prefab = null;
        mappedHex = string.Empty;
        for (int i = 0; i < mappings.Count; i++)
        {
            ColorPrefabMap map = mappings[i];
            if (map == null || map.prefab == null || string.IsNullOrWhiteSpace(map.hex))
                continue;
            if (!TryHexToColor32(map.hex, out Color32 mapped))
                continue;

            float d = GetColorDistance(pixel, mapped);
            if (d < bestDistance)
            {
                bestDistance = d;
                prefab = map.prefab;
                mappedHex = map.hex.Trim().ToUpperInvariant();
            }
        }

        if (prefab == null)
            return false;

        if (alwaysPickClosest || bestDistance <= colorTolerance)
            return true;

        prefab = null;
        return false;
    }

    private void PreviewInScene()
    {
        GameObject root = new GameObject("Preview_Grid_Level_From_Image");
        Undo.RegisterCreatedObjectUndo(root, "Create Grid Preview");
        Vector3 offset = centerGrid
            ? new Vector3((gridWidth - 1) / 2f, (gridHeight - 1) / 2f, 0f)
            : Vector3.zero;
        Block[] blockByCell = new Block[gridWidth * gridHeight];
        Circle[] circleByCell = new Circle[gridWidth * gridHeight];

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int cellIndex = GetCellIndex(x, y);
                int paletteIndex = cells[cellIndex];
                GameObject basePrefab = baseCells[cellIndex];
                if (basePrefab != null)
                {
                    GameObject baseGo = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                    baseGo.transform.SetParent(root.transform, false);
                    baseGo.transform.localPosition = (new Vector3(x, y, 0f) - offset) * cellSize;
                    blockByCell[cellIndex] = baseGo.GetComponent<Block>();
                }

                if (basePrefab != null && paletteIndex >= 0 && paletteIndex < prefabPalette.Count)
                {
                    GameObject dotPrefab = prefabPalette[paletteIndex];
                    if (dotPrefab != null)
                    {
                        GameObject dotGo = (GameObject)PrefabUtility.InstantiatePrefab(dotPrefab);
                        dotGo.transform.SetParent(root.transform, false);
                        dotGo.transform.localPosition = (new Vector3(x, y, 0.01f) - offset) * cellSize;
                        circleByCell[cellIndex] = dotGo.GetComponent<Circle>();
                    }
                }
            }
        }

        // Link base <-> dot on the same cell.
        for (int i = 0; i < blockByCell.Length; i++)
        {
            Block block = blockByCell[i];
            Circle circle = circleByCell[i];
            if (block == null || circle == null)
                continue;

            block.currentCircle = circle;
            circle.currentBlock = block;
        }

        // Build 4-direction near blocks (trùng mặc định connectBlockNeighborsDiagonally = false trên GridLevelData).
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int cellIndex = GetCellIndex(x, y);
                Block block = blockByCell[cellIndex];
                if (block == null)
                    continue;

                if (block.lsNearBlock == null)
                    block.lsNearBlock = new List<Block>();
                else
                    block.lsNearBlock.Clear();

                TryAddNearBlock(x - 1, y, block);
                TryAddNearBlock(x + 1, y, block);
                TryAddNearBlock(x, y - 1, block);
                TryAddNearBlock(x, y + 1, block);
            }
        }

        Selection.activeGameObject = root;

        void TryAddNearBlock(int nx, int ny, Block owner)
        {
            if (nx < 0 || ny < 0 || nx >= gridWidth || ny >= gridHeight)
                return;

            Block near = blockByCell[GetCellIndex(nx, ny)];
            if (near != null)
                owner.lsNearBlock.Add(near);
        }
    }

    private void ExportLevelAsset()
    {
        string path = EditorUtility.SaveFilePanelInProject("Save Grid Level", "GridLevelData_FromImage", "asset", "Chọn nơi lưu level asset");
        if (string.IsNullOrEmpty(path))
            return;

        GridLevelData level = ScriptableObject.CreateInstance<GridLevelData>();
        level.thumb = sourceSprite;
        level.gridWidth = gridWidth;
        level.gridHeight = gridHeight;
        level.cellSize = cellSize;
        level.connectBlockNeighborsDiagonally = false;
        level.centerGrid = centerGrid;
        level.prefabPalette = new List<GameObject>(prefabPalette);
        level.cells.Clear();
        level.spawnCells.Clear();
        level.openTargetIds.Clear();

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int cellIndex = GetCellIndex(x, y);
                if (!IsPaintableCell(cellIndex))
                    continue;

                int prefabIndex = cells[cellIndex];
                GameObject dotPrefab = null;
                if (prefabIndex >= 0 && prefabIndex < prefabPalette.Count)
                    dotPrefab = prefabPalette[prefabIndex];

                if (prefabIndex != EmptyCell)
                    level.cells.Add(new GridLevelCellData { x = x, y = y, prefabIndex = prefabIndex });

                level.spawnCells.Add(new GridLevelSpawnCellData
                {
                    x = x,
                    y = y,
                    basePrefab = baseCells[cellIndex],
                    dotPrefab = dotPrefab
                });
            }
        }

        List<OpenTargetId> targetIds = BuildOpenTargetIdsFromLevelCells();
        for (int i = 0; i < targetIds.Count; i++)
        {
            level.openTargetIds.Add(targetIds[i]);
        }

        AssetDatabase.CreateAsset(level, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorGUIUtility.PingObject(level);
    }

    private List<OpenTargetId> BuildOpenTargetIdsFromLevelCells()
    {
        Dictionary<int, OpenTargetId> byId = new Dictionary<int, OpenTargetId>();
        for (int i = 0; i < baseCells.Length; i++)
        {
            if (!IsPaintableCell(i))
                continue;

            GameObject basePrefab = baseCells[i];
            if (basePrefab == null)
                continue;

            Block block = basePrefab.GetComponent<Block>();
            if (block == null)
                continue;

            if (!byId.ContainsKey(block.id))
            {
                byId[block.id] = new OpenTargetId
                {
                    id = block.id,
                    name = GetDisplayNameFromPrefab(basePrefab),
                    numb = 0
                };
            }
        }

        List<OpenTargetId> result = new List<OpenTargetId>(byId.Values);
        result.Sort((a, b) => a.id.CompareTo(b.id));

        const int totalTargetSlots = 12;
        if (result.Count > 0)
        {
            int baseCount = totalTargetSlots / result.Count;
            int remainder = totalTargetSlots % result.Count;
            for (int i = 0; i < result.Count; i++)
            {
                result[i].numb = baseCount + (i < remainder ? 1 : 0);
            }
        }

        return result;
    }

    private bool isDragPainting;
    private int dragPaintValue = EmptyCell;

    private void HandlePaintInput(Rect rect, int cellIndex, Event evt)
    {
        if (!IsPaintableCell(cellIndex))
            return;

        if (evt.rawType == EventType.MouseUp)
            isDragPainting = false;
        if (!rect.Contains(evt.mousePosition))
            return;

        if (evt.rawType == EventType.MouseDown && evt.button == 0)
        {
            isDragPainting = true;
            dragPaintValue = selectedPaletteIndex;
            if (CanPlaceDotWithinDetectedLimit(dragPaintValue, cellIndex))
                cells[cellIndex] = dragPaintValue;
            evt.Use();
            Repaint();
            return;
        }

        if (evt.rawType == EventType.MouseDown && evt.button == 1)
        {
            isDragPainting = true;
            dragPaintValue = EmptyCell;
            cells[cellIndex] = dragPaintValue;
            evt.Use();
            Repaint();
            return;
        }

        if (evt.rawType == EventType.MouseDrag && isDragPainting)
        {
            if (cells[cellIndex] != dragPaintValue &&
                CanPlaceDotWithinDetectedLimit(dragPaintValue, cellIndex))
            {
                cells[cellIndex] = dragPaintValue;
                Repaint();
            }
            evt.Use();
        }
    }

    private bool CanPlaceDotWithinDetectedLimit(int paletteIndex, int cellIndex)
    {
        if (paletteIndex == EmptyCell)
            return true;
        if (cellIndex < 0 || cellIndex >= cells.Length)
            return false;
        if (paletteIndex < 0 || paletteIndex >= prefabPalette.Count)
            return false;

        GameObject dotPrefab = prefabPalette[paletteIndex];
        if (dotPrefab == null)
            return false;

        string targetColor = NormalizeName(dotPrefab.name);
        Dictionary<string, int> requiredByColor = BuildBaseRequiredCounterByColorName();
        Dictionary<string, int> usedByColor = BuildDotUsageCounterByColorName();

        usedByColor.TryGetValue(targetColor, out int usedCount);
        requiredByColor.TryGetValue(targetColor, out int requiredCount);

        int currentPaletteIndex = cells[cellIndex];
        if (currentPaletteIndex >= 0 && currentPaletteIndex < prefabPalette.Count)
        {
            GameObject currentDot = prefabPalette[currentPaletteIndex];
            if (currentDot != null && NormalizeName(currentDot.name) == targetColor)
                return true;
        }

        return usedCount < requiredCount;
    }

    private void AutoSetupMappingsPreset()
    {
        // Preset khoa cung theo palette anh ban cung cap.
        var preset = new (string hex, string prefabName)[]
        {
            ("EC5441", "Red"),
            ("FEE805", "Yellow"),
            ("FFF4C9", "White"),
            ("E5B5BD", "LightPink"),
            ("8D4650", "Maroon"),
            ("EF8F38", "Orange"),
            ("363636", "Black"),
            ("B4D94D", "LightGreen"),
            ("67BC4A", "Green"),
            ("6426C6", "Purple"),
            ("8B8B8B", "Gray"),
            ("6061D9", "DarkBlue"),
            ("DB5A8D", "Pink"),
            ("50A5D6", "Blue"),
            ("7FE5E7", "Turquoise"),
            ("A96232", "Brown"),
            ("FFDDB6", "Beige"),
            ("5C5C9F", "LightBlue"),
        };

        mappings.Clear();
        for (int i = 0; i < preset.Length; i++)
        {
            GameObject prefab = FindPrefabByColorName(basePrefabs, preset[i].prefabName);
            mappings.Add(
                new ColorPrefabMap
                {
                    hex = preset[i].hex,
                    prefab = prefab
                }
            );
        }

        Repaint();
    }

    private GameObject FindPrefabByColorName(List<GameObject> source, string colorName)
    {
        string target = NormalizeName(colorName);
        for (int i = 0; i < source.Count; i++)
        {
            GameObject prefab = source[i];
            if (prefab == null)
                continue;

            if (NormalizeName(prefab.name) == target)
            {
                return prefab;
            }
        }
        return null;
    }

    private static string NormalizeName(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        string normalized = input.Trim().ToLowerInvariant();
        normalized = normalized.Replace(" ", "_");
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

    private void AutoLoadDotPalette()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { DotPrefabFolder });

        if (guids == null || guids.Length == 0)
            return;

        List<GameObject> loaded = new List<GameObject>(guids.Length);
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                loaded.Add(prefab);
        }

        loaded.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

        prefabPalette.Clear();
        prefabPalette.AddRange(loaded);
        prefabPreviewCache.Clear();

        if (selectedPaletteIndex >= prefabPalette.Count)
        {
            selectedPaletteIndex = EmptyCell;
        }
        Repaint();
    }

    private void AutoLoadBasePrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { BasePrefabFolder });
        basePrefabs.Clear();
        if (guids == null || guids.Length == 0)
            return;

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                basePrefabs.Add(prefab);
            }
        }

        basePrefabs.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
    }

    private bool TryGetSourceTexture(out Texture2D tex, out Rect rect)
    {
        tex = null;
        rect = default;
        if (sourceSprite != null)
        {
            tex = sourceSprite.texture;
            rect = sourceSprite.textureRect;
            return tex != null;
        }
        if (sourceTexture != null)
        {
            tex = sourceTexture;
            rect = new Rect(0, 0, tex.width, tex.height);
            return true;
        }
        return false;
    }

    private void EnsureGridInitialized()
    {
        int required = Mathf.Max(1, gridWidth * gridHeight);
        if (cells == null || cells.Length != required)
        {
            cells = new int[required];
            baseCells = new GameObject[required];
            detectedPixelHexCells = new string[required];
            for (int i = 0; i < required; i++)
            {
                cells[i] = EmptyCell;
                baseCells[i] = null;
                detectedPixelHexCells[i] = null;
            }
        }
    }

    private void ResizeGrid(int newWidth, int newHeight)
    {
        int oldWidth = gridWidth;
        int oldHeight = gridHeight;
        int[] oldCells = cells;
        GameObject[] oldBaseCells = baseCells;
        string[] oldDetectedHexCells = detectedPixelHexCells;

        gridWidth = newWidth;
        gridHeight = newHeight;
        cells = new int[gridWidth * gridHeight];
        baseCells = new GameObject[gridWidth * gridHeight];
        detectedPixelHexCells = new string[gridWidth * gridHeight];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = EmptyCell;
            baseCells[i] = null;
            detectedPixelHexCells[i] = null;
        }

        int copyW = Mathf.Min(oldWidth, gridWidth);
        int copyH = Mathf.Min(oldHeight, gridHeight);
        for (int y = 0; y < copyH; y++)
        {
            for (int x = 0; x < copyW; x++)
            {
                int oldIndex = x + y * oldWidth;
                int newIndex = x + y * gridWidth;
                if (oldIndex < oldCells.Length)
                {
                    cells[newIndex] = oldCells[oldIndex];
                    if (oldBaseCells != null && oldIndex < oldBaseCells.Length)
                    {
                        baseCells[newIndex] = oldBaseCells[oldIndex];
                    }

                    if (oldDetectedHexCells != null && oldIndex < oldDetectedHexCells.Length)
                    {
                        detectedPixelHexCells[newIndex] = oldDetectedHexCells[oldIndex];
                    }
                }
            }
        }
    }

    private void RemovePaletteAt(int index)
    {
        if (index >= 0 && index < prefabPalette.Count)
        {
            GameObject prefabToRemove = prefabPalette[index];
            if (prefabToRemove != null)
            {
                prefabPreviewCache.Remove(prefabToRemove);
            }
        }

        prefabPalette.RemoveAt(index);
        if (selectedPaletteIndex == index)
            selectedPaletteIndex = EmptyCell;
        else if (selectedPaletteIndex > index)
            selectedPaletteIndex--;

        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i] == index)
                cells[i] = EmptyCell;
            else if (cells[i] > index)
                cells[i]--;
        }
    }

    private int GetCellIndex(int x, int y) => x + y * gridWidth;

    private bool IsPaintableCell(int cellIndex)
    {
        return baseCells != null &&
               cellIndex >= 0 &&
               cellIndex < baseCells.Length &&
               baseCells[cellIndex] != null;
    }

    private bool ShouldShowCellInGrid(int cellIndex)
    {
        if (cellIndex < 0)
            return false;

        if (IsPaintableCell(cellIndex))
            return true;

        return !string.IsNullOrEmpty(GetDetectedPixelHex(cellIndex));
    }

    private string GetDetectedPixelHex(int cellIndex)
    {
        if (detectedPixelHexCells == null ||
            cellIndex < 0 ||
            cellIndex >= detectedPixelHexCells.Length)
        {
            return null;
        }

        return detectedPixelHexCells[cellIndex];
    }

    private HashSet<string> BuildAvailableDotColorSetFromBaseGrid()
    {
        HashSet<string> colors = new HashSet<string>();
        if (baseCells == null)
            return colors;

        for (int i = 0; i < baseCells.Length; i++)
        {
            GameObject basePrefab = baseCells[i];
            if (basePrefab == null)
                continue;

            colors.Add(NormalizeName(basePrefab.name));
        }

        return colors;
    }

    private int CountAvailableDots(HashSet<string> availableDotColors)
    {
        int count = 0;
        for (int i = 0; i < prefabPalette.Count; i++)
        {
            if (IsDotAvailableByDetectedBase(i, availableDotColors))
                count++;
        }

        return count;
    }

    private bool IsDotAvailableByDetectedBase(int paletteIndex, HashSet<string> availableDotColors)
    {
        if (paletteIndex < 0 || paletteIndex >= prefabPalette.Count)
            return false;

        GameObject dotPrefab = prefabPalette[paletteIndex];
        if (dotPrefab == null)
            return false;

        return availableDotColors.Contains(NormalizeName(dotPrefab.name));
    }

    private Texture2D GetPrefabPreview(GameObject prefab)
    {
        if (prefab == null)
            return null;

        if (TryResolvePreviewSprite(prefab, out Sprite atlasSprite) && atlasSprite != null && atlasSprite.texture != null)
        {
            return atlasSprite.texture;
        }

        if (prefabPreviewCache.TryGetValue(prefab, out Texture2D cached))
            return cached;

        Texture2D preview = AssetPreview.GetAssetPreview(prefab);
        if (preview == null)
        {
            preview = AssetPreview.GetMiniThumbnail(prefab);
        }

        if (preview != null)
        {
            prefabPreviewCache[prefab] = preview;
        }
        else
        {
            // Cho AssetPreview tiep tuc render o frame sau.
            Repaint();
        }

        return preview;
    }

    private string GetCellLabel(int paletteIndex)
    {
        if (paletteIndex == EmptyCell)
            return ".";
        if (paletteIndex < 0 || paletteIndex >= prefabPalette.Count)
            return "!";
        GameObject prefab = prefabPalette[paletteIndex];
        if (prefab == null)
            return "?";
        return prefab.name.Length > 2 ? prefab.name.Substring(0, 2) : prefab.name;
    }

    private string GetCellLabelByPrefab(GameObject prefab)
    {
        if (prefab == null)
            return ".";
        return prefab.name.Length > 2 ? prefab.name.Substring(0, 2) : prefab.name;
    }

    private static float GetColorDistance(Color32 a, Color32 b)
    {
        int dr = a.r - b.r;
        int dg = a.g - b.g;
        int db = a.b - b.b;
        return Mathf.Sqrt(dr * dr + dg * dg + db * db);
    }

    private static bool TryHexToColor32(string hex, out Color32 color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
            return false;

        string normalized = hex.Trim().ToUpperInvariant();
        if (normalized.StartsWith("#"))
            normalized = normalized.Substring(1);
        if (normalized.Length != 6)
            return false;

        bool okR = byte.TryParse(normalized.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out byte r);
        bool okG = byte.TryParse(normalized.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out byte g);
        bool okB = byte.TryParse(normalized.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out byte b);
        if (!okR || !okG || !okB)
            return false;

        color = new Color32(r, g, b, 255);
        return true;
    }

    private Dictionary<GameObject, int> BuildBaseUsageCounter()
    {
        Dictionary<GameObject, int> counter = new Dictionary<GameObject, int>();
        if (baseCells == null)
            return counter;

        for (int i = 0; i < baseCells.Length; i++)
        {
            GameObject basePrefab = baseCells[i];
            if (basePrefab == null)
                continue;

            if (counter.TryGetValue(basePrefab, out int current))
            {
                counter[basePrefab] = current + 1;
            }
            else
            {
                counter.Add(basePrefab, 1);
            }
        }

        return counter;
    }

    private static int GetTotalPaintableCellCount(Dictionary<GameObject, int> counter)
    {
        int total = 0;
        foreach (KeyValuePair<GameObject, int> item in counter)
        {
            total += item.Value;
        }
        return total;
    }

    private Dictionary<string, int> BuildDotUsageCounterByColorName()
    {
        Dictionary<string, int> counter = new Dictionary<string, int>();
        if (cells == null || baseCells == null)
            return counter;

        int max = Mathf.Min(cells.Length, baseCells.Length);
        for (int i = 0; i < max; i++)
        {
            if (!IsPaintableCell(i))
                continue;

            int paletteIndex = cells[i];
            if (paletteIndex < 0 || paletteIndex >= prefabPalette.Count)
                continue;

            GameObject dotPrefab = prefabPalette[paletteIndex];
            if (dotPrefab == null)
                continue;

            string colorName = NormalizeName(dotPrefab.name);
            if (counter.TryGetValue(colorName, out int current))
            {
                counter[colorName] = current + 1;
            }
            else
            {
                counter.Add(colorName, 1);
            }
        }

        return counter;
    }

    private Dictionary<string, int> BuildBaseRequiredCounterByColorName()
    {
        Dictionary<string, int> counter = new Dictionary<string, int>();
        if (baseCells == null)
            return counter;

        for (int i = 0; i < baseCells.Length; i++)
        {
            GameObject basePrefab = baseCells[i];
            if (basePrefab == null)
                continue;

            string colorName = NormalizeName(basePrefab.name);
            if (counter.TryGetValue(colorName, out int current))
            {
                counter[colorName] = current + 1;
            }
            else
            {
                counter.Add(colorName, 1);
            }
        }

        return counter;
    }

    private static string BuildOverLimitWarningMessage(Dictionary<string, int> requiredByColor, Dictionary<string, int> usedByColor)
    {
        List<string> exceededTypes = new List<string>();
        foreach (KeyValuePair<string, int> item in usedByColor)
        {
            requiredByColor.TryGetValue(item.Key, out int maxAllowed);
            if (item.Value > maxAllowed)
            {
                exceededTypes.Add($"{ToDisplayName(item.Key)} {item.Value}/{maxAllowed}");
            }
        }

        if (exceededTypes.Count == 0)
            return string.Empty;

        return "Dot vuot gioi han: " + string.Join(", ", exceededTypes);
    }

    private static int GetTotalUsageByColor(Dictionary<string, int> counter)
    {
        int total = 0;
        foreach (KeyValuePair<string, int> item in counter)
        {
            total += item.Value;
        }
        return total;
    }

    private static string ColorToHex(Color32 color)
    {
        return $"{color.r:X2}{color.g:X2}{color.b:X2}";
    }

    private static void LogDetectedColors(string title, Dictionary<string, int> counter)
    {
        if (counter == null || counter.Count == 0)
        {
            Debug.Log($"{title}: none");
            return;
        }

        List<KeyValuePair<string, int>> entries = new List<KeyValuePair<string, int>>(counter);
        entries.Sort((a, b) => b.Value.CompareTo(a.Value));

        int showCount = Mathf.Min(entries.Count, 40);
        List<string> lines = new List<string>(showCount);
        for (int i = 0; i < showCount; i++)
        {
            KeyValuePair<string, int> item = entries[i];
            lines.Add($"#{item.Key}: {item.Value}");
        }

        Debug.Log($"{title} ({counter.Count} unique):\n- {string.Join("\n- ", lines)}");
    }
}
