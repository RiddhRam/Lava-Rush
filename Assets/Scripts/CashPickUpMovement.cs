using System.Collections;
using UnityEngine;

public class CashPickUpMovement : MonoBehaviour
{
    public RectTransform rectTransform;

    const float moveDuration = 0.5f;

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        // If loading isn't complete yet, bail out
        if (LoadingScreen.Instance.loadedItems < LoadingScreen.Instance.totalItems)
            return;

        StartCoroutine(MoveToTopOfScreen(UIDelegation.Instance.importantInfoCashIcon));
    }

    private IEnumerator MoveToTopOfScreen(RectTransform target)
    {
        Vector3 startPos = rectTransform.position;
        Vector3 endPos = target.position;
        float elapsed = 0f;

        // animate over moveDuration seconds
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            rectTransform.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        rectTransform.position = endPos;

        // enqueue immediately so other code knows it's in flight
        UIDelegation.Instance.cashPickUpObjects.Enqueue(gameObject);

        // deactivate when done
        gameObject.SetActive(false);
    }
}
