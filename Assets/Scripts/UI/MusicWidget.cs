/*********************************************************************************************
 * COMPONENT OF: none (part of GameUI and MainMenu)
 * REQUIRED DEPENDENCIES: MusicPlayer, UIKit
 * DESCRIPTION: The music box in the bottom right corner: the name of the song that is playing
 *              and < > buttons to switch songs. Put your own songs in Assets/Resources/Music.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.UI;

public class MusicWidget
{
    private readonly Text songText;

    public MusicWidget(RectTransform root)
    {
        Image back = UIKit.Slot(root, "Music Box", Color.white, 12f);
        back.raycastTarget = true;
        UIKit.Place(back.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-322f, 2f), new Vector2(-6f, 34f));

        Image note = UIKit.IconImage(back.transform, "music");
        if (note != null)
            UIKit.Place(note.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, -11f), new Vector2(30f, 11f));

        songText = UIKit.Label(back.transform, "", 13, TextAnchor.MiddleLeft, Color.white);
        // Long names are cut off at the end of the line
        songText.verticalOverflow = VerticalWrapMode.Truncate;
        UIKit.Place(songText.rectTransform, Vector2.zero, Vector2.one, new Vector2(34f, 2f), new Vector2(-74f, -2f));

        bool icons = UIKit.Icon("prev") != null;
        Button previous = icons ? UIKit.IconButton(back.transform, "prev", "", UIKit.Blue, MusicPlayer.Previous, 14) : UIKit.Button(back.transform, "<", UIKit.Blue, MusicPlayer.Previous, 16);
        UIKit.Place((RectTransform)previous.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, -13f), new Vector2(-40f, 13f));
        Button next = icons ? UIKit.IconButton(back.transform, "next", "", UIKit.Blue, MusicPlayer.Next, 14) : UIKit.Button(back.transform, ">", UIKit.Blue, MusicPlayer.Next, 16);
        UIKit.Place((RectTransform)next.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, -13f), new Vector2(-6f, 13f));
    }

    public void Update()
    {
        songText.text = MusicPlayer.Count > 1 ? MusicPlayer.SongName + "  (" + MusicPlayer.Count + " songs)" : MusicPlayer.SongName;
    }
}
