using UnityEngine;

public static class SceneAutoSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnSceneLoad()
    {
        if (Object.FindObjectOfType<GameManager>() == null)
        {
            GameObject go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
            Debug.Log("GameManager auto-initialized in scene!");
        }
    }
}
