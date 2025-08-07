using System.Collections;
using System.Numerics;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

public class SupplyCrateDelegator : MonoBehaviour, IDataPersistence
{
    private static SupplyCrateDelegator _instance;
    public static SupplyCrateDelegator Instance 
    {
        get  
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<SupplyCrateDelegator>();
            }
            return _instance;
        }
    }

    [Header("UI")]
    public GameObject openCratePanel;
    public GameObject extractingSuppliesPanel;
    public GameObject collectRewardPanel;
    public GameObject doubleRewardsButtons;

    public TextMeshProUGUI[] crateDisplays;
    public Slider crateExtractionProgressBar;
    public TextMeshProUGUI crateExtractionPercentageText;

    public TextMeshProUGUI cashReward;
    public TextMeshProUGUI gemReward;

    public Slider[] metersNeededBars;
    public TextMeshProUGUI metersNeededMiniBarText;
    public TextMeshProUGUI metersNeededMainBarText;

    public GameObject crateNoticeIcon;

    [Header("Audio")]
    public AudioClip crateUnlockSoundEffect;
    public AudioSource UISoundEffects;

    private BigInteger cashRewardAmount;
    private BigInteger gemRewardAmount;

    private int cratesAvailable = 1;
    private int progressToNextCrate = 0;
    private const int metersNeededToDestroy = 3000;

    PlayerState playerState;

    private bool disableAds = false;
    private bool adWatchedAlready = false;

    public void UpdateMetersNeededBars()
    {
        int metersLeft = metersNeededToDestroy - progressToNextCrate;

        for (int i = 0; i != metersNeededBars.Length; i++)
        {
            metersNeededBars[i].value = (float)progressToNextCrate / metersNeededToDestroy;
        }

        metersNeededMiniBarText.text = metersLeft.ToString();
        metersNeededMainBarText.text = GetLocalizedValue("{0} POINTS LEFT", metersLeft);
    }

    public void UpdateProgressToNextCrate(int amount, bool updateDisplays) {
        progressToNextCrate = amount;
        CheckIfEarnedNewCrate(updateDisplays);
    }

    public void ChangeProgressToNextCrate(int amount, bool updateDisplays) {
        progressToNextCrate += amount;
        CheckIfEarnedNewCrate(updateDisplays);
    }

    public void CheckIfEarnedNewCrate(bool updateDisplays = true) {
        // If we haven't earned a crate yet
        if (progressToNextCrate < metersNeededToDestroy)
        {
            if (updateDisplays)
            {
                UpdateMetersNeededBars();
            }
            
            return;
        }

        ChangeCrateCount(1, updateDisplays);
        // Doesn't cause an infinite recursion loop because of the if statement above
        UpdateProgressToNextCrate(0, updateDisplays);
    }

    public void UpdateCrateCount(int newCount) {
        cratesAvailable = newCount;
        UpdateCrateDisplay();
    }

    public void ChangeCrateCount(int amount, bool updateDisplays) {
        cratesAvailable += amount;

        if (updateDisplays)
        {
            UpdateCrateDisplay();
        }
    }

    public void UpdateCrateDisplay() {
        string cratesAvailableText = cratesAvailable.ToString();
        for (int i = 0; i != crateDisplays.Length; i++) {
            crateDisplays[i].text = cratesAvailableText;
        }

        if (cratesAvailable > 0) {
            crateNoticeIcon.SetActive(true);
        } else {
            crateNoticeIcon.SetActive(false);
        }
    }

    public void OpenAllCrates() {
        if (cratesAvailable <= 0) {
            UIDelegation.Instance.ShowError("NO CRATES AVAILABLE!");
            return;
        }
        StartOpeningCrate(true);
    }

    public void OpenOneCrate() {
        if (cratesAvailable <= 0) {
            UIDelegation.Instance.ShowError("NO CRATES AVAILABLE!");
            return;
        }
        StartOpeningCrate(false);
    }

    public void StartOpeningCrate(bool openAll) {
        openCratePanel.SetActive(false);
        extractingSuppliesPanel.SetActive(true);

        StartCoroutine(CrateExtraction(openAll));
    }

    private IEnumerator CrateExtraction(bool openAll) {
        adWatchedAlready = false;
        
        float duration = 5.0f; // Duration of the increase in seconds
        float elapsed = 0f;
        float extractionProgress;

        AudioDelegator.Instance.PlayAudio(UISoundEffects, crateUnlockSoundEffect, 1);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            extractionProgress = (int) Mathf.Lerp(0, crateExtractionProgressBar.maxValue, elapsed / duration);

            crateExtractionProgressBar.value = extractionProgress;

            // Round up to nearest int
            crateExtractionPercentageText.text = Mathf.CeilToInt(extractionProgress * 100 / crateExtractionProgressBar.maxValue) + "%";

            yield return null; // Wait for the next frame
        }

        crateExtractionProgressBar.value = crateExtractionProgressBar.maxValue;
        crateExtractionPercentageText.text = "100%";

        System.Random random = new System.Random();

        // Randomly choose reward amounts
        // Cash reward is based on the highest value of ores the player mined in a single mine
        double minReward = playerState.GetHighestMined() * 0.1;
        double maxReward = playerState.GetHighestMined() * 0.2f;

        double rawCashReward = minReward + random.NextDouble() * (maxReward - minReward);
        cashRewardAmount = new BigInteger(rawCashReward);
        gemRewardAmount = random.Next(7, 12);

        if (openAll) {
            cashRewardAmount *= cratesAvailable;
            gemRewardAmount *= cratesAvailable;
            try {
                AnalyticsDelegator.Instance.OpenCrate(cratesAvailable);
            } catch {
            }

            UpdateCrateCount(0);
        } else {
            try {
                AnalyticsDelegator.Instance.OpenCrate(1);
            } catch {
            }

            ChangeCrateCount(-1, true);
        }

        cashReward.text = playerState.FormatPrice(cashRewardAmount);
        gemReward.text = playerState.FormatPrice(gemRewardAmount);

        if (Application.internetReachability != NetworkReachability.NotReachable && !disableAds) {
            doubleRewardsButtons.SetActive(true);
        }

        extractingSuppliesPanel.SetActive(false);
        collectRewardPanel.SetActive(true);
    }

    public void CollectRewards() {
        playerState.AddCash((long) cashRewardAmount);
        playerState.AddGems((long) gemRewardAmount);

        cashRewardAmount = 0;
        gemRewardAmount = 0;

        collectRewardPanel.SetActive(false);
        openCratePanel.SetActive(true);
    }

    public void DoubleRewardsActivated() {
        adWatchedAlready = true;
        cashRewardAmount *= 2;
        gemRewardAmount *= 2;

        cashReward.text = playerState.FormatPrice(cashRewardAmount);
        gemReward.text = playerState.FormatPrice(gemRewardAmount);

        if (!disableAds) {
            doubleRewardsButtons.SetActive(false);
        }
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

    public int GetCratesAvailable() {
        return cratesAvailable;
    }
    
    public void LoadData(GameData data)
    {
        playerState = PlayerState.Instance;

        disableAds = true;
        
        this.cratesAvailable = data.cratesAvailable;
        this.progressToNextCrate = data.progressToNextCrate;

        if (progressToNextCrate > metersNeededToDestroy)
        {
            progressToNextCrate = metersNeededToDestroy;
        }

        UpdateCrateCount(cratesAvailable);
        UpdateProgressToNextCrate(progressToNextCrate, true);
    }

    public void SaveData(ref GameData data)
    {
        data.cratesAvailable = this.cratesAvailable;
        data.progressToNextCrate = this.progressToNextCrate;
    }
}