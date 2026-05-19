using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class Album : MonoBehaviour
{
    public Image imgThumb;
    public TextMeshProUGUI tvLevel;
    public void SetThumb(Sprite sprite, int level)
    {
        imgThumb.sprite = sprite;
        tvLevel.text = level.ToString();
    }
}
