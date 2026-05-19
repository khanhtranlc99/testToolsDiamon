using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using System.Collections;
using Sirenix.OdinInspector;
/// <summary>
/// Cách xác định ô BlockTarget nào là láng giềng khi nhấc nhiều circle cùng id (flood-fill).
/// </summary>
public enum BlockTargetNeighborMode
{
    Euclidean,
    SequentialList,
    ManualLists
}

/// <summary>
/// Quản lý board level (<see cref="levelBlocks"/>), thanh target và pool mở dần (<see cref="lsBlockTargets"/>, <see cref="lsOpenBlockTargets"/>).
/// Truy cập từ gameplay: <c>GamePlayController.Instance.playerContain.blockController</c>.
/// </summary>
public class BlockController : MonoBehaviour
{
    public List<BlockTarget> lsBlockTargets = new List<BlockTarget>();
    public List<BlockTarget> lsOpenBlockTargets = new List<BlockTarget>();

    public List<Block> levelBlocks = new List<Block>();

    [SerializeField] [Tooltip("Khoảng cách tối đa = dMin * hệ số; dMin là khoảng cách nhỏ nhất giữa 2 BlockTarget.")]
    private float _blockTargetNeighborDistanceFactor = 1.1f;
    [SerializeField] [Tooltip("SequentialList: hai ô kề = hai phần tử liền trong lsBlockTargets.")]
    private BlockTargetNeighborMode _blockTargetNeighborMode = BlockTargetNeighborMode.SequentialList;

    private Dictionary<BlockTarget, List<BlockTarget>> _blockTargetAdjacency;
    private bool _blockTargetAdjacencyDirty = true;
    private Coroutine _unlockRoutine;

    /// <summary>Ô board đã đăng ký từ level (read-only từ ngoài qua property).</summary>
    public IReadOnlyList<Block> LevelBlocks => levelBlocks;
    public GameObject decorUnlock;   


    public Block leftLimit;
    public Block rightLimit;
    public Block topLimit;
    public Block bottomLimit;   
   
   [HideInInspector] public Block centerLimit;
    public Vector3 centerPoint;
    public GameObject prefabVfx;

#if UNITY_EDITOR
    private void OnValidate()
    {
        _blockTargetAdjacencyDirty = true;
    }
#endif
[Tooltip("Kéo prefab Camera (root GameObject), không kéo component Camera.")]
    public Camera prefabCameraWin;
    public Camera cameraWin;
    [SerializeField] [Tooltip("Margin quanh board khi fit camera win (1.1 = thêm ~10%).")]
    private float cameraWinFitPadding = 1.12f;

 
    public void SpawnCameraWin()
    {
        if (cameraWin != null)
        {
            SimplePool2.Despawn(cameraWin.gameObject);
        }
        if(UseProfile.CurrentLevel == 0)
        {
                 cameraWin = SimplePool2.Spawn(prefabCameraWin);
                 cameraWin.transform.position = new Vector3(0, 14, 0);
        }
        else
        {
              HandleCameraWin();
                
        }
       
    }
    private void HandleCameraWin()
    {
        cameraWin = SimplePool2.Spawn(prefabCameraWin);
        if (cameraWin == null)
        {
            return;
        }

        if (!TryGetLevelBlocksWorldBounds(out Bounds boardBounds))
        {
            boardBounds = new Bounds(centerPoint, Vector3.one);
        }

        FitCameraWinToBounds(boardBounds);
    }

    /// <summary>Bounds world của toàn bộ levelBlocks (dùng sprite bounds nếu có).</summary>
    private bool TryGetLevelBlocksWorldBounds(out Bounds bounds)
    {
        bounds = default;
        if (levelBlocks == null || levelBlocks.Count == 0)
        {
            return false;
        }

        bool hasAny = false;
        for (int i = 0; i < levelBlocks.Count; i++)
        {
            Block block = levelBlocks[i];
            if (block == null)
            {
                continue;
            }

            Bounds blockBounds;
            SpriteRenderer sr = block.spriteRenderer != null
                ? block.spriteRenderer
                : block.GetComponent<SpriteRenderer>();

            if (sr != null)
            {
                blockBounds = sr.bounds;
            }
            else
            {
                blockBounds = new Bounds(block.transform.position, Vector3.one * 0.5f);
            }

            if (!hasAny)
            {
                bounds = blockBounds;
                hasAny = true;
            }
            else
            {
                bounds.Encapsulate(blockBounds);
            }
        }

        return hasAny;
    }

    private void FitCameraWinToBounds(Bounds boardBounds)
    {
        Vector3 center = boardBounds.center;
        centerPoint = new Vector3(center.x, center.y, 0f);

        float padding = Mathf.Max(1f, cameraWinFitPadding);
        float extentY = Mathf.Max(boardBounds.extents.y, 0.01f) * padding;
        float extentX = Mathf.Max(boardBounds.extents.x, 0.01f) * padding;
        float aspect = Mathf.Max(cameraWin.aspect, 0.01f);

        cameraWin.transform.position = new Vector3(center.x, center.y, cameraWin.transform.position.z);
        cameraWin.orthographicSize = Mathf.Max(extentY, extentX / aspect, 0.5f);
    }
      
 

    public void Init()
    {
        _blockTargetAdjacencyDirty = true;
    }

    public void SetLevelBlocks(List<Block> blocks)
    {
        if (blocks == null)
        {
            levelBlocks.Clear();
            ClearLevelBlockLimits();
            return;
        }

        levelBlocks.Clear();
        for (int i = 0; i < blocks.Count; i++)
        {
            Block block = blocks[i];
            if (block != null)
            {
                levelBlocks.Add(block);
            }
        }

        RefreshLevelBlockLimits();
    }

    private void ClearLevelBlockLimits()
    {
        leftLimit = null;
        rightLimit = null;
        topLimit = null;
        bottomLimit = null;
        centerLimit = null;
        centerPoint = Vector3.zero;
    }

    /// <summary>
    /// Gán các ô biên board theo vị trí world: trái (min X), phải (max X), trên (max Y), dưới (min Y).
    /// </summary>
    private void RefreshLevelBlockLimits()
    {
        ClearLevelBlockLimits();
        if (levelBlocks == null || levelBlocks.Count == 0)
        {
            return;
        }

        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;

        for (int i = 0; i < levelBlocks.Count; i++)
        {
            Block b = levelBlocks[i];
            if (b == null)
            {
                continue;
            }

            Vector3 p = b.transform.position;
            if (p.x < minX)
            {
                minX = p.x;
                leftLimit = b;
            }

            if (p.x > maxX)
            {
                maxX = p.x;
                rightLimit = b;
            }

            if (p.y < minY)
            {
                minY = p.y;
                bottomLimit = b;
            }

            if (p.y > maxY)
            {
                maxY = p.y;
                topLimit = b;
            }
        }

        if (leftLimit != null && rightLimit != null && topLimit != null && bottomLimit != null)
        {
            centerPoint = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
        }

        // for(int i = 0; i < levelBlocks.Count; i++)
        // {
        //     GameObject vfx = SimplePool2.Spawn(prefabVfx);
        //     vfx.transform.parent = levelBlocks[i].currentCircle.transform;
        //     vfx.transform.position = levelBlocks[i].transform.position;
        //     levelBlocks[i].currentCircle.particleSystem = vfx.GetComponentInChildren<ParticleSystem>();
          
        // }
    }

    public void MarkBlockTargetsAdjacencyDirty()
    {
        _blockTargetAdjacencyDirty = true;
    }

    private static void AddUndirectedEdge(Dictionary<BlockTarget, List<BlockTarget>> adj, BlockTarget a, BlockTarget b)
    {
        if (a == null || b == null || a == b)
        {
            return;
        }

        if (!adj.TryGetValue(a, out var listA))
        {
            listA = new List<BlockTarget>();
            adj[a] = listA;
        }

        if (!adj.TryGetValue(b, out var listB))
        {
            listB = new List<BlockTarget>();
            adj[b] = listB;
        }

        if (!listA.Contains(b))
        {
            listA.Add(b);
        }

        if (!listB.Contains(a))
        {
            listB.Add(a);
        }
    }

    private void RebuildBlockTargetAdjacency()
    {
        if (lsBlockTargets == null || lsBlockTargets.Count == 0)
        {
            _blockTargetAdjacency = new Dictionary<BlockTarget, List<BlockTarget>>();
            return;
        }

        _blockTargetAdjacency = new Dictionary<BlockTarget, List<BlockTarget>>();
        for (int i = 0; i < lsBlockTargets.Count; i++)
        {
            BlockTarget bt = lsBlockTargets[i];
            if (bt != null)
            {
                _blockTargetAdjacency[bt] = new List<BlockTarget>();
            }
        }

        switch (_blockTargetNeighborMode)
        {
            case BlockTargetNeighborMode.SequentialList:
                for (int i = 0; i < lsBlockTargets.Count - 1; i++)
                {
                    BlockTarget a = lsBlockTargets[i];
                    BlockTarget b = lsBlockTargets[i + 1];
                    AddUndirectedEdge(_blockTargetAdjacency, a, b);
                }
                return;

            case BlockTargetNeighborMode.ManualLists:
                for (int i = 0; i < lsBlockTargets.Count; i++)
                {
                    BlockTarget bt = lsBlockTargets[i];
                    if (bt == null || bt.lsNearTarget == null)
                    {
                        continue;
                    }

                    for (int j = 0; j < bt.lsNearTarget.Count; j++)
                    {
                        AddUndirectedEdge(_blockTargetAdjacency, bt, bt.lsNearTarget[j]);
                    }
                }
                return;

            case BlockTargetNeighborMode.Euclidean:
            default:
                break;
        }

        float dMin = float.MaxValue;
        for (int i = 0; i < lsBlockTargets.Count; i++)
        {
            BlockTarget a = lsBlockTargets[i];
            if (a == null)
                continue;
            for (int j = i + 1; j < lsBlockTargets.Count; j++)
            {
                BlockTarget b = lsBlockTargets[j];
                if (b == null)
                    continue;
                float d = Vector3.Distance(a.transform.position, b.transform.position);
                if (d > 0.0001f && d < dMin)
                {
                    dMin = d;
                }
            }
        }

        if (dMin >= float.MaxValue * 0.5f)
        {
            return;
        }

        float maxEdge = dMin * _blockTargetNeighborDistanceFactor;
        for (int i = 0; i < lsBlockTargets.Count; i++)
        {
            BlockTarget a = lsBlockTargets[i];
            if (a == null)
                continue;
            for (int j = i + 1; j < lsBlockTargets.Count; j++)
            {
                BlockTarget b = lsBlockTargets[j];
                if (b == null)
                    continue;
                float d = Vector3.Distance(a.transform.position, b.transform.position);
                if (d > 0.0001f && d <= maxEdge)
                {
                    AddUndirectedEdge(_blockTargetAdjacency, a, b);
                }
            }
        }
    }

    public List<BlockTarget> GetNeighborsBlockTarget(BlockTarget bt)
    {
        if (bt == null)
        {
            return null;
        }

        if (_blockTargetAdjacencyDirty)
        {
            RebuildBlockTargetAdjacency();
            _blockTargetAdjacencyDirty = false;
        }

        if (_blockTargetAdjacency != null && _blockTargetAdjacency.TryGetValue(bt, out var list) && list != null)
        {
            return list;
        }

        return null;
    }
    public void HandleUnlockBlockTarget(List<BlockTargetUnlock> lsBlockTargets)
    {
        if (_unlockRoutine != null)
        {
            StopCoroutine(_unlockRoutine);
            _unlockRoutine = null;
        }

        if (decorUnlock != null)
        {
            decorUnlock.transform.DOKill();
        }

        if (lsBlockTargets == null || lsBlockTargets.Count == 0)
        {
            SyncDecorUnlockToNextOpenTarget();
            return;
        }

        _unlockRoutine = StartCoroutine(UnlockBlockTarget(lsBlockTargets));
    }

    /// <summary>
    /// Decor unlock luôn đứng ở ô đầu tiên trong lsOpenBlockTargets (ô sắp mở tiếp theo).
    /// Khi đã mở hết thì ẩn decorUnlock.
    /// </summary>
    public void SyncDecorUnlockToNextOpenTarget(bool animate = false, float moveDuration = 0.2f)
    {
        if (decorUnlock == null)
        {
            return;
        }

        bool hasNextOpen = lsOpenBlockTargets != null && lsOpenBlockTargets.Count > 0 && lsOpenBlockTargets[0] != null;
        decorUnlock.SetActive(hasNextOpen);
        if (!hasNextOpen)
        {
            return;
        }

        BlockTarget next = lsOpenBlockTargets[0];
        decorUnlock.transform.DOKill();
        if (animate)
        {
            decorUnlock.transform.DOMove(next.transform.position, moveDuration);
        }
        else
        {
            decorUnlock.transform.position = next.transform.position;
        }
    }

     IEnumerator UnlockBlockTarget(List<BlockTargetUnlock> lsBlockTargets)
    {
        
        

        for(int i = 0; i < lsBlockTargets.Count; i++)
        {
            int index = i;
             yield return decorUnlock.transform.DOMove(lsBlockTargets[index].transform.position, 0.5f).OnComplete(delegate {
                lsBlockTargets[index].HandleUnlock();
             }).WaitForCompletion();   
        }

        SyncDecorUnlockToNextOpenTarget(animate: true, moveDuration: 0.2f);
        _unlockRoutine = null;
    }
   
    [Button]
    public void HandleTest()
    {
      for(int i = 0; i < levelBlocks.Count; i++)
      {
        levelBlocks[i].currentCircle.PlayShiny();  
      }
    }
    [Button]
    public void HandleTest2()
    {
      for(int i = 0; i < levelBlocks.Count; i++)
      {
        levelBlocks[i].currentCircle.PlayParticleSystem();  
      }
    }

}
