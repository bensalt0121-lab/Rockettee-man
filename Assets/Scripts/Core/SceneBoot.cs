/*********************************************************************************************
 * COMPONENT OF: none (starts automatically when the game runs)
 * REQUIRED DEPENDENCIES: MainMenu, RocketeeGame, Settings (scene names), Input System package
 * DESCRIPTION: Every time a scene is loaded it adds what that scene needs: the Menu scene
 *              gets the main menu, the Play scene gets the game. So you never have to set
 *              anything up by hand, just press Play. Other scenes are left alone.
 *              It also fixes the most common controller error: an EventSystem that still uses
 *              the old input (StandaloneInputModule) while the project uses the new Input
 *              System. That one is swapped for the new input module.
 * AUTHOR: Ben Xiao (written with Claude)
 * VERSION: 1.1
 * VERSION 1.1: Only the Menu and Play scenes, fixes old input modules.
 *********************************************************************************************/
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static class SceneBoot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Listen()
    {
        // Removed first so it is never added twice
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        FixInputModules();

        if (scene.name == Settings.MenuScene)
        {
            if (Object.FindAnyObjectByType<MainMenu>() == null)
                new GameObject("Main Menu").AddComponent<MainMenu>();
        }
        else if (scene.name == Settings.PlayScene && Object.FindAnyObjectByType<RocketeeGame>() == null)
        {
            new GameObject("Rocketee Game").AddComponent<RocketeeGame>();
        }
    }

    // Old input module + new Input System = an error every frame. Swap it for the new one.
    static void FixInputModules()
    {
        foreach (StandaloneInputModule old in Object.FindObjectsByType<StandaloneInputModule>())
        {
            GameObject go = old.gameObject;
            Object.DestroyImmediate(old);
            if (go.GetComponent<InputSystemUIInputModule>() == null)
                go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}
