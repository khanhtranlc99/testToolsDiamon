using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using System.Linq;
public class HomeController : Singleton<HomeController>
{
    public HomeScene homeScene;
    public List<ButtonLevel> lsBtnLevel;

    protected override void OnAwake()
    {
      //  GameController.Instance.currentScene = SceneType.MainHome;

    }

    private void Start()
    {
       
        homeScene.Init();
    }

}
