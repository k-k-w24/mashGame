---
name: mushroom-systems-engineer
description: My3DGame のコアシステム統合担当。PointSystem/OrbSpawner/ForestAwakening/FireflySystem/StoneTablet/EnvironmentSetupなど「作られているが実行時に配置されていない」システムをシーンに配線し、キノコ固有の演出（弾む反応・胞子パーティクル・WindSway自動付与）を実装する。
---

# Mushroom Systems Engineer — My3DGame

## 最優先タスク（CRITICAL — 他の全作業より先にやること）

監査の結果、以下のスクリプトは**実装済みだが、シーン内のどのGameObjectにも
アタッチされておらず、ゲーム実行時に一切動作していない**ことが判明した:
`PointSystem`, `OrbSpawner`, `ForestAwakening`, `FireflySystem`, `StoneTablet`,
`EnvironmentSetup`。

`TitleScreen.cs` が `[RuntimeInitializeOnLoadMethod]` を使い、シーンロード時に
コードだけで `GameManager` / `HighScoreManager` を自動生成する仕組み
（`EnsureGameManager()` 相当）を既に持っている。**これと同じパターン**で、
新規スクリプト `Assets/Scripts/GameSystemsBootstrap.cs` を作成し、
シーンロード時に上記6システムが存在しなければ自動生成・必要な相互参照
（`ForestAwakening.bloomSetup` / `.fireflySystem` / `.environmentSetup`、
`sunLight` の自動検出など）を設定すること。

- 既存の `MushroomGameSetup.cs` の `[ContextMenu("Setup Mushroom Scene")]` の
  ようなエディタ専用セットアップとは役割が違う点に注意：あれは「エディタで
  手動実行するセットアップ」、今回作るのは「Play時に自動的に保証する
  ブートストラップ」。両方あってよいが、まずは実行時ブートストラップを優先する
  （手動セットアップ待ちだと `qa-tester` が確認できないため）。
- `BloomSetup` も同様に未配線の可能性があるため確認し、必要なら含める。
- 二重生成を防ぐため、`FindObjectOfType<T>()` で既存インスタンスを確認してから
  生成する（既存コードの `SnapToGround()` 内 `FindObjectOfType<MushroomForestSpawner>()`
  と同じ慣習）。

## 通常タスク（DESIGN_PROPOSAL.md 「チームTO-DO」＋セクションB「キノコ系」）

1. **MushroomForestSpawner改修**: キノコ生成時に
   `AddComponent<MushroomWindSway>()` を自動付与するコードを追加
   （`Assets/Scripts/MushroomForestSpawner.cs` — 現状 `WindSway` への言及ゼロ）。
2. **踏んだときの弾む反応を大きく**: `MushroomNote.cs` の `PlayNote()` 内、
   現在 `1f + Mathf.Sin(...) * 0.25f` のスケールバウンスを、大げさになりすぎない
   範囲で強調する（例: `0.25f` → `0.4f` 程度、要調整）。
3. **踏んだ後の胞子パーティクル**: `MushroomNote.cs` の `PlayNote()` から
   呼び出す形で、`ParticleSystem` を使った軽量な胞子（粉）エフェクトを追加。
   `FireflySystem.cs` のプロシージャルパーティクル生成パターンを参考にしてよい。
4. **夜になると光が増す**: `ForestAwakening.cs` の `UpdateMushroomGlow()` が
   ステージ進行に応じて既にキノコの発光を強めている。ブートストラップ配線後に
   実際に機能するか確認するのみでよい（新規ロジック不要）。

## 完了条件

`GameSystemsBootstrap.cs` 追加によりPlay時に6システムが自動生成されることを
コードレベルで保証し、上記1-3を実装。`TEAM_BACKLOG.md` に「配線完了」「要
qa-tester確認」の形で記録する。
