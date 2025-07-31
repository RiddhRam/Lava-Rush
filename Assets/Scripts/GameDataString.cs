[System.Serializable]
public class GameDataString
{
    // This is going to be treated as a json version of GameData for when loading the game
    public string userCash;
    public string userXP;
    public string blocksMined;
    public string materialsSold;
    public string moneyEarned;
    public string highestMined;
    
    public string vehiclesOwned;
    public string currentVehicle;

    public string highestLevelReached;

    public string finishedTutorial;
    public string askedForReview;
    public string lastChallengeDate;
    public string challengeProgress;
    public string challengeCollection;
    public string superChallengeTimer;
    public string dailyChallengeAllTimeLowestDepth;
    public string dailyChallengeHighestMined;

    public string userGems;
    public string gemsEarned;
    public string gemRewardsToCollect;

    public string powerUpgradeLevels;

    public string alltimeLowestDepth;

    public string tutorialScreenIndex;

    public string cratesAvailable;
    public string progressToNextCrate;

    public string userCredits;

    public string offlineTime;
    
    public string bp;
    public string id;

    public GameDataString() {
    }
}
