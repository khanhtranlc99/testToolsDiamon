using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine.SceneManagement;
using UnityEngine.SocialPlatforms.Impl;

public class Winbox : BaseBox
{
    public static Winbox _instance;
    public static Winbox Setup()
    {
        if (_instance == null)
        {
            _instance = Instantiate(Resources.Load<Winbox>(PathPrefabs.WIN_BOX));
            _instance.Init();
        }
        _instance.InitState();
        return _instance;
    }

    public Button nextButton;
    public Image title;
 
    public void Init()
    {
        nextButton.onClick.AddListener(delegate { HandleNext();    });
  
    }   
    public void InitState()
    {
        GamePlayController.Instance.playerContain.blockController.SpawnCameraWin();
         UseProfile.CurrentLevel += 1;
        GameController.Instance.musicManager.PlayWinSound();
         nextButton.gameObject.SetActive(false);
         title.gameObject.SetActive(false);
          title.gameObject.transform.localScale = Vector3.zero;
        nextButton.gameObject.transform.localScale = Vector3.zero;
          nextButton.gameObject.SetActive(true);
         title.gameObject.SetActive(true);
          title.gameObject.transform.DOScale(1, 3).SetEase(Ease.OutBack).OnComplete(delegate {
                 nextButton.gameObject.transform.DOScale(1, 1.5f).SetEase(Ease.OutBack) ;
          });
      



     
    }    
    private void HandleNext()
    {
        GameController.Instance.musicManager.PlayClickSound();
 
     
        
        GameController.Instance.admobAds.ShowInterstitial(false, actionIniterClose: () => { Next(); }, actionWatchLog: "InterWinBox");
        void Next()
        {
        
            Close();
            Initiate.Fade(SceneName.GAME_PLAY, Color.black, 2f);

        }
    }
   
    private void OnDestroy()
    {
        nextButton.gameObject.transform.DOKill();
        title.gameObject.transform.DOKill();
    }
}
