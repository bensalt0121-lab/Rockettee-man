/*********************************************************************************************
 * COMPONENT OF: none (helper used by the other scripts; makes a "Sound Effects" object)
 * REQUIRED DEPENDENCIES: sounds in Assets/Resources/Audio (any missing sound is just skipped)
 * DESCRIPTION: Plays a short sound by name, for example Sfx.Play("jump").
 *              To make the sounds feel better and less robotic:
 *              - variants: if there are coin_1, coin_2, coin_3, Play("coin") picks one at random
 *              - every sound plays a tiny bit higher or lower each time (pitch)
 *              - a mix table keeps loud sounds and quiet sounds balanced
 *              - PlayAt() pans the sound left or right to where it happens on the screen
 *              - the same sound can't stack up many times at once (no ear-splitting coin spam)
 *              - Muffle (0..1): game sounds get muffled in thin air and space (UI sounds don't)
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 2.0
 * VERSION 2.0: Variants, pitch, mix table, panning, no stacking, muffled in space.
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

public static class Sfx
{
    // How loud each sound is in the mix (1 = as recorded)
    static readonly Dictionary<string, float> Mix = new Dictionary<string, float>
    {
        { "click", 0.6f }, { "hover", 0.25f }, { "step", 0.35f }, { "land", 0.5f }, { "jump", 0.5f },
        { "coin", 0.55f }, { "buy", 0.6f }, { "cash", 0.7f }, { "pickup", 0.7f }, { "place", 0.7f }, { "remove", 0.6f },
        { "hit", 0.85f }, { "explosion", 0.7f }, { "impact_big", 0.95f }, { "crush", 0.8f }, { "metal_hit", 0.8f },
        { "launch", 0.8f }, { "ignition", 0.9f }, { "alarm", 0.6f }, { "beep", 0.45f }, { "bird", 0.6f },
    };

    // UI sounds are never muffled and keep their pitch
    static readonly HashSet<string> UiSounds = new HashSet<string> { "click", "hover", "buy", "cash", "error", "beep", "bell" };

    private const int Voices = 16;
    private static readonly List<AudioSource> pool = new List<AudioSource>();
    private static readonly List<AudioLowPassFilter> filters = new List<AudioLowPassFilter>();
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private static readonly Dictionary<string, AudioClip[]> variants = new Dictionary<string, AudioClip[]>();
    private static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    private static readonly Dictionary<string, int> burst = new Dictionary<string, int>();
    private static int next;

    // 0 = clear sound, 1 = muffled (set by the game from how thick the air is)
    public static float Muffle { get; set; }

    public static void Play(string name, float volume = 1f)
    {
        PlayAt(name, null, volume);
    }

    // Plays a sound coming from a spot in the world (panned left or right).
    // pitch above 1 = higher (the coin combo goes up like a scale)
    public static void PlayAt(string name, Vector2? where, float volume = 1f, float pitch = 1f)
    {
        AudioClip clip = Pick(name);
        if (clip == null || !NotTooMany(name))
            return;

        AudioSource source = NextVoice(out AudioLowPassFilter filter);
        bool ui = UiSounds.Contains(name);
        Mix.TryGetValue(name, out float gain);
        if (gain <= 0f)
            gain = 1f;

        source.clip = clip;
        source.volume = Mathf.Clamp01(volume * gain * Settings.SoundVolume);
        source.pitch = (ui ? Random.Range(0.98f, 1.02f) : Random.Range(0.93f, 1.07f)) * pitch;
        source.panStereo = where.HasValue ? Pan(where.Value) : 0f;
        filter.cutoffFrequency = ui ? 22000f : Mathf.Lerp(22000f, 1200f, Mathf.Clamp01(Muffle));
        source.Play();
    }

    // The same sound at most 3 times in a tenth of a second
    static bool NotTooMany(string name)
    {
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(name, out float last) && now - last < 0.1f)
        {
            burst.TryGetValue(name, out int count);
            if (count >= 3)
                return false;
            burst[name] = count + 1;
        }
        else
        {
            burst[name] = 1;
        }
        lastPlayed[name] = now;
        return true;
    }

    static float Pan(Vector2 where)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return 0f;
        float halfWidth = cam.orthographicSize * cam.aspect;
        return Mathf.Clamp((where.x - cam.transform.position.x) / Mathf.Max(1f, halfWidth), -1f, 1f) * 0.6f;
    }

    // A free voice (or the oldest one) from the pool
    static AudioSource NextVoice(out AudioLowPassFilter filter)
    {
        if (pool.Count == 0 || pool[0] == null)
        {
            pool.Clear();
            filters.Clear();
            GameObject holder = new GameObject("Sound Effects");
            Object.DontDestroyOnLoad(holder);
            for (int i = 0; i < Voices; i++)
            {
                GameObject voice = new GameObject("Voice " + i);
                voice.transform.SetParent(holder.transform, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                // Button clicks still play in the pause menu
                source.ignoreListenerPause = true;
                pool.Add(source);
                filters.Add(voice.AddComponent<AudioLowPassFilter>());
            }
        }

        for (int i = 0; i < pool.Count; i++)
        {
            int index = (next + i) % pool.Count;
            if (!pool[index].isPlaying)
            {
                next = index + 1;
                filter = filters[index];
                return pool[index];
            }
        }
        int oldest = next % pool.Count;
        next = oldest + 1;
        filter = filters[oldest];
        return pool[oldest];
    }

    // name_1, name_2, ... if they exist (one at random), otherwise the sound itself
    static AudioClip Pick(string name)
    {
        if (!variants.TryGetValue(name, out AudioClip[] list))
        {
            List<AudioClip> found = new List<AudioClip>();
            for (int i = 1; i <= 8; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>("Audio/" + name + "_" + i);
                if (clip == null)
                    break;
                found.Add(clip);
            }
            list = found.ToArray();
            variants[name] = list;
        }
        if (list.Length > 0)
            return list[Random.Range(0, list.Length)];
        return Get(name);
    }

    // One sound file by its exact name (also used for loops)
    public static AudioClip Get(string name)
    {
        if (clips.TryGetValue(name, out AudioClip clip) && clip != null)
            return clip;
        clip = Resources.Load<AudioClip>("Audio/" + name);
        if (clip == null)
        {
            // A sound that only exists as variants (step_1, step_2, ...)
            clip = Resources.Load<AudioClip>("Audio/" + name + "_1");
        }
        clips[name] = clip;
        return clip;
    }

    // True if the sound (or one of its variants) exists
    public static bool Has(string name) => Get(name) != null;
}
