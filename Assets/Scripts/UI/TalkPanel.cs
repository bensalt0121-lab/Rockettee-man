/*********************************************************************************************
 * COMPONENT OF: none (part of GameUI)
 * REQUIRED DEPENDENCIES: YardNpc, Quests, UIKit
 * DESCRIPTION: The talk box at the bottom of the screen when you talk to someone in the yard:
 *              their picture, their name and what they say (quests, rewards, tips). It closes
 *              when you press E again or walk away.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.UI;

public class TalkPanel
{
    private readonly RocketeeGame game;
    private readonly GameObject panel;
    private readonly Image portrait;
    private readonly Text nameText;
    private readonly Text sayText;
    private YardNpc person;
    private string fullText = "";
    private float typed;

    public bool Visible => panel.activeSelf;

    public TalkPanel(RocketeeGame game, RectTransform root)
    {
        this.game = game;
        Image back = UIKit.Slot(root, "Talk Box", Color.white);
        UIKit.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-380f, 106f), new Vector2(380f, 266f));
        panel = back.gameObject;

        Image frame = UIKit.Slot(back.transform, "Portrait Frame", new Color(0.8f, 0.9f, 1f));
        UIKit.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, -62f), new Vector2(112f, 62f));
        portrait = UIKit.Image(frame.transform, "Portrait", Color.white);
        portrait.preserveAspect = true;
        UIKit.Fill(portrait.rectTransform, 10f);

        nameText = UIKit.Label(back.transform, "", 20, TextAnchor.MiddleLeft, UIKit.Gold);
        UIKit.Place(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(126f, -38f), new Vector2(-14f, -8f));
        sayText = UIKit.Label(back.transform, "", 16, TextAnchor.UpperLeft, Color.white);
        UIKit.Place(sayText.rectTransform, Vector2.zero, Vector2.one, new Vector2(126f, 10f), new Vector2(-14f, -40f));
        Text close = UIKit.Label(back.transform, "E: close", 13, TextAnchor.LowerRight, UIKit.TextDim);
        UIKit.Place(close.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 6f), new Vector2(-12f, 0f));

        panel.SetActive(false);
    }

    public bool IsTalkingTo(YardNpc npc) => Visible && person == npc;

    public void Open(YardNpc npc, string text)
    {
        person = npc;
        fullText = text;
        typed = 0f;
        nameText.text = npc.Info.name + "  <size=14><color=#cfd8ff>" + npc.Info.job + "</color></size>";
        portrait.sprite = npc.Portrait;
        portrait.color = npc.Info.tint;
        sayText.text = "";
        panel.SetActive(true);
        Sfx.Play("click", 0.5f);
    }

    public void Close()
    {
        person = null;
        panel.SetActive(false);
    }

    public void Update()
    {
        if (!Visible)
            return;
        // Walked away, or not in the yard any more
        YardPlayer player = game.Player;
        if (person == null || player == null || game.State != GameState.Yard || player.Hidden ||
            Vector2.Distance(player.transform.position, person.transform.position) > 4f)
        {
            Close();
            return;
        }

        // The words appear letter by letter (rich text tags are skipped so they never show)
        if (typed < fullText.Length)
        {
            typed = Mathf.Min(fullText.Length, typed + Time.unscaledDeltaTime * 90f);
            sayText.text = Typed(fullText, Mathf.FloorToInt(typed));
        }
    }

    // The first count letters, with the colour tags kept whole
    static string Typed(string text, int count)
    {
        if (count >= text.Length)
            return text;
        int cut = count;
        int open = text.LastIndexOf('<', Mathf.Max(0, cut - 1));
        int closeTag = text.LastIndexOf('>', Mathf.Max(0, cut - 1));
        if (open > closeTag)
            cut = open;
        string part = text.Substring(0, cut);
        // Close any colour or size tags that are still open
        int colors = Count(part, "<color") - Count(part, "</color>");
        int sizes = Count(part, "<size") - Count(part, "</size>");
        for (int i = 0; i < colors; i++)
            part += "</color>";
        for (int i = 0; i < sizes; i++)
            part += "</size>";
        return part;
    }

    static int Count(string text, string word)
    {
        int count = 0;
        int at = text.IndexOf(word, System.StringComparison.Ordinal);
        while (at >= 0)
        {
            count++;
            at = text.IndexOf(word, at + word.Length, System.StringComparison.Ordinal);
        }
        return count;
    }
}
