using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class PanelTut : MonoBehaviour
{
     public TMP_Text  textTut;
     public void InitState(string text)
     {
        textTut.text = text;
     }
      
}
