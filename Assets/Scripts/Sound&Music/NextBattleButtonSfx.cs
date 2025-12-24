using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class NextBattleButtonSfx : MonoBehaviour
{
    private void Awake()
    {
        var btn = GetComponent<Button>();

        // Add AFTER other listeners; plays even if other code also listens.
        btn.onClick.AddListener(() =>
        {
            UIClickSfx.Instance?.PlayNextBattle();
        });
    }
}
