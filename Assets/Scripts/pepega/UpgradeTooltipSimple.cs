using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeTooltipSimple : MonoBehaviour
{
    public Image IconImage;
    public TMP_Text TitleText;
    public TMP_Text BodyText;

    public void Show(string title, string body, Sprite icon = null)
    {
        if (TitleText) TitleText.text = title ?? "";
        if (BodyText) BodyText.text = body ?? "";

        if (IconImage)
        {
            IconImage.enabled = icon != null;
            IconImage.sprite = icon;
        }

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
