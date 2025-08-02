using UnityEngine;
using UnityEngine.EventSystems;

public class JoystickMovement : MonoBehaviour
{

    private static JoystickMovement _instance;
    public static JoystickMovement Instance 
    {
        get  
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<JoystickMovement>();
            }
            return _instance;
        }
    }

    public GameObject joystick;
    public GameObject joystickBG;
    public Vector2 joystickVec;
    public bool disableControls;
    private Vector2 joystickTouchPos;
    private Vector2 joystickOriginalPos;
    private float joystickRadius;

    // Start is called before the first frame update
    void Start()
    {
        joystickOriginalPos = Vector3.zero;
        joystickRadius = joystickBG.GetComponent<RectTransform>().sizeDelta.y / 4;
    }

    public void PointerDown() {
        if (Input.touchCount >= 2 || disableControls) {
            // User is zooming so reset the joystick
            PointerUp();
            return;
        }

        LavaManager.Instance.roundActive = true;
        TutorialManager.Instance.instructionText.SetActive(false);

        Vector2 localPoint = Input.mousePosition;

        joystick.transform.position = localPoint;
        joystickBG.transform.position = localPoint;
        joystickTouchPos = localPoint;

        joystick.SetActive(true);
        joystickBG.SetActive(true);
    }

    public void Drag(BaseEventData baseEventData)
    {
        if (Input.touchCount >= 2 || disableControls) {
            // User is zooming so reset the joystick
            PointerUp();
            return;
        }

        PointerEventData pointerEventData = baseEventData as PointerEventData;
        Vector2 dragPos = pointerEventData.position;
        joystickVec = (dragPos - joystickTouchPos).normalized;

        float joystickDist = Vector2.Distance(dragPos, joystickTouchPos);

        if (joystickDist > joystickRadius)
        {
            joystickDist = joystickRadius;
        }

        joystick.transform.position = joystickTouchPos + joystickVec * joystickDist;
    }

    public void PointerUp() {
        joystick.SetActive(false);
        joystickBG.SetActive(false);

        // User let go so reset the joystick
        joystickVec = Vector2.zero;
        joystick.transform.position = joystickOriginalPos;
        joystickBG.transform.position = joystickOriginalPos;
    }
}