/*********************************************************************************************
 * COMPONENT OF: Music (made by the game, kept between the Menu and Play scenes)
 * REQUIRED DEPENDENCIES: Assets/Resources/Audio/music.ogg, songs in Assets/Resources/Music
 * DESCRIPTION: Plays the music. The first song is the chill song the game came with; every
 *              song you put in Assets/Resources/Music (.ogg, .mp3 or .wav) is added after it,
 *              sorted by file name. The music box in the bottom right corner of the screen
 *              switches songs (< and >). When a song ends the next one starts.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: More than one song, next/previous, remembers the song you picked.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    // How loud the music is at full Music volume
    public float maxVolume = 0.45f;

    private static MusicPlayer instance;
    private readonly List<AudioClip> songs = new List<AudioClip>();
    private AudioSource source;
    private int current;

    // Starts the music if it is not already playing
    public static void Play()
    {
        if (instance != null)
            return;
        GameObject go = new GameObject("Music");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MusicPlayer>();
    }

    public static int Count => instance != null ? instance.songs.Count : 0;

    public static string SongName
    {
        get
        {
            if (instance == null || instance.songs.Count == 0)
                return "No music";
            AudioClip clip = instance.songs[instance.current];
            return clip.name == "music" ? "Bartender (TAD)" : clip.name;
        }
    }

    public static void Next() => instance?.Switch(1);
    public static void Previous() => instance?.Switch(-1);

    void Awake()
    {
        AudioClip first = Sfx.Get("music");
        if (first != null)
            songs.Add(first);

        List<AudioClip> added = new List<AudioClip>(Resources.LoadAll<AudioClip>("Music"));
        added.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        foreach (AudioClip clip in added)
        {
            if (!songs.Contains(clip))
                songs.Add(clip);
        }

        source = gameObject.AddComponent<AudioSource>();
        // Keeps playing in the pause menu
        source.ignoreListenerPause = true;
        source.loop = false;

        current = songs.Count > 0 ? Mathf.Abs(Settings.Song) % songs.Count : 0;
        StartSong();
    }

    void StartSong()
    {
        if (songs.Count == 0)
            return;
        source.clip = songs[current];
        // Only one song: just repeat it
        source.loop = songs.Count == 1;
        source.volume = maxVolume * Settings.MusicVolume;
        source.Play();
    }

    void Switch(int step)
    {
        if (songs.Count == 0)
            return;
        current = (current + step + songs.Count) % songs.Count;
        Settings.Song = current;
        StartSong();
    }

    void Update()
    {
        if (source == null)
            return;
        source.volume = maxVolume * Settings.MusicVolume;
        // The song ended: the next one (not while the game is paused in the background)
        if (songs.Count > 1 && !source.isPlaying && source.clip != null && source.time == 0f && Application.isFocused)
            Switch(1);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
