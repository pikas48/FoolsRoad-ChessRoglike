using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class NextBattleButtonSfx : MonoBehaviour
{
    private void Awake()
    {
        var btn = GetComponent<Button>();

        btn.onClick.AddListener(() =>
        {
            UIClickSfx.Instance?.PlayNextBattle();
        });
    }
}
