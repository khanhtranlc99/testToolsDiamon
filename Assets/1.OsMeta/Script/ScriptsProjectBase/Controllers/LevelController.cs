using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Sirenix.OdinInspector;


public class LevelController : MonoBehaviour
{
    [Serializable]
    private class CircleProgressState
    {
        public int originCellIndex;
        public bool onBlock;
        public int blockIndex;
        public string targetPath;
        public bool isUp;
    }

    [Serializable]
    private class OpenTargetProgressState
    {
        public string name;
        public int id;
        public int numb;
    }

    [Serializable]
    private class LevelProgressSaveData
    {
        /// <summary>0 = legacy save; 2 = có activeBlockTargetCount tin cậy khi path không khớp.</summary>
        public int saveFormatVersion;
        public string levelName;
        public List<string> activeTargetPaths = new List<string>();
        /// <summary>Số target đang mở (lsBlockTargets). Chỉ tin khi saveFormatVersion >= 2.</summary>
        public int activeBlockTargetCount;
        public List<OpenTargetProgressState> pendingOpenTargets = new List<OpenTargetProgressState>();
        public List<CircleProgressState> circles = new List<CircleProgressState>();
    }

    private const int SaveFormatVersionWithActiveTargetCount = 2;

    private const string SaveKeyPrefix = "LEVEL_PROGRESS_";
    private readonly Dictionary<Circle, int> _originCellIndexByCircle = new Dictionary<Circle, int>();

    [SerializeField] private GridLevelData levelData;
     public Transform levelRoot;
    [SerializeField] private bool clearBeforeInit = true;
    [SerializeField] private BlockController blockController;
    public List<OpenTargetId> pendingOpenTargetIds = new List<OpenTargetId>();

    

    [Button]
    public void Init()
    {
        
       levelData = GameController.Instance.dataContain.GetDataLevel(UseProfile.CurrentLevel).gridLevelData;
        BuildPendingOpenTargetIdsFromLevelData();

        Transform root = levelRoot != null ? levelRoot : transform;
        if (clearBeforeInit)
        {
            ClearChildren(root);
        }

        Vector3 offset = levelData.centerGrid
            ? new Vector3((levelData.gridWidth - 1) / 2f, (levelData.gridHeight - 1) / 2f, 0f)
            : Vector3.zero;

        int gridCount = Mathf.Max(1, levelData.gridWidth * levelData.gridHeight);
        Block[] blockByCell = new Block[gridCount];
        Circle[] circleByCell = new Circle[gridCount];

        if (levelData.spawnCells != null && levelData.spawnCells.Count > 0)
        {
            SpawnFromCombinedData(root, offset, blockByCell, circleByCell);
        }
        else
        {
            // Fallback for old assets that only store dot cells.
            SpawnFromLegacyDotData(root, offset, circleByCell);
        }

        LinkBlockAndCircle(blockByCell, circleByCell);
        BuildCircleOriginIndexMap(circleByCell);
        BuildNearBlocks(blockByCell);
        RegisterLevelBlocksForBlockController(blockByCell);
        ApplyCenterPointFromLevelData(root, offset);
        LoadData();
    }

    private void ApplyCenterPointFromLevelData(Transform root, Vector3 offset)
    {
        if (levelData == null)
            return;

        BlockController bc = ResolveBlockController();
        if (bc == null)
            return;

        float centerX = (levelData.gridWidth - 1) * 0.5f;
        float centerY = (levelData.gridHeight - 1) * 0.5f;
        Vector3 centerLocal = (new Vector3(centerX, centerY, 0f) - offset) * levelData.cellSize;

        Transform pivot = root != null ? root : transform;
        bc.centerPoint = pivot.TransformPoint(centerLocal);
        bc.centerLimit = null;
    }

    private void SpawnFromCombinedData(Transform root, Vector3 offset, Block[] blockByCell, Circle[] circleByCell)
    {
        for (int i = 0; i < levelData.spawnCells.Count; i++)
        {
            GridLevelSpawnCellData cell = levelData.spawnCells[i];
            if (!IsInBounds(cell.x, cell.y))
                continue;

            int cellIndex = GetCellIndex(cell.x, cell.y);
            Vector3 basePos = (new Vector3(cell.x, cell.y, 0f) - offset) * levelData.cellSize;

            if (cell.basePrefab != null)
            {
                GameObject baseGo = Instantiate(cell.basePrefab, root);
                baseGo.transform.localPosition = basePos;
                blockByCell[cellIndex] = baseGo.GetComponent<Block>();
            }

            if (cell.dotPrefab != null)
            {
                GameObject dotGo = Instantiate(cell.dotPrefab, root);
                dotGo.transform.localPosition = (new Vector3(cell.x, cell.y, 0.01f) - offset) * levelData.cellSize;
                circleByCell[cellIndex] = dotGo.GetComponent<Circle>();
            }
        }
    }

    private void SpawnFromLegacyDotData(Transform root, Vector3 offset, Circle[] circleByCell)
    {
        for (int i = 0; i < levelData.cells.Count; i++)
        {
            GridLevelCellData cell = levelData.cells[i];
            if (!IsInBounds(cell.x, cell.y))
                continue;
            if (cell.prefabIndex < 0 || cell.prefabIndex >= levelData.prefabPalette.Count)
                continue;

            GameObject dotPrefab = levelData.prefabPalette[cell.prefabIndex];
            if (dotPrefab == null)
                continue;

            GameObject dotGo = Instantiate(dotPrefab, root);
            dotGo.transform.localPosition = (new Vector3(cell.x, cell.y, 0.01f) - offset) * levelData.cellSize;
            circleByCell[GetCellIndex(cell.x, cell.y)] = dotGo.GetComponent<Circle>();
        }
    }

    private void LinkBlockAndCircle(Block[] blockByCell, Circle[] circleByCell)
    {
        int max = Mathf.Min(blockByCell.Length, circleByCell.Length);
        for (int i = 0; i < max; i++)
        {
            Block block = blockByCell[i];
            Circle circle = circleByCell[i];
            if (block == null || circle == null)
                continue;

            block.currentCircle = circle;
            circle.currentBlock = block;
            circle.RefreshCompletionVisual();
        }
    }

    private void BuildNearBlocks(Block[] blockByCell)
    {
        for (int y = 0; y < levelData.gridHeight; y++)
        {
            for (int x = 0; x < levelData.gridWidth; x++)
            {
                int cellIndex = GetCellIndex(x, y);
                Block block = blockByCell[cellIndex];
                if (block == null)
                    continue;

                if (block.lsNearBlock == null)
                    block.lsNearBlock = new List<Block>();
                else
                    block.lsNearBlock.Clear();

                TryAddNearBlock(x - 1, y, block, blockByCell);
                TryAddNearBlock(x + 1, y, block, blockByCell);
                TryAddNearBlock(x, y - 1, block, blockByCell);
                TryAddNearBlock(x, y + 1, block, blockByCell);
                TryAddNearBlock(x - 1, y - 1, block, blockByCell);
                TryAddNearBlock(x + 1, y - 1, block, blockByCell);
                TryAddNearBlock(x - 1, y + 1, block, blockByCell);
                TryAddNearBlock(x + 1, y + 1, block, blockByCell);
            }
        }
    }

    private void TryAddNearBlock(int nx, int ny, Block owner, Block[] blockByCell)
    {
        if (!IsInBounds(nx, ny))
            return;

        Block near = blockByCell[GetCellIndex(nx, ny)];
        if (near != null)
            owner.lsNearBlock.Add(near);
    }

    private int GetCellIndex(int x, int y)
    {
        return x + y * levelData.gridWidth;
    }

    private bool IsInBounds(int x, int y)
    {
        return x >= 0 && x < levelData.gridWidth && y >= 0 && y < levelData.gridHeight;
    }

    private void ClearChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Destroy(root.GetChild(i).gameObject);
        }
    }

    private BlockController ResolveBlockController()
    {
        if (blockController != null)
            return blockController;
        return GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.blockController
            : null;
    }

    private void RegisterLevelBlocksForBlockController(Block[] blockByCell)
    {
        BlockController bc = ResolveBlockController();
        if (bc == null || blockByCell == null)
            return;

        List<Block> spawnedBlocks = new List<Block>();
        for (int i = 0; i < blockByCell.Length; i++)
        {
            Block block = blockByCell[i];
            if (block != null)
            {
                spawnedBlocks.Add(block);
            }
        }

        bc.SetLevelBlocks(spawnedBlocks);
    }

    private void BuildCircleOriginIndexMap(Circle[] circleByCell)
    {
        _originCellIndexByCircle.Clear();
        if (circleByCell == null)
            return;

        for (int i = 0; i < circleByCell.Length; i++)
        {
            Circle circle = circleByCell[i];
            if (circle != null && !_originCellIndexByCircle.ContainsKey(circle))
            {
                _originCellIndexByCircle.Add(circle, i);
            }
        }
    }
    /// <summary>
    /// Mở thêm BlockTarget theo tiến độ hoàn thành id màu (openTargetIds), không còn theo % level.
    /// </summary>
    public void HandleOpenBlockTarget(float percent)
    {
        BlockController bc = ResolveBlockController();
        if (bc == null || pendingOpenTargetIds == null || pendingOpenTargetIds.Count == 0)
            return;

        IReadOnlyList<Block> blocks = bc.LevelBlocks;
        if (blocks == null || blocks.Count == 0)
            return;

        int i = 0;
        while (i < pendingOpenTargetIds.Count)
        {
            OpenTargetId target = pendingOpenTargetIds[i];
            if (target != null && IsColorIdCompleted(blocks, target.id))
            {
                int numb = Mathf.Max(0, target.numb);
                OpenBlockTarget(bc, numb);
                pendingOpenTargetIds.RemoveAt(i);
                continue;
            }

            i++;
        }
    }

    private static void OpenBlockTarget(BlockController bc, int count)
    {
        if (bc == null || count <= 0)
            return;

        count = Mathf.Min(count, bc.lsOpenBlockTargets.Count);
        List<BlockTargetUnlock> lsBlockTargets = new List<BlockTargetUnlock>();
        for (int k = 0; k < count; k++)
        {
            BlockTarget bt = bc.lsOpenBlockTargets[0];
            bc.lsOpenBlockTargets.RemoveAt(0);
            bc.lsBlockTargets.Add(bt);
            lsBlockTargets.Add(bt as BlockTargetUnlock);
        }
        bc.HandleUnlockBlockTarget(lsBlockTargets);  
        bc.MarkBlockTargetsAdjacencyDirty();
        GameController.Instance.musicManager.PlayCompelteColorSound();
    }


    public void OnApplicationFocus(bool focus)
    {
        SaveData();
    }
    public void OnApplicationPause(bool pause)
    {
        SaveData();
    }
    public void OnApplicationQuit()
    {
        SaveData();
        Debug.Log("OnApplicationQuit");
    }

    [Button]
    public void ClearData()
    {
        if (levelData == null)
            return;

        string saveKey = GetSaveKey();
        if (PlayerPrefs.HasKey(saveKey))
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }
    }


    public void SaveData()
    {
        if(UseProfile.CurrentLevel <= 0)
        {
            return;
        }
        if (levelData == null || _originCellIndexByCircle.Count == 0)
            return;

        BlockController bc = ResolveBlockController();
        if (bc == null)
            return;

        LevelProgressSaveData save = new LevelProgressSaveData();
        save.saveFormatVersion = SaveFormatVersionWithActiveTargetCount;
        save.levelName = levelData.name;
        if (bc.lsBlockTargets != null)
        {
            save.activeBlockTargetCount = bc.lsBlockTargets.Count;
        }

        List<BlockTarget> allTargets = GetAllTargets(bc);
        Dictionary<Circle, string> targetPathByCircle = new Dictionary<Circle, string>();
        for (int i = 0; i < allTargets.Count; i++)
        {
            BlockTarget bt = allTargets[i];
            if (bt == null)
                continue;

            string path = GetTransformPath(bt.transform);
            if (bc.lsBlockTargets.Contains(bt))
            {
                save.activeTargetPaths.Add(path);
            }

            if (bt.CurrentCircle != null)
            {
                targetPathByCircle[bt.CurrentCircle] = path;
            }
        }

        for (int i = 0; i < pendingOpenTargetIds.Count; i++)
        {
            OpenTargetId data = pendingOpenTargetIds[i];
            if (data == null)
                continue;

            save.pendingOpenTargets.Add(new OpenTargetProgressState
            {
                name = data.name,
                id = data.id,
                numb = data.numb
            });
        }

        List<Block> blocks = bc.levelBlocks;
        for (int i = 0; i < blocks.Count; i++)
        {
            Block block = blocks[i];
            if (block == null || block.currentCircle == null)
                continue;

            Circle c = block.currentCircle;
            if (!_originCellIndexByCircle.TryGetValue(c, out int originCell))
                continue;

            save.circles.Add(new CircleProgressState
            {
                originCellIndex = originCell,
                onBlock = true,
                blockIndex = i,
                targetPath = string.Empty,
                isUp = false
            });
        }

        foreach (KeyValuePair<Circle, int> pair in _originCellIndexByCircle)
        {
            Circle circle = pair.Key;
            if (circle == null || circle.currentBlock != null)
                continue;
            if (!targetPathByCircle.TryGetValue(circle, out string targetPath))
                continue;

            save.circles.Add(new CircleProgressState
            {
                originCellIndex = pair.Value,
                onBlock = false,
                blockIndex = -1,
                targetPath = targetPath,
                isUp = false
            });
        }

        string saveKey = GetSaveKey();
        PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }
    private void LoadData() 
    {
        if (levelData == null || _originCellIndexByCircle.Count == 0)
            return;

        string saveKey = GetSaveKey();
        string json = PlayerPrefs.GetString(saveKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return;

        LevelProgressSaveData save = JsonUtility.FromJson<LevelProgressSaveData>(json);
        if (save == null)
            return;
        if (save.circles == null)
        {
            save.circles = new List<CircleProgressState>();
        }

        BlockController bc = ResolveBlockController();
        if (bc == null)
            return;

        List<Block> blocks = bc.levelBlocks;
        if (blocks == null || blocks.Count == 0)
            return;

        List<BlockTarget> allTargets = GetAllTargets(bc);
        Dictionary<string, BlockTarget> targetByPath = new Dictionary<string, BlockTarget>();
        for (int i = 0; i < allTargets.Count; i++)
        {
            BlockTarget bt = allTargets[i];
            if (bt == null)
                continue;

            string path = GetTransformPath(bt.transform);
            if (!targetByPath.ContainsKey(path))
            {
                targetByPath.Add(path, bt);
            }
        }

        ApplyTargetOpenStateFromSave(
            bc,
            allTargets,
            targetByPath,
            save.activeTargetPaths,
            save.saveFormatVersion,
            save.activeBlockTargetCount);
        ApplyOpenTargetProgressFromSave(save.pendingOpenTargets);

        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] != null)
            {
                blocks[i].currentCircle = null;
            }
        }

        for (int i = 0; i < allTargets.Count; i++)
        {
            if (allTargets[i] != null)
            {
                allTargets[i].CurrentCircle = null;
            }
        }

        Dictionary<int, Circle> circleByOrigin = new Dictionary<int, Circle>();
        foreach (KeyValuePair<Circle, int> pair in _originCellIndexByCircle)
        {
            Circle c = pair.Key;
            if (c == null)
                continue;

            circleByOrigin[pair.Value] = c;
            c.currentBlock = null;
            c.SnapGroundState();
        }

        HashSet<Circle> placedCircles = new HashSet<Circle>();
        for (int i = 0; i < save.circles.Count; i++)
        {
            CircleProgressState state = save.circles[i];
            if (state == null)
                continue;
            if (!circleByOrigin.TryGetValue(state.originCellIndex, out Circle circle) || circle == null)
                continue;
            if (placedCircles.Contains(circle))
                continue;

            if (state.onBlock)
            {
                Block block = null;
                if (state.blockIndex >= 0 && state.blockIndex < blocks.Count)
                {
                    block = blocks[state.blockIndex];
                }
                if (block == null || block.currentCircle != null)
                {
                    block = FindFallbackBlockForCircle(blocks, circle);
                }
                if (block == null)
                    continue;

                // Trở về trạng thái "nằm trên block".
                circle.SnapGroundState();
                AttachCircleToLevelRootOnLoad(circle);
                block.currentCircle = circle;
                circle.currentBlock = block;
                circle.transform.position = block.transform.position;
                circle.RefreshCompletionVisual();
                placedCircles.Add(circle);
            }
            else
            {
                if (string.IsNullOrEmpty(state.targetPath))
                    continue;
                BlockTarget target = ResolveTargetBySavedPath(state.targetPath, targetByPath, allTargets);
                if (target == null || target.CurrentCircle != null)
                    continue;

                // Trở về trạng thái "nằm trong BlockTarget".
                circle.SnapGroundState();
                target.CurrentCircle = circle;
                circle.currentBlock = null;
                AttachCircleToTargetOnLoad(circle, target);
                circle.transform.position = target.transform.position;
                circle.RefreshCompletionVisual();
                placedCircles.Add(circle);
            }
        }

        // Fallback cuối: không để circle nào bị "mồ côi" sau load.
        foreach (KeyValuePair<int, Circle> pair in circleByOrigin)
        {
            Circle circle = pair.Value;
            if (circle == null || placedCircles.Contains(circle))
                continue;

            Block fallbackBlock = FindFallbackBlockForCircle(blocks, circle);
            if (fallbackBlock == null)
                continue;

            circle.SnapGroundState();
            AttachCircleToLevelRootOnLoad(circle);
            fallbackBlock.currentCircle = circle;
            circle.currentBlock = fallbackBlock;
            circle.transform.position = fallbackBlock.transform.position;
            circle.RefreshCompletionVisual();
            placedCircles.Add(circle);
        }
        ApplyUnlockedTargetVisuals(bc);
    }

    private static BlockTarget ResolveTargetBySavedPath(
        string savedPath,
        Dictionary<string, BlockTarget> targetByPath,
        List<BlockTarget> allTargets)
    {
        if (string.IsNullOrEmpty(savedPath))
            return null;

        if (targetByPath != null && targetByPath.TryGetValue(savedPath, out BlockTarget direct) && direct != null)
            return direct;

        string leaf = savedPath;
        int slash = savedPath.LastIndexOf('/');
        if (slash >= 0 && slash < savedPath.Length - 1)
        {
            leaf = savedPath.Substring(slash + 1);
        }

        BlockTarget uniqueLeaf = null;
        int sameLeafCount = 0;
        for (int i = 0; i < allTargets.Count; i++)
        {
            BlockTarget bt = allTargets[i];
            if (bt == null || bt.transform == null || bt.transform.name != leaf)
                continue;

            sameLeafCount++;
            uniqueLeaf = bt;
            if (sameLeafCount > 1)
                break;
        }

        if (sameLeafCount == 1)
            return uniqueLeaf;

        BlockTarget matchedBySuffix = null;
        for (int i = 0; i < allTargets.Count; i++)
        {
            BlockTarget bt = allTargets[i];
            if (bt == null)
                continue;

            string fullPath = GetTransformPath(bt.transform);
            if (string.IsNullOrEmpty(fullPath))
                continue;

            if (fullPath == savedPath || savedPath.EndsWith(fullPath, StringComparison.Ordinal))
            {
                if (matchedBySuffix != null)
                {
                    return null;
                }
                matchedBySuffix = bt;
            }
        }

        return matchedBySuffix;
    }

    private static Block FindFallbackBlockForCircle(List<Block> blocks, Circle circle)
    {
        if (blocks == null || circle == null)
            return null;

        for (int i = 0; i < blocks.Count; i++)
        {
            Block block = blocks[i];
            if (block == null || block.currentCircle != null)
                continue;
            if (block.id == circle.id)
                return block;
        }

        for (int i = 0; i < blocks.Count; i++)
        {
            Block block = blocks[i];
            if (block != null && block.currentCircle == null)
                return block;
        }

        return null;
    }

    private static void ApplyUnlockedTargetVisuals(BlockController bc)
    {
        if (bc == null || bc.lsBlockTargets == null)
        {
            return;
        }

        for (int i = 0; i < bc.lsBlockTargets.Count; i++)
        {
            if (bc.lsBlockTargets[i] is BlockTargetUnlock unlocked)
            {
                unlocked.SnapUnlockVisual();
            }
        }
    }

    private void AttachCircleToLevelRootOnLoad(Circle circle)
    {
        if (circle == null)
            return;

        Transform root = levelRoot != null ? levelRoot : transform;
        if (root != null)
        {
            circle.transform.SetParent(root, true);
        }

        if (circle.originalScale.sqrMagnitude > 1e-8f)
        {
            circle.transform.localScale = circle.originalScale;
        }
        else
        {
            circle.transform.localScale = Vector3.one;
        }
    }

    private const float CircleOnBlockTargetLocalScale = 1.5f;

    private static void AttachCircleToTargetOnLoad(Circle circle, BlockTarget target)
    {
        if (circle == null || target == null)
            return;

        circle.transform.SetParent(target.transform, true);
        circle.transform.localScale = Vector3.one * CircleOnBlockTargetLocalScale;
        SpriteRenderer circleRenderer = circle.GetComponent<SpriteRenderer>();
        if (circleRenderer != null)
        {
            int baseOrder = 0;
            if (target.spriteRenderer != null)
            {
                baseOrder = target.spriteRenderer.sortingOrder;
            }

            circleRenderer.sortingOrder = baseOrder + 2;
        }
    }

    private string GetSaveKey()
    {
        return SaveKeyPrefix + levelData.name;
    }

    private static List<BlockTarget> GetAllTargets(BlockController bc)
    {
        List<BlockTarget> all = new List<BlockTarget>();
        if (bc == null)
            return all;

        AddUniqueTargets(all, bc.lsBlockTargets);
        AddUniqueTargets(all, bc.lsOpenBlockTargets);
        return all;
    }

    private static void AddUniqueTargets(List<BlockTarget> output, List<BlockTarget> source)
    {
        if (output == null || source == null)
            return;

        for (int i = 0; i < source.Count; i++)
        {
            BlockTarget bt = source[i];
            if (bt != null && !output.Contains(bt))
            {
                output.Add(bt);
            }
        }
    }

    /// <summary>
    /// Khi path đầy đủ không khớp: khớp theo tên leaf duy nhất, hoặc theo đuôi path khi có nhiều cùng tên.
    /// </summary>
    private static void TryFillActiveSetByLeafPathMatch(
        List<string> activePaths,
        List<BlockTarget> allTargets,
        Dictionary<string, BlockTarget> targetByPath,
        HashSet<BlockTarget> activeSet)
    {
        Dictionary<string, List<BlockTarget>> byLeaf = new Dictionary<string, List<BlockTarget>>();
        for (int i = 0; i < allTargets.Count; i++)
        {
            BlockTarget bt = allTargets[i];
            if (bt == null)
                continue;

            string leaf = bt.transform.name;
            if (!byLeaf.TryGetValue(leaf, out List<BlockTarget> list))
            {
                list = new List<BlockTarget>();
                byLeaf[leaf] = list;
            }
            list.Add(bt);
        }

        for (int i = 0; i < activePaths.Count; i++)
        {
            string path = activePaths[i];
            if (string.IsNullOrEmpty(path))
                continue;

            if (targetByPath.TryGetValue(path, out BlockTarget direct) && direct != null)
            {
                activeSet.Add(direct);
                continue;
            }

            string leaf = path;
            int slash = path.LastIndexOf('/');
            if (slash >= 0 && slash < path.Length - 1)
            {
                leaf = path.Substring(slash + 1);
            }

            if (!byLeaf.TryGetValue(leaf, out List<BlockTarget> candidates) || candidates == null || candidates.Count == 0)
                continue;

            if (candidates.Count == 1)
            {
                activeSet.Add(candidates[0]);
                continue;
            }

            BlockTarget matched = null;
            for (int c = 0; c < candidates.Count; c++)
            {
                BlockTarget bt = candidates[c];
                if (bt == null)
                    continue;

                string fullPath = GetTransformPath(bt.transform);
                if (fullPath == path || (!string.IsNullOrEmpty(fullPath) && path.EndsWith(fullPath, StringComparison.Ordinal)))
                {
                    if (matched != null)
                    {
                        matched = null;
                        break;
                    }

                    matched = bt;
                }
            }

            if (matched != null)
            {
                activeSet.Add(matched);
            }
        }
    }

    private static string GetTransformPath(Transform tr)
    {
        if (tr == null)
            return string.Empty;

        string path = tr.name;
        while (tr.parent != null)
        {
            tr = tr.parent;
            path = tr.name + "/" + path;
        }
        return path;
    }

    private static void ApplyTargetOpenStateFromSave(
        BlockController bc,
        List<BlockTarget> allTargets,
        Dictionary<string, BlockTarget> targetByPath,
        List<string> activePaths,
        int saveFormatVersion,
        int savedActiveBlockTargetCount)
    {
        if (bc == null || allTargets == null)
            return;

        HashSet<BlockTarget> activeSet = new HashSet<BlockTarget>();
        if (activePaths != null)
        {
            for (int i = 0; i < activePaths.Count; i++)
            {
                string path = activePaths[i];
                if (string.IsNullOrEmpty(path))
                    continue;
                if (targetByPath.TryGetValue(path, out BlockTarget bt) && bt != null)
                {
                    activeSet.Add(bt);
                }
            }
        }

        // Path đầy đủ không khớp (đổi hierarchy, clone prefab, tên trùng bị ghi đè dictionary…).
        if (activePaths != null && activePaths.Count > 0 && activeSet.Count == 0)
        {
            TryFillActiveSetByLeafPathMatch(activePaths, allTargets, targetByPath, activeSet);
        }

        // Vẫn rỗng: khôi phục theo thứ tự GetAllTargets (lsBlockTargets trước, lsOpen sau) — chỉ với save mới.
        if (activeSet.Count == 0
            && saveFormatVersion >= SaveFormatVersionWithActiveTargetCount
            && savedActiveBlockTargetCount > 0
            && savedActiveBlockTargetCount <= allTargets.Count)
        {
            for (int i = 0; i < savedActiveBlockTargetCount; i++)
            {
                BlockTarget bt = allTargets[i];
                if (bt != null)
                {
                    activeSet.Add(bt);
                }
            }
        }

        List<BlockTarget> newActive = new List<BlockTarget>();
        List<BlockTarget> newOpen = new List<BlockTarget>();
        for (int i = 0; i < allTargets.Count; i++)
        {
            BlockTarget bt = allTargets[i];
            if (bt == null)
                continue;

            if (activeSet.Contains(bt))
            {
                newActive.Add(bt);
            }
            else
            {
                newOpen.Add(bt);
            }
        }

        bc.lsBlockTargets.Clear();
        bc.lsBlockTargets.AddRange(newActive);
        bc.lsOpenBlockTargets.Clear();
        bc.lsOpenBlockTargets.AddRange(newOpen);
        bc.MarkBlockTargetsAdjacencyDirty();
        bc.SyncDecorUnlockToNextOpenTarget();
    }

    private void ApplyOpenTargetProgressFromSave(List<OpenTargetProgressState> pending)
    {
        if (pending == null || pending.Count == 0)
            return;

        pendingOpenTargetIds.Clear();
        for (int i = 0; i < pending.Count; i++)
        {
            OpenTargetProgressState state = pending[i];
            if (state == null)
                continue;

            pendingOpenTargetIds.Add(new OpenTargetId
            {
                name = state.name,
                id = state.id,
                numb = state.numb
            });
        }
    }

    private void BuildPendingOpenTargetIdsFromLevelData()
    {
        pendingOpenTargetIds.Clear();
        if (levelData == null || levelData.openTargetIds == null)
            return;

        for (int i = 0; i < levelData.openTargetIds.Count; i++)
        {
            OpenTargetId src = levelData.openTargetIds[i];
            if (src == null)
                continue;

            pendingOpenTargetIds.Add(new OpenTargetId
            {
                name = src.name,
                id = src.id,
                numb = src.numb
            });
        }
    }

    private static bool IsColorIdCompleted(IReadOnlyList<Block> blocks, int colorId)
    {
        bool foundAny = false;
        for (int i = 0; i < blocks.Count; i++)
        {
            Block block = blocks[i];
            if (block == null || block.id != colorId)
                continue;

            foundAny = true;
            if (block.currentCircle == null || block.currentCircle.id != colorId)
            {
                return false;
            }
        }

        return foundAny;
    }
}
