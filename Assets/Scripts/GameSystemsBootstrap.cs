using UnityEngine;

/// <summary>
/// [mushroom-systems-engineer] コアシステム自動配線
/// PointSystem / OrbSpawner / ForestAwakening / FireflySystem / EnvironmentSetup /
/// BloomSetup / StoneTabletSpawner は実装済みだったが、シーン内のどの
/// GameObjectにもアタッチされておらず Play しても一切動作していなかった。
/// TitleScreen.cs の RuntimeInitializeOnLoadMethod パターンに倣い、
/// シーンロード時にこれらを自動生成・相互配線する。
/// </summary>
public class GameSystemsBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (Object.FindAnyObjectByType<GameSystemsBootstrap>() != null) return;
        var go = new GameObject("[GameSystemsBootstrap]");
        go.AddComponent<GameSystemsBootstrap>();
    }

    void Awake()
    {
        var environmentSetup = EnsureSingleton<EnvironmentSetup>("[EnvironmentSetup]");
        var bloomSetup       = EnsureSingleton<BloomSetup>("[BloomSetup]");
        var pointSystem      = EnsureSingleton<PointSystem>("[PointSystem]");
        var orbSpawner       = EnsureSingleton<OrbSpawner>("[OrbSpawner]");
        var fireflySystem    = EnsureSingleton<FireflySystem>("[FireflySystem]");
        var forestAwakening  = EnsureSingleton<ForestAwakening>("[ForestAwakening]");
        var puddleReflection = EnsureSingleton<PuddleReflection>("[PuddleReflection]");
        EnsureSingleton<StoneTabletSpawner>("[StoneTabletSpawner]");

        // [重要な修正] MelodyChallenge / MushroomManager / GameUI はコード上は完成していたが
        // シーン内のどのGameObjectにもアタッチされておらず、コアのメロディ当てゲームプレイと
        // HUD表示が一切動作していなかった。他の自動配線システムと同様にここで生成する。
        EnsureSingleton<MelodyChallenge>("[MelodyChallenge]");
        EnsureSingleton<MushroomManager>("[MushroomManager]");
        EnsureSingleton<GameUI>("[GameUI]");

        // [リアリティUP] Poly Haven (CC0) の実写PBRアセットで足元の装飾を強化
        EnsureSingleton<RealisticPropSpawner>("[RealisticPropSpawner]");

        // [美しい自然の景色] 森の外周に遠景の山を配置し、世界が森だけで終わっていないように見せる
        EnsureSingleton<DistantScenerySpawner>("[DistantScenerySpawner]");

        // かわいい森の敵（Xキー攻撃 / ジャンプで踏んで倒せる。プレイヤーへの危害なし）
        EnsureSingleton<CuteEnemySpawner>("[CuteEnemySpawner]");

        // ForestAwakening が他システムを操作できるよう相互参照を配線
        if (forestAwakening != null)
        {
            if (forestAwakening.environmentSetup == null) forestAwakening.environmentSetup = environmentSetup;
            if (forestAwakening.bloomSetup == null)        forestAwakening.bloomSetup = bloomSetup;
            if (forestAwakening.fireflySystem == null)     forestAwakening.fireflySystem = fireflySystem;
            if (forestAwakening.puddleReflection == null)  forestAwakening.puddleReflection = puddleReflection;

            if (forestAwakening.sunLight == null)
            {
                foreach (var light in FindObjectsOfType<Light>())
                {
                    if (light.type == LightType.Directional)
                    {
                        forestAwakening.sunLight = light;
                        break;
                    }
                }
            }
        }

        Debug.Log("[GameSystemsBootstrap] コアシステムを自動配線しました（PointSystem / OrbSpawner / ForestAwakening / FireflySystem / EnvironmentSetup / BloomSetup / PuddleReflection / StoneTabletSpawner / MelodyChallenge / MushroomManager / GameUI）");
    }

    /// <summary>指定コンポーネントを持つGameObjectがシーンになければ生成する（二重生成防止）</summary>
    T EnsureSingleton<T>(string objectName) where T : Component
    {
        var existing = FindObjectOfType<T>();
        if (existing != null) return existing;

        var go = new GameObject(objectName);
        return go.AddComponent<T>();
    }
}
