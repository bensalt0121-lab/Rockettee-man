/*********************************************************************************************
 * COMPONENT OF: the people in the yard (made by the game, one for each person in Quests)
 * REQUIRED DEPENDENCIES: Quests (who they are and their quests), RocketeeGame, GameUI (the
 *                        talk box), YardGround, sprites <name>_idle / _walk1 / _walk2, bang
 * DESCRIPTION: A person who walks around their spot in the yard. When you come close they stop
 *              and look at you. Press E to talk: they give you a quest, or a reward when you
 *              finished it (a bouncing "!" over their head means they have something for you).
 *              After all their quests they tell you tips.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using UnityEngine;

public class YardNpc : Interactable
{
    public float walkSpeed = 1.3f;
    public Vector2 spriteSize = new Vector2(1f, 1.5f);

    public int Index { get; private set; }
    public Person Info => Quests.People[Index];

    private SpriteRenderer look;
    private SpriteRenderer marker;
    private Sprite idle, walk1, walk2;
    private float targetX;
    private float waitTimer;
    private float animTimer;
    private int chatLine;
    // The yard is flat, so the ground height is looked up once (not every frame)
    private float groundY;

    public override Vector2 InteractPoint => (Vector2)transform.position + Vector2.up * 0.75f;

    public override string Prompt
    {
        get
        {
            RocketeeGame game = RocketeeGame.Instance;
            bool news = game != null && Quests.HasNews(game.Data, Index) && Quests.Talked(game.Data, Index);
            return "E: Talk to " + Info.name + " (" + Info.job + ")" + (news ? "   <color=#7dff8a>REWARD!</color>" : "");
        }
    }

    // Makes everyone in the yard (people already there are kept)
    public static void CreateAll(float left, float right)
    {
        bool[] have = new bool[Quests.People.Length];
        foreach (YardNpc npc in FindObjectsByType<YardNpc>())
        {
            if (npc.Index < have.Length)
                have[npc.Index] = true;
        }
        for (int i = 0; i < Quests.People.Length; i++)
        {
            if (have[i])
                continue;
            float x = Mathf.Clamp(Quests.People[i].home, left + 2f, right - 2f);
            GameObject go = new GameObject("NPC - " + Quests.People[i].name);
            go.transform.position = new Vector3(x, YardGround.TopAt(x), 0f);
            YardNpc npc = go.AddComponent<YardNpc>();
            npc.Setup(i);
        }
    }

    void Setup(int index)
    {
        Index = index;
        range = 1.6f;
        string set = Info.sprite;
        idle = SpriteLib.Get(set + "_idle", Info.tint, 32, 48);
        walk1 = SpriteLib.Has(set + "_walk1") ? SpriteLib.Get(set + "_walk1", Info.tint, 32, 48) : idle;
        walk2 = SpriteLib.Has(set + "_walk2") ? SpriteLib.Get(set + "_walk2", Info.tint, 32, 48) : idle;
        look = SpriteLib.Show(transform, "Look", idle, spriteSize, 9);
        look.color = Info.tint;
        look.transform.localPosition = new Vector3(0f, spriteSize.y * 0.5f, 0f);
        marker = SpriteLib.Show(transform, "!", SpriteLib.Get("bang", UIKit.Gold, 16, 16), Vector2.one * 0.5f, 20);
        marker.transform.localPosition = new Vector3(0f, spriteSize.y + 0.45f, 0f);
        targetX = transform.position.x;
        groundY = YardGround.TopAt(transform.position.x);
        waitTimer = Random.Range(0.5f, 3f);
        chatLine = Random.Range(0, 10);
    }

    public Sprite Portrait => idle;

    void Update()
    {
        RocketeeGame game = RocketeeGame.Instance;
        if (game == null || look == null)
            return;

        // The "!" bounces when they have news for you
        bool news = Quests.HasNews(game.Data, Index);
        marker.enabled = news;
        if (news)
            marker.transform.localPosition = new Vector3(0f, spriteSize.y + 0.45f + Mathf.Abs(Mathf.Sin(Time.time * 3f + Index)) * 0.2f, 0f);

        // Stop and look at the player when they are close
        YardPlayer player = game.Player;
        bool playerNear = player != null && !player.Hidden && Mathf.Abs(player.transform.position.x - transform.position.x) < 2.8f;
        float x = transform.position.x;
        bool walking = false;
        if (playerNear)
        {
            look.flipX = player.transform.position.x < x;
        }
        else if (Mathf.Abs(targetX - x) > 0.05f)
        {
            x = Mathf.MoveTowards(x, targetX, walkSpeed * Time.deltaTime);
            look.flipX = targetX < x;
            walking = true;
        }
        else
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waitTimer = Random.Range(1.5f, 4.5f);
                targetX = Info.home + Random.Range(-Info.roam, Info.roam);
                targetX = Mathf.Clamp(targetX, game.YardLeft + 2f, game.YardRight - 2f);
            }
        }
        transform.position = new Vector3(x, groundY, 0f);

        Sprite frame = idle;
        if (walking)
        {
            animTimer += Time.deltaTime;
            frame = Mathf.FloorToInt(animTimer / 0.18f) % 2 == 0 ? walk1 : walk2;
        }
        if (look.sprite != frame)
        {
            look.sprite = frame;
            SpriteLib.Fit(look, spriteSize);
        }
    }

    public override void Interact()
    {
        RocketeeGame game = RocketeeGame.Instance;
        if (game == null || game.UI == null)
            return;
        if (game.UI.Talk.IsTalkingTo(this))
        {
            game.UI.Talk.Close();
            return;
        }
        game.UI.Talk.Open(this, Talk(game));
    }

    // What they say now (and pays the reward if a quest is done)
    string Talk(RocketeeGame game)
    {
        GameSave save = game.Data;
        string text = "";
        if (!Quests.Talked(save, Index))
        {
            save.npcTalked |= 1 << Index;
            text = Info.hello + "\n\n";
        }

        Quest quest = Quests.Current(save, Index);
        if (quest != null && Quests.Done(save, quest))
        {
            save.money += quest.reward;
            save.npcQuest[Index]++;
            text += quest.thanks + "  <color=#ffd54a>+$" + quest.reward + "</color>";
            Sfx.Play(Sfx.Has("cash") ? "cash" : "buy");
            if (game.Effects != null)
                game.Effects.Sparks((Vector2)transform.position + Vector2.up * 1.8f, UIKit.Gold, 14);
            FloatText.Show((Vector2)transform.position + Vector2.up * 2f, "+$" + quest.reward, UIKit.Gold, 0.5f, 1.5f);
            DevLog.Log(DevLog.Yard, Info.name + " paid $" + quest.reward + " for: " + quest.goal);
            quest = Quests.Current(save, Index);
            if (quest != null)
                text += "\n\nNext: " + quest.ask;
            else
                text += "\n\nThat was my last job for you. Thank you!";
        }
        else if (quest != null)
        {
            text += quest.ask + "\n<color=#9fd8ff>" + quest.goal + ":  " + Quests.Progress(save, quest) + "    Reward: $" + quest.reward + "</color>";
        }
        else
        {
            chatLine++;
            text += Info.chat[chatLine % Info.chat.Length];
        }

        // The fisherman keeps your fish log
        if (Index == 1 && save.fishCaught > 0)
        {
            text += "\n<color=#cfe8ff>Fish log: ";
            for (int i = 0; i < Fishing.Kinds.Length; i++)
                text += (i > 0 ? ",  " : "") + (save.fishLog[i] > 0 ? Fishing.Kinds[i].name + " x" + save.fishLog[i] : "???");
            text += "</color>";
        }
        save.Save();
        return text;
    }
}
