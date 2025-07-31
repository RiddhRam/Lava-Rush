using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameData
{
    // Make everything have [Serialize Field] or public or else it won't be loaded or saved
    // Not sure about [Serialize Field] in production, but it works in development
    // Public works in production for sure
    public string userCash;
    public string userXP;
    public string blocksMined;
    public string materialsSold;
    public string moneyEarned;
    public double highestMined;
    public List<string> vehiclesOwned;
    public string currentVehicle;
    
    // Helps with onboarding, we can track if its the first time a player reaches a new mine
    public int highestLevelReached;

    public bool finishedTutorial;
    public bool askedForReview;

    public int lastChallengeDate;
    public double[] challengeProgress;
    public bool[] challengeCollection;
    public int superChallengeTimer;
    public int dailyChallengeAllTimeLowestDepth;
    public double dailyChallengeHighestMined;

    public string userGems;
    public string gemsEarned;
    public long gemRewardsToCollect;

    public SerializableDictionary<string, int> powerUpgradeLevels;

    public int alltimeLowestDepth;

    public int tutorialScreenIndex;

    public int cratesAvailable;
    public int progressToNextCrate;

    public string userCredits;

    // The time the player last logged off
    public long offlineTime;

    // bp = Beta Player. 0 = not a beta player, 2 = beta player
    public int bp;

    // the first version (android bundle) id that this player last played on. Can also be found in CloudDelegator.cs
    public int id;

    public GameData() {
        // Starter cash
        this.userCash = "30000";
        this.userXP = "0";
        this.blocksMined = "0";
        this.materialsSold = "0";
        this.moneyEarned = "0";

        // This is just so the supply crates rewards and other things aren't too low
        this.highestMined = 10_000;
        
        this.vehiclesOwned = new List<string> { "GRINDER" };
        this.currentVehicle = "GRINDER";
        this.highestLevelReached = 0;

        this.finishedTutorial = false;
        this.askedForReview = false;
        this.lastChallengeDate = (int) (DateTime.UtcNow.Date - new DateTime(2024, 12, 8, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        this.challengeProgress = new double[6];
        this.challengeCollection = new bool[6];
        this.superChallengeTimer = 1200;
        this.dailyChallengeAllTimeLowestDepth = this.alltimeLowestDepth;
        this.dailyChallengeHighestMined = this.highestMined;

        this.userGems = "0";
        this.gemsEarned = "0";
        this.gemRewardsToCollect = 0;

        this.powerUpgradeLevels = new();

        this.alltimeLowestDepth = 0;

        this.tutorialScreenIndex = 0;

        this.cratesAvailable = 0;
        this.progressToNextCrate = 0;
        
        this.userCredits = "0";

        this.offlineTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        this.bp = 1;
        this.id = 1;
    }
}
