using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
public class BoosterMagnet : MonoBehaviour
{
    public Button PlusMoves_Btn;
    public Text tvNum;
    public GameObject objNum;
    public GameObject parentTvCoin;
    public GameObject lockIcon; 
    public bool wasUseMagnet_Booster;

    public GameObject vfxMoveBooster;
    public Transform canvas;
    public Transform target;
    public int level_unlock;
    public Text tv_level_unlock;

    PlayerContain playerContain;

    /// <summary>
    /// True khi đang có ít nhất 1 cặp swap khả thi (mutual swap hoặc tìm được donor).
    /// False trong các trường hợp: không có ô sai vị trí (mọi block đều đúng / trống),
    /// chỉ có duy nhất 1 ô sai mà không có ô khác chứa circle phù hợp để swap, v.v.
    /// </summary>
    public bool isCanUseMagnet
    {
        get
        {
            if (playerContain == null || playerContain.blockController == null)
                return false;

            List<Block> blocks = playerContain.blockController.levelBlocks;
            if (blocks == null || blocks.Count == 0)
                return false;

            List<Block> wrongBlocks = new List<Block>();
            for (int i = 0; i < blocks.Count; i++)
            {
                Block b = blocks[i];
                if (b == null || b.currentCircle == null)
                    continue;
                if (b.id != b.currentCircle.id)
                    wrongBlocks.Add(b);
            }

            if (wrongBlocks.Count == 0)
                return false;

            HashSet<Block> used = new HashSet<Block>();

            // Pass 1: mutual swap (a ↔ partner solve cả hai cùng lúc).
            for (int i = 0; i < wrongBlocks.Count; i++)
            {
                Block a = wrongBlocks[i];
                if (used.Contains(a) || a.currentCircle == null)
                    continue;
                if (FindMutualSwapPartner(wrongBlocks, a, used) != null)
                    return true;
            }

            // Pass 2: donor (block khác đang giữ circle cần cho a, và bản thân donor cũng sai vị trí).
            for (int i = 0; i < wrongBlocks.Count; i++)
            {
                Block a = wrongBlocks[i];
                if (used.Contains(a))
                    continue;
                int needColorId = a.id;
                if (FindDonorBlock(blocks, a, needColorId, used) != null)
                    return true;
            }

            return false;
        }
    }

    
    public void Init(PlayerContain param)
    {
        playerContain = param;
        tv_level_unlock.text = "Level " + level_unlock.ToString();
        wasUseMagnet_Booster = false;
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
            PlusMoves_Btn.onClick.AddListener(HandleMagnet_Booster);
            if (UseProfile.Magnet_Booster > 0)
            {
                objNum.SetActive(true);
                tvNum.text = UseProfile.Magnet_Booster.ToString();
                parentTvCoin.SetActive(false);
            }
            else
            {
                objNum.SetActive(false);
                tvNum.gameObject.SetActive(false);
                parentTvCoin.SetActive(true);
            }
            EventDispatcher.EventDispatcher.Instance.RegisterListener(EventID.CHANGE_MAGNET_BOOSTER, ChangeText);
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





    public void HandleMagnet_Booster()
    {
        //GameController.Instance.musicManager.PlayClickSound();
        if (UseProfile.Magnet_Booster >= 1)
        {
           
          if (!isCanUseMagnet)
          {
            return;
          }
            UseProfile.Magnet_Booster -= 1;
             var temp = SimplePool2.Spawn(vfxMoveBooster);
             temp.transform.SetParent(canvas);
             
              temp.transform.position = PlusMoves_Btn.transform.position;
              temp.transform.localScale = Vector3.zero;
              temp.transform.DOScale(1, 0.5f).SetEase(Ease.OutBack).OnComplete(() => {
       
         
             temp.transform.DOMove(target.position, 0.35f).SetEase(Ease.InOutBack).OnComplete(() => {
                HandleLogicMagnet();
                SimplePool2.Despawn(temp.gameObject);
             });
             });
            
         
        }
        else
        {
          GameController.Instance.admobAds.ShowVideoReward(
                actionReward: () =>
                {


                  UseProfile.Magnet_Booster += 3;
                   List<GiftRewardShow> giftRewardShows = new List<GiftRewardShow>();
                             giftRewardShows.Add(new GiftRewardShow() { amount = 3, type = GiftType.Magnet_Booster });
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
                ActionWatchVideo.Magnet_Booster,
                UseProfile.CurrentLevel.ToString());
        }

    }

    private void HandleLogicMagnet()
    {
        if (playerContain == null || playerContain.blockController == null)
            return;

        List<Block> blocks = playerContain.blockController.levelBlocks;
        if (blocks == null || blocks.Count == 0)
            return;

        const int maxPairs = 10;
        const float moveDuration = 0.25f;

        List<Block> wrongBlocks = new List<Block>();
        for (int i = 0; i < blocks.Count; i++)
        {
            Block b = blocks[i];
            if (b == null || b.currentCircle == null)
                continue;
            if (b.id != b.currentCircle.id)
                wrongBlocks.Add(b);
        }

        List<(Block a, Block b)> pairs = new List<(Block, Block)>();
        HashSet<Block> used = new HashSet<Block>();

        // Pass 1 — ưu tiên: cặp tráo chỗ tuyệt đối (a giữ circle của b, b giữ circle của a) → swap là solved cả hai.
        for (int i = 0; i < wrongBlocks.Count && pairs.Count < maxPairs; i++)
        {
            Block a = wrongBlocks[i];
            if (used.Contains(a) || a.currentCircle == null)
                continue;

            Block partner = FindMutualSwapPartner(wrongBlocks, a, used);
            if (partner == null)
                continue;

            pairs.Add((a, partner));
            used.Add(a);
            used.Add(partner);
        }

        // Pass 2 — random donor cho phần còn lại (giữ hành vi cũ).
        ShuffleBlocks(wrongBlocks);
        for (int i = 0; i < wrongBlocks.Count && pairs.Count < maxPairs; i++)
        {
            Block a = wrongBlocks[i];
            if (used.Contains(a))
                continue;

            int needColorId = a.id;
            Block donor = FindDonorBlock(blocks, a, needColorId, used);
            if (donor == null)
                continue;

            pairs.Add((a, donor));
            used.Add(a);
            used.Add(donor);
        }

        if (pairs.Count == 0)
            return;

        Sequence seq = DOTween.Sequence();
        for (int i = 0; i < pairs.Count; i++)
        {
            Block blockA = pairs[i].a;
            Block blockB = pairs[i].b;
            Circle ca = blockA.currentCircle;
            Circle cb = blockB.currentCircle;
            if (ca == null || cb == null)
                continue;

            ca.isUp = false;
            cb.isUp = false;

            blockA.currentCircle = cb;
            blockB.currentCircle = ca;
            ca.currentBlock = blockB;
            cb.currentBlock = blockA;

            var srCa = ca.GetComponent<SpriteRenderer>();
            var srCb = cb.GetComponent<SpriteRenderer>();
            if (srCa != null) srCa.sortingOrder = 1;
            if (srCb != null) srCb.sortingOrder = 1;

            Vector3 posA = blockA.transform.position;
            Vector3 posB = blockB.transform.position;
            // ca gán vào block B → về đúng ô B; cb gán vào block A → về đúng ô A
            seq.Join(ca.transform.DOMove(posB, moveDuration));
            seq.Join(cb.transform.DOMove(posA, moveDuration));
        }

        seq.OnComplete(() =>
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                Block b = blocks[i];
                if (b?.currentCircle != null)
                {
                    b.currentCircle.RefreshCompletionVisual();
                }
            }

            if (playerContain != null && playerContain.inputController != null)
            {
                playerContain.inputController.HandleAutoMovesFinished();
            }
        });
        seq.Play();
    }

    /// <summary>Tìm block partner sao cho swap a↔partner giải đúng cả hai (cb.id == a.id && ca.id == partner.id).</summary>
    private static Block FindMutualSwapPartner(List<Block> wrongBlocks, Block a, HashSet<Block> used)
    {
        Circle ca = a.currentCircle;
        if (ca == null)
            return null;

        for (int j = 0; j < wrongBlocks.Count; j++)
        {
            Block b = wrongBlocks[j];
            if (b == null || b == a || used.Contains(b))
                continue;
            Circle cb = b.currentCircle;
            if (cb == null)
                continue;
            if (cb.id == a.id && ca.id == b.id)
                return b;
        }

        return null;
    }

    /// <summary>Ô có circle đúng màu cần cho A (id == A.id), không dùng ô đã hoàn thành làm nguồn.</summary>
    private static Block FindDonorBlock(List<Block> all, Block a, int needCircleId, HashSet<Block> used)
    {
        List<Block> candidates = new List<Block>();
        for (int i = 0; i < all.Count; i++)
        {
            Block b = all[i];
            if (b == null || b == a || used.Contains(b))
                continue;
            if (b.currentCircle == null)
                continue;
            if (b.currentCircle.id != needCircleId)
                continue;
            if (b.id == b.currentCircle.id)
                continue;
            candidates.Add(b);
        }

        if (candidates.Count == 0)
            return null;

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


    

    public void ChangeText(object param)
    {
        tvNum.text = UseProfile.Magnet_Booster.ToString();
        if (UseProfile.Magnet_Booster > 0)
        {
            objNum.SetActive(true);
            tvNum.gameObject.SetActive(true);
            tvNum.text = UseProfile.Magnet_Booster.ToString();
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
        EventDispatcher.EventDispatcher.Instance.RemoveListener(EventID.CHANGE_MAGNET_BOOSTER, ChangeText);
    }
}
