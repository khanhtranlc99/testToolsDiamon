using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlockTarget : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    [SerializeField] private Circle currentCircle;
    [Tooltip("Ô kề với target này (khi InputController dùng chế độ ManualLists). Giống Block.lsNearBlock.")]
    public List<BlockTarget> lsNearTarget;

    public Circle CurrentCircle
    {
        get => currentCircle;
        set => currentCircle = value;
    }


}
