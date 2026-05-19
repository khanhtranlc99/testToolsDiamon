using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
public class BoosterStar : MonoBehaviour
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

    public FX_Booster_Star fxBoosterStar;

    public FX_Booster_Star currentFXBoosterStar;


    
    public void Init(PlayerContain param)
    {
        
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
            PlusMoves_Btn.onClick.AddListener(HandleStar_Booster);
            if (UseProfile.Star_Booster > 0)
            {
                objNum.SetActive(true);
                tvNum.text = UseProfile.Star_Booster.ToString();
                parentTvCoin.SetActive(false);
            }
            else
            {
                objNum.SetActive(false);
                tvNum.gameObject.SetActive(false);
                parentTvCoin.SetActive(true);
            }
            EventDispatcher.EventDispatcher.Instance.RegisterListener(EventID.CHANGE_STAR_BOOSTER, ChangeText);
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





    public void HandleStar_Booster()
    {
        //GameController.Instance.musicManager.PlayClickSound();
        if (UseProfile.Star_Booster >= 1)
        {
             if(currentFXBoosterStar != null)
             {
                SimplePool2.Despawn(currentFXBoosterStar.gameObject);    
                currentFXBoosterStar = null;
                GamePlayController.Instance.playerContain.inputController.isOn = true;
             }
             else 
             {
                PlusMoves_Btn.interactable = false;
             GamePlayController.Instance.playerContain.inputController.isOn = false;
             var temp = SimplePool2.Spawn(vfxMoveBooster);
             temp.transform.SetParent(canvas);
             temp.transform.position = PlusMoves_Btn.transform.position;
             temp.transform.localScale = Vector3.zero;
             temp.transform.DOScale(1, 0.5f).SetEase(Ease.OutBack).OnComplete(() => {  
             temp.transform.DOMove(target.position, 1f).OnComplete(() => {
                HandleLogicStar();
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


                  UseProfile.Star_Booster += 3;
                   List<GiftRewardShow> giftRewardShows = new List<GiftRewardShow>();
                             giftRewardShows.Add(new GiftRewardShow() { amount = 3, type = GiftType.Star_Booster });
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
                ActionWatchVideo.Star_Booster,
                UseProfile.CurrentLevel.ToString());
        }

    }

    private void HandleLogicStar()
    {  
        PlusMoves_Btn.interactable = true;
      foreach(var block in GamePlayController.Instance.playerContain.blockController.levelBlocks)
      {
          if(block.currentCircle != null)
          {
            block.currentCircle.TryHandleDown();
          }
      }
     
      currentFXBoosterStar = SimplePool2.Spawn(fxBoosterStar.gameObject).GetComponent<FX_Booster_Star>();
      currentFXBoosterStar.transform.position = target.position;
      

    }

    public void HandleLogicStarComplete()
    {
        GamePlayController.Instance.playerContain.inputController.isOn = true;
        currentFXBoosterStar = null;
       
    }


    

    public void ChangeText(object param)
    {
                tvNum.text = UseProfile.Star_Booster.ToString();
        if (UseProfile.Star_Booster > 0)
        {
            objNum.SetActive(true);
            tvNum.gameObject.SetActive(true);
            tvNum.text = UseProfile.Star_Booster.ToString();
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
        EventDispatcher.EventDispatcher.Instance.RemoveListener(EventID.CHANGE_STAR_BOOSTER, ChangeText);
    }
}
