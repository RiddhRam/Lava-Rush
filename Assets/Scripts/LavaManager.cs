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
    public Coroutine encouragingPlayer;

    int maxFollowDistance = 25;
    float firstIntervalMaxSpeed = 3f;

    void Awake()
    {
        Time.fixedDeltaTime = 0.01f;

        lavaOriginalY = transform.position.y;

        StartCoroutine(ThrobColours(lava, Color.white, new(0.8f, 0.8f, 0.8f)));
    }

    void FixedUpdate()
    {
        float playerY = PlayerMovement.Instance.transform.position.y;
        float lavaY = transform.position.y;
        //const int maxFollowDistance = 30;

        // Cannot trail the player by too far, even while frozen
        if (lavaY > playerY + maxFollowDistance + halfHeight && !pauseGame)
        {
            // Give the lava a small boost if this is the case
            transform.position -= new Vector3(0f, speed, 0f);
        }

        // Lava is 120 units tall
        float distance = Mathf.Abs((lavaY - halfHeight) - playerY);

        if (MenuManager.Instance.gameStarted)
        {
            if (AudioDelegator.Instance.soundFXEnabled && !pauseGame && !freezeLava)
            {
                lavaAudioSource.volume = Mathf.Lerp(1, 0, Mathf.InverseLerp(0f, maxFollowDistance, distance));
            }
            else
            {
                lavaAudioSource.volume = 0;
            }
        }

        throbDuration = Mathf.Lerp(0.6f, 2.5f, Mathf.InverseLerp(0f, maxFollowDistance + 10, distance));

        GameCameraController.Instance.cameraShake = throbDuration;

        if (!roundActive || pauseGame || freezeLava)
        {
            return;
        }

        float speedToUse = GetLavaSpeed();

        transform.position -= new Vector3(0f, speedToUse, 0f);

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

        DataPersistenceManager.Instance.GetGameDataRef().runCounter++;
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
        if (encouragingPlayer != null || !roundActive)
        {
            return;
        }

        AudioDelegator.Instance.PlayAudio(audioSource, audioClip, 0.6f);

        // Can only lose in the tutorial after 800m
        if (!TutorialManager.Instance.finishedTutorial && PlayerMovement.Instance.GetLowestDepth() > -800)
        {
            encouragingPlayer = StartCoroutine(TutorialManager.Instance.EncouragePlayerToTryAgain());
            return;
        }

        roundActive = false;
        JoystickMovement.Instance.disableControls = true;

        PlayerState.Instance.UpdateHighestMined(MineRenderer.Instance.currentMineValue);

        StartCoroutine(ShowGameOverScreen());

        AnalyticsDelegator.Instance.EndRun((int)(-PlayerMovement.Instance.transform.position.y * UpgradesDelegator.Instance.GetPointsMultiplier()));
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

    public float GetLavaSpeed()
    {
        return speed * GetSpeedModifier() * (1 - UpgradesDelegator.Instance.lavaBoost / 100);
    }

    public float GetSpeedModifier()
    {
        int depth = (int)-transform.position.y;
        float t;

        // Increase speed quickly for the first interval, then slow down the rate of increase
        const float firstInterval = 1500f;
        //const float firstIntervalMaxSpeed = 3f;
        if (depth <= firstInterval)
        {
            t = Mathf.Clamp01(depth / firstInterval);
            return Mathf.SmoothStep(1.7f, firstIntervalMaxSpeed, t);
        }

        // Significantly slower rate of increase
        const float secondInterval = 8_000f;
        t = Mathf.Clamp01((depth - firstInterval) / (secondInterval - firstInterval));
        return Mathf.SmoothStep(firstIntervalMaxSpeed, 4, t);
    }

    public void SetCohort(string cohort)
    {
        Debug.Log("COHORT: " + cohort);
        // Base values are already set as default
        if (cohort == "A")
        {
            return;
        }

        if (cohort == "B")
        {
            firstIntervalMaxSpeed = 2.4f;
            return;
        }

        if (cohort == "C")
        {
            maxFollowDistance = 35;
            return;
        }

        if (cohort == "D")
        {
            maxFollowDistance = 35;
            firstIntervalMaxSpeed = 2.4f;
            return;
        }
    }

}