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

        bool escPressed = kb.escapeKey.wasPressedThisFrame;
        bool qPressed   = kb.qKey.wasPressedThisFrame;
        if (!escPressed && !qPressed) return;

        var gm = GameManager.Instance;
        bool inTitle = gm == null || gm.currentState == GameManager.GameState.Title;

        // タイトル画面（またはGameManager未生成）では従来どおりEsc/Qどちらでも即終了
        if (inTitle)
        {
            Debug.Log("[QuitHotkey] タイトルでEsc/Qを検出 → 終了します。");
            QuitNow();
            return;
        }

        // プレイ中はQのすぐ隣にWASDがあり誤操作で即終了しやすいため、Qでの即終了は行わない。
        // Escはポーズの開閉のみに変更する（[🔬 QA] レビュー指摘：誤操作防止）。
        if (escPressed)
        {
            if (gm.currentState == GameManager.GameState.Playing)
                gm.ChangeState(GameManager.GameState.Paused);
            else if (gm.currentState == GameManager.GameState.Paused)
                gm.ChangeState(GameManager.GameState.Playing);
        }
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
