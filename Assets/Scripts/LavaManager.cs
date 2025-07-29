using UnityEngine;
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
    public float throbDuration = 1f;
    public Transform driedMagma;


    const int halfHeight = 60;

    void Awake()
    {
        StartCoroutine(ThrobColours(lava, Color.white, new(0.8f, 0.8f, 0.8f)));
    }

    void FixedUpdate()
    {
        float playerY = PlayerMovement.Instance.transform.position.y;

        // Lava is 120 units tall
        float distance = Mathf.Abs((transform.position.y - halfHeight) - playerY);

        throbDuration = Mathf.Lerp(0.6f, 2.5f, Mathf.InverseLerp(0f, 50f, distance));

        GameCameraController.Instance.cameraShake = throbDuration;

        transform.position -= new Vector3(0f, speed * GetSpeedModifier(), 0f);

        const int maxFollowDistance = 60;
        // Cannot trail the player by too far
        if (transform.position.y > playerY + maxFollowDistance + halfHeight)
        {
            transform.position = new Vector3(0f, playerY + maxFollowDistance + halfHeight, 0f);
        }

        // Move magma between -20 and 20
        float x = Mathf.PingPong(Time.time * 10f, 20f * 2) - 20;
        Vector3 pos = driedMagma.position;
        pos.x = x;
        driedMagma.position = pos;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.transform.name != "Player Vehicle")
        {
            return;
        }

        Debug.Log("GAME OVER!!!");
    }

    private IEnumerator ThrobColours(SpriteRenderer image, Color startColour, Color endColor)
    {
        float t = 0f;

        while (true)
        {
            // Loop t from 0 to 1 and back using PingPong
            t += Time.deltaTime;
            float lerp = Mathf.PingPong(t, throbDuration) / throbDuration;
            image.color = Color.Lerp(startColour, endColor, lerp);
            yield return null;
        }
    }

    public float GetSpeedModifier()
    {
        float t = Mathf.Clamp01(-transform.position.y / 1000f);
        return 1f + Mathf.SmoothStep(0f, 2.5f, t);
    }

}