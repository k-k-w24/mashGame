# 🍄 光るキノコの音楽会 — セットアップガイド

## スクリプト一覧

| ファイル | 役割 |
|---|---|
| `PlayerController.cs` | WASDでプレイヤーを動かす（新InputSystem対応済み）|
| `FollowCamera.cs` | カメラがプレイヤーを追う |
| `MushroomNote.cs` | キノコの音・光・ヒント・虹色エフェクト |
| `FloatingLabel.cs` | キノコの真上に音名を表示（近づくと拡大）|
| `MushroomGameSetup.cs` | シーンとチャレンジの自動セットアップ |
| `MushroomManager.cs` | キノコ全体の管理・Transform取得 |
| `MelodyChallenge.cs` | お題メロディ・正誤判定・スコア |
| `MelodyVisualizer.cs` | お題をキノコの色ブロックで画面下部に表示 |
| `MelodyProgressUI.cs` | 現在の進捗をドット（●）で表示 |
| `NoteCompass.cs` | 次のキノコへの方向矢印を表示 |
| `GameUI.cs` | フラッシュ・スコア・UIサウンド |
| `GameManager.cs` | ゲーム状態管理（タイトル→プレイ→クリア）|
| `TitleScreen.cs` | タイトル画面 |
| `HighScoreManager.cs` | ハイスコアをPlayerPrefsで保存 |

---

## Unity セットアップ手順（2ステップ）

### Step 1: シーンを生成する
1. Hierarchy で空の GameObject を作成
2. `MushroomGameSetup` スクリプトをアタッチ
3. Inspector で右クリック →「**Setup Mushroom Scene**」
4. 8本のキノコ（音名ラベル付き）・プレイヤー・カメラ・蛍が自動生成

### Step 2: メロディチャレンジを追加する
1. 同じ GameObject（MushroomGameSetup がついてるもの）を選択
2. Inspector で右クリック →「**Setup Melody Challenge**」
3. 以下が自動作成されます：
   - `GameLogic` → MelodyChallenge + MushroomManager
   - `GameCanvas` → GameUI + MelodyVisualizer（下部カラーブロック）+ NoteCompass（方向矢印）

### Step 3: Play！
- ▶ ボタンを押す
- 2秒後にお題メロディが流れる（キノコが光る）
- 画面下の色ブロックで「次は何色のキノコ」か確認
- WASDでキノコに近づいて踏む
- 矢印がターゲットキノコの方向を指してガイドしてくれる

---

## ゲームの流れ

```
タイトル画面（スペースキーでスタート）
    ↓
カウントダウン（3・2・1・スタート！）
    ↓
お題メロディ表示（キノコが順番に光る）
    ↓
入力待機（コンパス矢印＋カラーブロックでガイド）
    ↓ 全音符正解          ↓ 3回ミス
クリア！虹色エフェクト   ゲームオーバー→リスタート
    ↓
次のメロディへ（全5曲）
    ↓
全曲クリア → ハイスコア保存
```

## 収録メロディ

1. きらきら星（ドドソソララソ）
2. かえるの歌（ドレミファミレド）
3. 喜びの歌（ミミファソソファミレ）
4. ハッピーバースデー（ドドレドファミ）
5. 森の魔法・オリジナル（ドミソド♪ミソラファ）

## スコアシステム

- 正解: 100点
- コンボボーナス: +50点 × (コンボ数-1)
- 例: 3コンボ目 = 100 + 100 = 200点
- HighScoreManager がベストスコア・コンボ・クリア回数をローカル保存

## キノコの色と音

| noteIndex | 音 | 色 | 周波数 |
|---|---|---|---|
| 0 | ド | 赤 | 261.63 Hz |
| 1 | レ | オレンジ | 293.66 Hz |
| 2 | ミ | 黄 | 329.63 Hz |
| 3 | ファ | 緑 | 349.23 Hz |
| 4 | ソ | 水色 | 392.00 Hz |
| 5 | ラ | 青 | 440.00 Hz |
| 6 | シ | 紫 | 493.88 Hz |
| 7 | ド♪ | ピンク | 523.25 Hz |

## 難易度設定

Hierarchy → `GameLogic` → Inspector → Melody Challenge → Difficulty

| 設定 | お題表示速度 | 対象 |
|---|---|---|
| Easy | 1.2秒/音符 | 子供・初心者 |
| Normal | 0.9秒/音符 | 標準 |
| Hard | 0.55秒/音符 | 上級者 |

## NoteCompass のセットアップ（自動）

「Setup Melody Challenge」を実行すると自動でCanvasに追加されます。
Inspector で arrowRect / arrowImage を確認してください。
△の白い正方形が矢印の代わりに使われます（スプライト差し替え可）。

## 🧑‍🤝‍🧑 追加システム（NeuroBurstチーム / 自動化済み・手動セットアップ不要）

以下は `GameSystemsBootstrap.cs` / 各スクリプト自身の `RuntimeInitializeOnLoadMethod`
により **Play時に自動生成される** ため、Step 1-3 に加えて手動でGameObjectを
作る必要はない。詳細な実装経緯は `TEAM_BACKLOG.md` / `DESIGN_PROPOSAL.md` 参照。

| ファイル | 役割 | 自動生成 |
|---|---|---|
| `GameSystemsBootstrap.cs` | 下記システムをPlay時にまとめて生成・配線 | ✅ |
| `PointSystem.cs` | 探索ポイント(EP)・レベル・アンロック管理 | ✅ |
| `PointSystemUI.cs` | EP/レベルバー/レベルアップバナーのHUD | ✅ |
| `OrbSpawner.cs` / `ExplorationOrb.cs` | 探索オーブの出現・収集 | ✅ |
| `ForestAwakening.cs` | メロディクリア数に応じた森の段階的覚醒演出 | ✅ |
| `FireflySystem.cs` | 蛍パーティクル | ✅ |
| `EnvironmentSetup.cs` | 霧・アンビエントライト・時間帯プリセット | ✅ |
| `BloomSetup.cs` | Bloom/Color Grading/Vignette (URP Post Processing) | ✅ |
| `PuddleReflection.cs` | 水たまり反射演出 | ✅ |
| `StoneTabletSpawner.cs` / `StoneTablet.cs` | 石碑5個の配置・ストーリー解放 | ✅ |
| `MushroomWindSway.cs` | キノコの風揺れ（`MushroomForestSpawner`生成時に自動付与） | ✅（生成元経由）|
| `FootstepSystem.cs` | 足音（地形タグ別・走行時テンポアップ）| 手動アタッチ（Player） |

手動調整が必要なのは、各コンポーネントのInspector上の数値（EP上限・オーブ数・
霧の濃さ等）のチューニングのみ。

### 新しい操作
- **Shift**: 走る（足音のテンポも変わる）
- **Space**: ジャンプ（着地時に軽いスクワット演出）

## トラブルシューティング

| 症状 | 解決方法 |
|---|---|
| 音が鳴らない | Main Camera に AudioListener があるか確認 |
| キノコが反応しない | Playerタグが「Player」か確認 |
| マゼンタ素材 | 「Setup Mushroom Scene」をもう一度実行 |
| `Tag: Mushroom is not defined` | Project Settings → Tags → +「Mushroom」追加 |
| FloatingLabel が表示されない | TextMeshPro が使えるか確認（Window→Package Manager→TMP） |
| NoteCompass の矢印が動かない | GameLogicのMushroomManagerが起動しているか確認 |
