using MoreMountains.NiceVibrations;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;
using TMPro;
public class HomeScene : BaseScene
{

    public Button btnSetting;
    public Button btnPlay;
    public Button btnGallary;
    public Button btnBack;

    public TMP_Text tvGift;
     public TMP_Text tvGift_2;
     public TMP_Text tvGift_3;


      public TMP_Text tvGift_4;

      public Album album;
      public Transform trAlbum;   
      public GameObject pageAlbum;
 
    public void ShowGift()
    {
         

    }
    public int NumberPage(ButtonType buttonType)
    {
        switch (buttonType)
        {
            case ButtonType.ShopButton:
                return 0;
                break;

            case ButtonType.HomeButton:
                return 1;
                break;

            case ButtonType.RankButton:
                return 2;
                break;

        }
        return 0;
    }


    public void Init()
    {
   
   
      
        btnBack.onClick.AddListener(delegate { GameController.Instance.musicManager.PlayClickSound(); OnBackClick(); });
        btnSetting.onClick.AddListener(delegate { GameController.Instance.musicManager.PlayClickSound(); OnSettingClick(); });

  
        btnPlay.onClick.AddListener(delegate { GameController.Instance.musicManager.PlayClickSound(); OnPlayClick(); });
        
        btnGallary.onClick.AddListener(delegate { GameController.Instance.musicManager.PlayClickSound(); OnGallaryClick(); });
   
        tvGift.text = "" + (UseProfile.CurrentLevel ).ToString();
        tvGift_2.text = "" + (UseProfile.CurrentLevel + 1).ToString();
         tvGift_3.text = "" + (UseProfile.CurrentLevel + 2).ToString();
         tvGift_4.text = "" + (UseProfile.CurrentLevel + 3).ToString();
        SetAlbum();

    }
    public void SetAlbum()
    {
        int index = UseProfile.CurrentLevel ;
         for(int i = 1; i < GameController.Instance.dataContain.listGridLevelData.Count; i++)
         {
             if(i<index)
             {
                var temp = SimplePool2.Spawn(album.gameObject);
                temp.transform.SetParent(trAlbum,false);
                temp.GetComponent<Album>().SetThumb(GameController.Instance.dataContain.GetDataLevel(i).gridLevelData.thumb, GameController.Instance.dataContain.GetDataLevel(i).level);
           
             }
           
         }
    }
  
    
    private void OnPlayClick()
    {
          MMVibrationManager.Haptic(HapticTypes.HeavyImpact    );
        var name = SceneName.GAME_PLAY;
        Initiate.Fade(name, Color.black, 2f);
    }
    private void OnGallaryClick()
    {
      
        pageAlbum.SetActive(true);
    }
    private void OnBackClick()
    {
        pageAlbum.SetActive(false);
    }





    public override void OnEscapeWhenStackBoxEmpty()
    {
        //Hiển thị popup bạn có muốn thoát game ko?
    }
    private void OnSettingClick()
    {
        MMVibrationManager.Haptic(HapticTypes.HeavyImpact    );
        SettingBox.Setup(true  ).Show();
        //MMVibrationManager.Haptic(HapticTypes.MediumImpact);
    }

    


}
