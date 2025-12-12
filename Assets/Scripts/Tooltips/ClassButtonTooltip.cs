using UnityEngine;
using UnityEngine.EventSystems;

public class ClassButtonTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Range(0,10)]
    public int index;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (CLASSUITT.Instance != null)
            CLASSUITT.Instance.ShowByIndex(index);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (CLASSUITT.Instance != null)
            CLASSUITT.Instance.Hide();
    }
}
