using UnityEngine;

public class GameCameraController : MonoBehaviour
{
    private static GameCameraController _instance;
    public static GameCameraController Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<GameCameraController>();
            }
            return _instance;
        }
    }

    public Rect cameraBounds;

    public Transform droneToFollow;

    [Header("Config")]
    private const float zoomSmoothTime = 0.45f;
    public float targetOrthographicSize;
    public float cameraShake;
    public const float shakeSpeed = 20f;
    public float verticalAdjustment;

    private Vector3 positionVelocity;
    private float zoomVelocity;

    private Vector3 targetPosition;
    const int targetZPos = -10;
    private const float positionSmoothTime = 0.09f;

    const float targetAspect = 9f / 16f;
    const float originalOrthographicSize = 24.85f;

    [Header("References")]
    private Camera mainCamera;

    void Awake()
    {
        mainCamera = Camera.main;

        // Initialize targets to the camera's starting state
        targetPosition = new(transform.position.x, transform.position.y, targetZPos);
        targetOrthographicSize = mainCamera.orthographicSize;
    }

    void FixedUpdate()
    {
        float currentAspect = (float)Screen.width / Screen.height;

        if (currentAspect < targetAspect)
        {
            // Increase orthographicSize to maintain horizontal field of view
            Camera.main.orthographicSize = originalOrthographicSize * (targetAspect / currentAspect);
        }
        else
        {
            // Use base orthographic size (you'll just see more vertically)
            Camera.main.orthographicSize = originalOrthographicSize;
        }

        // If game is loading, don't allow any camera movement
        if (LoadingScreen.Instance.loadedItems < LoadingScreen.Instance.totalItems)
        {
            return;
        }

        if (droneToFollow)
        {
            // Make the drone be in the lower half of the screen by adding to the cameras y pos.
            // This makes it easier to tap the drone, players finger doesn't need to reach as far
            targetPosition = new Vector3(0, droneToFollow.position.y + verticalAdjustment, targetZPos);
        }
        /*else
        {
            targetPosition = LavaManager.Instance.transform.position;
        }*/
        
        ClampTargetPosition();

        // Smoothly interpolate the camera's actual position and size towards their targets.
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref positionVelocity, positionSmoothTime);
        mainCamera.orthographicSize = Mathf.SmoothDamp(mainCamera.orthographicSize, targetOrthographicSize, ref zoomVelocity, zoomSmoothTime);

        // Shake camera
        if (cameraShake < 0.6f)
        {
            cameraShake = 2.5f;
        }
        if (cameraShake >= 2f)
        {
            return;
        }

        // remap cameraShake ∈ [0.6, 2) → t ∈ [1, 0]
        float t = Mathf.InverseLerp(2f, 0.6f, cameraShake);
        // compute current shake amplitude
        float shakeAmt = Mathf.Lerp(0f, 0.5f, t);
        // add a small, fast noise offset
        Vector2 offset = Random.insideUnitCircle * shakeAmt;
        // sine or Perlin can smooth it if you like:
        float smooth = Mathf.Sin(Time.time * shakeSpeed) * 0.5f + 0.5f;
        offset *= smooth;

        // apply only XY shake
        transform.position += new Vector3(offset.x, offset.y, 0f);
    }
    
    private void ClampTargetPosition()
    {
        float camHeight = targetOrthographicSize * 2f;
        float camWidth = camHeight * mainCamera.aspect;

        float minX = cameraBounds.xMin + camWidth / 2f;
        float maxX = cameraBounds.xMax - camWidth / 2f;

        // If the bounds are smaller than the camera view, the camera will be fixed to the center
        if (minX > maxX) minX = maxX = cameraBounds.center.x;

        float clampedX = Mathf.Clamp(targetPosition.x, minX, maxX);
        float y = targetPosition.y;

        targetPosition = new Vector3(clampedX, y, targetZPos);
    }
    
}