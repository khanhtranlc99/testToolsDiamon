using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
public class TutGamePlay_Step_5 : TutorialBase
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
            Debug.LogError("TutGamePlay_Step_5");
               GamePlayController.Instance.tutorial_Level_1.gameObject.GetComponent<TutGamePlay>().HandleOffHand(this);
            StartCoroutine(SpawnHand());
         
            panelTut.InitState("Take The <color=Yellow>Yellow Gem</color>");
            panelTut.gameObject.SetActive(true);
             foreach(Block block in GamePlayController.Instance.playerContain.blockController.levelBlocks  )
            {
              block.gameObject.GetComponent<BoxCollider2D>().enabled = false  ;
            }
            foreach(BlockTarget blockTarget in GamePlayController.Instance.playerContain.blockController.lsBlockTargets  )
            {
                blockTarget.gameObject.GetComponent<BoxCollider2D>().enabled = true;
            }
        }    
   

        
       
    }


    IEnumerator  SpawnHand()
    {
        yield return new WaitForSeconds(0.2f);

    
      Debug.Log("Camera.main.orthographicSize: " + Camera.main.orthographicSize);
   currentHand = SimplePool2.Spawn(handTut);
       currentHand.transform.position = new Vector3(-4.4f, 1.83f, 0);
       currentHand.transform.localScale = new Vector3(2, 2, 2);
       currentHand.transform.localEulerAngles = new Vector3(0, 0, -173.373f);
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
