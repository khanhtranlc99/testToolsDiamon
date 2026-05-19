using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using MoreMountains.NiceVibrations;
public class SettingBox : BaseBox
{
    #region instance
    public static SettingBox instance;
    public static SettingBox Setup(bool isOffButton, bool isSaveBox = false, Action actionOpenBoxSave = null)
    {
        if (instance == null)
        {
            instance = Instantiate(Resources.Load<SettingBox>(PathPrefabs.SETTING_BOX));
            instance.Init();
        }

        instance.InitState(isOffButton);
        return instance;
    }
    #endregion
    #region Var

    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnHome;
 
  

    [SerializeField] private Button btnVibration;
    [SerializeField] private Button btnMusic;
    [SerializeField] private Button btnSound;

    public RectTransform objMusic;
    public RectTransform objVibra;
    public RectTransform objSound;
    public Image imgMusic;
    public Image imgVibration;
    public Image imgSound;

   
    public Sprite spriteOn;
    public Sprite spriteOff;

    public Image imgVibrationToggle;
    public Image imgMusicToggle;
    public Image imgSoundToggle;
 
  
    public Button btnRestart;

    public bool isGameplay;

    public Vector3 postOn = new Vector3(90, -36, 0);
    public Vector3 postOff = new Vector3(35, -36, 0);

    #endregion
    private void Init()
    {
        btnClose.onClick.AddListener(delegate { OnClickButtonClose(); }); 
        btnVibration.onClick.AddListener(delegate { OnClickBtnVibration(); });
        btnMusic.onClick.AddListener(delegate { OnClickBtnMusic(); });
        btnSound.onClick.AddListener(delegate { OnClickBtnSound(); });
        
  
  
        btnRestart.onClick.AddListener(delegate { HandleBtnRestart(); });
        btnHome.onClick.AddListener(delegate { HandleBtnHome11(); });
        btnClose.onClick.AddListener(delegate { Close(); });
    }
    private void HandleBtnRestart()
    {
       GamePlayController.Instance.playerContain.levelController.ClearData(); 



        GameController.Instance.musicManager.PlayClickSound();
        var name = SceneName.GAME_PLAY;
        Initiate.Fade(name, Color.black, 2f);



    }
    private void HandleBtnHome11()
    {
        GameController.Instance.musicManager.PlayClickSound();
        var name = SceneName.HOME_SCENE;
        Initiate.Fade(name, Color.black, 2f);
        GamePlayController.Instance.playerContain.levelController.SaveData();    
    }
    private void InitState(bool param)
    {
        isGameplay = param;
        if(isGameplay)
        {
            btnHome.gameObject.SetActive(false);
            btnRestart.gameObject.SetActive(false);

        }
        else
        {
            btnHome.gameObject.SetActive(true);
            btnRestart.gameObject.SetActive(true);
            GamePlayController.Instance.playerContain.inputController.isOn = false;
            if( GamePlayController.Instance.playerContain.boosterStar.currentFXBoosterStar != null)
            {
                GamePlayController.Instance.playerContain.boosterStar.currentFXBoosterStar.gameObject.SetActive(false);
            }
        }
    
        SetUpBtn();
     //   GameController.Instance.admobAds.HandleShowMerec();
       
    }

    
    private void SetUpBtn()
    {
        if (GameController.Instance.useProfile.OnVibration)
        {
           // imgVibration.sprite = spriteOn;
            objVibra.anchoredPosition = postOn;
            imgVibrationToggle.sprite = spriteOn;
        }
        else
        {
           // imgVibration.sprite = spriteOff;
            objVibra.anchoredPosition = postOff;
            imgVibrationToggle.sprite = spriteOff;
        }

        if (GameController.Instance.useProfile.OnMusic)
        {
          //  imgMusic.sprite = spriteOn;
            objMusic.anchoredPosition = postOn;
            imgMusicToggle.sprite = spriteOn;
        }
        else
        {
          //  imgMusic.sprite = spriteOff;
            objMusic.anchoredPosition = postOff;
            imgMusicToggle.sprite = spriteOff;
        }

        if (GameController.Instance.useProfile.OnSound)
        {
            objSound.anchoredPosition = postOn;
          //  imgSound.sprite = spriteOn;
            imgSoundToggle.sprite = spriteOn;
        }
        else
        {
            objSound.anchoredPosition = postOff;
           // imgSound.sprite = spriteOff;
            imgSoundToggle.sprite = spriteOff;
        }
      
    }

  
    private void OnClickBtnVibration()
    {
          MMVibrationManager.Haptic(HapticTypes.HeavyImpact    );
        GameController.Instance.musicManager.PlayClickSound();
        if (GameController.Instance.useProfile.OnVibration)
        {
            GameController.Instance.useProfile.OnVibration = false;
        }
        else
        {
            GameController.Instance.useProfile.OnVibration = true;
        }
        SetUpBtn();
    }

    private void OnClickBtnMusic()
    {
          MMVibrationManager.Haptic(HapticTypes.HeavyImpact    );
        GameController.Instance.musicManager.PlayClickSound();
        if (GameController.Instance.useProfile.OnMusic)
        {
            GameController.Instance.useProfile.OnMusic = false;
        }
        else
        {
            GameController.Instance.useProfile.OnMusic = true;
        }
        SetUpBtn();
    }
    private void OnClickBtnSound()
    {
          MMVibrationManager.Haptic(HapticTypes.HeavyImpact    );
        GameController.Instance.musicManager.PlayClickSound();
        if (GameController.Instance.useProfile.OnSound)
        {
            GameController.Instance.useProfile.OnSound = false;
        }
        else
        {
            GameController.Instance.useProfile.OnSound = true;
        }
        SetUpBtn();
    }


    private void OnClickButtonClose()
    {
        if(!isGameplay)
        {
         
            if( GamePlayController.Instance.playerContain.boosterStar.currentFXBoosterStar != null)
            {
                GamePlayController.Instance.playerContain.boosterStar.currentFXBoosterStar.gameObject.SetActive(true);
            }
            else
            {
                GamePlayController.Instance.playerContain.inputController.isOn = true;
            }
           
        }
        else
        {
            MMVibrationManager.Haptic(HapticTypes.HeavyImpact    );
        }
        GameController.Instance.admobAds.ShowInterstitial(false, actionIniterClose: () => { Next(); }, actionWatchLog: "BtnBackHomeSettingBox");

        void Next()
        {

            Close();


        }

    }


    public void HandleBtnHome()
    {

        GameController.Instance.admobAds.ShowInterstitial(false, actionIniterClose: () => { Next(); }, actionWatchLog: "BtnBackHomeSettingBox");

        void Next()
        {

            GameController.Instance.musicManager.PlayClickSound();
            Close();
        }
      



    }
 
    private void OnClickRestorePurchase()
    {
        GameController.Instance.iapController.RestorePurchases();
    }

    public override void Close()
    {
        base.Close();

     //   GameController.Instance.admobAds.HandleHideMerec();
    }

}
