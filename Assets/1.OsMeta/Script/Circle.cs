using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using Sirenix.OdinInspector;
using Coffee.UIEffects;
using UnityEngine.U2D;
 
public class Circle : MonoBehaviour
{
    /// <summary>Khớp <see cref="TryHandleUp"/> — scale khi đang nhấc trên block.</summary>
    public const float LiftScaleMultiplier = 1.1f;

     public int id;
    public Block currentBlock;
    public bool isUp = false;
     [SerializeField] private SpriteRenderer spriteRenderer;
     public SpriteShiny spriteShiny;

     public Vector3 originalScale;
  
     public Sprite spriteComplete;

     private Sprite _spriteGameplayDefault;

     public string nameCircleDefault;
     public string nameCircleComplete;
     public SpriteAtlas spriteAtlas;
     public ShaderStar shaderStar;

     [Button]
     public void Test()
     {
         spriteRenderer.sprite = spriteAtlas.GetSprite(nameCircleDefault);
     }

     private void Awake()
     {
        spriteRenderer.sprite = spriteAtlas.GetSprite(nameCircleDefault);
         EnsureOriginalScaleCached();
         if (spriteRenderer != null)
         {
             _spriteGameplayDefault = spriteRenderer.sprite;
         }

         if (shaderStar == null)
         {
             shaderStar = GetComponentInChildren<ShaderStar>(true);
         }
     }

     private void Start()
     {
         EnsureOriginalScaleCached();
     }

     private void EnsureOriginalScaleCached()
     {
         if (originalScale.sqrMagnitude < 1e-8f)
         {
             originalScale = transform.localScale;
         }
     }

     /// <summary>Dừng tween, đặt scale/sorting như đang nằm trên ô — dùng sau load save hoặc khi cần đồng bộ trạng thái chơi được.</summary>
     public void SnapGroundState()
     {
         transform.DOKill();
         EnsureOriginalScaleCached();
         transform.localScale = originalScale;
         isUp = false;
         if (spriteRenderer != null)
         {
             spriteRenderer.sortingOrder = 1;
         }
     }
      
     
     public void HandleUp()
     {
          TryHandleUp();
     }

     public bool TryHandleUp()
     {
          if (isUp)
          {
               return false;
          }
          spriteRenderer.sortingOrder = 2;
          transform.DOScale(originalScale * LiftScaleMultiplier, 0.25f);
          transform.DOMoveY(currentBlock.transform.position.y + 0.74f, 0.1f);
          isUp = true;
               GameController.Instance.musicManager.PlayClickDiamon();
          return true;
          
     }
     
     public bool TryHandleDown()
     {
          if (!isUp)
          {
               return false;
          }
          transform.DOScale(originalScale, 0.25f);
          spriteRenderer.sortingOrder = 1;
          transform.DOMove(currentBlock.transform.position, 0.1f).OnComplete(delegate {
            isUp = false;
            RefreshCompletionVisual();
         });
         
          return true;
     }
    
     /// <summary>Sau khi circle đã nằm trên block, đặt localScale đúng originalScale (ví dụ sau tween từ target).</summary>
     public void SetLocalScaleToOriginal()
     {
         if (originalScale.sqrMagnitude < 1e-8f)
         {
             originalScale = transform.localScale;
         }

         transform.localScale = originalScale.sqrMagnitude > 1e-8f ? originalScale : Vector3.one;
     }

     /// <summary>Nếu đang nằm trên block và circle.id == block.id: đổi sprite complete (nếu có) + scale 1.4.
     /// Ngược lại: trả sprite/scale gameplay (khi sang ô sai, lên target, v.v.).</summary>
     public void RefreshCompletionVisual()
     {
         EnsureOriginalScaleCached();
         if (currentBlock != null && id == currentBlock.id)
         {
             HandleComplete();
             return;
         }

         if (spriteRenderer != null && _spriteGameplayDefault != null)
         {
             spriteRenderer.sprite = _spriteGameplayDefault;
         }

         // Đang nhấc (TryHandleUp): giữ scale phóng to — đừng gọi SetLocalScaleToOriginal (sẽ tụt về 1.5 sau refresh sau move).
         if (isUp && currentBlock != null)
         {
             transform.localScale = originalScale * LiftScaleMultiplier;
             return;
         }

         SetLocalScaleToOriginal();
     }

     /// <summary>Gọi sau batch di chuyển / load để đồng bộ toàn bộ ô.</summary>
     public static void RefreshCompletionVisualsOnLevelBlocks(IReadOnlyList<Block> levelBlocks)
     {
         if (levelBlocks == null)
         {
             return;
         }

         for (int i = 0; i < levelBlocks.Count; i++)
         {
             Block b = levelBlocks[i];
             if (b?.currentCircle != null)
             {
                 b.currentCircle.RefreshCompletionVisual();
             }
         }
     }

     public Tween MoveOut()
     {
          return transform.DOMove(currentBlock.transform.position, 0.1f).OnComplete(delegate {

              spriteRenderer.sortingOrder = 1;
              isUp = false;
              RefreshCompletionVisual();
              GameController.Instance.musicManager.PlayPullDiamon();
              PlayShiny();
         });
     }
     
     public void PlayShiny()
     {
          spriteShiny.Play();
     }
     public void PlayParticleSystem()
     {  
       
           if (shaderStar != null)
          {
              shaderStar.Play();
          }
     }

     IEnumerator HandlevfxCompleteCoroutine()
     {
          yield return new WaitForSeconds(0.75f);
        
     }
     public void HandleComplete()
     {
          if (spriteRenderer == null)
          {
               return;
          }

          if (spriteComplete != null)
          {
               spriteRenderer.sprite = spriteComplete;
          }

          transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
     }
   



}
