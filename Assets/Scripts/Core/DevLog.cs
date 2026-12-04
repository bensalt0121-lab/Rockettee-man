/*********************************************************************************************
 * COMPONENT OF: none (helper used by the other scripts)
 * REQUIRED DEPENDENCIES: Settings (dev mode)
 * DESCRIPTION: Debug messages sorted into groups (tags), so the Console is not flooded:
 *              Physics, Meteors, Factory, Research, Flight. Each group can be turned on or off
 *              in the dev tools. Nothing is written unless dev mode is on.
 *              Example: DevLog.Log(DevLog.Factory, "Order ready: Cola");
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.0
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

    public static readonly string[] Groups = { Physics, Meteors, Factory, Research, Flight };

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
