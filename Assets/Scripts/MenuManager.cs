using System.Collections;
using UnityEngine;

public class MenuManager : MonoBehaviour
{
    private static MenuManager _instance;
    public static MenuManager Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<MenuManager>();
            }
            return _instance;
        }
    }

    public CanvasGroup menuCanvasGroup;
    public GameObject importantRoundInfoPanel;
    private Coroutine startGamecoroutine;

    public void StartGame()
    {
        if (startGamecoroutine != null)
        {
            return;
        }

        startGamecoroutine = StartCoroutine(StartGameCoroutine());
    }

    private IEnumerator StartGameCoroutine()
    {
        const float duration = 1f;
        float elapsed = 0f;
        float startAlpha = menuCanvasGroup.alpha;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
            menuCanvasGroup.alpha = newAlpha;
            yield return null;
        }

        menuCanvasGroup.alpha = 0f;
        menuCanvasGroup.gameObject.SetActive(false);

        UIDelegation.Instance.RevealElement(importantRoundInfoPanel);
        LavaManager.Instance.StartRun();

        startGamecoroutine = null; // Reset so it can be triggered again if needed
    }

}