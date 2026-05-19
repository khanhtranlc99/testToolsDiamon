using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutGamePlay : TutorialFunController
{
     
     public void HandleOffHand(TutorialBase tutorial)
     {
        for(int i = 0; i < tutorials.Count; i++)
        {
            if(tutorials[i] != tutorial)
            {
                tutorials[i].PlusVoid();
            }
        }
     }
}
