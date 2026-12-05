/*********************************************************************************************
 * COMPONENT OF: none (helper used by the other scripts)
 * REQUIRED DEPENDENCIES: Settings (dev mode)
 * DESCRIPTION: Debug messages sorted into groups (tags), so the Console is not flooded:
 *              Physics, Meteors, Factory, Research, Flight, Yard. Each group can be turned on or off
 *              in the dev tools. Nothing is written unless dev mode is on.
 *              Example: DevLog.Log(DevLog.Factory, "Order ready: Cola");
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Yard group (fishing and the yard people).
 *********************************************************************************************/
using System.Collections.Generic;
using UnityEngine;

public static class DevLog
{
    public const string Physics = "Physics";
    public const string Meteors = "Meteors";
    public const string Factory = "Factory";
    public const string Research = "Research";
    public const string Flight = "Flight";
    public const string Yard = "Yard";

    public static readonly string[] Groups = { Physics, Meteors, Factory, Research, Flight, Yard };

    private static readonly HashSet<string> off = new HashSet<string>();

    public static bool IsOn(string group) => !off.Contains(group);

    public static void Toggle(string group)
    {
        if (!off.Remove(group))
            off.Add(group);
    }

    public static void Log(string group, string message)
    {
        if (Settings.DevMode && IsOn(group))
            Debug.Log("[" + group + "] " + message);
    }
}
