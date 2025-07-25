using UnityEngine;
using System;
using UnityEngine.UI;
using System.Collections;

public class LavaManager : MonoBehaviour
{
    private static LavaManager _instance;
    public static LavaManager Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<LavaManager>();
            }
            return _instance;
        }
    }

    [Header("Movement")]
    public float speed;

    [Header("Visual")]
    public SpriteRenderer lava;
    public SpriteRenderer lavaDetails;

    void Awake()
    {
        StartCoroutine(AnimateColours());
    }

    void FixedUpdate()
    {
        transform.position -= new Vector3(0f, speed, 0f);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.transform.name != "Player Vehicle")
        {
            return;
        }

        Debug.Log("GAME OVER!!!");
    }

    private IEnumerator AnimateColours()
    {
        StartCoroutine(ThrobColours(lava, new(1, 16/255f, 16/255f), new(190/255f, 0, 0)));
        yield return new WaitForSeconds(5);
        StartCoroutine(ThrobColours(lavaDetails, Color.white, new(0.5f, 0.5f, 0.5f)));
    }

    private IEnumerator ThrobColours(SpriteRenderer image, Color startColour, Color endColor)
    {
        const float duration = 1f;
        float t = 0f;

        while (true)
        {
            // Loop t from 0 to 1 and back using PingPong
            t += Time.deltaTime;
            float lerp = Mathf.PingPong(t, duration) / duration;
            image.color = Color.Lerp(startColour, endColor, lerp);
            yield return null;
        }
    }

}