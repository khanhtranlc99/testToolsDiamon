using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
public class BoosterClean : MonoBehaviour
{
     public Button PlusMoves_Btn;
    public Text tvNum;
    public GameObject objNum;
    public GameObject parentTvCoin;
    public GameObject lockIcon; 
    public bool wasUseTNT_Booster;

    public GameObject vfxMoveBooster;
    public Transform canvas;
    public Transform target;


    public int level_unlock;
    public Text tv_level_unlock;

    PlayerContain playerContain;
    public SpriteRenderer spriteRenderer;

    public bool isClean
    {
        get
        {
            bool isClean = true;

            for(int i = 0; i < playerContain.blockController.lsBlockTargets.Count; i++)
            {
                BlockTarget blockTarget = playerContain.blockController.lsBlockTargets[i];
                if(blockTarget != null && blockTarget.CurrentCircle != null)
                {
                    isClean = false;
                }
            }
            return isClean;
        }
    }

    public void Init(PlayerContain param)
    {
        playerContain = param;
       tv_level_unlock.text = "Level " + level_unlock.ToString();
        wasUseTNT_Booster = false;
        if (UseProfile.CurrentLevel >= level_unlock)//9
        {

            //unLockIcon.gameObject.SetActive(true);
            lockIcon.gameObject.SetActive(false);
            HandleUnlock();


        }
        else
        {
            //unLockIcon.gameObject.SetActive(false);
            lockIcon.gameObject.SetActive(true);
            objNum.SetActive(false);
            HandleLock();

        }


        void HandleUnlock()
        {
            PlusMoves_Btn.onClick.AddListener(HandleClean_Booster);
            if (UseProfile.Clean_Booster > 0)
            {
                objNum.SetActive(true);
                tvNum.text = UseProfile.Clean_Booster.ToString();
                parentTvCoin.SetActive(false);
            }
            else
            {
                objNum.SetActive(false);
                tvNum.gameObject.SetActive(false);
                parentTvCoin.SetActive(true);
            }
            EventDispatcher.EventDispatcher.Instance.RegisterListener(EventID.CHANGE_CLEAN_BOOSTER, ChangeText);
        }
        void HandleLock()
        {


            PlusMoves_Btn.onClick.AddListener(HandleLockBtn);
        }
    }

    public void HandleLockBtn()
    {
        GameController.Instance.musicManager.PlayClickSound();
        GameController.Instance.moneyEffectController.SpawnEffectText_FlyUp
                              (
                              PlusMoves_Btn.transform.position,
                              "Unlock at level " + level_unlock.ToString(),
                              Color.white,
                              isSpawnItemPlayer: true
                              );
    }





    public void HandleClean_Booster()
    {

         
        //GameController.Instance.musicManager.PlayClickSound();
        if (UseProfile.Clean_Booster >= 1)
        {
             
           if(isClean)
           {
            HandleNoti();
          
           }
           else
           {
               UseProfile.Clean_Booster -= 1;
             var temp = SimplePool2.Spawn(vfxMoveBooster);
             temp.transform.SetParent(canvas);
             temp.transform.position = PlusMoves_Btn.transform.position;
             temp.transform.localScale = Vector3.zero;
             temp.transform.DOScale(1, 0.5f).SetEase(Ease.OutBack).OnComplete(() => {
       
         
             temp.transform.DOMove(target.position, 0.35f).SetEase(Ease.InOutBack).OnComplete(() => {
                HandleLogicClean();
                SimplePool2.Despawn(temp.gameObject);
             });
             });
           }

         
        }
        else
        {
          GameController.Instance.admobAds.ShowVideoReward(
                actionReward: () =>
                {


                  UseProfile.Clean_Booster += 3;
                   List<GiftRewardShow> giftRewardShows = new List<GiftRewardShow>();
                             giftRewardShows.Add(new GiftRewardShow() { amount = 3, type = GiftType.Clean_Booster });
                             PopupRewardBase.Setup(false).Show(giftRewardShows, delegate { });

                },
                actionNotLoadedVideo: () =>
                {
                 
                    GameController.Instance.moneyEffectController.SpawnEffectText_FlyUp_UI
                     (
                        PlusMoves_Btn.transform
                        ,
                     PlusMoves_Btn.transform.position,
                     "No video",
                     Color.white,
                     isSpawnItemPlayer: true
                     );
                },
                actionClose: null,
                ActionWatchVideo.Clean_Booster,
                UseProfile.CurrentLevel.ToString());
        }

    }

    public void HandleNoti()
    {
      spriteRenderer.DOColor(Color.yellow, 0.25f).OnComplete(() => {  
        spriteRenderer.DOColor(Color.white, 0.25f).OnComplete(() => {
           spriteRenderer.DOColor(Color.yellow, 0.25f).OnComplete(() => {  
        spriteRenderer.DOColor(Color.white, 0.25f).OnComplete(() => {
         


        });
      });


        });
      });
        GameController.Instance.moneyEffectController.SpawnEffectText_FlyUp
                     (
                     
                     PlusMoves_Btn.transform.position,
                     "All shelves are clean",
                     Color.white,
                     isSpawnItemPlayer: false
                     );
    }

    private void HandleLogicClean()
    {
        if (playerContain == null || playerContain.blockController == null)
            return;
        List<BlockTarget> lsTargets = playerContain.blockController.lsBlockTargets;
        List<Block> levelBlocks = playerContain.blockController.levelBlocks;
        if (lsTargets == null || levelBlocks == null)
            return;
        StartCoroutine(CleanBoosterRoutine());
    }

    private IEnumerator CleanBoosterRoutine()
    {
        List<BlockTarget> lsTargets = playerContain.blockController.lsBlockTargets;
        List<Block> levelBlocks = playerContain.blockController.levelBlocks;
        const float moveDuration = 0.15f;

        // A: toàn bộ circle đang nằm trên thanh target.
        List<(BlockTarget bt, Circle circle)> snapshot = new List<(BlockTarget, Circle)>();
        for (int i = 0; i < lsTargets.Count; i++)
        {
            BlockTarget bt = lsTargets[i];
            if (bt != null && bt.CurrentCircle != null)
                snapshot.Add((bt, bt.CurrentCircle));
        }

        if (snapshot.Count == 0)
            yield break;

        // B: block có id nằm trong A và hiện chưa solved.
        HashSet<int> idsInTargets = new HashSet<int>();
        for (int i = 0; i < snapshot.Count; i++)
        {
            Circle c = snapshot[i].circle;
            if (c != null)
                idsInTargets.Add(c.id);
        }

        List<Block> candidateBlocks = new List<Block>();
        for (int i = 0; i < levelBlocks.Count; i++)
        {
            Block b = levelBlocks[i];
            if (b == null || !idsInTargets.Contains(b.id))
                continue;
            if (b.currentCircle == null || b.currentCircle.id != b.id)
                candidateBlocks.Add(b);
        }

        // Nếu B thiếu chỗ thì nới ra thêm block cùng id để đảm bảo "bấm là dọn sạch target".
        if (candidateBlocks.Count < snapshot.Count)
        {
            for (int i = 0; i < levelBlocks.Count; i++)
            {
                Block b = levelBlocks[i];
                if (b == null || !idsInTargets.Contains(b.id) || candidateBlocks.Contains(b))
                    continue;
                candidateBlocks.Add(b);
                if (candidateBlocks.Count >= snapshot.Count)
                    break;
            }
        }

        if (candidateBlocks.Count == 0)
            yield break;

        HashSet<Block> reservedDestBlocks = new HashSet<Block>();
        Sequence allMovesSeq = DOTween.Sequence();
        bool hasAnyMove = false;
        for (int s = 0; s < snapshot.Count; s++)
        {
            BlockTarget bt = snapshot[s].bt;
            Circle circle = snapshot[s].circle;
            if (bt == null || circle == null)
                continue;
            if (bt.CurrentCircle != circle)
                continue;

            int needId = circle.id;
            if (!FindFirstBlockBySameId(candidateBlocks, needId, reservedDestBlocks, out Block dest) &&
                !FindFirstAnyBlock(candidateBlocks, reservedDestBlocks, out dest))
                continue;

            reservedDestBlocks.Add(dest);

            if (dest.currentCircle == null)
            {
                bt.CurrentCircle = null; // Bắt buộc dọn target.
                ClearCircleFromOldBlock(circle);
                circle.currentBlock = dest;
                dest.currentCircle = circle;
                circle.isUp = false;
                ApplySortCircle(circle);
                AttachCircleToLevelRoot(circle); // detach khỏi BlockTarget parent, giữ world position.

                Vector3 endScale = circle.originalScale.sqrMagnitude > 1e-8f ? circle.originalScale : Vector3.one;
                allMovesSeq.Join(circle.transform.DOScale(endScale, moveDuration));
                allMovesSeq.Join(circle.transform.DOMove(dest.transform.position, moveDuration));
                hasAnyMove = true;
                continue;
            }

            Circle displaced = dest.currentCircle;
            if (displaced == null)
                continue;

            // Cần có chỗ đẩy an toàn cho displaced trước khi commit.
            if (!FindFirstAnyEmptyBlock(levelBlocks, out Block pushDest, dest))
            {
                continue;
            }

            bt.CurrentCircle = null; // Chỉ clear target khi chắc chắn có thể xử lý xong.
            ClearCircleFromOldBlock(circle);

            circle.currentBlock = dest;
            dest.currentCircle = circle;
            circle.isUp = false;
            ApplySortCircle(circle);
            AttachCircleToLevelRoot(circle); // detach khỏi BlockTarget parent, giữ world position.

            pushDest.currentCircle = displaced;
            displaced.currentBlock = pushDest;
            displaced.isUp = false;
            ApplySortCircle(displaced);

            Vector3 endScaleFromTarget = circle.originalScale.sqrMagnitude > 1e-8f ? circle.originalScale : Vector3.one;
            allMovesSeq.Join(circle.transform.DOScale(endScaleFromTarget, moveDuration));
            allMovesSeq.Join(circle.transform.DOMove(dest.transform.position, moveDuration));
            allMovesSeq.Join(displaced.transform.DOMove(pushDest.transform.position, moveDuration));
            hasAnyMove = true;
        }

        if (!hasAnyMove)
        {
            yield break;
        }

        yield return allMovesSeq.WaitForCompletion(true);

        for (int i = 0; i < levelBlocks.Count; i++)
        {
            Block b = levelBlocks[i];
            if (b?.currentCircle != null)
            {
                b.currentCircle.RefreshCompletionVisual();
            }
        }

        // Cùng hành vi với BoosterMagnet: báo InputController để chạy refresh + log progress + check win.
        if (playerContain != null && playerContain.inputController != null)
        {
            playerContain.inputController.HandleAutoMovesFinished();
        }
    }

    private static bool FindFirstBlockBySameId(List<Block> levelBlocks, int needId, HashSet<Block> reservedDestBlocks, out Block dest)
    {
        dest = null;
        for (int i = 0; i < levelBlocks.Count; i++)
        {
            Block b = levelBlocks[i];
            if (b == null || b.id != needId || reservedDestBlocks.Contains(b))
                continue;
            dest = b;
            return true;
        }
        return false;
    }

    private static bool FindFirstAnyBlock(List<Block> levelBlocks, HashSet<Block> reservedDestBlocks, out Block dest, Block exclude = null)
    {
        dest = null;
        for (int i = 0; i < levelBlocks.Count; i++)
        {
            Block b = levelBlocks[i];
            if (b == null || b == exclude)
                continue;
            if (reservedDestBlocks != null && reservedDestBlocks.Contains(b))
                continue;
            dest = b;
            return true;
        }
        return false;
    }

    private static bool FindFirstAnyEmptyBlock(List<Block> levelBlocks, out Block dest, Block exclude = null)
    {
        dest = null;
        if (levelBlocks == null)
            return false;

        for (int i = 0; i < levelBlocks.Count; i++)
        {
            Block b = levelBlocks[i];
            if (b == null || b == exclude)
                continue;
            if (b.currentCircle != null)
                continue;

            dest = b;
            return true;
        }

        return false;
    }

    private static void ClearCircleFromOldBlock(Circle circle)
    {
        if (circle == null)
            return;

        Block oldBlock = circle.currentBlock;
        if (oldBlock != null && oldBlock.currentCircle == circle)
            oldBlock.currentCircle = null;
    }

    private static void ApplySortCircle(Circle circle)
    {
        if (circle == null)
            return;

        var sr = circle.GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.sortingOrder = 1;
    }

    /// <summary>
    /// Đưa circle ra khỏi parent BlockTarget, gắn về <c>levelRoot</c> để scale board không bị ảnh hưởng bởi parent.
    /// Giữ world position để không bị nhảy vị trí trước khi tween.
    /// </summary>
    private void AttachCircleToLevelRoot(Circle circle)
    {
        if (circle == null)
            return;

        circle.transform.DOKill(false);

        Transform root = playerContain != null && playerContain.levelController != null
            ? playerContain.levelController.levelRoot
            : null;
        if (root != null)
        {
            circle.transform.SetParent(root, true);
        }
    }


    public void ChangeText(object param)
    {
        tvNum.text = UseProfile.Clean_Booster.ToString();
        if (UseProfile.Clean_Booster > 0)
        {
            objNum.SetActive(true);
            tvNum.gameObject.SetActive(true);
            tvNum.text = UseProfile.Clean_Booster.ToString();
            parentTvCoin.SetActive(false);
        }
        else
        {
            objNum.SetActive(false);
            tvNum.gameObject.SetActive(false);
            parentTvCoin.SetActive(true);
        }
    }
    public void OnDestroy()
    {
        EventDispatcher.EventDispatcher.Instance.RemoveListener(EventID.CHANGE_CLEAN_BOOSTER, ChangeText);
    }
}
