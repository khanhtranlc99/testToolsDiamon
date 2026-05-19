using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.EventSystems;
public class FX_Booster_Star : MonoBehaviour
{
    private const int MaxBlocksInside = 9;

     public SpriteRenderer spriteRenderer;      
     public GameObject objDecor; 
     public List<Block> lsBlockInside;

    private static bool IsBoundsFullyInside(Bounds outer, Bounds inner)
    {
        return outer.min.x <= inner.min.x && outer.max.x >= inner.max.x
            && outer.min.y <= inner.min.y && outer.max.y >= inner.max.y
            && outer.min.z <= inner.min.z && outer.max.z >= inner.max.z;
    }

    /// <summary>Collider/bounds của block nằm hoàn toàn trong vùng sprite (không chỉ cắt mép).</summary>
    private static bool IsBlockFullyInsideSpriteZone(Block b, Bounds zone)
    {
        if (b == null)
        {
            return false;
        }

        Collider2D col = b.GetComponent<Collider2D>();
        if (col != null)
        {
            return IsBoundsFullyInside(zone, col.bounds);
        }

        return zone.Contains(b.transform.position);
    }

    /// <summary>
    /// Lấy biên board từ <see cref="BlockController"/> (ô trái/phải/trên/dưới). Trả false nếu chưa có level.
    /// </summary>
    private static bool TryGetBoardClampBounds(BlockController bc, out float minX, out float maxX, out float minY, out float maxY)
    {
        minX = maxX = minY = maxY = 0f;
        if (bc == null)
        {
            return false;
        }

        Block left = bc.leftLimit;
        Block right = bc.rightLimit;
        Block top = bc.topLimit;
        Block bottom = bc.bottomLimit;
        if (left == null || right == null || top == null || bottom == null)
        {
            return false;
        }

        minX = Mathf.Min(left.transform.position.x, right.transform.position.x);
        maxX = Mathf.Max(left.transform.position.x, right.transform.position.x);
        minY = Mathf.Min(bottom.transform.position.y, top.transform.position.y);
        maxY = Mathf.Max(bottom.transform.position.y, top.transform.position.y);
        return true;
    }

     private static bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        bool isOverUI = EventSystem.current.IsPointerOverGameObject();
        if (isOverUI)
        {
            PointerEventData pointerData = new PointerEventData(EventSystem.current)
            {
                position = Input.mousePosition
            };
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, results);

            if (results.Count == 0)
            {
                Debug.Log("[FX_Booster_Star] Pointer over UI nhưng RaycastAll không tìm thấy phần tử nào.");
            }
            else
            {
                for (int i = 0; i < results.Count; i++)
                {
                    GameObject go = results[i].gameObject;
                    string path = GetHierarchyPath(go);
                    Debug.Log($"[FX_Booster_Star] UI hit [{i}]: name='{go.name}', path='{path}', module='{results[i].module}'", go);
                }
            }
        }

        return isOverUI;
    }

    /// <summary>
    /// Kiểm tra vị trí chuột/touch (đã quy đổi sang world + offset y giống lúc di chuyển FX)
    /// có nằm trong vùng board giới hạn bởi leftLimit/rightLimit/topLimit/bottomLimit hay không.
    /// </summary>
    private static bool IsPointerInsideBoardBounds()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            return true; // không xác định được -> coi như hợp lệ
        }

        BlockController bc = GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.blockController
            : null;
        if (!TryGetBoardClampBounds(bc, out float minX, out float maxX, out float minY, out float maxY))
        {
            return true; // chưa có biên -> không chặn
        }

        Vector3 temp = cam.ScreenToWorldPoint(Input.mousePosition);
        float x = temp.x;
        float y = temp.y + 5f;
        return x >= minX && x <= maxX && y >= minY && y <= maxY;
    }

    private static string GetHierarchyPath(GameObject go)
    {
        if (go == null)
        {
            return string.Empty;
        }

        string path = go.name;
        Transform parent = go.transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }

    /// <summary>
    /// Log khoảng cách từ điểm chạm (world-space tại gameplay plane) tới transform.position của FX này.
    /// In ra cả khoảng cách screen-space (px) để dễ so sánh giữa các kích cỡ máy.
    /// </summary>
    private void LogTouchToTransformDistance(string phase)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            return;
        }

        Vector3 screenPos = Input.mousePosition;
        Vector3 touchWorld = cam.ScreenToWorldPoint(screenPos);
        touchWorld.z = transform.position.z;

        Vector3 selfScreen = cam.WorldToScreenPoint(transform.position);

        Vector2 screenDelta = new Vector2(screenPos.x - selfScreen.x, screenPos.y - selfScreen.y);
        Vector3 worldDelta = touchWorld - transform.position;

        Debug.LogError(
            $"[FX_Booster_Star/{phase}] touch screen=({screenPos.x:F1},{screenPos.y:F1}) self screen=({selfScreen.x:F1},{selfScreen.y:F1}) " +
            $"| screenDist={screenDelta.magnitude:F1}px (Δx={screenDelta.x:F1}, Δy={screenDelta.y:F1}) " +
            $"| worldDist={worldDelta.magnitude:F3} (Δx={worldDelta.x:F3}, Δy={worldDelta.y:F3})");
    }
    
    


    // Update is called once per frame
    void Update()
    {

        if(Input.GetMouseButtonDown(0))
        {
        
            if (IsPointerOverUI()) // trúng UI thì bỏ qua
            {
                Debug.Log("Ignore mouse: pointer over UI");
                return;
            }

            if (!IsPointerInsideBoardBounds())
            {
                Debug.Log("Ignore mouse down: pointer outside board bounds");
                return;
            }
        }
        if(Input.GetMouseButton(0))
        {
                 if (IsPointerOverUI()) // trúng UI thì bỏ qua
            {
                Debug.Log("Ignore mouse: pointer over UI");
                return;
            }
          Camera cam = Camera.main;
          if (cam == null)
          {
              return;
          }

          var temp = cam.ScreenToWorldPoint(Input.mousePosition);
          float x = temp.x;
          float y = temp.y + 5f;

          BlockController bc = GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
              ? GamePlayController.Instance.playerContain.blockController
              : null;
          if (TryGetBoardClampBounds(bc, out float minX, out float maxX, out float minY, out float maxY))
          {
              // Ngoài vùng giới hạn board (leftLimit/rightLimit/topLimit/bottomLimit) -> không di chuyển
              if (x < minX || x > maxX || y < minY || y > maxY)
              {
                  return;
              }
          }
          
          transform.position = new Vector3(x, y, 96);
        }
        if(Input.GetMouseButtonUp(0))
        {
              if (IsPointerOverUI()) // trúng UI thì bỏ qua
            {
                Debug.LogError("GetMouseButtonUp: pointer over UI");
                return;
            }
            if (lsBlockInside == null)
            {
                lsBlockInside = new List<Block>();
            }
            else
            {
                lsBlockInside.Clear();
            }

            if (spriteRenderer == null)
            {
                return;
            }

            BlockController blockController = GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
                ? GamePlayController.Instance.playerContain.blockController
                : null;
            if (blockController == null || blockController.levelBlocks == null)
            {
                return;
            }

            Bounds zone = spriteRenderer.bounds;
            IList<Block> blocks = blockController.levelBlocks;
            for (int i = 0; i < blocks.Count && lsBlockInside.Count < MaxBlocksInside; i++)
            {
                Block b = blocks[i];
                if (b == null)
                {
                    continue;
                }

                if (IsBlockFullyInsideSpriteZone(b, zone))
                {
                    lsBlockInside.Add(b);
                }
            }

            if (lsBlockInside.Count > 0)
            {
                if (AreAllBlocksSolved(lsBlockInside))
                {
                    HandleNoti();
                    return;
                }
                else
                {
                    TrySolveBlocksLikeMagnet(blockController);
                }
            }
              Camera cam = Camera.main;
          if (cam == null)
          {
              return;
          }
          var temp = cam.ScreenToWorldPoint(Input.mousePosition);
          float x = temp.x;
          float y = temp.y + 5f;

          BlockController bc = GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
              ? GamePlayController.Instance.playerContain.blockController
              : null;
             if (TryGetBoardClampBounds(bc, out float minX, out float maxX, out float minY, out float maxY))
          {
              // Ngoài vùng giới hạn board (leftLimit/rightLimit/topLimit/bottomLimit) -> không di chuyển
              if (x < minX || x > maxX || y < minY || y > maxY)
              {
                  return;
              }
          }

            GamePlayController.Instance.playerContain.boosterStar.HandleLogicStarComplete();
            SimplePool2.Despawn(gameObject); 
            if(lsBlockInside.Count > 0)
            {
                   UseProfile.Star_Booster -= 1;   
            }
         
            Debug.LogError("GetMouseButtonUp:  ");   
        }
    }
    public void HandleNoti()
    {
    //    GameController.Instance.moneyEffectController.SpawnEffectText_FlyUp
    //                  (
    //                  objDecor.transform.position,
    //                  "All blocks are Solved",
    //                  Color.white,
    //                  isSpawnItemPlayer: false
    //                  );
         GamePlayController.Instance.playerContain.boosterStar.HandleLogicStarComplete();
           SimplePool2.Despawn(gameObject);
    }

    private static bool AreAllBlocksSolved(List<Block> blocks)
    {
        if (blocks == null || blocks.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < blocks.Count; i++)
        {
            Block b = blocks[i];
            if (b == null || b.currentCircle == null || b.id != b.currentCircle.id)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Cùng ý tưởng <see cref="BoosterMagnet.HandleLogicMagnet"/>: đổi chỗ circle để ô trong vùng star khớp màu đích.</summary>
    private void TrySolveBlocksLikeMagnet(BlockController blockController)
    {
        List<Block> all = blockController.levelBlocks;
        if (all == null || all.Count == 0)
        {
            return;
        }

        const int maxPairs = 10;
        const float moveDuration = 0.25f;

        List<Block> wrongBlocks = new List<Block>();
        for (int i = 0; i < lsBlockInside.Count; i++)
        {
            Block b = lsBlockInside[i];
            if (b == null || b.currentCircle == null)
            {
                continue;
            }

            if (b.id != b.currentCircle.id)
            {
                wrongBlocks.Add(b);
            }
        }

        ShuffleBlocks(wrongBlocks);

        List<(Block a, Block b)> pairs = new List<(Block, Block)>();
        HashSet<Block> used = new HashSet<Block>();

        for (int i = 0; i < wrongBlocks.Count && pairs.Count < maxPairs; i++)
        {
            Block a = wrongBlocks[i];
            if (used.Contains(a))
            {
                continue;
            }

            int needColorId = a.id;
            Block donor = FindDonorBlock(all, a, needColorId, used);
            if (donor == null)
            {
                continue;
            }

            pairs.Add((a, donor));
            used.Add(a);
            used.Add(donor);
        }

        if (pairs.Count == 0)
        {
            return;
        }

        Sequence seq = DOTween.Sequence();
        for (int i = 0; i < pairs.Count; i++)
        {
            Block blockA = pairs[i].a;
            Block blockB = pairs[i].b;
            Circle ca = blockA.currentCircle;
            Circle cb = blockB.currentCircle;
            if (ca == null || cb == null)
            {
                continue;
            }

            ca.isUp = false;
            cb.isUp = false;

            blockA.currentCircle = cb;
            blockB.currentCircle = ca;
            ca.currentBlock = blockB;
            cb.currentBlock = blockA;

            SpriteRenderer srCa = ca.GetComponent<SpriteRenderer>();
            SpriteRenderer srCb = cb.GetComponent<SpriteRenderer>();
            if (srCa != null)
            {
                srCa.sortingOrder = 1;
            }

            if (srCb != null)
            {
                srCb.sortingOrder = 1;
            }

            Vector3 posA = blockA.transform.position;
            Vector3 posB = blockB.transform.position;
            seq.Join(ca.transform.DOMove(posB, moveDuration));
            seq.Join(cb.transform.DOMove(posA, moveDuration));
        }

        seq.OnComplete(() =>
        {
            for (int i = 0; i < all.Count; i++)
            {
                Block b = all[i];
                if (b?.currentCircle != null)
                {
                    b.currentCircle.RefreshCompletionVisual();
                }
            }
        });
        seq.Play();
    }

    private static Block FindDonorBlock(List<Block> all, Block a, int needCircleId, HashSet<Block> used)
    {
        List<Block> candidates = new List<Block>();
        for (int i = 0; i < all.Count; i++)
        {
            Block b = all[i];
            if (b == null || b == a || used.Contains(b))
            {
                continue;
            }

            if (b.currentCircle == null)
            {
                continue;
            }

            if (b.currentCircle.id != needCircleId)
            {
                continue;
            }

            if (b.id == b.currentCircle.id)
            {
                continue;
            }

            candidates.Add(b);
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[Random.Range(0, candidates.Count)];
    }

    private static void ShuffleBlocks(List<Block> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Block t = list[i];
            list[i] = list[j];
            list[j] = t;
        }
    }
}
