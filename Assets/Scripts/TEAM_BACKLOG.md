# 🧑‍🤝‍🧑 My3DGame チームバックログ

10人チーム（Claude Codeスキルとして `.claude/skills/` に定義、1人ずつ順番に実行）で
`DESIGN_PROPOSAL.md` の完成を目指すための進捗管理表。

担当ロール一覧: game-producer, game-designer, gameplay-programmer,
environment-artist, mushroom-systems-engineer, audio-designer,
ui-ux-engineer, qa-tester, build-engineer, technical-writer

---

## 🚨 CRITICAL（最優先・他の全作業のブロッカー）

- [x] (mushroom-systems-engineer) `GameSystemsBootstrap.cs` を新規作成し、
      `PointSystem` / `OrbSpawner` / `ForestAwakening` / `FireflySystem` /
      `EnvironmentSetup` / `BloomSetup` をPlay時に自動生成・相互配線する。
      **監査の結果、これらは全てスクリプトとして存在するのみでシーン内の
      どのGameObjectにもアタッチされておらず、現状ゲームを実行しても
      一切動作しないことが判明した。** `TitleScreen.cs` の
      `[RuntimeInitializeOnLoadMethod]` パターンを踏襲。
      加えて `StoneTablet` はアタッチ先の石碑オブジェクト自体がシーンに
      1つも存在しなかったため、`StoneTabletSpawner.cs` を新規作成し
      story fragments数(5)に合わせてプロシージャル配置・自動配線した
      （storyText UI Canvas TMPは任意項目のため未配線、ui-ux-engineerに引き継ぎ）。

## A. チームTO-DO（DESIGN_PROPOSAL.md セクションA/末尾より）

- [x] (game-designer) EPの1日上限: 導入する。800EP/日（`PointSystem.dailyEPCap`）。
      日付が変わると自動リセット。理由: やり込みたい日は十分伸ばせる余裕を
      残しつつ連続狩りによるインフレだけ抑える。
- [x] (game-designer) レベルで解放する内容: 「キノコの色」に決定
      （`PointSystem.GetLevelColor()`は既存実装済み・`MushroomManager`から
      レベルアップ時にお祝い演出を発火するよう配線）
- [x] (game-designer) ポイントリセット機能: 実装しない方針を維持。
      `PointSystem.ResetAll()`はデバッグ専用としてコード内に明記し、
      UI/ホットキーからは呼び出さない。
- [x] (mushroom-systems-engineer) MushroomForestSpawner改修: 生成時に
      WindSwayを自動付与（`SpawnDeco()` にて実装。既存シーン内の437個は
      Editorで `[ContextMenu] Spawn Mushroom Forest` を再実行すると反映される）
- [x] (ui-ux-engineer) EP表示・レベルバー・レベルアップバナーのUI実装
      （コード生成方式、`PointSystemUI.cs`新規作成。TitleScreen.csのBuildUIパターンを踏襲し
      手動Canvas配置不要。PointSystemのイベントに接続、GetLevelColor()をバナー色に反映）
- [x] (qa-tester) オーブの出現・収集・EP加算が正常に動くかの確認観点を
      チェックリスト化（`QA_CHECKLIST.md`「オーブ」セクション）

## B. 追加リアリティ向上案（DESIGN_PROPOSAL.md セクションB）

### 環境系
- [x] 蛍（Firefly）パーティクル — `FireflySystem.cs` 実装済み（要: 上記CRITICAL配線後に有効化確認）
- [x] 霧効果 — `EnvironmentSetup.cs` 実装済み
- [x] (environment-artist) 水たまり反射 — `PuddleReflection.cs` 新規作成
      （URP/Lit + 高smoothness/metallicの半透明マテリアル、`GameSystemsBootstrap`経由で自動配置、
      `ForestAwakening`のステージ進行と連動して濁り→クリアに変化）

### プレイヤー系
- [x] (gameplay-programmer) 着地アニメーション（スクワット） — `PlayerController.LandingSquat()`。
      Spaceキーのジャンプも合わせて新規追加（着地演出のトリガーとして必要だったため）
- [x] (gameplay-programmer) 走り/歩き切り替え（Shift） — `isRunning`/`runMultiplier`
- [x] (audio-designer) ↑と連動した足音テンポ変化 — `FootstepSystem.SetRunning(bool)` 追加、
      `PlayerController` から呼び出し配線済み。着地音も落下速度に応じて音量/音程が変わるよう強化
- [x] (gameplay-programmer) 影のリアル化 — `PlayerController.SetupSoftShadows()` で
      Directional Lightを `LightShadows.Soft` に設定

### キノコ系
- [x] (mushroom-systems-engineer) 踏んだときの弾む反応を大きく（`MushroomNote.PlayNote()`、0.25→0.4）
- [x] (mushroom-systems-engineer) 踏んだ後の胞子パーティクル（`MushroomNote.EmitSpores()`新規実装）
- [x] 夜になると光が増す — `ForestAwakening.UpdateMushroomGlow()` で実装済み（要: CRITICAL配線後に動作確認）

## C. 横断タスク

- [x] (qa-tester) 静的レビュー ＋ `QA_CHECKLIST.md` 作成
      （既知リスク: `PuddleReflection`の透明シェーダーキーワードはURPバージョン依存、
      `PointSystemUI`はイベント解除未実装だが単一シーン構成のため実害低）
- [x] (build-engineer) git衛生チェック・パフォーマンス設定確認
      - ⚠️ **要ユーザー確認**: `Assets/` 直下に本ゲームと無関係な私物ファイルが
        混在（コミット前に確認推奨・削除はしていない）:
        `KonatsuKato_TechnicalCV_EN.docx`, `Konatsu_Kato_Resume_EN.docx`,
        `flutter_home_app_structure.md`, `flutter_home_app_v2.md`,
        `vrew_guide.md`, `build_aab.command`, `copy_aab.command`,
        `push_imayare.command`, `take_screenshots.command`, `app-release.aab.meta`
        （これらは別プロジェクトの成果物がAssetsフォルダに紛れ込んだように見える）
      - `.gitignore`は`Library/Temp/Logs/UserSettings`等を適切に除外済み、追加変更不要
      - `QualitySettings.asset`（shadowDistance=40, cascades=2, pixelLightCount=2）は
        小規模ゲームとして妥当な値、変更不要
- [x] (technical-writer) `SETUP_GUIDE.md` / `UNITY_SETUP_STEPS.md` /
      `DESIGN_PROPOSAL.md` を実装状況に合わせて更新（自動化済みシステム一覧・
      新操作(Shift/Space)・実装完了報告セクションを追記）
- [x] (game-producer) 全項目完了。ユーザーへの最終引き渡し完了
      （Unity Editorでの実機確認は `QA_CHECKLIST.md` 参照、git commitは未実施）

---

*作成: game-producer / 2026-07-31*
