# ✅ QA_CHECKLIST — My3DGame 手動プレイテスト観点

qa-tester による静的レビュー完了。以下はUnity Editorで実際にPlayして確認する項目。
（このエージェントはEditorを起動できないため、コードレベルの整合性確認のみ実施）

## 静的レビュー結果（コンパイル・参照周り）

- 新規/変更ファイルは相互参照（`ForestAwakening` ⇔ `BloomSetup`/`FireflySystem`/
  `EnvironmentSetup`/`PuddleReflection`、`PlayerController` ⇔ `FootstepSystem`）
  について型・メソッド名の不整合なし。
- シングルトン系はすべて `FindObjectOfType` による二重生成ガードあり
  （`GameSystemsBootstrap.EnsureSingleton<T>`、`PuddleReflection`/`StoneTabletSpawner`
  の `SpawnPuddles`/`SpawnTablets` 内チェック）。
- イベント購読/解除: `MushroomManager`, `StoneTablet`, `ForestAwakening` は
  `OnDestroy` で解除あり。`PointSystemUI` は解除処理を入れていない
  （このゲームは単一シーン構成でPlay中に破棄されない想定のため実害は低いが、
  将来シーン遷移を追加する場合は要対応）。
- ⚠️ **既知のリスク**: `PuddleReflection.cs` の半透明マテリアル設定は
  URP/Litのシェーダーキーワードをコードから手動設定しており、URPのバージョンに
  よっては意図通りTransparentにならない可能性がある。Editorで水たまりが
  不透明な板に見える場合は、生成されたマテリアルのInspectorで
  `Surface Type` を手動で `Transparent` に切り替えて確認する。

## 手動確認チェックリスト

### CRITICAL: システム配線
- [ ] Playすると Hierarchy に `[GameSystemsBootstrap]` `[PointSystem]` `[OrbSpawner]`
      `[ForestAwakening]` `[FireflySystem]` `[EnvironmentSetup]` `[BloomSetup]`
      `[PuddleReflection]` `[StoneTabletSpawner]` `[PointSystemUI]` が自動生成される
- [ ] Consoleに `[GameSystemsBootstrap] コアシステムを自動配線しました...` が出る

### EP / レベル
- [ ] 画面左上にEP・レベルバーが表示される（`PointSystemUI`）
- [ ] キノコを踏む/メロディクリア/オーブ収集でEPが増える
- [ ] レベルアップ時に中央にバナーが数秒表示され、キノコが軽く光る
- [ ] 1日800EPを超えて稼ごうとするとConsoleに上限メッセージが出る
      （`ForestAwakening.DebugReset`等のContextMenuと組み合わせて確認可）

### プレイヤー操作
- [ ] Shiftを押しながら移動すると速く走り、足音の間隔も速くなる
- [ ] Spaceキーでジャンプでき、着地時に一瞬つぶれるスクワット演出が入る
- [ ] 高い所から着地すると足音が低く・大きく鳴る（弱い着地は逆）
- [ ] 影が柔らかく（Soft Shadows）表示される

### 環境
- [ ] 蛍・霧が表示され、`ForestAwakening` のステージが進む(メロディクリア数)ほど
      明るくキノコの発光が増す
- [ ] 森の中に水たまりが数個あり、環境を反射しているように見える
      （不透明な板に見えたら上記の既知リスク参照）
- [ ] `EnvironmentSetup` の `[ContextMenu]` (Apply: Dawn/Dusk/Night/Noon) で
      時間帯プリセットが切り替わる

### キノコ
- [ ] 生成されたキノコが風でゆっくり揺れる（`MushroomWindSway`自動付与）
- [ ] 踏んだ瞬間の弾む反応が以前よりはっきりしている
- [ ] 踏んだ後に胞子のような粒子が舞う

### 石碑
- [ ] 森に5個の石碑（`StoneTablet_0`〜`_4`）が配置されている
- [ ] 近づいてメロディをクリアするとルーン文字が浮かび上がる

### オーブ
- [ ] 森に光る球（オーブ）が出現し、近づくと自動収集されEPが加算される
- [ ] 収集後、一定時間で別の位置にリスポーンする

## 既知の未対応・引き継ぎ事項

- `Assets/` 直下に本ゲームと無関係な私物ファイル
  （履歴書docx、Flutterアプリのメモ、`.command`スクリプト等）が混在。
  git commit前に build-engineer が確認・整理する。
- `PointSystemUI` のイベント購読解除は未実装（上記参照）。
