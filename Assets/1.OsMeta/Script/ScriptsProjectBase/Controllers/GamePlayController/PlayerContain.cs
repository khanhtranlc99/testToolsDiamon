using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
public class PlayerContain : MonoBehaviour
{
 
    public InputController inputController;
    public LevelController levelController;
    public BlockController blockController;
    public BoosterClean boosterClean;
    public BoosterMagnet boosterMagnet;
    public BoosterStar boosterStar; 
 
    public void Init()
    { 
        
        blockController.Init();
        levelController.Init();
        inputController.Init();
        boosterClean.Init(this);
        boosterMagnet.Init(this);
        boosterStar.Init(this);
    }

  
}
