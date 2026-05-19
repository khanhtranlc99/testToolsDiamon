using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEngine.U2D;
public class Block : MonoBehaviour
{
   public int id;
   public Circle currentCircle;
   public List<Block> lsNearBlock;
   public string nameBlock;

   public SpriteRenderer spriteRenderer;
   public SpriteAtlas spriteAtlas;
   
  [Button]
  public void Test()
  {
   spriteRenderer.sprite = spriteAtlas.GetSprite(nameBlock);
  }
  private void Awake()
  {
    spriteRenderer.sprite = spriteAtlas.GetSprite(nameBlock);
  }
   
   public List<Circle> HandleClick()
   {
      if (currentCircle == null)
      {
         return new List<Circle>();
      }

      // Ô đã đúng màu đích: không nhấc, không flood-fill từ đây.
      if (currentCircle.id == id)
      {
         return new List<Circle>();
      }

      int targetId = currentCircle.id;
      return RaiseConnectedBlocksById(targetId);
   }

   private List<Circle> RaiseConnectedBlocksById(int targetId)
   {
      List<Circle> raisedCircles = new List<Circle>();
      Queue<Block> queue = new Queue<Block>();
      HashSet<Block> visited = new HashSet<Block>();

      queue.Enqueue(this);
      visited.Add(this);

      while (queue.Count > 0)
      {
         Block block = queue.Dequeue();
         if (!IsSelectableCircleForRaise(block, targetId))
         {
            continue;
         }

         // Ô đã ghép đúng vẫn có thể là cầu nối trong BFS, nhưng không nhấc circle lên.
         if (block.currentCircle != null && block.currentCircle.id != block.id)
         {
            if (block.currentCircle.TryHandleUp())
            {
               raisedCircles.Add(block.currentCircle);
            }
         }

         if (block.lsNearBlock == null)
         {
            continue;
         }

         for (int i = 0; i < block.lsNearBlock.Count; i++)
         {
            Block near = block.lsNearBlock[i];
            if (near == null || visited.Contains(near))
            {
               continue;
            }

            if (!CanTraverseForSelection(block, near, targetId))
            {
               continue;
            }

            visited.Add(near);
            queue.Enqueue(near);
         }
      }

      return raisedCircles;
   }

   /// <summary>
   /// Láng giềng lưới: 4 hướng hoặc chéo (theo khoảng cách transform). Flood-fill gameplay dùng trực tiếp <see cref="lsNearBlock"/>.
   /// </summary>
   public bool ShouldTraverseNeighbor(Block near)
   {
      if (near == null)
      {
         return false;
      }

      return AreOrthogonalGridNeighbors(this, near) || AreDiagonalGridNeighbors(this, near);
   }

   private static bool IsMatchingCircleId(Block block, int targetId)
   {
      if (block == null)
      {
         return false;
      }
      
      // Flood-fill theo id của circle, không phụ thuộc id ô block.
      return block.currentCircle != null && block.currentCircle.id == targetId;
   }

   // Chỉ coi là có thể nhấc khi cùng id và chưa đúng đích block.
   private static bool IsSelectableCircleForRaise(Block block, int targetId)
   {
      return IsMatchingCircleId(block, targetId) && block.currentCircle.id != block.id;
   }

   /// <summary>
   /// Cho phép đi theo mọi ô đã link trong lsNearBlock (kể cả chéo),
   /// nhưng chỉ đi qua các circle cùng id và chưa hoàn thành.
   /// </summary>
   private static bool CanTraverseForSelection(Block from, Block to, int targetId)
   {
      if (!IsSelectableCircleForRaise(to, targetId))
      {
         return false;
      }
      return true;
   }

   /// <summary>Ô kề cạnh (trục X hoặc Y).</summary>
   private static bool AreOrthogonalGridNeighbors(Block a, Block b)
   {
      Vector2 d = b.transform.position - a.transform.position;
      float ax = Mathf.Abs(d.x);
      float ay = Mathf.Abs(d.y);
      if (ax < 1e-5f && ay < 1e-5f)
      {
         return false;
      }

      float minc = Mathf.Min(ax, ay);
      float maxc = Mathf.Max(ax, ay);
      return minc <= maxc * 0.2f;
   }

   /// <summary>Ô chéo (cả Δx và Δy đáng kể, tỉ lệ gần 1).</summary>
   private static bool AreDiagonalGridNeighbors(Block a, Block b)
   {
      Vector2 d = b.transform.position - a.transform.position;
      float ax = Mathf.Abs(d.x);
      float ay = Mathf.Abs(d.y);
      if (ax < 1e-5f || ay < 1e-5f)
      {
         return false;
      }

      float minc = Mathf.Min(ax, ay);
      float maxc = Mathf.Max(ax, ay);
      return minc >= maxc * 0.5f;
   } 

}
