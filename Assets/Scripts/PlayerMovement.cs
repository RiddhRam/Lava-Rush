using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private static PlayerMovement _instance;
    public static PlayerMovement Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<PlayerMovement>();
            }
            return _instance;
        }
    }

    // Just stop moving
    public bool stopMoving;
    // Completely stop FixedUpdate()
    public bool completelyFreeze = false;
    public DrillerController drillerController;
    public TextMeshProUGUI lowestDepthText;

    private float originalPlayerSpeed;
    [SerializeField] private float playerSpeed = 5f;
    public Rigidbody2D rb;
    private float lastRotation; // To track the last rotation angle
    // If the difference between last and current rotation is less than this, we assume it's stuck
    /*[SerializeField]
    private float rotationThreshold;  // should be 0.1*/
    Transform frontWheels;

    private Vector2 joystickVec;
    private float targetAngle;
    private float currentAngle;
    private float newAngle;
    private float tempLastRotation;

    // Used for steering wheel
    private readonly float maxBodyRotation = 40;
    private readonly float maxChangeRotation = 30;
    private float wheelRotation;

    int lowestDepth = 0;

    // Used for reversing the vehicle
    public List<Vector2> lastMovements = new();

    // Start is called before the first frame update
    void Start()
    {
        originalPlayerSpeed = playerSpeed;

        stopMoving = false;
        rb = GetComponent<Rigidbody2D>();
    }

    // 50 times a second
    void FixedUpdate()
    {
        if (completelyFreeze) {
            return;
        }

        float y = transform.position.y;
        float x = transform.position.x;

        if (x > 25 || x < -25)
        {
            transform.position = new(0, transform.position.y, 0);
        }
        if (y > 24)
        {
            transform.position = new(0, 10, 0);
        }

        joystickVec = JoystickMovement.Instance.joystickVec;

        int currentDepth = (int) (y * UpgradesDelegator.Instance.GetPointsMultiplier());
        // Update lowest depth text, if player went further down
        if (currentDepth < lowestDepth)
        {
            lowestDepthText.text = FormatPositionY(-currentDepth);

            MineRenderer.Instance.UpdateLowestDepth(currentDepth);

            // Reward tracking
            int distanceTraveled = lowestDepth - currentDepth;
            DailyChallengeDelegator.Instance.DepthTraveled(distanceTraveled);
            SupplyCrateDelegator.Instance.ChangeProgressToNextCrate(distanceTraveled, false);
            DailyChallengeDelegator.Instance.NewDepthReached(-lowestDepth);

            lowestDepth = currentDepth;
        }

        // Only used for the tutorial
        if (!TutorialManager.Instance.finishedTutorial)
        {
            lastMovements.Add(joystickVec);
            // Only store the last 2 seconds of movements (50 fps)
            if (lastMovements.Count > 100)
            {
                lastMovements.RemoveAt(0);
            }
        }

        // Make sure vehicle is trying to move
        if (stopMoving || (joystickVec.x == 0 && joystickVec.y == 0))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float speed = playerSpeed * LavaManager.Instance.GetSpeedModifier();

        // Translation logic
        // Translate the vehicle position
        rb.linearVelocity = new Vector2(
            joystickVec.x * speed,
            joystickVec.y * speed
        );

        RotateVehicle(joystickVec);

        // Front wheels logic
        if (frontWheels)
        {
            SteerWheel(tempLastRotation, newAngle);
        }
    }

    public void RotateVehicle(Vector2 direction)
    {
        // Rotation logic
        // Calculate target angle in degrees
        targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90;
        // Normalize the angle to keep it within [0, 360] degrees
        targetAngle = (targetAngle + 360) % 360;

        // Smoothly rotate towards the target angle over time (0.3 second)
        //currentAngle = transform.eulerAngles.z;
        //newAngle = Mathf.LerpAngle(currentAngle, targetAngle, 8f * Time.deltaTime); // 8f = sharpness, higher is snappier
        newAngle = targetAngle;
        
        transform.rotation = Quaternion.Euler(0, 0, newAngle);

        // Save this value in case it's needed for front wheels
        tempLastRotation = lastRotation;
        // Update the last known rotation angle
        lastRotation = newAngle;
    }

    private void SteerWheel(float tempLastRotation, float newAngle)
    {

        // Might fail after changing vehicle
        try
        {

            if (tempLastRotation - 90 > newAngle)
            {
                newAngle += 360;
            }

            if (tempLastRotation < 0)
            {
                tempLastRotation += 360;
            }

            // newAngle - tempLastRotation is same as rotationDifference, but without Mathf.Abs
            // Wheel rotation cannot exceed maxBodyRotation degrees of the body
            wheelRotation = Mathf.Clamp((newAngle - tempLastRotation) * 10, -maxBodyRotation, maxBodyRotation);

            // Wheel rotation cannot exceed maxChangeRotation degrees of the last frame's rotation
            wheelRotation = Mathf.Clamp(wheelRotation - frontWheels.GetChild(0).rotation.z, -maxChangeRotation, maxChangeRotation);
            for (int i = 0; i != frontWheels.childCount; i++)
            {
                frontWheels.GetChild(i).rotation = Quaternion.Euler(0, 0, wheelRotation + newAngle);
            }
        }
        catch
        {
        }
    }

    public void SetSpeed(float newSpeed)
    {
        playerSpeed = newSpeed;

        Transform vehicle = transform.GetChild(0);
        // SetSpeed is called when a new vehicle is placed
        // When a new vehicle is placed we should also check if it needs animated wheels or not
        for (int i = 0; i != vehicle.childCount; i++)
        {
            if (vehicle.GetChild(i).name == "Front Wheels")
            {
                frontWheels = vehicle.GetChild(i);
                return;
            }
        }
        frontWheels = null;
    }

    public float GetOriginalSpeed()
    {
        return originalPlayerSpeed;
    }

    public float GetSpeed()
    {
        return playerSpeed;
    }

    public int GetLowestDepth()
    {
        return lowestDepth;
    }

    public DrillerController GetDrillerController()
    {
        return drillerController;
    }

    private string FormatPositionY(int positionY)
    {
        if (positionY <= 0)
        {
            return "0";
        }

        /*if (positionY >= 1_000)
        {
            // Truncate to 3 decimal places and format with "KM"
            return (positionY / 1_000) + " KM";
        }
        else
        {
            return 
        }*/

        return positionY.ToString();
    }

}