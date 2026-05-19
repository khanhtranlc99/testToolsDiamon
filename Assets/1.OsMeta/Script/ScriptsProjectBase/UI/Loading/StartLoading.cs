using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;   
public class StartLoading : MonoBehaviour
{
    
    public Image progressBar;
    private string sceneName;
    public int countSecond;
    Coroutine coroutineLoad;
    public bool wasCoolDown;
    public List<Transform > lsDot;     
     public List<Transform > lsLoading;  

    public void Init()
    {
        wasCoolDown = true;
        progressBar.fillAmount = 0f;
        countSecond = 0;
        coroutineLoad = StartCoroutine(LoadAdsToChangeScene());
       
    }

    // Use this for initialization
    IEnumerator ChangeScene()
    {
        yield return new WaitForSeconds(1);
        progressBar.fillAmount = 0f;
        string name = "";
        if (UseProfile.LevelEggChest == 1)
        {
            name = SceneName.GAME_PLAY;
        }
        else
        {
            name = SceneName.HOME_SCENE;
        }
        name = SceneName.HOME_SCENE;
        var _asyncOperation = SceneManager.LoadSceneAsync(name, LoadSceneMode.Single);
       
        while (!_asyncOperation.isDone)
        {
            progressBar.fillAmount = Mathf.Clamp01(_asyncOperation.progress / 0.9f);
            yield return null;

        
        }
    }

    private IEnumerator LoadAdsToChangeScene()
    {
        yield return new WaitForSeconds(1);

         Sequence sequence = DOTween.Sequence();
         for (int i = 0; i < lsDot.Count; i++)
         {
           sequence.Append(lsDot[i].transform.DOScale(1.7f, 0.2f));
            sequence.Append(lsDot[i].transform.DOMove(lsLoading[i].position,  0.2f));
         }
        sequence.OnComplete(delegate {
           name = SceneName.GAME_PLAY;
        Initiate.Fade(name, Color.black, 2f);
        });
            
      

    }

 
}
