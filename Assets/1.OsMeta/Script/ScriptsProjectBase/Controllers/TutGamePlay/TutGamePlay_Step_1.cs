using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class TutGamePlay_Step_1 : TutorialBase
{
  
    GameObject currentHand;
    public Button btnHome;
    public Image imgBlack;
    public PanelTut panelTut;
    public List<Block> listBlockGreen;
    public BoxCollider2D boxCollider2D;

   
 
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
            Debug.LogError("TutGamePlay_Step_1");
            btnHome.gameObject.SetActive(false);
            StartCoroutine(SpawnHand());
            imgBlack.gameObject.SetActive(true);
            imgBlack.color = Color.white;
            panelTut.gameObject.SetActive(true);
            foreach(Block block in GamePlayController.Instance.playerContain.blockController.levelBlocks  )
            {
                if(block.id == 18)
                {
                  block.gameObject.GetComponent<BoxCollider2D>().enabled = false;
                }
            }
             foreach(BlockTarget blockTarget in GamePlayController.Instance.playerContain.blockController.lsBlockTargets  )
            {
                blockTarget.gameObject.GetComponent<BoxCollider2D>().enabled = false;
            }
              foreach(BlockTarget blockTarget in GamePlayController.Instance.playerContain.blockController.lsOpenBlockTargets  )
            {
                blockTarget.gameObject.GetComponent<BoxCollider2D>().enabled = false;
            }
            boxCollider2D.enabled = false;
          


        }    
   

        
       
    }


    IEnumerator  SpawnHand()
    {
        yield return new WaitForSeconds(0.2f);
      
      Camera.main.orthographicSize = 19.2f;    
      Camera.main.transform.position = new Vector3(0, 6.28f, -5);
      Debug.Log("Camera.main.orthographicSize: " + Camera.main.orthographicSize);
      imgBlack.DOFade(0, 0.5f).OnComplete(() => {
       imgBlack.gameObject.SetActive(false);
       currentHand = SimplePool2.Spawn(handTut);
       currentHand.transform.position = new Vector3(-3.92f, 8, 0);
       currentHand.transform.localScale = new Vector3(-2, 2, 2);
       currentHand.GetComponent<HandTutWorkPost>().Init();
       
      });
        GamePlayController.Instance.playerContain.levelController.levelRoot.transform.position = new Vector3(0, 14, 96);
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
