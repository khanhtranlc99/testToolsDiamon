using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
using UnityEngine.UI;
using DG.Tweening;
 
 

public class GameScene : BaseScene
{
    
    public Button btnSetting;  
    public Canvas canvas;

    public void Init(   )
    {
       
        btnSetting.onClick.AddListener(delegate { GameController.Instance.musicManager.PlayClickSound(); SettingBox.Setup(false).Show(); });
    }
   
    public override void OnEscapeWhenStackBoxEmpty()
    {
     
    }
    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.Space))
        {
           GamePlayController.Instance.playerContain.inputController.Test();
        }
    }
}
