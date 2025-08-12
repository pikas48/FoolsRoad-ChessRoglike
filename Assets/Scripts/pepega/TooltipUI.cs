using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TooltipUI : MonoBehaviour
{
    public Image TooltipImage;
    public TMP_Text TooltipText;

    public void ShowTooltip(Sprite sprite, string description)
    {
        TooltipImage.sprite = sprite;
        TooltipImage.enabled = (sprite != null);
        TooltipText.text = description;
        gameObject.SetActive(true);
    }

    public void HideTooltip()
    {
        gameObject.SetActive(false);
    }
}
