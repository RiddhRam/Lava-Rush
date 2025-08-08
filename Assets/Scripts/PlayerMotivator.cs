using TMPro;
using UnityEngine;
using System;
using System.Collections;

public class PlayerMotivator : MonoBehaviour
{
    [Header("UI")]
    public GameObject scoreToBeatPanel;
    public GameObject personalChallengePanel;

    [Header("Score to beat")]
    public TextMeshProUGUI otherPlayerNameText;
    public TextMeshProUGUI otherPlayerBestScoreText;
    public TextMeshProUGUI scoreRemainingText;

    [Header("Personal Challenge")]
    public TextMeshProUGUI challengeDescription;
    public TextMeshProUGUI progressLeftText;

    System.Random rng = new();

    private static readonly string[] botNames = {
        "Crimson", "Rusty", "Lunar", "Solar", "Astro", "Quantum",
        "Nova", "Phantom", "Obsidian", "Cobalt", "Plasma", "Ironclad",
        "Zephyr", "Void", "Gritty", "Vortex", "Redshift", "Orbital",
        "Radiant", "Pyro", "Blazing", "Silent", "Nebula", "Electric",
        "Shadow", "Frozen", "Glitchy", "Titan", "Infernal", "Chrome",
        "Echo", "Warped", "Venomous", "Hazard", "Stellar", "Jaded",
        "Atomic", "Grim", "Pixelated", "Blistered", "Cyber", "Fractal",
        "Miner", "Rover", "Seeker",
        "Pioneer", "Scout", "Prospector", "Nomad", "Quaker", "Astronaut",
        "Digger", "Crawler", "Core", "Reactor", "Golem", "Harvester",
        "Excavator", "Sentinel", "Warden", "Breaker", "Scraper", "Forager",
        "Smelter", "Raider", "Assembler", "Tracer", "Forgemaster", "Grinder",
        "Operator", "Runner", "Chiseler", "Refiner", "Surveyor", "Plunderer",
        "Reclaimer", "Destructor", "Engineer", "Drifter", "Observer", "Stalker",
        "M1ner", "D1gg3r", "R0verX", "B00t404", "Dr1ll3r", "Nom4d",
        "Qw4ker", "H4ulr", "S3eker", "Gr1nder", "Ph4ntom", "Xpl0rer",
        "AstroN0m", "Obsid1an", "R3dsh1ft", "C0reBrkr", "Fr4ct4l",
        "Harv3ster", "D1v3r", "R0gueX", "W4rpdriv3", "G1itch", "V01dX",
        "Tr4cer77", "Bl1zz4rd", "Chrom3X", "Re4ct0r9", "V0rt3x99", "P1x3l",
        "Ember", "Tectonic", "Pulsar", "Nebulark", "Solaris", "Quasar",
        "Turbine", "Maelstrom", "Flux", "Oblivion", "Rift", "Singularity",
        "Eclipse", "Pyronova", "Thunderstrike", "Sentient", "Overdrive", "Chrono",
        "Blitz", "Warpcore", "Circuit", "Voltage", "Nanite", "Zenith",
        "Helion", "Omicron", "Catalyst", "Dynamo", "Onyx", "Phazer",
        "Reverberate", "Cryo", "Mecha", "Spectron", "Monolith", "Ether",
        "Gyrator", "Vanguard", "Titanium", "Mach", "Overseer", "Resonance",
        "Serrator", "Pulsewave", "Sonic", "Forgecore", "Amplify", "Kinetix",
        "Neutron", "Plasmonic", "Metron", "Ionic", "Havoc", "Zenon",
        "Stratos", "Hyperion", "Synthetix", "Photon", "Spectra", "Fusion",
        "Aegis", "Kryptron", "Shredder", "OblivionX", "Syphon", "Hydron",
        "Nexon", "Xenotron", "Etherion", "Velocitron", "Vortexus", "Catalyx",
        "Synthar", "Axion", "Dimensia", "Polaron", "HorizonX", "Ruptor",
        "Exotron", "Silicore", "Nocturn", "Halcyon", "Excalibur", "Typhon",
        "EchoCore", "NeonEdge", "ChronoX", "Celestus", "Pyrevolt", "Stormdrift",
        "Dreadnought", "Evolvion", "Voltar", "Strikron", "Roguewave", "Cipheron",
        "Glacion", "HyperCore", "Tesseract", "Omniflare", "Infernix", "Mechara",
        "Nucleon", "Skybreaker", "Voidstorm", "Cyclonix", "Oblivix", "Fission",
        "T3rra", "D3f1ler", "M3chX", "Crat3r", "Bl4st0ff", "F1ss10n", "Ast3r01d99",
        "T0rqu3", "Xen0nX", "Hydr0Ph4z3", "P3rmafrost", "L4vafl0w", "N3bularX",
        "Cyb3rnaut", "Quantum99", "R3nd3rX", "Z3r0P01nt", "Excav8r", "Thr4sh3r",
        "T1m3warp", "S0n1cX", "W4rpg4te", "Ragnar0k", "Pyr0x", "Dr4g0nB0t",
        "BlackH0l3", "V3l0c1tr0n", "R4d10act1v3", "Synth3X", "Turb0C0r3", "H3llfir3",
        "Gl4c14l", "Xpl01t3r", "M0chafl3re", "N1ghtSh4d3", "D3m0n1cX", "Puls4r99",
        "C0sm0tr0n", "D4t4M1n3r", "T3kn0M4ncer", "X-t3rmin8r", "Crypt0X", "F1r3wallX",
        "Bl1tzkr13g", "Str4t0blast", "C3l3st14lX", "Ph0t0nDr1ft", "T0rment0r", "V0rax",
        "Ex0G3n", "Lun4rM3ch", "D3struct0rX", "Havoc99", "M0n0l1thX", "Solara", "Nebulite",
        "Quantara", "Eclipseon", "Marsforge", "Orbitron",  "Fizzcrank",
        "Gravion", "Celestior", "Voidcore", "Exohelm", "Starforge", "Zenithal",
        "Planetrak", "Lunaris", "Orbex", "Pulsanova", "Aerion", "Astrogon",
        "Thrustar", "Galaxior", "Scrapline", "Steeljaw", "Rustclank", "Coregrind",
        "Drillbit", "Rockmaw", "Depthcrawler", "Ironbore", "Gritforge", "Shaftwalker",
        "Coremauler", "Deepgrip", "Crustpiercer", "Burrower", "Gunkrake",
        "Tunneljaw", "Maghammer", "Coregnaw", "Crushunit", "Codeburn", "SyntaxX",
        "Bytevoid", "Hackbit", "Packetstorm", "Glitchphase", "Compilr", "Databurn",
        "Cryptron", "0vercrank", "Err0rUnit", "Ramcore", "Debugga", "Fragloop",
        "S3gm3ntX", "Nullwave", "Cr4shdr1ll", "M4lfunct", "Bitm4sk", "C0d3Wr3ck",
        "M1n3R4g3", "Dr1ftX99", "Cl4wB0t", "R0ck3tM1n3", "N0D3cr4ck", "T3rr4Dr1ll",
        "R3kt0r", "S1l1c0nX", "V01dR1pp3r", "D34dB00t", "Gr1mF1nn", "Sh4d0wC0r3",
        "Sp1nDr1ll", "R4v3nM3ch", "M1n3flare", "Carb0nCr0wl", "Xcv8Roid", "D3pthC0de",
        "PlasmGr1nd", "T1nkrX", "Thudbrick", "Vantabot", "Blortok", "Greeblor",
        "Hexnut", "Plink99", "Drubbler", "Torqueleech", "Yttrion", "Ogranik",
        "Drossel", "Splinewalker", "Bronzorb", "Nokturne", "Frakspur", "Grundlebot",
        "Screevix", "Dustwhirl", "Squirmatron", "Bytequake", "CryoCore", "SynthForge",
        "Mechaweld", "Nanoflux", "Voxcircuit", "ExoShaft", "Rustpulse", "W4rpOre",
        "Zerobit", "V1rusPrime", "Pulsebyte", "Nanonite", "GhostProc", "Bitrend",
        "LagSpike", "HaxxorX", "KernelDrill", "C0d3spl1n3", "Crypt0burn", "Datawr4ck",
        "Glitchnode", "NullForge", "Shaftcore", "Quakejaw", "Tunnelgrind", "Orevex",
        "Drillquake", "Grindjaw", "Loadcore", "Tectodrill", "Ravencore", "Dredgebot",
        "Ironpick", "Corelatch", "Shovax", "Graveldent", "Deepburrow", "Substrator",
        "Excavix", "Pitburner", "Stratavore", "Chasmwalker", "Corehound", "Smeltlock",
        "Subcore", "Drillstorm", "Tremorclank", "Dustcrank", "Blastjaw", "Forgeleech",
        "Pickshard", "Hackminr", "Tunnellite", "Gravshift", "Bytecrack", "Frackbyte",
        "Nodeclank", "Burrowcore", "Voidminer", "EchoDrill", "Bitshredder", "Rubble",
        "Gritunit", "Shattercore", "Digipick", "Lodebyte", "Orebit", "Rocktide",
        "Downbit", "Clangbo", "Breachcore", "Furnix", "V1b3drill", "Fractanite",
        "SubnetX", "Blazebore", "TunnelByte", "Plasmcore", "Thumpjaw", "Ramshard",
        "Forkbit", "MagForge", "Crackrake", "Xtractron", "Shardflux", "Corefuse",
        "DrillNova", "orock", "Wrenchbit", "Datadent", "TremorX", "Krushbyte",
        "Burstrak", "Shov3lr", "Coalbolt", "Plasmweld", "Nodeflare", "Pitshift",
        "Drivax", "Drillgeist", "Voidclank", "Orecrank", "Dustprobe", "Mineweld",
        "Shatter", "Warpforge", "EchoNode", "Cryptforge", "Crackbit", "V0ltbore",
        "Dr1llwr4th", "Fract0byte", "DataSp1ke", "Br3achdrill", "Gl1tchr1ft", "Excavatr0n",
        "Sm3ltByte", "Foragron", "Weldshift", "Dr3dgex", "Coreb1t3", "Bitcr4wl", "LavaCoreX",
        "Downshard", "Sp1kegr1nd", "Ramgrind", "Tunnelbit", "Nodebreaker", "Shockcrank",
        "Ch4smX", "Cr4ck3r", "Grittr0n", "Boltjaw", "Ironcrawl", "Spl1nt3r", "Orekn1ght",
        "Zer0core", "Nodev1per", "Tunnelclaw", "SubterraX", "Obsidrax", "Nanogrind",
        "Slic3o", "Strataclaw", "Hackjaw", "Borift", "Crustmole", "GravforgeX",
        "Excavat3r77", "B1tburn", "CryoD1g", "Rockbyte", "Gnashunit", "S0ilburst",
        "Corebl1tz", "Faultbt", "D3pthshock", "B0rex", "R1ftbit", "VoidripperX",
        "Downclank", "Sh3arot", "Orew1zard", "D3epFl4re", "Smeltbyte", "Tunn3lDr0id",
        "Wrenchflux", "Gritslicer", "VoidB0t99", "F1ssot", "Axebot", "Depthbore",
        "Rockgr1nd", "B1tm4gnet", "Tect0buster", "Tr3morphase", "Furnacrusher", "OreSurge",
        "Chasmf1re", "Frackture", "Spl1nto", "Downbit3", "Mechdenter", "Loadsplit",
        "Magdriller", "Voltb0re", "Voidgrindr", "CorejawX", "B0tM1ner", "Thrashtr0n",
        "Subb0tX", "Tectonizer", "R0ckBr34k3r", "M1nerCl4nk", "NullM1ner", "Shaftb1t",
        "Dr1llburst", "Burrowb1t3", "MineR0v3", "Blastshaft", "Sk1ncr4per", "StrataSp1n",
        "OreJawz", "L0wbit", "Trenchcore", "Krankforge", "RubbleClank", "Chiselcore",
        "Fragmentor", "IroncoreX", "Digiz3r0", "Faultline", "Coreshock", "Tectogrid",
        "Draggat", "Voltrench", "Crackcore", "Cl4nkb1t", "Tunn3lJaw", "Xpl0drill",
        "Rustw0rm", "Tremorbolt", "Rubblebyte", "Voidtick", "Crushblitz", "Gritchurn",
        "Corequake", "B1tf0ssil", "Chasmflare", "Crush99", "Sh4ftsm4sh", "Xdr1ll3r",
        "Depthfury", "Gr1tcr4wl", "Frackbl4st", "Dr1llsp1n", "Cryoclaw", "Loadgr1p",
        "Tunnelcrack", "R1ftzone", "Slagot", "B0r3storm", "Oreblitz", "Magcrush",
        "Shatterminr", "Mechfract", "Digg0tron", "Pulverizer", "StrataX", "Downsplit",
        "Clunkbyte", "Subm3ch", "Gritstream", "Slicebore", "Gouget", "Blastknuckle",
        "Corepit", "BurnboX", "Shaftb1nder", "Flaregr1nd", "Fr4ckstorm", "WeldcoreX",
        "D3pthslicer", "LoadbitX", "Corecl4w", "Plungebit", "H4mmerJaw", "Moltenr1ft",
        "ExoCore", "Grimjaw", "Mineflare", "Cl4nkburst", "Nullshred", "Bytefracture",
        "Excavatik", "Tunnelcrusher", "Ironshifter", "Forgebyte", "Faultbreaker",
        "MinecrushX", "LavaChurn", "Blasterclank", "Shaftstrike", "Tect0flare",
        "Tunn3lshock", "Pickblitz", "Rustquake", "Coalstorm", "Fractunit", "Splint3rdrill",
        "Pitblast", "Shockvane", "D1ggrX", "OverburdenX", "Smashbit", "VoidScrap",
        "Oregrinder", "Deepbit", "Voltagrind", "Ironburst", "ShardbX", "Nodeblaster",
        "Bitstrike", "Rocksplit", "Drillblitz", "Nulljaw", "Fraybt", "Orelock",
        "Tunnelthrasher", "QuakeSp1n", "Depthjaw", "Datashard", "Gritpulse", "Burrowburn",
        "Oreburst", "M1n3sl4sh"
    };

    void Awake()
    {

        // 34% chance of showing player bot's score they need to beat
        if (rng.NextDouble() < 0.66)
        {
            scoreToBeatPanel.SetActive(true);
            StartCoroutine(ManageOtherPlayerHighScore());
        }
        // 66% chance of getting a personal
        else
        {
            personalChallengePanel.SetActive(true);
            // 50% chance of getting the depth based challenge
            if (rng.NextDouble() < 0.5f)
            {
                StartCoroutine(ManageDepthChallenge());
            }
            // 50% change of getting the cash based challenge
            else
            {
                StartCoroutine(ManageCashChallenge());
            }
        }
    }

    private IEnumerator ManageOtherPlayerHighScore()
    {
        yield return new WaitUntil(() => LoadingScreen.Instance.loadedItems >= LoadingScreen.Instance.totalItems);

        // Don't show in tutorial
        if (!TutorialManager.Instance.finishedTutorial)
        {
            scoreToBeatPanel.SetActive(false);
            yield break;
        }

        otherPlayerNameText.text = botNames[rng.Next(0, botNames.Length - 1)];
        double otherPlayerBestScore = Math.Floor(-MineRenderer.Instance.GetAllTimeLowestDepth() * (0.6 + rng.NextDouble() * 0.2));
        otherPlayerBestScoreText.text = PlayerState.Instance.GetLocalizedValue("BEST: {0}", otherPlayerBestScore);

        Transform playerTransform = PlayerMovement.Instance.transform;

        while (-PlayerMovement.Instance.GetLowestDepth() < otherPlayerBestScore)
        {
            scoreRemainingText.text = PlayerState.Instance.GetLocalizedValue("{0} POINTS LEFT", otherPlayerBestScore + PlayerMovement.Instance.GetLowestDepth());
            yield return null;
        }

        PlayerState.Instance.AddGems(400);
        scoreToBeatPanel.SetActive(false);
    }

    private IEnumerator ManageDepthChallenge()
    {
        yield return new WaitUntil(() => LoadingScreen.Instance.loadedItems >= LoadingScreen.Instance.totalItems);

        // Don't show in tutorial
        if (!TutorialManager.Instance.finishedTutorial)
        {
            personalChallengePanel.SetActive(false);
            yield break;
        }

        double scoreToReach = Math.Floor(-MineRenderer.Instance.GetAllTimeLowestDepth() * (0.2 + rng.NextDouble() * 0.2));
        challengeDescription.text = PlayerState.Instance.GetLocalizedValue("REACH {0} POINTS", scoreToReach);

        while (-PlayerMovement.Instance.GetLowestDepth() < scoreToReach)
        {
            progressLeftText.text = PlayerState.Instance.GetLocalizedValue("{0} POINTS LEFT", scoreToReach + PlayerMovement.Instance.GetLowestDepth());
            yield return null;
        }

        PlayerState.Instance.AddGems(30);
        personalChallengePanel.SetActive(false);
    }
    
    private IEnumerator ManageCashChallenge()
    {
        yield return new WaitUntil(() => LoadingScreen.Instance.loadedItems >= LoadingScreen.Instance.totalItems);

        // Don't show in tutorial
        if (!TutorialManager.Instance.finishedTutorial)
        {
            personalChallengePanel.SetActive(false);
            yield break;
        }

        double scoreToReach = Math.Floor(PlayerState.Instance.GetHighestMined() * (0.2 + rng.NextDouble() * 0.2));
        challengeDescription.text = PlayerState.Instance.GetLocalizedValue("COLLECT {0} CASH", scoreToReach);

        while (MineRenderer.Instance.currentMineValue < scoreToReach)
        {
            progressLeftText.text = PlayerState.Instance.GetLocalizedValue("{0}", scoreToReach - MineRenderer.Instance.currentMineValue);
            yield return null;
        }
        
        PlayerState.Instance.AddGems(30);
        personalChallengePanel.SetActive(false);
    }
}
