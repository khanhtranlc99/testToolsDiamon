using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

public class InputController : MonoBehaviour
{
    [SerializeField] private LayerMask blockLayerMask = ~0;
    [SerializeField] private Circle currentCircle;
    [SerializeField] private List<Circle> lsCurrentCircles = new List<Circle>();
    public bool isOn = false;
    [SerializeField] public List<Block> listC = new List<Block>();

    [SerializeField] [Tooltip("Để trống sẽ dùng GamePlayController.Instance.playerContain.blockController.")]
    private BlockController blockController;

    private readonly Dictionary<Circle, BlockTarget> _circleToTargetMap = new Dictionary<Circle, BlockTarget>();
    private readonly HashSet<Circle> _selectedFromTargets = new HashSet<Circle>();
    /// <summary>localPosition.y trước khi nhấc circle khỏi BlockTarget — dùng để hạ về đúng chỗ với DOLocalMoveY.</summary>
    private readonly Dictionary<Circle, float> _targetCircleRestingLocalY = new Dictionary<Circle, float>();
    /// <summary>Độ cao nhấc khỏi BlockTarget (local space của target).</summary>
    private const float TargetCircleLiftLocalDeltaY = 0.74f;
    /// <summary>Duration tween nhấc/hạ circle trên BlockTarget.</summary>
    private const float TargetCircleLiftDuration = 0.1f;
    private readonly HashSet<int> _completedColorIdsPlayedShiny = new HashSet<int>();
    private bool _hasLoggedWin = false;
    private bool _isMultiTouchGesture;
    [SerializeField] private float tapSuppressAfterMultiTouchSeconds = 0.12f;
    private float _suppressTapUntilTime;
    /// <summary>Khoảng cách (pixel) tối đa giữa Began và Ended để vẫn coi là tap. Vượt qua coi là pan/swipe và hủy tap.</summary>
    [SerializeField] private float tapMaxMovePixels = 18f;
    private int _trackingFingerId = -1;
    private Vector2 _tapStartPosition;
    private bool _tapAborted;
    private const string TAG = "[CLICK_DEBUG]";
    private BlockController B
    {
        get
        {
            if (blockController != null)
                return blockController;
            return GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
                ? GamePlayController.Instance.playerContain.blockController
                : null;
        }
    }
    public ParticleSystem vfxConfesty   ;
    public GameObject panelTemp;   

    public void Init()
    {
        currentCircle = null;
        lsCurrentCircles.Clear();
        isOn = true;
        _hasLoggedWin = false;
        _completedColorIdsPlayedShiny.Clear();
        _isMultiTouchGesture = false;
        _suppressTapUntilTime = 0f;
        _trackingFingerId = -1;
        _tapAborted = false;
    }
    void Update()
    {
        if(!isOn)
        {
            return;
        }

        if (Input.touchSupported)
        {
            HandleTouchInput();
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
          //  Debug.Log($"{TAG} Mouse down pos={Input.mousePosition}");
            if (IsPointerOverUI()) // trúng UI thì bỏ qua
            {
                Debug.Log($"{TAG} Ignore mouse: pointer over UI");
                return;
            }
            TryHitBlock(Input.mousePosition); // trúng block thì xử lý
        }

        //for (int i = 0; i < Input.touchCount; i++)
        //{
        //    Touch touch = Input.GetTouch(i);
        //    if (touch.phase != TouchPhase.Began)
        //        continue;
        //    Debug.Log($"{TAG} Touch began id={touch.fingerId}, pos={touch.position}");
        //    if (IsPointerOverUI(touch.fingerId))
        //    {
        //        Debug.Log($"{TAG} Ignore touch: pointer over UI, id={touch.fingerId}");
        //        continue;
        //    }
        //    TryHitBlock(touch.position);
        //}
    }

    private void HandleTouchInput()
    {
        int touchCount = Input.touchCount;
        if (touchCount >= 2)
        {
            // Đang pinch/zoom => khoá click block + hủy tap đang theo dõi.
            _isMultiTouchGesture = true;
            _suppressTapUntilTime = Time.unscaledTime + tapSuppressAfterMultiTouchSeconds;
            _trackingFingerId = -1;
            _tapAborted = true;
            return;
        }

        if (touchCount == 0)
        {
            _isMultiTouchGesture = false;
            _trackingFingerId = -1;
            _tapAborted = false;
            return;
        }

        Touch touch = Input.GetTouch(0);

        if (_isMultiTouchGesture || Time.unscaledTime < _suppressTapUntilTime)
        {
            // Trong vùng "cooldown" sau khi rời đa-chạm: không bắt đầu/finalize tap.
            return;
        }

        switch (touch.phase)
        {
            case TouchPhase.Began:
                if (IsPointerOverUI(touch.fingerId))
                {
                    Debug.Log($"{TAG} Ignore touch: pointer over UI, id={touch.fingerId}");
                    _trackingFingerId = -1;
                    _tapAborted = true;
                    return;
                }

                _trackingFingerId = touch.fingerId;
                _tapStartPosition = touch.position;
                _tapAborted = false;
                return;

            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                if (touch.fingerId != _trackingFingerId || _tapAborted)
                    return;

                Vector2 deltaMove = touch.position - _tapStartPosition;
                if (deltaMove.sqrMagnitude > tapMaxMovePixels * tapMaxMovePixels)
                {
                    // Vượt ngưỡng -> đây là pan/swipe, không phải tap. Hủy chọn circle.
                    _tapAborted = true;
                }
                return;

            case TouchPhase.Ended:
                if (touch.fingerId != _trackingFingerId)
                    return;

                bool aborted = _tapAborted;
                _trackingFingerId = -1;
                _tapAborted = false;

                if (aborted)
                    return;

                if (IsPointerOverUI(touch.fingerId))
                {
                    Debug.Log($"{TAG} Ignore touch on end: pointer over UI, id={touch.fingerId}");
                    return;
                }

                TryHitBlock(touch.position);
                return;

            case TouchPhase.Canceled:
                if (touch.fingerId == _trackingFingerId)
                {
                    _trackingFingerId = -1;
                    _tapAborted = false;
                }
                return;
        }
    }

    private void TryHitBlock(Vector2 screenPosition)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError($"{TAG} Camera.main is NULL");
            return;
        }

        Vector3 worldPoint = cam.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, -cam.transform.position.z)
        );

      //  Debug.Log($"{TAG} TryHitBlock screen={screenPosition}, world={worldPoint}, mask={blockLayerMask.value}");

        RaycastHit2D hit = Physics2D.Raycast(worldPoint, Vector2.zero, 0f, blockLayerMask);

        if (!hit.collider)
        {
            Debug.Log($"{TAG} No collider hit at world={worldPoint}");
           
            return;
        }
          if(hit.collider.gameObject.tag == "Bg")
        {
           HandleBgClick(); 
             Debug.Log($"{TAG} Branch: different id + empty block -> ResetSelection");
        }
         

    //    Debug.Log($"{TAG} Hit collider={hit.collider.name}, layer={LayerMask.LayerToName(hit.collider.gameObject.layer)}");

        BlockTarget blockTarget = hit.collider.GetComponent<BlockTarget>();
        if (blockTarget != null)
        {
            Debug.Log($"{TAG} Hit BlockTarget={blockTarget.name}");
            HandleBlockTargetClick(blockTarget);
            return;
        }

        Block block = hit.collider.GetComponent<Block>();
        if (block == null)
        {
            Debug.LogWarning($"{TAG} Hit object has no Block/BlockTarget: {hit.collider.name}");
            return;
        }

    //    Debug.Log($"{TAG} Hit Block={block.name}, block.id={block.id}, block.currentCircle={(block.currentCircle == null ? "NULL" : block.currentCircle.name)}, currentCircle={(currentCircle == null ? "NULL" : currentCircle.name)}");

        if (currentCircle == null)
        {
            Block resolved = ResolveLiftWhenUnselected(block);
            Debug.Log($"{TAG} Branch: currentCircle NULL -> SelectFromBlock (resolved={resolved?.name})");
            SelectFromBlock(resolved);
            return;
        }

        // Đang chọn: bấm ô đang có gem — quanh lsNearBlock (~8 hướng) tìm ô trống có block.id trùng màu gem (currentCircle.id).
        // Cần chạy trước so sánh block.id với currentCircle.id: ô sai màu (vd nâu + circle trắng) vẫn fill xuống ô trắng kề.
        if (block.currentCircle != null
            && TryFindNeighborEmptyBlockSameId(block, currentCircle.id, out Block nearEmptyFill))
        {
            Debug.Log($"{TAG} Branch: has selection + tapped occupied block + neighbor empty matching gem id -> MoveSelectionToEmptyCluster");
            MoveSelectionToEmptyCluster(nearEmptyFill);
            GamePlayController.Instance.tutorial_Level_1.NextTut();
            return;
        }

       // Debug.Log($"{TAG} Compare block.id={block.id} with currentCircle.id={currentCircle.id}");

        if (block.id == currentCircle.id)
        {
            if (block.currentCircle == null)
            {
                Debug.Log($"{TAG} Branch: same id + empty block -> MoveSelectionToEmptyCluster");
                MoveSelectionToEmptyCluster(block);
                   GamePlayController.Instance.tutorial_Level_1.NextTut();
            }
            else
            {
                Debug.Log($"{TAG} Branch: same id + occupied block (neighbor fill already handled) -> ResetSelection + SelectFromBlock");
                ResetSelection();
                SelectFromBlock(block);
            }
        }
        else
        {
            if (block.currentCircle == null)
            {
                // Ô trống sai id: trong vòng 2 bước (lsNearBlock) có ô nhấc được → đổi selection sang đó.
                Block liftNear = FindLiftableBlockWithinGraphHops(block, 2);
                if (liftNear != null)
                {
                    Debug.Log($"{TAG} Branch: different id + empty block -> switch select to liftable within 2 hops");
                    ResetSelection();
                    SelectFromBlock(liftNear);
                    return;
                }

                Debug.Log($"{TAG} Branch: different id + empty block -> ResetSelection");
                ResetSelection();
            }
            else
            {
                Debug.Log($"{TAG} Branch: different id + occupied block -> ResetSelection + SelectFromBlock");
                ResetSelection();
                SelectFromBlock(block);
            }
        }

      
    }

    private void HandleBgClick()
    {
        if (lsCurrentCircles != null && lsCurrentCircles.Count > 0)
        {
            ResetSelection();
            return;
        }

        if (currentCircle != null)
        {
            ResetSelection();
        }
    }

    private static bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
        {
            return false;
        }
        return EventSystem.current.IsPointerOverGameObject();
    }

    private static bool IsPointerOverUI(int fingerId)
    {
        if (EventSystem.current == null)
        {
            return false;
        }
        return EventSystem.current.IsPointerOverGameObject(fingerId);
    }

    private static Transform GetLevelRootTransform()
    {
        if (GamePlayController.Instance == null
            || GamePlayController.Instance.playerContain == null
            || GamePlayController.Instance.playerContain.levelController == null)
        {
            return null;
        }

        return GamePlayController.Instance.playerContain.levelController.levelRoot;
    }

    private const float CircleOnBlockTargetLocalScale = 1.5f;
    private static readonly Vector3 CircleOnBlockTargetScaleVector = Vector3.one * CircleOnBlockTargetLocalScale;
    private const float CircleBoardMoveTweenDuration = 0.1f;

    private static void AttachCircleToTarget(Circle circle, BlockTarget target, bool applyTargetScaleImmediately = true)
    {
        if (circle == null || target == null)
            return;

        circle.transform.DOKill(false);
        circle.transform.SetParent(target.transform, true);
        if (applyTargetScaleImmediately)
        {
            circle.transform.localScale = CircleOnBlockTargetScaleVector;
        }

        var sr = circle.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingOrder = GetCircleOrderOnTarget(target);
        }
    }

    private static void AttachCircleToLevelRoot(Circle circle, bool applyBoardScaleImmediately = true)
    {
        if (circle == null)
            return;

        circle.transform.DOKill(false);
        Transform root = GetLevelRootTransform();
        if (root != null)
        {
            circle.transform.SetParent(root, true);
        }

        if (applyBoardScaleImmediately)
        {
            if (circle.originalScale.sqrMagnitude > 1e-8f)
            {
                circle.transform.localScale = circle.originalScale;
            }
            else
            {
                circle.transform.localScale = Vector3.one;
            }
        }
    }

    private static int GetCircleOrderOnTarget(BlockTarget target)
    {
        if (target == null || target.spriteRenderer == null)
            return 2;

        return target.spriteRenderer.sortingOrder + 2;
    }

    private List<Block> CollectNearNullBlocksSameId(Block blockA)
    {
        if (listC == null)
            listC = new List<Block>();
        listC.Clear();
        if (blockA == null || blockA.lsNearBlock == null)
        {
            return listC;
        }

        int rootId = blockA.id;
        Queue<Block> queue = new Queue<Block>();
        HashSet<Block> visited = new HashSet<Block>();
        queue.Enqueue(blockA);
        visited.Add(blockA);

        while (queue.Count > 0)
        {
            Block current = queue.Dequeue();
            if (current == null)
            {
                continue;
            }

            // Chỉ flood-fill trong vùng cùng id.
            // Gặp id khác thì chặn tại đây, không lan tiếp qua ô đó.
            if (current.id != rootId)
            {
                continue;
            }

            // Không đi xuyên qua ô đã có circle (trừ ô bắt đầu).
            // Như vậy chỉ lấy cụm ô trống liền kề thật sự.
            if (current != blockA && current.currentCircle != null)
            {
                continue;
            }

            if (current.currentCircle == null)
            {
                listC.Add(current);
            }

            if (current.lsNearBlock == null)
            {
                continue;
            }

            // Dùng toàn bộ lsNearBlock (kể cả chéo) để khớp flood-fill nhấc circle trong Block.HandleClick.
            for (int i = 0; i < current.lsNearBlock.Count; i++)
            {
                Block next = current.lsNearBlock[i];
                if (next == null || visited.Contains(next))
                {
                    continue;
                }

                visited.Add(next);
                queue.Enqueue(next);
            }
        }

        return listC;
    }

    /// <summary>
    /// Chưa có selection: xác định ô nào dùng làm gốc <see cref="Block.HandleClick"/>.
    /// Ô đã complete không nhấc được — chỉ tìm trong phạm vi 2 vòng láng giền (<see cref="Block.lsNearBlock"/>).
    /// </summary>
    private static Block ResolveLiftWhenUnselected(Block tapped)
    {
        if (tapped == null)
        {
            return null;
        }

        if (CanRaiseFromBlock(tapped))
        {
            return tapped;
        }

        Block near = FindLiftableBlockWithinGraphHops(tapped, 2);
        return near != null ? near : tapped;
    }

    private static bool CanRaiseFromBlock(Block block)
    {
        return block != null
            && block.currentCircle != null
            && block.currentCircle.id != block.id;
    }

    private static bool IsCompletedBlock(Block block)
    {
        return block != null
            && block.currentCircle != null
            && block.currentCircle.id == block.id;
    }

    private static bool TryFindNeighborEmptyBlockSameId(Block center, int id, out Block result)
    {
        result = null;
        if (center == null || center.lsNearBlock == null || center.lsNearBlock.Count == 0)
            return false;

        for (int i = 0; i < center.lsNearBlock.Count; i++)
        {
            Block near = center.lsNearBlock[i];
            if (near == null)
                continue;
            if (near.id != id)
                continue;
            if (near.currentCircle != null)
                continue;

            result = near;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Từ ô gốc, BFS theo từng lớp láng giền (lsNearBlock): tìm ô đầu tiên có thể nhấc gem,
    /// chỉ trong phạm vi tối đa <paramref name="maxHops"/> cạnh (1 = láng giềng trực tiếp, 2 = thêm vòng ngoài).
    /// </summary>
    private static Block FindLiftableBlockWithinGraphHops(Block start, int maxHops)
    {
        if (start == null || maxHops < 1)
        {
            return null;
        }

        HashSet<Block> visited = new HashSet<Block>();
        visited.Add(start);

        List<Block> frontier = new List<Block>();
        AppendUnvisitedNeighbors(start, visited, frontier);

        for (int hop = 1; hop <= maxHops; hop++)
        {
            for (int i = 0; i < frontier.Count; i++)
            {
                Block b = frontier[i];
                if (CanRaiseFromBlock(b))
                {
                    return b;
                }
            }

            if (hop == maxHops)
            {
                break;
            }

            List<Block> next = new List<Block>();
            for (int i = 0; i < frontier.Count; i++)
            {
                AppendUnvisitedNeighbors(frontier[i], visited, next);
            }

            frontier = next;
        }

        return null;
    }

    private static void AppendUnvisitedNeighbors(Block b, HashSet<Block> visited, List<Block> addTo)
    {
        if (b?.lsNearBlock == null)
        {
            return;
        }

        for (int i = 0; i < b.lsNearBlock.Count; i++)
        {
            Block near = b.lsNearBlock[i];
            if (near == null || visited.Contains(near))
            {
                continue;
            }

            visited.Add(near);
            addTo.Add(near);
        }
    }

    private void SelectFromBlock(Block block)
    {
        if (block == null)
            return;

        _selectedFromTargets.Clear();
        lsCurrentCircles.Clear();
        lsCurrentCircles.AddRange(block.HandleClick());
        // HandleClick có thể trả nhiều gem nhấc; primary = gem đầu trong flood (không gán nhầm ô complete).
        currentCircle = lsCurrentCircles.Count > 0 ? lsCurrentCircles[0] : null;

        if (lsCurrentCircles.Count > 0)
        {
            GameController.Instance.musicManager.PlayClickDiamon();
        }

        GamePlayController.Instance.tutorial_Level_1.NextTut();
        
        
       
     

    }

    /// <summary>Có selection (đã nhấc gem từ block hoặc đang chọn từ target).</summary>
    public bool HasSelection => currentCircle != null || (lsCurrentCircles != null && lsCurrentCircles.Count > 0);

    // Tween dài nhất khi reset selection (DOScale 0.25 + DOMove 0.1 ≈ 0.25–0.3s).
    private const float ResetSelectionAnimationDuration = 0.3f;
    private float _clearSelectionEndTime = float.NegativeInfinity;

    /// <summary>True trong lúc các circle còn đang chạy tween hạ xuống.</summary>
    public bool IsClearingSelection => Time.time < _clearSelectionEndTime;

    /// <summary>Đang chọn hoặc còn animation hạ xuống chưa xong.</summary>
    public bool HasSelectionOrIsClearing => HasSelection || IsClearingSelection;

    private int _activeBoardMoveCount;
    /// <summary>True nếu đang có sequence di chuyển circle (block↔block, block↔target) chưa kết thúc.</summary>
    public bool IsAnimatingBoardMoves => _activeBoardMoveCount > 0;

    private void BeginBoardMoveAnimation()
    {
        _activeBoardMoveCount++;
    }

    private void EndBoardMoveAnimation()
    {
        _activeBoardMoveCount = Mathf.Max(0, _activeBoardMoveCount - 1);
    }

    /// <summary>Hạ selection nếu đang có. Trả về true khi vừa reset, false khi không có gì để reset.</summary>
    public bool ClearSelectionIfAny()
    {
        if (!HasSelection)
        {
            return false;
        }

        ResetSelection();
        _clearSelectionEndTime = Time.time + ResetSelectionAnimationDuration;
        return true;
    }

    private void ResetSelection()
    {
        for (int i = 0; i < lsCurrentCircles.Count; i++)
        {
            Circle circle = lsCurrentCircles[i];
            if (circle == null)
                continue;

            if (_selectedFromTargets.Contains(circle) && _circleToTargetMap.TryGetValue(circle, out var sourceTarget) && sourceTarget != null)
            {
                var sr = circle.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder = GetCircleOrderOnTarget(sourceTarget);
                }
                // Hạ trong local-space của BlockTarget (parent) — về đúng vị trí trước khi được nhấc.
                float restingLocalY = _targetCircleRestingLocalY.TryGetValue(circle, out float cachedY)
                    ? cachedY
                    : 0f;
                Circle capturedCircle = circle;
                capturedCircle.transform.DOLocalMoveY(restingLocalY, TargetCircleLiftDuration).OnComplete(() =>
                {
                    capturedCircle.isUp = false;
                    _targetCircleRestingLocalY.Remove(capturedCircle);
                });
            }
            else
            {
                circle.TryHandleDown();
            }
        }

        lsCurrentCircles.Clear();
        currentCircle = null;
        _selectedFromTargets.Clear();
        if (listC != null)
            listC.Clear();
    }

    private void MoveSelectionToEmptyCluster(Block targetBlock)
    {
        List<Block> targets = CollectNearNullBlocksSameId(targetBlock);
        if (targets.Count == 0 || lsCurrentCircles.Count == 0)
            return;

        int moveCount = Mathf.Min(lsCurrentCircles.Count, targets.Count);
        if (moveCount <= 0)
            return;
        
        bool startedFromTargets = _selectedFromTargets.Count > 0;

        HashSet<Circle> fromTargetsSnapshot = new HashSet<Circle>(_selectedFromTargets);

        List<Circle> movingCircles = new List<Circle>(moveCount);
        for (int i = 0; i < moveCount; i++)
        {
            movingCircles.Add(lsCurrentCircles[i]);
        }

        lsCurrentCircles.RemoveRange(0, moveCount);

        // Commit data immediately so player can keep tapping while tween is playing.
        for (int i = 0; i < moveCount; i++)
        {
            Circle circle = movingCircles[i];
            Block newBlock = targets[i];
            if (circle == null || newBlock == null)
                continue;

            if (_circleToTargetMap.TryGetValue(circle, out var oldTarget) && oldTarget != null && oldTarget.CurrentCircle == circle)
            {
                oldTarget.CurrentCircle = null;
                AttachCircleToLevelRoot(circle, false);
            }
            _circleToTargetMap.Remove(circle);
            _selectedFromTargets.Remove(circle);
            _targetCircleRestingLocalY.Remove(circle);

            Block oldBlock = circle.currentBlock;
            if (oldBlock != null && oldBlock.currentCircle == circle)
            {
                oldBlock.currentCircle = null;
            }

            circle.currentBlock = newBlock;
            newBlock.currentCircle = circle;
        }
        
        Sequence sequence = DOTween.Sequence();
        Sequence moveOutSequence = DOTween.Sequence();
        for (int i = 0; i < moveCount; i++)
        {
            Circle circle = movingCircles[i];
            if (circle == null)
                continue;

            if (fromTargetsSnapshot.Contains(circle))
            {
                Block dest = circle.currentBlock;
                if (dest == null)
                    continue;

                Vector3 endScale = circle.originalScale.sqrMagnitude > 1e-8f ? circle.originalScale : Vector3.one;
                float dur = CircleBoardMoveTweenDuration;
                Sequence one = DOTween.Sequence();
                one.Join(circle.transform.DOScale(endScale, dur));
                one.Join(circle.transform.DOMove(dest.transform.position, dur));
                one.OnComplete(() =>
                {
                    SpriteRenderer sr = circle.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        sr.sortingOrder = 1;
                    }

                    circle.isUp = false;
                    circle.RefreshCompletionVisual();
                    GameController.Instance.musicManager.PlayPullDiamon();
                    circle.PlayShiny();
                });
                moveOutSequence.Append(one);
            }
            else
            {
                moveOutSequence.Append(circle.MoveOut());
            }
        }
        sequence.Append(moveOutSequence);

        if (startedFromTargets)
        {
            // Đang kéo từ BlockTarget -> giữ các circle còn lại ở trạng thái chọn (không hạ xuống),
            // nhưng vẫn compact về đầu dãy để giữ thứ tự/nhóm id ổn định.
            Sequence compactSequence = ReflowTargetsGroupedById(false);
            if (compactSequence != null)
            {
                sequence.Insert(0f, compactSequence);
            }
        }

        if (lsCurrentCircles.Count == 0)
        {
            _selectedFromTargets.Clear();
            currentCircle = null;
        }
        else
        {
            currentCircle = lsCurrentCircles[0];
        }

        BeginBoardMoveAnimation();
        bool finished = false;
        System.Action finish = () =>
        {
            if (finished) return;
            finished = true;
            EndBoardMoveAnimation();
            OnBoardMoveAnimationsComplete();
        };
        sequence.OnComplete(() => finish());
        sequence.OnKill(() => finish());
    }

    /// <summary>
    /// Wrapper public cho các booster gọi sau khi tween hoàn tất: refresh visual, log progress, check win.
    /// </summary>
    public void HandleAutoMovesFinished()
    {
        OnBoardMoveAnimationsComplete();
    }

    /// <summary>
    /// Sau khi tween di chuyển circle trên board xong: log % ô đã đúng vị trí, rồi kiểm tra win.
    /// </summary>
    private void OnBoardMoveAnimationsComplete()
    {
        BlockController bc = B;
        if (bc != null)
        {
            Circle.RefreshCompletionVisualsOnLevelBlocks(bc.LevelBlocks);
        }

        LogLevelBlocksCompletionProgress();
        PlayShinyForNewlyCompletedColors();
        CheckAndDebugWin();
    }

    /// <summary>
    /// Ô được tính là hoàn thành khi có circle và circle.id == block.id.
    /// </summary>
    private void LogLevelBlocksCompletionProgress()
    {
        BlockController b = B;
        if (b == null)
            return;

        IReadOnlyList<Block> levelBlockList = b.LevelBlocks;
        if (levelBlockList == null || levelBlockList.Count == 0)
            return;

        int total = 0;
        int completed = 0;
        for (int i = 0; i < levelBlockList.Count; i++)
        {
            Block block = levelBlockList[i];
            if (block == null)
                continue;

            total++;
            if (block.currentCircle != null && block.id == block.currentCircle.id)
                completed++;
        }

        if (total == 0)
            return;

        float percent = 100f * completed / total;
        GamePlayController.Instance.playerContain.levelController.HandleOpenBlockTarget(percent);
        Debug.Log($"LevelBlocks: {completed}/{total} ô đúng ({percent:F1}%).");
    }

    /// <summary>
    /// Khi một màu vừa hoàn thành (toàn bộ block có id đó đã đúng màu), phát shiny + particle cho toàn bộ circle cùng id.
    /// Chỉ phát 1 lần cho mỗi id để tránh lặp hiệu ứng mỗi lần chạm.
    /// </summary>
    private void PlayShinyForNewlyCompletedColors()
    {
        BlockController b = B;
        if (b == null)
            return;

        IReadOnlyList<Block> levelBlockList = b.LevelBlocks;
        if (levelBlockList == null || levelBlockList.Count == 0)
            return;

        Dictionary<int, int> totalById = new Dictionary<int, int>();
        Dictionary<int, int> solvedById = new Dictionary<int, int>();

        for (int i = 0; i < levelBlockList.Count; i++)
        {
            Block block = levelBlockList[i];
            if (block == null)
                continue;

            if (!totalById.ContainsKey(block.id))
            {
                totalById[block.id] = 0;
                solvedById[block.id] = 0;
            }

            totalById[block.id]++;
            if (block.currentCircle != null && block.currentCircle.id == block.id)
            {
                solvedById[block.id]++;
            }
        }

        foreach (KeyValuePair<int, int> pair in totalById)
        {
            int id = pair.Key;
            int total = pair.Value;
            if (total <= 0)
                continue;
            if (_completedColorIdsPlayedShiny.Contains(id))
                continue;

            int solved = solvedById.TryGetValue(id, out int value) ? value : 0;
            if (solved == total)
            {
                PlayShinyForColorId(id, b);
                _completedColorIdsPlayedShiny.Add(id);
            }
        }
     
    }

    private static void PlayShinyForColorId(int id, BlockController b)
    {
        HashSet<Circle> unique = new HashSet<Circle>();

        IReadOnlyList<Block> levelBlockList = b.LevelBlocks;
        if (levelBlockList != null)
        {
            for (int i = 0; i < levelBlockList.Count; i++)
            {
                Block block = levelBlockList[i];
                if (block?.currentCircle != null && block.currentCircle.id == id)
                {
                    unique.Add(block.currentCircle);
                }
            }
        }

        if (b.lsBlockTargets != null)
        {
            for (int i = 0; i < b.lsBlockTargets.Count; i++)
            {
                BlockTarget bt = b.lsBlockTargets[i];
                if (bt?.CurrentCircle != null && bt.CurrentCircle.id == id)
                {
                    unique.Add(bt.CurrentCircle);
                }
            }
        }

        if (b.lsOpenBlockTargets != null)
        {
            for (int i = 0; i < b.lsOpenBlockTargets.Count; i++)
            {
                BlockTarget bt = b.lsOpenBlockTargets[i];
                if (bt?.CurrentCircle != null && bt.CurrentCircle.id == id)
                {
                    unique.Add(bt.CurrentCircle);
                }
            }
        }

        // PlayShiny được bắn per-circle ngay tại OnComplete của từng tween (Circle.MoveOut / Sequence trong MoveSelectionToEmptyCluster),
        // ở đây chỉ giữ lại particle celebration khi một màu vừa hoàn thành.
        foreach (Circle circle in unique)
        {
            if (circle != null)
            {
                circle.PlayParticleSystem();
            }
        }
    }

    private List<Circle> BuildGroupedCirclesById(List<Circle> circles)
    {
        List<Circle> grouped = new List<Circle>();
        if (circles == null || circles.Count == 0)
            return grouped;

        List<int> idOrder = new List<int>();
        Dictionary<int, List<Circle>> byId = new Dictionary<int, List<Circle>>();
        for (int i = 0; i < circles.Count; i++)
        {
            Circle circle = circles[i];
            if (circle == null)
                continue;

            int id = circle.id;
            if (!byId.TryGetValue(id, out var bucket))
            {
                bucket = new List<Circle>();
                byId[id] = bucket;
                idOrder.Add(id);
            }
            bucket.Add(circle);
        }

        for (int i = 0; i < idOrder.Count; i++)
        {
            int id = idOrder[i];
            if (!byId.TryGetValue(id, out var bucket))
                continue;

            grouped.AddRange(bucket);
        }

        return grouped;
    }

    private Sequence ReflowTargetsGroupedById(bool lowerRaisedCircles)
    {
        Sequence reflowSequence = DOTween.Sequence();
        BlockController bc = B;
        if (bc == null || bc.lsBlockTargets == null || bc.lsBlockTargets.Count == 0)
            return reflowSequence;

        List<BlockTarget> lsBlockTargets = bc.lsBlockTargets;

        List<Circle> occupiedCircles = new List<Circle>();
        for (int i = 0; i < lsBlockTargets.Count; i++)
        {
            BlockTarget bt = lsBlockTargets[i];
            if (bt != null && bt.CurrentCircle != null)
            {
                occupiedCircles.Add(bt.CurrentCircle);
            }
        }

        List<Circle> groupedCircles = BuildGroupedCirclesById(occupiedCircles);

        for (int i = 0; i < lsBlockTargets.Count; i++)
        {
            BlockTarget bt = lsBlockTargets[i];
            if (bt != null)
            {
                bt.CurrentCircle = null;
            }
        }

        int assignCount = Mathf.Min(groupedCircles.Count, lsBlockTargets.Count);
        List<(Circle circle, BlockTarget target, bool wasUp, bool keepRaised)> reassignPairs = new List<(Circle, BlockTarget, bool, bool)>(assignCount);
        for (int i = 0; i < assignCount; i++)
        {
            Circle circle = groupedCircles[i];
            BlockTarget target = lsBlockTargets[i];
            if (circle == null || target == null)
                continue;

            bool wasUp = circle.isUp;
            bool keepRaised = !lowerRaisedCircles && _selectedFromTargets.Contains(circle);
            circle.currentBlock = null;
            target.CurrentCircle = circle;
            _circleToTargetMap[circle] = target;
            AttachCircleToTarget(circle, target, false);
            var sr = circle.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = keepRaised ? GetCircleOrderOnTarget(target) + 1 : GetCircleOrderOnTarget(target);
            }

            circle.isUp = keepRaised;
            reassignPairs.Add((circle, target, wasUp, keepRaised));
        }

        if (lowerRaisedCircles)
        {
            const float lowerDuration = 0.12f;
            for (int i = 0; i < reassignPairs.Count; i++)
            {
                Circle circle = reassignPairs[i].circle;
                if (circle == null || !reassignPairs[i].wasUp || reassignPairs[i].keepRaised)
                    continue;

                reflowSequence.Join(circle.transform.DOMoveY(circle.transform.position.y - 0.74f, lowerDuration));
            }

            reflowSequence.AppendInterval(lowerDuration);
        }

        float reflowDur = CircleBoardMoveTweenDuration;
        for (int i = 0; i < reassignPairs.Count; i++)
        {
            Circle circle = reassignPairs[i].circle;
            BlockTarget target = reassignPairs[i].target;
            if (circle == null || target == null)
                continue;

            Vector3 targetPos = target.transform.position;
            if (reassignPairs[i].keepRaised)
            {
                targetPos.y += 0.74f;
            }
            reflowSequence.Join(circle.transform.DOScale(CircleOnBlockTargetScaleVector, reflowDur));
            reflowSequence.Join(circle.transform.DOMove(targetPos, reflowDur));
        }

        return reflowSequence;
    }

    private Sequence CompactTargetsToFrontAndLower()
    {
        return ReflowTargetsGroupedById(true);
    }

    private void HandleBlockTargetClick(BlockTarget clickedTarget)
    {
        if (clickedTarget == null)
            return;
       
       
        Debug.LogError  ("11111");
        GamePlayController.Instance.tutorial_Level_1.NextTut();
        if (lsCurrentCircles.Count > 0)
        {
            if (_selectedFromTargets.Count > 0)
            {
                if (clickedTarget.CurrentCircle == null)
                {
                    ResetSelection();
              Debug.LogError  ("22222");
                    return;
                }

                int selectedId = currentCircle != null ? currentCircle.id : lsCurrentCircles[0].id;
                int clickedId = clickedTarget.CurrentCircle.id;
                if (clickedId != selectedId)
                {
                    ResetSelection();
                    SelectFromTargetsByClicked(clickedTarget);
                        Debug.LogError  ("33333");
                    return;
                }
                Debug.LogError  ("44444");
                ResetSelection();
                return;
            }

            bool hasEmptyTarget = false;
            BlockController bc = B;
            List<BlockTarget> lsBlockTargets = bc != null ? bc.lsBlockTargets : null;
            if (lsBlockTargets != null)
            {
                for (int i = 0; i < lsBlockTargets.Count; i++)
                {
                    BlockTarget bt = lsBlockTargets[i];
                    if (bt != null && bt.CurrentCircle == null)
                    {
                        hasEmptyTarget = true;
                        break;
                    }
                }
            }
            Debug.LogError  ("55555");

            // Đang chọn từ Block nhưng thanh target đã full:
            // hạ selection hiện tại xuống và đổi sang chọn ở BlockTarget vừa bấm.
            if (!hasEmptyTarget)
            {
                ResetSelection();
                SelectFromTargetsByClicked(clickedTarget);
                Debug.LogError  ("66666");
                return;
            }

            MoveSelectionToTargets();
            Debug.LogError  ("77777");
            return;
        }
        Debug.LogError  ("88888");
        SelectFromTargetsByClicked(clickedTarget);
      
    }

    /// <summary>
    /// Chỉ nhấc các circle cùng id nối liền với BlockTarget vừa bấm (giống flood-fill trên Block), không gom hết cùng id trên toàn bộ lưới.
    /// </summary>
    private void SelectFromTargetsByClicked(BlockTarget clickedTarget)
    {
        Debug.LogError  ("99999");
        if (clickedTarget.CurrentCircle == null)
            return;
        Debug.LogError  ("101010");
        int targetId = clickedTarget.CurrentCircle.id;
        lsCurrentCircles.Clear();
        _selectedFromTargets.Clear();

        Queue<BlockTarget> queue = new Queue<BlockTarget>();
        HashSet<BlockTarget> visited = new HashSet<BlockTarget>();
        queue.Enqueue(clickedTarget);
        visited.Add(clickedTarget);

        while (queue.Count > 0)
        {
            BlockTarget bt = queue.Dequeue();
            if (bt == null || bt.CurrentCircle == null || bt.CurrentCircle.id != targetId)
            {
                continue;
            }

            Circle circle = bt.CurrentCircle;
            lsCurrentCircles.Add(circle);
            _selectedFromTargets.Add(circle);
            _circleToTargetMap[circle] = bt;

            if (!circle.isUp)
            {
                var sr = circle.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sortingOrder = GetCircleOrderOnTarget(bt) + 1;
                // Nhấc trong local-space của BlockTarget (parent), tránh lệch khi target scroll/scale.
                float restingLocalY = circle.transform.localPosition.y;
                _targetCircleRestingLocalY[circle] = restingLocalY;
                circle.transform.DOLocalMoveY(restingLocalY + TargetCircleLiftLocalDeltaY, TargetCircleLiftDuration);
                circle.isUp = true;
                Debug.LogError  ("111111");
                   GameController.Instance.musicManager.PlayClickDiamon();
            }

            BlockController bCtl = B;
            List<BlockTarget> neighbors = bCtl != null ? bCtl.GetNeighborsBlockTarget(bt) : null;
            if (neighbors == null)
            {
                continue;
            }

            for (int i = 0; i < neighbors.Count; i++)
            {
                BlockTarget next = neighbors[i];
                if (next == null || visited.Contains(next))
                {
                    continue;
                }

                visited.Add(next);
                queue.Enqueue(next);
            }
        }

        currentCircle = lsCurrentCircles.Count > 0 ? lsCurrentCircles[0] : null;
    }

    private void MoveSelectionToTargets()
    {
        if (lsCurrentCircles.Count <= 0)
            return;

        BlockController bc = B;
        if (bc == null || bc.lsBlockTargets == null)
            return;

        List<BlockTarget> lsBlockTargets = bc.lsBlockTargets;

        List<Circle> existingTargetCircles = new List<Circle>();
        for (int i = 0; i < lsBlockTargets.Count; i++)
        {
            BlockTarget bt = lsBlockTargets[i];
            if (bt != null && bt.CurrentCircle != null)
            {
                existingTargetCircles.Add(bt.CurrentCircle);
            }
        }

        int emptyCount = lsBlockTargets.Count - existingTargetCircles.Count;
        int moveCount = Mathf.Min(emptyCount, lsCurrentCircles.Count);
        if (moveCount <= 0)
            return;

        List<Circle> incomingCircles = new List<Circle>(moveCount);
        for (int i = 0; i < moveCount; i++)
        {
            Circle circle = lsCurrentCircles[i];
            if (circle != null)
            {
                incomingCircles.Add(circle);
            }
        }

        List<Circle> allCircles = new List<Circle>(existingTargetCircles.Count + incomingCircles.Count);
        allCircles.AddRange(existingTargetCircles);
        allCircles.AddRange(incomingCircles);
        List<Circle> groupedCircles = BuildGroupedCirclesById(allCircles);

        Dictionary<Circle, BlockTarget> finalTargetByCircle = new Dictionary<Circle, BlockTarget>();
        int assignCount = Mathf.Min(groupedCircles.Count, lsBlockTargets.Count);
        for (int i = 0; i < assignCount; i++)
        {
            Circle circle = groupedCircles[i];
            BlockTarget target = lsBlockTargets[i];
            if (circle == null || target == null)
                continue;
            finalTargetByCircle[circle] = target;
        }

        for (int i = 0; i < lsBlockTargets.Count; i++)
        {
            BlockTarget bt = lsBlockTargets[i];
            if (bt != null)
            {
                bt.CurrentCircle = null;
            }
        }

        Sequence sequence = DOTween.Sequence();
        Sequence shiftExistingSequence = DOTween.Sequence();
        HashSet<Circle> incomingSet = new HashSet<Circle>(incomingCircles);

        foreach (var pair in finalTargetByCircle)
        {
            Circle circle = pair.Key;
            BlockTarget target = pair.Value;
            if (circle == null || target == null)
                continue;

            if (incomingSet.Contains(circle))
                continue;

            target.CurrentCircle = circle;
            _circleToTargetMap[circle] = target;
            circle.currentBlock = null;
            AttachCircleToTarget(circle, target, false);
            float dur = CircleBoardMoveTweenDuration;
            shiftExistingSequence.Join(circle.transform.DOScale(CircleOnBlockTargetScaleVector, dur));
            shiftExistingSequence.Join(circle.transform.DOMove(target.transform.position, dur).OnComplete(delegate {
                circle.isUp = false;
                GameController.Instance.musicManager.PlayPullDiamon();
            }));
        }
        sequence.Append(shiftExistingSequence);
        sequence.AppendInterval(0.02f);

        for (int i = 0; i < moveCount; i++)
        {
            Circle circle = lsCurrentCircles[i];
            if (circle == null)
                continue;

            if (!finalTargetByCircle.TryGetValue(circle, out var target) || target == null)
                continue;

            if (circle == null || target == null)
                continue;

            if (_circleToTargetMap.TryGetValue(circle, out var oldTarget) && oldTarget != null && oldTarget.CurrentCircle == circle)
            {
                oldTarget.CurrentCircle = null;
            }
            _circleToTargetMap.Remove(circle);

            Block oldBlock = circle.currentBlock;
            if (oldBlock != null && oldBlock.currentCircle == circle)
            {
                oldBlock.currentCircle = null;
            }

            circle.currentBlock = null;
            target.CurrentCircle = circle;
            _circleToTargetMap[circle] = target;
            AttachCircleToTarget(circle, target, false);
            float dur = CircleBoardMoveTweenDuration;
            Sequence incoming = DOTween.Sequence();
            incoming.Join(circle.transform.DOScale(CircleOnBlockTargetScaleVector, dur));
            incoming.Join(circle.transform.DOMove(target.transform.position, dur).OnComplete(delegate {
                  circle.isUp = false;
                GameController.Instance.musicManager.PlayPullDiamon();
            }));
            sequence.Append(incoming);
        }

        lsCurrentCircles.RemoveRange(0, moveCount);
        if (lsCurrentCircles.Count == 0)
        {
            _selectedFromTargets.Clear();
            currentCircle = null;
        }
        else
        {
            currentCircle = lsCurrentCircles[0];
        }

        BeginBoardMoveAnimation();
        bool finishedTargets = false;
        System.Action finishTargets = () =>
        {
            if (finishedTargets) return;
            finishedTargets = true;
            EndBoardMoveAnimation();
            LogLevelBlocksCompletionProgress();
        };
        sequence.OnComplete(() => finishTargets());
        sequence.OnKill(() => finishTargets());
    }

    private void CheckAndDebugWin()
    {
        if (_hasLoggedWin)
            return;

        BlockController b = B;
        if (b == null)
            return;

        IReadOnlyList<Block> levelBlockList = b.LevelBlocks;
        if (levelBlockList == null || levelBlockList.Count == 0)
            return;

        for (int i = 0; i < levelBlockList.Count; i++)
        {
            Block block = levelBlockList[i];
            if (block == null || block.currentCircle == null)
                return;

            if (block.id != block.currentCircle.id)
                return;
        }

        _hasLoggedWin = true;
        // for (int i = 0; i < levelBlockList.Count; i++)
        // {
        //     Block block = levelBlockList[i];
        //     if (block != null && block.currentCircle != null)
        //         block.currentCircle.PlayShiny();
        // }
       
        GamePlayController.Instance.tutorial_Level_1.NextTut();
        panelTemp.gameObject.SetActive(false);
    
             StartCoroutine(ShowPopupWin());
            
        
        
       
        Debug.Log("WIN");
    }

   

    IEnumerator ShowPopupWin()
    {
         yield return new WaitForSeconds(0.5f);
          for (int i = 0; i < GamePlayController.Instance.playerContain.blockController.LevelBlocks.Count; i++)
        {
            GamePlayController.Instance.playerContain.blockController.LevelBlocks[i].currentCircle.PlayShiny();
        }
       yield return new WaitForSeconds(1f);
        foreach(var Block in GamePlayController.Instance.playerContain.blockController.LevelBlocks)
        {
             Block.currentCircle.PlayParticleSystem();
        }
         yield return new WaitForSeconds(0.5f);
         GameController.Instance.musicManager.PlayConfesti();
         vfxConfesty.gameObject.SetActive(true);
          vfxConfesty.Play();
      yield return new WaitForSeconds(2.5f);
        Winbox.Setup().Show();   
    }
    

 public void Test()
    {
           StartCoroutine(ShowPopupWin());
            vfxConfesty.gameObject.SetActive(true);
          vfxConfesty.Play();
    }
  
}
