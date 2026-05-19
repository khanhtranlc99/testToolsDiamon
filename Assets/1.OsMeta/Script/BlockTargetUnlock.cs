using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;    
public class BlockTargetUnlock : BlockTarget  
{
     public Transform     decorUnlock;    

     public void     HandleUnlock()
     {
       
          decorUnlock.DOScale(1, 0.25f);
     }

     /// <summary>Dùng sau load save / khôi phục scene — ô đã mở nhưng chưa chạy tween unlock.</summary>
     public void SnapUnlockVisual()
     {
          if (decorUnlock == null)
          {
               return;
          }

          decorUnlock.DOKill();
          decorUnlock.localScale = Vector3.one;
     }
}
