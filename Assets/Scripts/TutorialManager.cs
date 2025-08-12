using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour, IDataPersistence
{
    private static TutorialManager _instance;
    public static TutorialManager Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<TutorialManager>();
            }
            return _instance;
        }
    }

    [Header("Other")]
    public GameObject instructionText;
    public GameObject tryAgainText;
    public bool finishedTutorial;
    public int tutorialScreenIndex = 0; // Tracks the current tutorial screen
    public GameObject pointArrow;

    [Header("UI Buttons")]
    public Button playButton;
    public Transform challengesButtonTransform;
    public Transform upgradesButtonTransform;

    [Header("UI Panels")]
    public GameObject challengesPanel;
    public GameObject upgradesPanel;

    private Coroutine arrowAnimation;

    private IEnumerator DisplayTutorial()
    {
        yield return null;

        // Wait for all items to be loaded
        yield return new WaitUntil(() => LoadingScreen.Instance.loadedItems >= LoadingScreen.Instance.totalItems);

        while (tutorialScreenIndex <= 6)
        {
            Debug.Log(tutorialScreenIndex);

            AnalyticsDelegator.Instance.TutorialStep(tutorialScreenIndex);

            // Start first game automatically
            if (tutorialScreenIndex == 0)
            {
                playButton.onClick.Invoke();
                // Signifies camera and everything is in place, but lava isn't moving yet
                yield return new WaitUntil(() => Mathf.Approximately(GameCameraController.Instance.verticalAdjustment, 3));
                TellPlayerToMove();
                ShowHowToPlayInstruction();
            }
            // Wait for game to end
            else if (tutorialScreenIndex == 1)
            {
                // If player left before finishing first run properly
                if (!MenuManager.Instance.gameStarted)
                {
                    tutorialScreenIndex = 0;
                    continue;
                }

                yield return new WaitUntil(() => LavaManager.Instance.roundActive);
                // Signifies end of round
                yield return new WaitUntil(() => !LavaManager.Instance.roundActive);
            }
            // Show upgrades
            else if (tutorialScreenIndex == 2)
            {
                pointArrow.transform.localPosition = new(-700, -759, 0);
                arrowAnimation = StartCoroutine(AnimateArrow(pointArrow, 40, 0));
                pointArrow.transform.localRotation = Quaternion.Euler(0, 0, 270);

                yield return new WaitUntil(() => upgradesPanel.activeSelf);

                if (arrowAnimation != null)
                {
                    StopCoroutine(arrowAnimation);
                }
                pointArrow.SetActive(false);
            }
            // Close upgrades
            else if (tutorialScreenIndex == 3)
            {
                yield return new WaitUntil(() => !upgradesPanel.activeSelf);
            }
            // Show challenges
            else if (tutorialScreenIndex == 4)
            {
                pointArrow.transform.localPosition = new(-700, -511, 0);
                arrowAnimation = StartCoroutine(AnimateArrow(pointArrow, 40, 0));
                pointArrow.transform.localRotation = Quaternion.Euler(0, 0, 270);

                yield return new WaitUntil(() => challengesPanel.activeSelf);

                if (arrowAnimation != null)
                {
                    StopCoroutine(arrowAnimation);
                }
                pointArrow.SetActive(false);
            }
            // Close challenges
            else if (tutorialScreenIndex == 5)
            {
                yield return new WaitUntil(() => !challengesPanel.activeSelf);
            }
            // Start new game
            else if (tutorialScreenIndex == 6)
            {
                pointArrow.transform.localPosition = new(0, -450, 0);
                pointArrow.transform.localRotation = Quaternion.Euler(0, 0, 0);
                arrowAnimation = StartCoroutine(AnimateArrow(pointArrow, 40, 1));

                yield return new WaitUntil(() => MenuManager.Instance.gameStarted);

                if (arrowAnimation != null)
                {
                    StopCoroutine(arrowAnimation);
                }
                pointArrow.SetActive(false);
            }

            tutorialScreenIndex++;
        }

        // Sync values
        GameObject.Find("Settings Delegator").GetComponent<SettingsDelegator>().UpdateBools();

        try
        {
            DoneTutorial();
        }
        catch (Exception ex)
        {
            Debug.Log(ex.Message);
        }
    }

    public void DoneTutorial()
    {
        // Only send event once
        if (!finishedTutorial)
        {
            try
            {
                AnalyticsDelegator.Instance.FinishTutorial();
            }
            catch
            {
            }
        }

        this.finishedTutorial = true;
    }

    private IEnumerator AnimateArrow(GameObject arrow, float amplitude, int axis) {
        // axis 0 = x, axis 1 = y

        arrow.SetActive(true);

        RectTransform rectTransform = arrow.GetComponent<RectTransform>();
        // Save the original position for reference
        Vector2 originalPos = rectTransform.anchoredPosition;

        const float speed = 3f;      // Controls the speed of the oscillation

        // Animate horizontally
        if (axis == 0)
        {
            while (true)
            {
                // Calculate the new x offset using Mathf.Sin
                float offsetX = Mathf.Sin(Time.time * speed) * amplitude;

                // Update the anchored position while preserving the y-coordinate
                rectTransform.anchoredPosition = new Vector2(originalPos.x + offsetX, originalPos.y);

                // Wait until the next frame
                yield return null;
            }
        }
        // Animate vertically
        else
        {
            while (true)
            {
                // Calculate the new y offset using Mathf.Sin
                float offsetY = Mathf.Sin(Time.time * speed) * amplitude;

                // Update the anchored position while preserving the x-coordinate
                rectTransform.anchoredPosition = new Vector2(originalPos.x, originalPos.y + offsetY);

                // Wait until the next frame
                yield return null;
            }
        }
    }

    /*private IEnumerator FlashMessage(GameObject msg, int flashes, float interval) {
        for (int i = 0; i < flashes; i++) {
            msg.SetActive(false);
            yield return new WaitForSeconds(interval);
            msg.SetActive(true);
            yield return new WaitForSeconds(interval);
        }
    }

    private IEnumerator TypeOutMessage(string messageKey)
    {
        string messageToType = GetLocalizedValue(messageKey);

        instructionText.transform.parent.gameObject.SetActive(true);

        // Clear previous text
        instructionText.text = "";

        const float delay = 0.05f; // 20 characters per second

        string output = "";

        foreach (char letter in messageToType)
        {
            output += letter;
            instructionText.text = output + "|";

            yield return new WaitForSeconds(delay);
        }

        instructionText.text = output;
    }*/

    public void TellPlayerToMove() {
        Transform movementJoystick = JoystickMovement.Instance.transform;

        for (int i = 0; i != movementJoystick.childCount; i++)
        {
            movementJoystick.GetChild(i).localPosition = new(300, -540);
            movementJoystick.GetChild(i).gameObject.SetActive(true);
        }
    }

    public void ShowHowToPlayInstruction()
    {
        UIDelegation.Instance.RevealElement(instructionText);
    }

    public IEnumerator EncouragePlayerToTryAgain()
    {
        PlayerMovement playerMovement = PlayerMovement.Instance;

        LavaManager.Instance.pauseGame = true;
        playerMovement.completelyFreeze = true;

        tryAgainText.SetActive(true);

        // Reverse the lava back up
        Transform lava = LavaManager.Instance.transform;
        while (true)
        {
            // Move lava up
            lava.position += new Vector3(0, LavaManager.Instance.GetLavaSpeed(), 0);

            // Reverse the player
            if (playerMovement.lastMovements.Count > 0)
            {

                Vector2 direction = playerMovement.lastMovements[^1];

                float speed = playerMovement.GetSpeed() * LavaManager.Instance.GetSpeedModifier();
                playerMovement.rb.linearVelocity = new Vector2(
                    -direction.x * speed,
                    -direction.y * speed
                );

                // Vector.zero makes them face to the right
                if (direction != Vector2.zero)
                {
                    playerMovement.RotateVehicle(direction);
                }

                playerMovement.lastMovements.RemoveAt(playerMovement.lastMovements.Count - 1);
            }
            else
            {
                playerMovement.rb.linearVelocity = Vector2.zero;
            }

            if (lava.position.y >= playerMovement.transform.position.y + 100 && playerMovement.lastMovements.Count == 0)
            {
                break;
            }

            yield return new WaitForFixedUpdate();
        }

        tryAgainText.SetActive(false);

        playerMovement.completelyFreeze = false;
        LavaManager.Instance.pauseGame = false;
        LavaManager.Instance.encouragingPlayer = null;
    }

    public void LoadData(GameData data)
    {
        // Set up A/B
        string cohort = PlayerPrefs.GetString("Cohort", "No Cohort");

        if (cohort == "No Cohort")
        {
            System.Random cohortRNG = new();
            double rand = cohortRNG.NextDouble();

            // 35/15/35/15 split
            if (rand < 0.35)
            {
                cohort = "A";
            }
            else if (rand < 0.5)
            {
                cohort = "B";
            }
            else if (rand < 0.85)
            {
                cohort = "C";
            }
            else
            {
                cohort = "D";
            }

            PlayerPrefs.SetString("Cohort", cohort);
        }

        LavaManager.Instance.SetCohort(cohort);

        this.finishedTutorial = data.finishedTutorial;
        this.tutorialScreenIndex = data.tutorialScreenIndex;

        try
        {
            if (this.finishedTutorial)
            {
                return;
            }
        }
        catch
        {
            return;
        }

        if (tutorialScreenIndex == 0)
        {
            AnalyticsDelegator.Instance.StartTutorial();
        }

        StartCoroutine(DisplayTutorial());
    }

    public void SaveData(ref GameData data)
    {
        data.finishedTutorial = this.finishedTutorial;
        data.tutorialScreenIndex = this.tutorialScreenIndex;
    }

}