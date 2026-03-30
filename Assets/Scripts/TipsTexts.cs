using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TipsTexts : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI tipText;
    [SerializeField] private GameController gameController;
    [SerializeField] private RectTransform[] positions;

    [Header("Timing")]
    [SerializeField] private float minInterval = 12f;
    [SerializeField] private float maxInterval = 25f;
    [SerializeField] private float typewriterSpeed = 0.04f;  // seconds per character
    [SerializeField] private float displayDuration = 4f;     // how long the full tip stays visible
    [SerializeField] private float fadeDuration = 1.2f;

    private readonly string[] tips = new string[]
    {
        "Control the center when you can.",
        "Develop your pieces early.",
        "Do not move the same piece too many times in the opening.",
        "Castle early to keep your king safe.",
        "Bring knights out before bishops in many openings.",
        "Try not to leave pieces undefended.",
        "Before every move, check what your opponent threatens.",
        "Look for captures, checks, and attacks every turn.",
        "Pawns cannot move backward, so push them carefully.",
        "Trade pieces when you are ahead in material.",
        "Avoid unnecessary pawn moves.",
        "Do not bring your queen out too early.",
        "Use rooks on open files.",
        "Connected rooks are usually stronger.",
        "A knight on an outpost can be very strong.",
        "Bishops like open diagonals.",
        "Passed pawns can decide games.",
        "Double attacks often win material.",
        "Pinning a piece can stop it from moving safely.",
        "Forks are one of the strongest tactical ideas.",
        "Always ask: is my move safe?",
        "Improve your worst placed piece.",
        "Every move should have a purpose.",
        "Do not ignore king safety just to attack.",
        "Pieces work best when they support each other.",
        "If a piece has no safe squares, it may be trapped.",
        "Try to keep your pieces active.",
        "Centralized knights and queens can pressure many squares.",
        "In the endgame, activate your king.",
        "Think about your opponent's best reply, not only your own plan.",
        "Do not rush into trades without a reason.",
        "A defended piece is harder to attack.",
        "Try to place your pieces on useful squares, not just safe ones.",
        "Open lines for your bishops and rooks.",
        "Knights are strongest near the center.",
        "Bishops can become weak if your pawns block them.",
        "Watch for pieces lined up on the same file, rank, or diagonal.",
        "One threat can force a mistake, two threats are even stronger.",
        "Do not grab pawns if it costs too much time or safety.",
        "If you are under attack, look for simple defensive moves first.",
        "A check is only good if it improves your position.",
        "Sometimes the best move is to prevent your opponent's plan.",
        "Try not to weaken the squares around your king.",
        "Rooks belong behind passed pawns.",
        "In closed positions, knights are often stronger than bishops.",
        "In open positions, bishops are often stronger than knights.",
        "When ahead, simplify the position carefully.",
        "When behind, keep pieces on the board and look for chances.",
        "A strong pawn chain can protect space and support attacks.",
        "Good moves solve more than one problem at once.",
    };

    private Coroutine _loopCoroutine;

    private void Start()
    {
        if (tipText != null)
        {
            tipText.text = "";
            SetAlpha(0f);
        }
    }

    private void OnEnable()
    {
        _loopCoroutine = StartCoroutine(TipLoop());
    }

    private void OnDisable()
    {
        if (_loopCoroutine != null)
            StopCoroutine(_loopCoroutine);
    }

    private IEnumerator TipLoop()
    {
        List<int> shuffled = new();

        while (true)
        {
            // Wait for a battle to be active
            yield return new WaitUntil(() => gameController != null && !gameController.IsInShopPhase);

            // Random delay before showing next tip
            float wait = Random.Range(minInterval, maxInterval);
            float elapsed = 0f;
            while (elapsed < wait)
            {
                if (gameController == null || gameController.IsInShopPhase)
                    goto nextCycle;
                yield return null;
                elapsed += Time.deltaTime;
            }

            // Pick a random tip (shuffle-bag to avoid repeats)
            if (shuffled.Count == 0)
            {
                for (int i = 0; i < tips.Length; i++) shuffled.Add(i);
                // Fisher-Yates shuffle
                for (int i = shuffled.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
                }
            }
            int idx = shuffled[^1];
            shuffled.RemoveAt(shuffled.Count - 1);

            // Pick a random position
            if (positions != null && positions.Length > 0)
            {
                RectTransform tipRect = tipText.rectTransform;
                RectTransform chosen = positions[Random.Range(0, positions.Length)];
                tipRect.anchorMin = chosen.anchorMin;
                tipRect.anchorMax = chosen.anchorMax;
                tipRect.pivot = chosen.pivot;
                tipRect.anchoredPosition = chosen.anchoredPosition;
                tipRect.sizeDelta = chosen.sizeDelta;
            }

            yield return StartCoroutine(ShowTip(tips[idx]));

            nextCycle:;
        }
    }

    private IEnumerator ShowTip(string tip)
    {
        tipText.text = "";
        SetAlpha(1f);

        // Typewriter
        for (int i = 0; i < tip.Length; i++)
        {
            // Abort if shop starts mid-tip
            if (gameController != null && gameController.IsInShopPhase)
            {
                yield return StartCoroutine(FadeOut());
                yield break;
            }
            tipText.text = tip[..(i + 1)];
            yield return new WaitForSeconds(typewriterSpeed);
        }

        // Hold
        float held = 0f;
        while (held < displayDuration)
        {
            if (gameController != null && gameController.IsInShopPhase)
                break;
            yield return null;
            held += Time.deltaTime;
        }

        // Fade out
        yield return StartCoroutine(FadeOut());
        tipText.text = "";
    }

    private IEnumerator FadeOut()
    {
        float t = fadeDuration;
        Color c = tipText.color;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            c.a = Mathf.Clamp01(t / fadeDuration);
            tipText.color = c;
            yield return null;
        }
        SetAlpha(1f); // reset alpha for next tip
    }

    private void SetAlpha(float a)
    {
        Color c = tipText.color;
        c.a = a;
        tipText.color = c;
    }
}
