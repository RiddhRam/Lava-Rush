using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.SceneManagement;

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

    [Header("Audio")]
    public AudioSource lavaAudioSource;
    public AudioSource audioSource;
    public AudioClip audioClip;

    [Header("UI")]
    public GameObject gameOverScreen;
    public TextMeshProUGUI cashEarnedText;
    public TextMeshProUGUI lowestDepthText;
    public GameObject homeButton;
    public GameObject bufferCircle;

    const int halfHeight = 60;
    private float lavaOriginalY;

    public bool roundActive = false;
    public bool pauseGame = false;
    // Pauses lava movement and colour throbbing
    public bool freezeLava = false;

    private Coroutine adjustCameraHeight;

    void Awake()
    {
        Time.fixedDeltaTime = 0.01f;
        
        lavaOriginalY = transform.position.y;

        StartCoroutine(ThrobColours(lava, Color.white, new(0.8f, 0.8f, 0.8f)));
    }

    void FixedUpdate()
    {
        if (!roundActive || pauseGame || freezeLava)
        {
            return;
        }

        float playerY = PlayerMovement.Instance.transform.position.y;
        // Lava is 120 units tall
        float distance = Mathf.Abs((transform.position.y - halfHeight) - playerY);
        const int maxFollowDistance = 40;

        if (AudioDelegator.Instance.soundFXEnabled && roundActive)
        {
            lavaAudioSource.volume = Mathf.Lerp(1, 0, Mathf.InverseLerp(0f, maxFollowDistance, distance));
        }
        else
        {
            lavaAudioSource.volume = 0;
        }
        
        throbDuration = Mathf.Lerp(0.6f, 2.5f, Mathf.InverseLerp(0f, maxFollowDistance + 10, distance));

        GameCameraController.Instance.cameraShake = throbDuration;

        float speedToUse = speed * GetSpeedModifier() * (1 - UpgradesDelegator.Instance.lavaBoost / 100);
        // Clamp at the start of the game
        if (transform.position.y > -500 && speedToUse > 0.07f)
        {
            speedToUse = 0.07f;
        }

        transform.position -= new Vector3(0f, speedToUse, 0f);
        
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

        EndCurrentRun();
    }

    public void StartRun()
    {
        // Reset positions
        transform.position = new(0, lavaOriginalY, 0);
        Transform playerTransform = PlayerMovement.Instance.transform;
        playerTransform.SetPositionAndRotation(new(0, 1.4f, 0), Quaternion.Euler(0, 0, 180));

        // This is activated in JoystickMovement
        //roundActive = true;
        JoystickMovement.Instance.disableControls = false;

        if (adjustCameraHeight != null)
        {
            StopCoroutine(adjustCameraHeight);
        }
        adjustCameraHeight = StartCoroutine(AdjustCameraHeight(3));

        AnalyticsDelegator.Instance.StartRun();
    }

    public void RestartRun()
    {
        StartRun();

        // Reload scene, easier than resetting
        homeButton.SetActive(false);
        StartCoroutine(SpinBufferCircle());
        bufferCircle.SetActive(true);

        DataPersistenceManager.Instance.SaveGame(false);

        SceneManager.LoadSceneAsync("Singleplayer");
    }

    public void EndCurrentRun()
    {
        roundActive = false;
        JoystickMovement.Instance.disableControls = true;

        PlayerState.Instance.UpdateHighestMined(MineRenderer.Instance.currentMineValue);

        StartCoroutine(ShowGameOverScreen());

        AudioDelegator.Instance.PlayAudio(audioSource, audioClip, 0.6f);

        AnalyticsDelegator.Instance.EndRun((int) (-PlayerMovement.Instance.transform.position.y * UpgradesDelegator.Instance.GetPointsMultiplier()));
    }

    private IEnumerator ShowGameOverScreen()
    {
        // Make lava the center of the screen
        if (adjustCameraHeight != null)
        {
            StopCoroutine(adjustCameraHeight);
        }
        adjustCameraHeight = StartCoroutine(AdjustCameraHeight(65));

        yield return adjustCameraHeight;

        cashEarnedText.text = MineRenderer.Instance.currentMineValueText.text;
        lowestDepthText.text = PlayerMovement.Instance.lowestDepthText.text;

        UIDelegation.Instance.HideAll();
        UIDelegation.Instance.RevealElement(gameOverScreen);
    }

    private IEnumerator SpinBufferCircle()
    {
        const float rotationSpeed = -200f; // Speed of buffer rotation in degrees per second

        while (true)
        {
            bufferCircle.transform.Rotate(0f, 0f, -rotationSpeed * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator AdjustCameraHeight(float newHeight)
    {
        float duration = 2.5f;
        float elapsed = 0f;
        float startHeight = GameCameraController.Instance.verticalAdjustment;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // ease in/out with SmoothStep
            float easedT = Mathf.SmoothStep(0f, 1.5f, t);
            GameCameraController.Instance.verticalAdjustment =
                Mathf.Lerp(startHeight, newHeight, easedT);
            yield return null;
        }

        GameCameraController.Instance.verticalAdjustment = newHeight;
    }

    private IEnumerator ThrobColours(SpriteRenderer image, Color startColour, Color endColor)
    {
        float t = 0f;

        while (true)
        {
            if (!freezeLava)
            {
                // Loop t from 0 to 1 and back using PingPong
                t += Time.deltaTime;
                float lerp = Mathf.PingPong(t, throbDuration) / throbDuration;
                image.color = Color.Lerp(startColour, endColor, lerp);
            }
            
            yield return null;
        }
    }

    public float GetSpeedModifier()
    {
        int depth = (int) -transform.position.y;
        float t;

        // Increase speed quickly for the first interval, then slow down the rate of increase
        const float firstInterval = 1200f;
        const float firstIntervalMaxSpeed = 2.3f;
        if (depth <= firstInterval)
        {
            t = Mathf.Clamp01(depth / firstInterval);
            return Mathf.SmoothStep(1f, firstIntervalMaxSpeed, t);
        }

        // Significantly slower rate of increase
        const float secondInterval = 10_000f;
        t = Mathf.Clamp01((depth - firstInterval) / (secondInterval - firstInterval));
        return Mathf.SmoothStep(firstIntervalMaxSpeed, 4f, t);
    }

}