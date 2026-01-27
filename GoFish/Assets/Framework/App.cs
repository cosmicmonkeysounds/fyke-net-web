using UnityEngine;
using UnityEditor;

namespace Framework
{
    
/// <summary>
/// Minimal bootstrap that instantiates core services.
/// Services register themselves - no more App.Audio, App.Dialogue, etc.
/// Use Services.Get<AudioService>() instead.
/// </summary>
public static class App 
{
    
    /// <summary>
    /// Runs before the first scene loads.
    /// Instantiates the App prefab which holds core services.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        
        // Skip in editor if testing isolated scenes
        #if UNITY_EDITOR
        if (ShouldSkipBootstrap()) return;
        #endif 

        Debug.Log("========== APP BOOTSTRAP ==========");

        // Instantiate the App prefab which has services attached
        var appPrefab = Resources.Load<GameObject>("App");
        if (appPrefab == null)
        {
            Debug.LogError("App prefab not found in Resources folder!");
            return;
        }

        var app = Object.Instantiate(appPrefab);
        app.name = "App"; // Remove "(Clone)" from name
        Object.DontDestroyOnLoad(app);

        Debug.Log("========== BOOTSTRAP COMPLETE ==========");
    }

    public static void Quit()
    {
        #if UNITY_EDITOR
        EditorApplication.isPlaying = false;
        #endif

        Application.Quit();
    }

    #if UNITY_EDITOR
    /// <summary>
    /// Skip bootstrap if current scene is not in build settings.
    /// Allows testing scenes in isolation.
    /// </summary>
    private static bool ShouldSkipBootstrap()
    {
        var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.path == activeScene.path)
            {
                return false;
            }
        }

        Debug.Log($"Skipping bootstrap for isolated scene: {activeScene.name}");
        return true;
    }
    #endif
}
}