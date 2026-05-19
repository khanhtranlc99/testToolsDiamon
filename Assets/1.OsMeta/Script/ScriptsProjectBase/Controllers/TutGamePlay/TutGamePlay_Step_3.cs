using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
public class TutGamePlay_Step_3 :TutorialBase
{
  
    GameObject currentHand;
 
    public PanelTut panelTut;
 
    public override bool IsCanEndTut()
    {
        if(currentHand != null)
        {
            currentHand.transform.DOKill();
            Destroy(currentHand.gameObject);
        }

     return true; 
    }

 

    public override void StartTut()
    {  
        
           if(UseProfile.CurrentLevel == 0)
        {
               GamePlayController.Instance.tutorial_Level_1.gameObject.GetComponent<TutGamePlay>().HandleOffHand(this);
            Debug.LogError("TutGamePlay_Step_3");
            StartCoroutine(SpawnHand());
         
   
            panelTut.InitState("Click On The <color=Green>Green Gem </color>");
            panelTut.gameObject.SetActive(true);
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
      
    }
}
