using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Localization.Tables;

public class DailyChallengeDelegator : MonoBehaviour, IDataPersistence
{
    private static DailyChallengeDelegator _instance;
    public static DailyChallengeDelegator Instance 
    {
        get  
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<DailyChallengeDelegator>();
            }
            return _instance;
        }
    }

    [Header("UI")]
    public TextMeshProUGUI dailyTimerText;
    public GameObject[] challengeButtons;
    [Header("Super Challenge Only")]
    public GameObject superChallengeStartButtonGO;
    public TextMeshProUGUI superChallengeStartButtonText;
    public Slider superChallengeSlider;
    public TextMeshProUGUI superChallengeTimerText;
    public TextMeshProUGUI superChallengeProgressText;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip audioClip;

    [Header("Extra")]
    public GameObject challengeNoticeIcon;

    // Generating challenges
    // Used to check index
    // THERES AN AVERAGE OF 2.7 ORES MINED PER CHUNK ROW
    private readonly string[] challengeTypes = { "COLLECT ALL DAILY CHALLENGES", "REACH {0} POINTS", "COLLECT {0} CASH", "EARN {0} TOTAL POINTS" };
    // This one is not related to challenge types, just order of challenges display
    private readonly int[] difficulty = { 8, 2, 3, 6, 4, 3 };
    private const int baseGemReward = 20;

    // Save these
    // Time user generated challenges in seconds, since last period
    private int lastChallengeDate;
    private double[] challengeProgress = new double[6];
    private bool[] challengeCollection = new bool[6];
    private readonly int superChallengeStartTimer = 1200;
    public int superChallengeTimer = 1200;
    // We save these at the start of each day that way the difficulties don't increase as the day goes on and the player plays more
    public int dailyChallengeAllTimeLowestDepth;
    public double dailyChallengeHighestMined;

    private DateTime endTime;
    private TimeSpan timeRemaining;
    private string timeString;

    private int initializeCount = 0;
    // initializeCount must be at least this number in order for daily challenges to initialize
    private const int minimumInitializeCount = 2;

    // Cache
    private Image[] challengeStatusIcons = new Image[6];
    private TextMeshProUGUI[] challengeTextMeshes = new TextMeshProUGUI[6];
    private TextMeshProUGUI[] rewardTextMeshes = new TextMeshProUGUI[6];
    private Slider[] challengeProgressSliders = new Slider[6];
    private TextMeshProUGUI[] challengeProgressSlidersText = new TextMeshProUGUI[6];
    // Can be retrieved through seed generation
    private int[] selectedChallenges = new int[6];
    private int[] challengeValues = new int[6];
    private int[] rewardAmounts = new int[6];
    private System.Random rng;

    void Awake() {
        for (int i = 0; i != challengeButtons.Length; i++) {
            challengeStatusIcons[i] = challengeButtons[i].transform.GetChild(0).GetChild(0).GetComponent<Image>();
            challengeTextMeshes[i] = challengeButtons[i].transform.GetChild(0).GetChild(1).GetChild(0).GetComponent<TextMeshProUGUI>();
            rewardTextMeshes[i] = challengeButtons[i].transform.GetChild(0).GetChild(2).GetChild(1).GetComponent<TextMeshProUGUI>();
            challengeProgressSliders[i] = challengeButtons[i].transform.GetChild(0).GetChild(1).GetChild(1).GetComponent<Slider>();
            challengeProgressSlidersText[i] = challengeButtons[i].transform.GetChild(0).GetChild(1).GetChild(1).GetChild(2).GetComponent<TextMeshProUGUI>();
        }
    }

    public void Initialize() {
        
        // Initialize is called twice, once from MineRenderer, one from here. Only initialize once both calls are made
        initializeCount++;
        if (initializeCount < minimumInitializeCount)
        {
            return;
        }
        
        // Load user's progress for today
        if (lastChallengeDate == TimeSinceBirthday())
        {
            GenerateChallenges(true);
        }
        // Its a new day, load new challenges
        else
        {
            GenerateChallenges(false);
        }

        SetDailyTimer();
        StartCoroutine(TimerController());
    }

    private IEnumerator TimerController() {
        while (true) {
            timeRemaining = endTime - DateTime.UtcNow;
            timeString = string.Format("{0:D2}:{1:D2}:{2:D2}", timeRemaining.Hours, timeRemaining.Minutes, timeRemaining.Seconds);
            dailyTimerText.text = GetLocalizedValue("RESETS IN {0}", timeString);

            if (timeRemaining.TotalSeconds <= 0) {
                ResetDailyChallenges();
                SetDailyTimer();
            }

            yield return new WaitForSecondsRealtime(1);
        }
    }

    private string GetLocalizedValue(string key, params object[] args)
    {
        var table = LocalizationSettings.StringDatabase.GetTable("UI Tables");

        StringTableEntry entry = table.GetEntry(key);;

        // If no translation, just return the key
        if (entry == null) {
            return string.Format(key, args);
        }

        // Use string.Format to replace placeholders with arguments
        return string.Format(entry.LocalizedValue, args);
    }

    public void SetDailyTimer() {
        DateTime now = DateTime.UtcNow;
        DateTime targetTime = new(now.Year, now.Month, now.Day, 12, 0, 0, DateTimeKind.Utc);

        // If the current time is already past 12:00 PM, set it for tomorrow
        if (now > targetTime) {
            targetTime = targetTime.AddDays(1);
        }

        endTime = targetTime;
    }

    public void GenerateChallenges(bool loading) {

        lastChallengeDate = TimeSinceBirthday();

        // New day, new targets
        if (!loading)
        {
            dailyChallengeAllTimeLowestDepth = -MineRenderer.Instance.GetAllTimeLowestDepth();
            dailyChallengeHighestMined = PlayerState.Instance.GetHighestMined();
        }

        if (dailyChallengeAllTimeLowestDepth <= 0)
        {
            dailyChallengeAllTimeLowestDepth = 10000;
        }

        // Don't set the last one
        for (int i = 0; i != selectedChallenges.Length; i++)
        {
            // Put seed inside brackets
            rng = new System.Random(lastChallengeDate + i);
            selectedChallenges[i] = rng.Next(1, challengeTypes.Length);

            // If its a super challenge, it can only be certain challenges
            if (i == 0)
            {
                int[] possibleValues = { 2, 3 };
                selectedChallenges[i] = possibleValues[rng.Next(0, possibleValues.Length)];
            }

            int goalAmount;

            // COLLECT ALL DAILY CHALLENGES
            if (selectedChallenges[i] == 0)
            {
                goalAmount = 5;
            }
            // REACH {0} POINTS
            else if (selectedChallenges[i] == 1)
            {
                goalAmount = rng.Next((int)(dailyChallengeAllTimeLowestDepth * 0.1), (int)(dailyChallengeAllTimeLowestDepth * 0.25));
                goalAmount = Math.Clamp(goalAmount, 0, 100_000);
            }
            // COLLECT {0} CASH
            else if (selectedChallenges[i] == 2)
            {
                goalAmount = rng.Next((int)(dailyChallengeHighestMined * 1), (int)(dailyChallengeHighestMined * 3));
                // Number may flip around to the negative if player reached a high number
                if (goalAmount < 0)
                {
                    goalAmount = int.MaxValue;
                }
                goalAmount = Math.Clamp(goalAmount, 0, 7_500_000);
            }
            // EARN {0} TOTAL POINTS
            else
            {
                goalAmount = rng.Next((int)(dailyChallengeAllTimeLowestDepth * 1), (int)(dailyChallengeAllTimeLowestDepth * 3));
                goalAmount = Math.Clamp(goalAmount, 0, 1_000_000);
            }

            goalAmount = RoundTo2SigDigs(goalAmount);

            // Determine goal
            challengeValues[i] = difficulty[i] * goalAmount;

            // Set value to 0 if new and show as uncollected
            if (!loading)
            {
                challengeProgress[i] = 0;
                challengeCollection[i] = false;

                challengeStatusIcons[i].color = new(255 / 255, 0, 0);
                challengeStatusIcons[i].transform.parent.parent.GetComponent<Button>().interactable = true;
            }

            // Determine reward
            rewardAmounts[i] = difficulty[i] * baseGemReward;
        }

        // Super challenge has increased rewards and difficulty (higher goal and limited time)
        challengeValues[0] = (int) (1.5f * challengeValues[0]);
        rewardAmounts[0] *= 2;
        // COMPLETE ALL DAILY CHALLENGES
        selectedChallenges[5] = 0;
        challengeValues[5] = 5;

        UpdateDisplay();
    }

    public void UpdateDisplay()
    {
        // Wait for everything to be initialized
        if (challengeTextMeshes[0] == null || initializeCount < minimumInitializeCount)
        {
            return;
        }

        string oreName = "";

        bool uncollectedReward = false;

        for (int i = 0; i != selectedChallenges.Length; i++)
        {
            // Clamp
            if (challengeProgress[i] > challengeValues[i])
            {
                challengeProgress[i] = challengeValues[i];
            }

            // Update the panel
            challengeTextMeshes[i].text = GetLocalizedValue(challengeTypes[selectedChallenges[i]], challengeValues[i], oreName);
            rewardTextMeshes[i].text = rewardAmounts[i].ToString();
            challengeProgressSliders[i].value = (float)challengeProgress[i] / challengeValues[i];
            challengeProgressSlidersText[i].text = Math.Floor(challengeProgress[i]).ToString();

            // Determine whether to notify player or not
            if (challengeProgress[i] >= challengeValues[i] && !challengeCollection[i])
            {
                uncollectedReward = true;
            }

            if (challengeProgress[i] != challengeValues[i])
            {
                challengeStatusIcons[i].color = new(255 / 255, 0, 0);
            }
            else
            {
                challengeStatusIcons[i].color = new(42 / 255f, 153 / 255f, 21 / 255f);
            }
        }

        if (uncollectedReward)
        {
            challengeNoticeIcon.SetActive(true);
        }
        else
        {
            challengeNoticeIcon.SetActive(false);
        }

        // These are not in the panel, these are in the menu
        superChallengeSlider.value = (float)challengeProgress[0] / challengeValues[0];
        superChallengeProgressText.text = challengeProgress[0].ToString();
    }

    public void MinedOres(Dictionary<string, int> quantities) {

        foreach (string key in quantities.Keys)
        {
            // Find all challenges which ask for mining ores
            for (int i = 0; i != selectedChallenges.Length; i++)
            {
                // If super challenge index, and super challenge is not active, skip
                if (i == 0 && (superChallengeTimer == superChallengeStartTimer || superChallengeTimer == 0))
                {
                    continue;
                }

                // Make sure its the collect cash challenge
                /*if (selectedChallenges[i] != 1 && selectedChallenges[i] != 2)
                {
                    continue;
                }
                if (selectedChallenges[i] == 1)
                {
                    challengeProgress[i] += quantities[key];
                }*/
            }
        }
    }

    public void DepthTraveled(int depthTraveled)
    {
        if (depthTraveled < 1)
        {
            return;
        }

        // Find all challenges which ask for traveling a certain distance
        for (int i = 0; i != selectedChallenges.Length; i++)
        {
            // If super challenge index, and super challenge is not active, skip
            if (i == 0 && (superChallengeTimer == superChallengeStartTimer || superChallengeTimer == 0))
            {
                continue;
            }

            // Make sure its the travel depth challenge
            if (selectedChallenges[i] != 3)
            {
                continue;
            }

            challengeProgress[i] += depthTraveled;
        }
    }

    public void NewDepthReached(int newDepth)
    {
        // Find all challenges which ask for reaching a certain depth
        for (int i = 0; i != selectedChallenges.Length; i++)
        {
            // If super challenge index, and super challenge is not active, skip
            if (i == 0 && (superChallengeTimer == superChallengeStartTimer || superChallengeTimer == 0))
            {
                continue;
            }
            
            // Make sure its the reach depth challenge
            if (selectedChallenges[i] != 1)
            {
                continue;
            }

            // If new depth is better
            if (newDepth > challengeProgress[i])
            {
                challengeProgress[i] = newDepth;
            }
        }
    }

    public void CollectedCash(double cashEarned)
    {
        // Find all challenges which ask for collecting cash
        for (int i = 0; i != selectedChallenges.Length; i++)
        {
            // If super challenge index, and super challenge is not active, skip
            if (i == 0 && (superChallengeTimer == superChallengeStartTimer || superChallengeTimer == 0))
            {
                continue;
            }

            // Make sure its the collect cash challenge
            if (selectedChallenges[i] != 2)
            {
                continue;
            }

            challengeProgress[i] += cashEarned;
        }
    }

    public void CollectReward(int challengeIndex)
    {
        if (challengeProgress[challengeIndex] != challengeValues[challengeIndex])
        {
            return;
        }

        PlayerState.Instance.AddGems((long)rewardAmounts[challengeIndex]);
        DisableChallengeButton(challengeIndex);
        challengeProgress[5]++;

        AudioDelegator.Instance.PlayAudio(audioSource, audioClip, 0.5f);

        AnalyticsDelegator.Instance.CollectChallengeReward(selectedChallenges[challengeIndex]);

        UpdateDisplay();
    }

    private void DisableChallengeButton(int challengeIndex)
    {
        challengeStatusIcons[challengeIndex].transform.parent.parent.GetComponent<Button>().interactable = false;
        challengeCollection[challengeIndex] = true;
    }

    private int TimeSinceBirthday() {
        return (int)(DateTime.UtcNow.Date - new DateTime(2024, 12, 8, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
    }

    public void StartSuperChallenge() {
        StartCoroutine(CountdownSuperChallengeTimer(superChallengeStartTimer));
        AnalyticsDelegator.Instance.StartSuperChallenge(selectedChallenges[0]);
    }

    private IEnumerator CountdownSuperChallengeTimer(int startTime) {
        superChallengeTimer = startTime;
        int minutes;
        int seconds;

        superChallengeStartButtonGO.GetComponent<Button>().interactable = false;
        superChallengeSlider.gameObject.SetActive(true);
        superChallengeTimerText.gameObject.SetActive(true);

        // Wait for initialization
        while (initializeCount < minimumInitializeCount)
        {
            yield return null;
        }

        while (superChallengeTimer > 0 && challengeProgress[0] < challengeValues[0])
        {
            superChallengeTimer--;
            // Calculate minutes and seconds
            minutes = superChallengeTimer / 60;
            seconds = superChallengeTimer % 60;
            superChallengeTimerText.text = $"{minutes}:{seconds:D2}";
            superChallengeStartButtonText.text = $"{minutes}:{seconds:D2}";
            yield return new WaitForSeconds(1f);
        }

        superChallengeSlider.gameObject.SetActive(false);
        superChallengeTimerText.gameObject.SetActive(false);
        
        if (challengeProgress[0] < challengeValues[0]) {
            challengeProgress[0] = 0;
            superChallengeStartButtonGO.GetComponent<Button>().interactable = true;
        } else {
            // If successfully completed then log how long it took
            AnalyticsDelegator.Instance.CompleteSuperChallenge(selectedChallenges[0], superChallengeTimer);
        }

        superChallengeStartButtonText.text = "START";

        UpdateDisplay();
    }

    private void ResetDailyChallenges() {
        superChallengeTimer = 0;

        GenerateChallenges(false);
    }

    private int RoundTo2SigDigs(int number)
    {
        if (number == 0) return 0;

        int digits = (int)Math.Floor(Math.Log10(Math.Abs(number))) + 1;
        int factor = (int)Math.Pow(10, digits - 2);
        return Math.Sign(number) * ((Math.Abs(number) + factor / 2) / factor) * factor;
    }

    public void LoadData(GameData data)
    {
        // Initialization happens in mine renderer, this just loads the data
        this.lastChallengeDate = data.lastChallengeDate;
        this.challengeProgress = data.challengeProgress;
        this.challengeCollection = data.challengeCollection;
        this.superChallengeTimer = data.superChallengeTimer;
        this.dailyChallengeAllTimeLowestDepth = data.dailyChallengeAllTimeLowestDepth;
        this.dailyChallengeHighestMined = data.dailyChallengeHighestMined;

        // Don't let players collect a reward if already collected
        for (int i = 0; i != challengeCollection.Length; i++)
        {
            if (challengeCollection[i])
            {
                DisableChallengeButton(i);

                if (i == 0)
                {
                    superChallengeStartButtonGO.SetActive(false);
                }
            }
        }

        // If challenge timer is running, and the reward was not collected yet
        if (superChallengeTimer < superChallengeStartTimer && !challengeCollection[0])
        {
            StartCoroutine(CountdownSuperChallengeTimer(superChallengeTimer));
        }

        Initialize();
    }

    public void SaveData(ref GameData data)
    {
        data.lastChallengeDate = this.lastChallengeDate;
        data.challengeProgress = this.challengeProgress;
        data.challengeCollection = this.challengeCollection;
        data.superChallengeTimer = this.superChallengeTimer;
        data.dailyChallengeAllTimeLowestDepth = this.dailyChallengeAllTimeLowestDepth;
        data.dailyChallengeHighestMined = this.dailyChallengeHighestMined;
    }
}