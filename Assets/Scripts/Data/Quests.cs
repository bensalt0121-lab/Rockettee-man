/*********************************************************************************************
 * COMPONENT OF: none (shared data used by YardNpc, TalkPanel and GuidePanel)
 * REQUIRED DEPENDENCIES: GameSave, World, Fishing, Research
 * DESCRIPTION: The people in the yard and their quests. Each person has a list of goals, one
 *              after the other. When you reach a goal, talk to them again to get the reward
 *              (a "!" over their head shows that a reward is waiting).
 *              - Fizzy Fran, the scientist: fly higher and higher
 *              - Captain Fizz, the fisherman: catch fish (and the rare ones)
 *              - Professor Pop, the coin collector: coins, combos and many flights
 *              - Mechanic Max: research and bigger rockets
 *              Goals count everything you did, also before you talked to them.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using UnityEngine;

public class Quest
{
    // Short goal for the guide: "Fly to 300 m"
    public string goal;
    // What they ask for
    public string ask;
    // What they say when you did it
    public string thanks;
    public float target;
    public System.Func<GameSave, float> value;
    // Show the progress as a height ("120 m / 300 m")
    public bool meters;
    public int reward;
}

public class Person
{
    public string name;
    public string job;
    // Picture set: "player2" uses player2_idle, player2_walk1, ...
    public string sprite;
    public Color tint = Color.white;
    // Where they walk around (world x) and how far
    public float home;
    public float roam;
    public string hello;
    // What they say after all their quests are done
    public string[] chat;
    public Quest[] quests;
}

public static class Quests
{
    static float Best(GameSave save) => save.best;
    static float Fish(GameSave save) => save.fishCaught;
    static float Researched(GameSave save) => save.researched.Count - 1;
    static float Parts(GameSave save) => save.layout.Count;

    public static readonly Person[] People =
    {
        new Person
        {
            name = "Fizzy Fran", job = "Scientist", sprite = "player2", tint = new Color(0.85f, 1f, 0.9f), home = -22f, roam = 2.5f,
            hello = "Hi! I'm Fran. I study how high a cola rocket can go. Help me with my research!",
            chat = new[] { "You flew to the Sun on cola! My science paper will be famous.", "Fun fact: the higher you go, the thinner the air, so there is less drag.", "Gravity gets a bit weaker the higher you fly." },
            quests = new[]
            {
                new Quest { goal = "Fly to 100 m", ask = "Can your rocket reach 100 m? Two colas might just do it!", thanks = "100 m! The cola really works!", target = 100f, value = Best, meters = true, reward = 25 },
                new Quest { goal = "Fly to 300 m", ask = "Next: 300 m. More colas = more push, but also more weight.", thanks = "300 m! Higher than a skyscraper!", target = 300f, value = Best, meters = true, reward = 60 },
                new Quest { goal = "Fly to 1,000 m", ask = "Now a whole kilometer! Fins and a nose cone help a lot.", thanks = "One kilometer! I'm writing that down.", target = 1000f, value = Best, meters = true, reward = 200 },
                new Quest { goal = "Fly to 2,000 m", ask = "2,000 m. Try tanks and pipes for more fuel.", thanks = "2 km! The birds can't even see you up there.", target = 2000f, value = Best, meters = true, reward = 450 },
                new Quest { goal = "Fly to 4,000 m", ask = "Above 4,000 m you need oxygen. Can you get there?", thanks = "4 km! Did you remember to breathe?", target = 4000f, value = Best, meters = true, reward = 900 },
                new Quest { goal = "Reach space (10,000 m)", ask = "SPACE! It starts at 10,000 m. Watch out for meteors up there.", thanks = "You are an astronaut now!", target = World.SpaceHeight, value = Best, meters = true, reward = 2500 },
                new Quest { goal = "Fly past Mars (20,000 m)", ask = "Mars is at 20,000 m. Wave at it for me!", thanks = "Mars! It really is red.", target = World.MarsHeight, value = Best, meters = true, reward = 5000 },
                new Quest { goal = "Fly to 50,000 m", ask = "Halfway to the Sun: 50,000 m. Bring a heat shield soon!", thanks = "Halfway! The Sun is getting big.", target = 50000f, value = Best, meters = true, reward = 10000 },
            },
        },
        new Person
        {
            name = "Captain Fizz", job = "Fisherman", sprite = "player4", tint = new Color(0.8f, 0.9f, 1f), home = -33.5f, roam = 1.5f,
            hello = "Ahoy! The pond is full of fish. Stand on the dock and press E to fish!",
            chat = new[] { "The Golden Fizzfish loves a good rod.", "Fishing is relaxing while the factory works.", "Ahoy! Caught anything good?" },
            quests = new[]
            {
                new Quest { goal = "Catch a fish", ask = "Catch your first fish! Wait for the splash, then SPACE.", thanks = "Your first fish! A true sailor.", target = 1f, value = Fish, reward = 15 },
                new Quest { goal = "Catch 5 fish", ask = "Catch 5 fish. Don't press too early!", thanks = "5 fish! Smells great.", target = 5f, value = Fish, reward = 40 },
                new Quest { goal = "Catch a Rocket Trout", ask = "I've heard of a Rocket Trout in this pond. Catch one!", thanks = "A Rocket Trout! It's so fast!", target = 1f, value = s => s.fishLog[2], reward = 80 },
                new Quest { goal = "Catch 15 fish", ask = "Catch 15 fish in all.", thanks = "15 fish! You could open a shop.", target = 15f, value = Fish, reward = 120 },
                new Quest { goal = "Catch a Space Eel", ask = "Something purple glows down there... a Space Eel! Catch it!", thanks = "A Space Eel! How did it get in a pond?", target = 1f, value = s => s.fishLog[3], reward = 250 },
                new Quest { goal = "Catch 30 fish", ask = "Catch 30 fish in all. A better rod helps!", thanks = "30 fish! A real fisher.", target = 30f, value = Fish, reward = 400 },
                new Quest { goal = "Catch a Golden Fizzfish", ask = "The legend: the Golden Fizzfish. Only the best catch it!", thanks = "THE GOLDEN FIZZFISH! I can't believe it!", target = 1f, value = s => s.fishLog[4], reward = 1000 },
                new Quest { goal = "Catch every kind of fish", ask = "Catch one of every kind of fish. I keep your fish log, just ask me!", thanks = "Every fish in the pond! You are the captain now.", target = Fishing.Kinds.Length, value = s => Fishing.KindsCaught(s), reward = 1500 },
            },
        },
        new Person
        {
            name = "Professor Pop", job = "Coin Collector", sprite = "player3", tint = new Color(1f, 0.95f, 0.8f), home = 21.5f, roam = 2.5f,
            hello = "Coins! Coins in the sky! Grab them in a row for a COMBO, they count double, triple...",
            chat = new[] { "Space gems are worth a lot, but they float near meteors.", "Fly through coins quickly to keep the combo going!", "The glowing green Fizz refills in the sky give you more fuel." },
            quests = new[]
            {
                new Quest { goal = "Grab 5 coins in one flight", ask = "Grab 5 coins in one flight. Tilt with A/D to reach them!", thanks = "5 coins! Shiny!", target = 5f, value = s => s.bestCoins, reward = 30 },
                new Quest { goal = "Get a x3 coin combo", ask = "Grab coins quickly one after the other to make a x3 COMBO.", thanks = "x3 COMBO! Triple money!", target = 3f, value = s => s.bestCombo, reward = 60 },
                new Quest { goal = "Grab 15 coins in one flight", ask = "15 coins in one flight!", thanks = "15! My collection grows.", target = 15f, value = s => s.bestCoins, reward = 150 },
                new Quest { goal = "Fly 15 times", ask = "Practice makes perfect: fly 15 times.", thanks = "15 flights! You're a pro pilot.", target = 15f, value = s => s.flights, reward = 200 },
                new Quest { goal = "Get a x5 coin combo", ask = "Now the biggest combo: x5!", thanks = "x5 COMBO! Amazing!", target = 5f, value = s => s.bestCombo, reward = 300 },
                new Quest { goal = "Grab 30 coins in one flight", ask = "30 coins in one flight. The Coin Magnet helps!", thanks = "30 coins! I need a bigger jar.", target = 30f, value = s => s.bestCoins, reward = 600 },
                new Quest { goal = "Zap 20 meteors", ask = "Zap 20 meteors with the Meteor Zapper. Pew pew!", thanks = "20 meteors zapped! The sky is safer now.", target = 20f, value = s => s.meteorsDodged, reward = 2000 },
                new Quest { goal = "Grab 50 coins in one flight", ask = "The last one: 50 coins (or gems) in one flight!", thanks = "50! You are the coin champion!", target = 50f, value = s => s.bestCoins, reward = 2500 },
            },
        },
        new Person
        {
            name = "Mechanic Max", job = "Mechanic", sprite = "player", tint = new Color(1f, 0.75f, 0.5f), home = 34f, roam = 3f,
            hello = "Yo! I'm Max. I fix rockets. Research new parts at the factory and build bigger!",
            chat = new[] { "Put engines in the middle, or the rocket spins.", "Pipes connect tanks to engines: use the pipe tool (P) when building.", "Research Labs make every research faster.", "Wide rockets have more air drag. Tall and thin is fast!" },
            quests = new[]
            {
                new Quest { goal = "Finish 2 researches", ask = "Do 2 researches at the factory (Tab, then Research).", thanks = "Nice, science!", target = 2f, value = Researched, reward = 40 },
                new Quest { goal = "Build a rocket with 8 parts", ask = "Build a rocket with 8 parts or more.", thanks = "Now that's a rocket!", target = 8f, value = Parts, reward = 100 },
                new Quest { goal = "Finish 5 researches", ask = "5 researches done. Try the Research Lab!", thanks = "5! The lab is buzzing.", target = 5f, value = Researched, reward = 150 },
                new Quest { goal = "Finish 10 researches", ask = "10 researches. Rocket Fuel is worth it!", thanks = "10 researches. You are a real engineer.", target = 10f, value = Researched, reward = 500 },
                new Quest { goal = "Build a rocket with 25 parts", ask = "Build a big one: 25 parts!", thanks = "25 parts! A monster rocket!", target = 25f, value = Parts, reward = 800 },
                new Quest { goal = "Finish 18 researches", ask = "18 researches done.", thanks = "18! Almost everything.", target = 18f, value = Researched, reward = 2000 },
                new Quest { goal = "Finish every research", ask = "Finish EVERY research in the tree!", thanks = "The whole tree! You know everything about rockets.", target = Research.All.Length - 1, value = Researched, reward = 6000 },
            },
        },
    };

    public static Quest Current(GameSave save, int person)
    {
        Quest[] list = People[person].quests;
        int done = save.npcQuest[person];
        return done < list.Length ? list[done] : null;
    }

    public static bool Done(GameSave save, Quest quest) => quest != null && quest.value(save) >= quest.target - 0.001f;

    // A reward is waiting for you (or you never talked to them)
    public static bool HasNews(GameSave save, int person) => !Talked(save, person) || Done(save, Current(save, person));

    public static bool Talked(GameSave save, int person) => (save.npcTalked & (1 << person)) != 0;

    public static string Progress(GameSave save, Quest quest)
    {
        float now = Mathf.Min(quest.value(save), quest.target);
        if (quest.meters)
            return World.Meters(now) + " / " + World.Meters(quest.target);
        return Mathf.FloorToInt(now) + " / " + Mathf.RoundToInt(quest.target);
    }

    // The quest that is closest to done, for the guide ("Fizzy Fran: Fly to 300 m")
    public static string BestGoal(GameSave save)
    {
        string best = null;
        float bestDone = -1f;
        for (int i = 0; i < People.Length; i++)
        {
            Quest quest = Current(save, i);
            if (quest == null || !Talked(save, i))
                continue;
            if (Done(save, quest))
                return "Talk to " + People[i].name + " to get $" + quest.reward + "!";
            float done = quest.value(save) / Mathf.Max(0.001f, quest.target);
            if (done > bestDone)
            {
                bestDone = done;
                best = People[i].name + ": " + quest.goal + " (" + Progress(save, quest) + ", $" + quest.reward + ")";
            }
        }
        return best;
    }
}
