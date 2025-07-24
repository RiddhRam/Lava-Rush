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

    [Header("Scripts")]
    public SupplyCrateDelegator supplyCrateDelegator;

    [Header("Drone Upgrade Bay")]
    public GameObject pointToGarageArrow;

    [Header("Other")]
    public GameObject TutorialUIParent;
    public TextMeshProUGUI instructionText;
    public bool finishedTutorial;
    public int tutorialScreenIndex = 0; // Tracks the current tutorial screen
    private int highestLevelReached;

    [Header("Notice Icons")]
    public GameObject premiumShopNoticeIcon;

    [Header("UI Buttons")]
    public GameObject dailyChallengeButton;
    public GameObject dailyChallengePlaceholder;
    public GameObject supplyCrateButton;
    public GameObject adButton;

    private Coroutine arrowAnimation;
    private Coroutine typingMesssage;

    private IEnumerator DisplayTutorial()
    {
        // Wait for all items to be loaded
        yield return new WaitUntil(() => LoadingScreen.Instance.loadedItems >= LoadingScreen.Instance.totalItems);
        yield return new WaitForSeconds(0.5f);

        while (tutorialScreenIndex <= 12)
        {
            Debug.Log(tutorialScreenIndex);

            AnalyticsDelegator.Instance.TutorialStep(tutorialScreenIndex);

            /*
            // Load mine
            if (tutorialScreenIndex == 0)
            {
                // Wait for mine to load
                yield return new WaitUntil(() => refineryController.mineRenderer.mineInitialization != 0);
            }
            // Point to garage
            else if (tutorialScreenIndex == 1)
            {
                typingMesssage = StartCoroutine(TypeOutMessage("LET'S BUY OUR FIRST DRONE!"));

                PointToGarage();

                // Wait for panel to open
                yield return new WaitUntil(() => droneUpgradeBayPanel.activeSelf);

                if (arrowAnimation != null)
                {
                    StopCoroutine(arrowAnimation);
                }

                if (typingMesssage != null)
                {
                    StopCoroutine(typingMesssage);
                    instructionText.transform.parent.gameObject.SetActive(false);
                }

                pointToGarageArrow.SetActive(false);
            }
            // Buy a drone
            else if (tutorialScreenIndex == 2)
            {
                VehicleUpgradeBayManager.Instance.FlashDroneUpgradeButton();

                // Wait until purchase, or panel closes
                yield return new WaitUntil(() => VehicleUpgradeBayManager.Instance.BoughtOneDroneUpgrade() || !droneUpgradeBayPanel.activeSelf);

                VehicleUpgradeBayManager.Instance.flashButton = false;

                // Flash for flash to stop
                yield return null;
                yield return null;

                // If they closed the panel, drop back
                if (!droneUpgradeBayPanel.activeSelf)
                {
                    tutorialScreenIndex = 1;
                    continue;
                }
            }
            // Close garage
            else if (tutorialScreenIndex == 3)
            {
                VehicleUpgradeBayManager.Instance.FlashCloseButton();

                // Wait for garage to close
                yield return new WaitUntil(() => !droneUpgradeBayPanel.activeSelf);

                VehicleUpgradeBayManager.Instance.flashButton = false;

                // Flash for flash to stop
                yield return null;
                yield return null;
            }
            // Let player explore by themself for a bit. They buy some upgrades on their own, and then maybe run out of cash
            else if (tutorialScreenIndex == 4)
            {
                yield return new WaitUntil(() => RefineryUpgradePad.Instance.BoughtTenUpgrades() || (RefineryUpgradePad.Instance.BoughtThreeUpgrades() && ((double)PlayerState.Instance.GetUserCash() < RefineryUpgradePad.Instance.GetMaterialUpgradePrice(0))));
            }
            // Close panel
            else if (tutorialScreenIndex == 5)
            {
                refineryInstruction.SetActive(true);
                yield return new WaitUntil(() => !refineryUpgradeBayPanel.activeSelf || !OreDelegation.Instance.refineryAlternatePanel.activeSelf);
                refineryInstruction.SetActive(false);
            }
            // ENSURE that they bought at least 10
            else if (tutorialScreenIndex == 6)
            {
                yield return new WaitUntil(() => RefineryUpgradePad.Instance.BoughtTenUpgrades());
                refineryInstruction.SetActive(true);
            }
            // Point to refinery upgrades
            else if (tutorialScreenIndex == 7)
            {
                PointToProceed();

                // Wait for panel to open
                yield return new WaitUntil(() => refineryProceedPanel.activeSelf);
                refineryInstruction.SetActive(false);

                if (arrowAnimation != null)
                {
                    StopCoroutine(arrowAnimation);
                }

                pointToGarageArrow.SetActive(false);
            }
            else if (tutorialScreenIndex == 8)
            {
                // Tell player to upgrade their ore
                upgradeRefineryInstruction.SetActive(true);

                // Wait to tell the player to buy the profit ugrade
                yield return new WaitUntil(() => PlayerState.Instance.GetUserCash() >= VehicleUpgradeBayManager.Instance.firstProfitUpgradePrice || VehicleUpgradeBayManager.Instance.BoughtProfitUpgrade());

                // If already purchased then skip ahead
                if (VehicleUpgradeBayManager.Instance.BoughtProfitUpgrade())
                {
                    tutorialScreenIndex = 9;
                    continue;
                }

                upgradeRefineryInstruction.SetActive(false);

                StartCoroutine(FlashMessage(refineryInstruction, 3, 0.5f));
            }
            else if (tutorialScreenIndex == 9)
            {
                // If already purchased then skip ahead
                if (VehicleUpgradeBayManager.Instance.BoughtProfitUpgrade())
                {
                    tutorialScreenIndex = 10;
                    continue;
                }

                PointToGarage();

                // Wait for panel to open
                yield return new WaitUntil(() => droneUpgradeBayPanel.activeSelf);

                pointToGarageArrow.SetActive(false);

                // If they spent some, give them the rest that they need
                if (PlayerState.Instance.GetUserCash() < VehicleUpgradeBayManager.Instance.firstProfitUpgradePrice)
                {
                    PlayerState.Instance.AddCash(VehicleUpgradeBayManager.Instance.firstProfitUpgradePrice - (double)PlayerState.Instance.GetUserCash());
                }

                VehicleUpgradeBayManager.Instance.FlashProfitUpgradeButton();
            }
            else if (tutorialScreenIndex == 10)
            {
                // Wait for player to buy the upgrade
                yield return new WaitUntil(() => VehicleUpgradeBayManager.Instance.BoughtProfitUpgrade() || !droneUpgradeBayPanel.activeSelf);

                VehicleUpgradeBayManager.Instance.flashButton = false;

                // Player didn't buy upgrade
                if (!VehicleUpgradeBayManager.Instance.BoughtProfitUpgrade())
                {
                    tutorialScreenIndex = 9;
                    continue;
                }

                // Back to old instruction
                refineryInstruction.SetActive(false);
                upgradeRefineryInstruction.SetActive(true);

                VehicleUpgradeBayManager.Instance.FlashCloseButton();

                // Close panel
                yield return new WaitUntil(() => !droneUpgradeBayPanel.activeSelf);

                VehicleUpgradeBayManager.Instance.flashButton = false;
            }
            else if (tutorialScreenIndex == 11)
            {
                // Wait for player to buy max upgrades needed
                yield return new WaitUntil(() => RefineryUpgradePad.Instance.Bought25Upgrades());
            }
            else if (tutorialScreenIndex == 12)
            {
                PointToProceed();

                // Wait for panel to open
                yield return new WaitUntil(() => refineryProceedPanel.activeSelf);

                if (arrowAnimation != null)
                {
                    StopCoroutine(arrowAnimation);
                }

                pointToGarageArrow.SetActive(false);
            }

            tutorialScreenIndex++;*/
        }

        // Sync values
        GameObject.Find("Settings Delegator").GetComponent<SettingsDelegator>().UpdateBools();

        finishedTutorial = true;

        try
        {
            //PlayerState.Instance.RewardPlayerWithGems(10000, "YOU FINISHED THE TUTORIAL!");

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

    private IEnumerator FlashMessage(GameObject msg, int flashes, float interval) {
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
    }

    private void PointToGarage()
    {
        RectTransform arrowRT = pointToGarageArrow.GetComponent<RectTransform>();

        // Use bottom-stretch positioning
        arrowRT.anchorMin = new Vector2(0, 0); // left-bottom
        arrowRT.anchorMax = new Vector2(1, 0); // right-bottom
        arrowRT.pivot = new Vector2(0.5f, 0); // top center

        Vector2 p = arrowRT.anchoredPosition;

        p.y = 733f;
        arrowRT.anchoredPosition = p;

        arrowRT.offsetMin = new Vector2(374f, arrowRT.offsetMin.y);
        arrowRT.offsetMax = new Vector2(-1356f, arrowRT.offsetMax.y);

        arrowRT.rotation = Quaternion.Euler(0, 0, 180);

        arrowAnimation = StartCoroutine(AnimateArrow(pointToGarageArrow, 90, 1));
    }

    private void PointToProceed()
    {
        RectTransform arrowRT = pointToGarageArrow.GetComponent<RectTransform>();

        // Use top-stretch positioning
        arrowRT.anchorMin = new Vector2(0, 1); // left-top
        arrowRT.anchorMax = new Vector2(1, 1); // right-top
        arrowRT.pivot = new Vector2(0.5f, 1);   // top center

        Vector2 p = arrowRT.anchoredPosition;
        p.y = -1443;
        arrowRT.anchoredPosition = p;

        arrowRT.offsetMin = new Vector2(1580f, arrowRT.offsetMin.y);
        arrowRT.offsetMax = new Vector2(67f, arrowRT.offsetMax.y);

        arrowRT.rotation = Quaternion.Euler(0, 0, 0);

        arrowAnimation = StartCoroutine(AnimateArrow(pointToGarageArrow, 90, 1));
    }

    private string GetLocalizedValue(string key, params object[] args)
    {
        var table = LocalizationSettings.StringDatabase.GetTable("UI Tables");

        StringTableEntry entry = table.GetEntry(key); ;

        // If no translation, just return the key
        if (entry == null)
        {
            return string.Format(key, args);
        }

        // Use string.Format to replace placeholders with arguments
        return string.Format(entry.LocalizedValue, args);
    }

    public void TellPlayerToMove() {
        Transform movementJoystick = JoystickMovement.Instance.transform;
        
        for (int i = 0; i != movementJoystick.childCount; i++)
        {
            movementJoystick.GetChild(i).transform.localPosition = new(300, -540);
            movementJoystick.GetChild(i).gameObject.SetActive(true);
        }
    }

    public void LoadData(GameData data)
    {
        // Set up A/B
        string cohort = PlayerPrefs.GetString("Cohort", "No Cohort");

        if (cohort == "No Cohort")
        {
            System.Random cohortRNG = new();
            double rand = cohortRNG.NextDouble();

            if (rand < 0.25)
            {
                cohort = "A";
            }
            else if (rand < 0.5)
            {
                cohort = "B";
            }
            else if (rand < 0.75)
            {
                cohort = "C";
            }
            else
            {
                cohort = "D";
            }

            PlayerPrefs.SetString("Cohort", cohort);
        }

        TutorialUIParent.SetActive(true);

        this.finishedTutorial = data.finishedTutorial;
        this.tutorialScreenIndex = data.tutorialScreenIndex;

        // Hide supply crate, ad button and camera controls until second level. Hide proceed button until that step is ready.
        // Point to the drill if needed
        if (data.mineCount < 2)
        {
            supplyCrateButton.SetActive(false);
            adButton.SetActive(false);
        }

        // Hide daily challenge and target depth button until third level
        // Point to the drill if needed
        if (data.mineCount < 3)
        {
            dailyChallengeButton.SetActive(false);
            dailyChallengePlaceholder.SetActive(true);
        }

        this.highestLevelReached = data.mineCount;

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
        data.highestLevelReached = this.highestLevelReached;
    }

}