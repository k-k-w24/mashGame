using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// タイトル有無に関係なく、Esc / Q で Play を止める（やめる）
/// Game ビューをクリックしてフォーカスしてからキーを押すこと
/// </summary>
public class QuitHotkey : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Object.FindAnyObjectByType<QuitHotkey>() != null) return;
        var go = new GameObject("QuitHotkey");
        DontDestroyOnLoad(go);
        go.AddComponent<QuitHotkey>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        bool quit =
            kb.escapeKey.wasPressedThisFrame ||
            kb.qKey.wasPressedThisFrame ||
            kb[Key.Escape].wasPressedThisFrame;

        if (!quit) return;

        Debug.Log("[QuitHotkey] Esc/Q を検出 → 終了します。Gameビューにフォーカスがあるか確認済み想定。");
        QuitNow();
    }

    public static void QuitNow()
    {
#if UNITY_EDITOR
        if (EditorApplication.isPlaying)
            EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
