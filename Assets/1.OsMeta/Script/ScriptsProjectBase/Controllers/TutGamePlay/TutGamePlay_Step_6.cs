using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
public class TutGamePlay_Step_6 : TutorialBase
{
  
    GameObject currentHand;
 
    public PanelTut panelTut;
    public Camera camTut;
 
    public override bool IsCanEndTut()
    {
             
        if(currentHand != null)
        {
            currentHand.transform.DOKill();
            Destroy(currentHand.gameObject);
            panelTut.gameObject.SetActive(false);
             foreach(Block block in GamePlayController.Instance.playerContain.blockController.levelBlocks  )
            {     
                  block.gameObject.GetComponent<BoxCollider2D>().enabled = false;           
            }
        }

     return true; 
    }

 

    public override void StartTut()
    {
        
           if(UseProfile.CurrentLevel == 0)
        {
            Debug.LogError("TutGamePlay_Step_6");
               GamePlayController.Instance.tutorial_Level_1.gameObject.GetComponent<TutGamePlay>().HandleOffHand(this);
            StartCoroutine(SpawnHand());
         
            GamePlayController.Instance.playerContain.blockController.SpawnCameraWin();
            camTut =  GamePlayController.Instance.playerContain.blockController.cameraWin ;
            panelTut.InitState("Put Them On The <color=Yellow>Yellow Grid</color>");
            panelTut.gameObject.SetActive(true);
            camTut.orthographicSize = 9.3f;
       
               foreach(Block block in GamePlayController.Instance.playerContain.blockController.levelBlocks  )
            {
                if(block.id == 7)
                {
                  block.gameObject.GetComponent<BoxCollider2D>().enabled = false  ;
                }
                else if(block.id == 18)
                {
                  block.gameObject.GetComponent<BoxCollider2D>().enabled = true;
                }
            }
            foreach(BlockTarget blockTarget in GamePlayController.Instance.playerContain.blockController.lsBlockTargets  )
            {
                blockTarget.gameObject.GetComponent<BoxCollider2D>().enabled = false;
            }
        }    
   

        
       
    }


    IEnumerator  SpawnHand()
    {
        yield return new WaitForSeconds(0.2f);

    
      Debug.Log("Camera.main.orthographicSize: " + Camera.main.orthographicSize);
      currentHand = SimplePool2.Spawn(handTut);
       currentHand.transform.position = new Vector3(1.07f, 12, 0);
       currentHand.transform.localScale = new Vector3(-2, 2, 2);
       currentHand.GetComponent<HandTutWorkPost>().Init();
      
    }    
     public override void PlusVoid()
    {
       if(currentHand != null)
        {
            currentHand.transform.DOKill();
            Destroy(currentHand.gameObject);
        }
    }

 



   
    protected override void SetNameTut()
    {
     
    }
    public override void OnEndTut()
    {
      PlusVoid();
    }
}
