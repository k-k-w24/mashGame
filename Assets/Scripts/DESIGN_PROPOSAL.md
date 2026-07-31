# 🍄 Mushroom Forest — リアリティ & ポイントシステム 設計提案
**チーム: NeuroBurst / 作成: 2026-07-30**
*「明日の朝までに考えておいてほしい」対応 — 実装済みスクリプト + 今後の検討事項*

---

## ✅ 今回実装したもの（コードに追加済み）

### 1. `PointSystem.cs` — 永続探索ポイント（EP）システム
- キノコを正しく踏む (+20 EP)、メロディクリア (+150 EP)、オーブ収集 (+10 EP)で貯まる
- 累計EPに応じてレベルアップ（Lv1〜10+）
- PlayerPrefsで永続保存 → 次のセッションに引き継ぎ可能
- レベルに応じてキノコの色・メロディのアンロックに拡張可能

### 2. `ExplorationOrb.cs` + `OrbSpawner.cs` — 探索オーブ
- 森の中にランダムで光る球（オーブ）が15個出現
- プレイヤーが近づくと自動収集（半径2m）→ EP加算
- 一定時間後にリスポーン（デフォルト8秒）
- 「歩き回ることに意味を持たせる」施策

### 3. `MushroomWindSway.cs` — リアルな風の揺れ
- キノコが自然な風で揺れるアニメーション
- パーリンノイズを使った不規則な揺れ
- 突風（Gust）機能付き: ランダムな間隔で一時的に大きく揺れる
- MushroomNote の上下ボブと独立して動作

### 4. `FootstepSystem.cs` — 足音システム
- 移動中に一定間隔でプロシージャル足音を生成
- 地形のタグ（Grass, Stone, Wood...）ごとに音色変更可能
- 着地時の着地音対応
- 外部サウンドファイル不要（サイン波合成で動作）

### 5. `PlayerController.cs` v2 — 慣性(Inertia)移動
- 入力→速度の変化に加速・減速を追加
- 止まるときにスムーズに減速するためリアルな動きに
- `acceleration` / `deceleration` パラメータで調整可能

---

## 🧠 チームで議論してほしい項目

### A. ポイント経済設計 — 「何がユーザーにとって嬉しいか」

| 案 | メリット | 懸念点 |
|---|---|---|
| **レベル解放型**（今回実装） | 「次のレベルまで○○EP」で毎回目標が明確 | レベルが上がりすぎると飽き |
| **コレクション型** | キノコの種類を集める楽しさ | 実装コスト大 |
| **デイリーミッション** | 毎日ログインする理由ができる | サーバー管理が必要 |
| **フレンドランキング** | 競争心で継続率UP | オンライン機能が必要 |

**今週の結論として決めたいこと:**
- [ ] EPの1日上限はつけるか？（インフレ防止）
- [ ] レベルで解放するのは「キノコの色」か「新しいメロディ」か「エリア」か
- [ ] ポイントのリセット機能は必要か（NG: 喪失感が強い）

---

### B. リアリティ向上 — さらに追加できるもの

#### 環境系（実装難易度: 中）
- **蛍（Firefly）パーティクル**: 夜っぽい雰囲気のためのホタル
- **霧効果**: Distance Fog を調整してミステリアスな森に
- **水たまり反射**: 地面に水たまりでリアルな反射

#### プレイヤー系（実装難易度: 低〜中）
- **着地アニメーション**: ジャンプ→着地時のスクワット
- **走り vs 歩きの切り替え**: Shiftキーで速度アップ + 足音テンポ変化
- **影のリアル化**: キャラクターのシャドウ設定改善

#### キノコ系（実装難易度: 低）
- **踏んだときの弾む反応**: 現在のスケールバウンスをより大きく
- **踏んだ後の胞子パーティクル**: キノコから粉が舞う視覚効果
- **夜になると光が増す**: 時間帯システム（Time.time ベース）

---

### C. ユーザー体験の仮説（検証したいこと）

1. **「歩くこと自体が報酬になるか？」** → オーブシステムで検証
   - 仮説: オーブがあることでプレイ時間が20%増える
   - 測定方法: セッション時間の平均、オーブ収集率

2. **「レベルアップの頻度は適切か？」** → 現在の設定では
   - Lv2: 200 EP (= オーブ20個 or メロディ1クリア少し + 数分プレイ)
   - Lv3: 500 EP, Lv4: 1000 EP と指数的に増加
   - 最初の数回は頻繁に上がって「気持ちよさ」を演出

3. **「音の多様性は足りているか？」** → 5曲（きらきら星など）
   - Lv5以上でオリジナル曲が増えると嬉しい？
   - コミュニティからの曲追加機能も？

---

## 📋 セットアップ手順（Unity側でやること）

### PointSystem の追加
1. 空の GameObject `[PointSystem]` を作成
2. `PointSystem` スクリプトをアタッチ
3. Canvas に以下の TextMeshPro UIを作って接続:
   - `EP Text`: 現在のEP表示
   - `Level Text`: レベル・進捗バー
   - `LevelUp Banner`: レベルアップ時に一時表示（初期は非アクティブ）

### OrbSpawner の追加
1. 空の GameObject `[OrbSpawner]` を作成
2. `OrbSpawner` スクリプトをアタッチ
3. maxOrbs, spawnRadius を好みで調整
4. orbPrefab は空でもOK（デフォルトの球体が自動生成される）

### MushroomWindSway の追加
1. 各キノコ GameObject に `MushroomWindSway` をアタッチ
   - または `MushroomForestSpawner` 内でキノコ生成時に `AddComponent<MushroomWindSway>()` を追記
2. swayAmount: 2〜4 程度が自然

### FootstepSystem の追加
1. Player GameObject に `FootstepSystem` スクリプトをアタッチ
2. 地面オブジェクトのタグを設定（Grass / Ground / Stone など）

### PlayerController v2
- 既存の PlayerController.cs と置き換え済み
- Inspector で `acceleration` / `deceleration` を調整

---

## 🎯 明日の朝までに決めること（チームTO-DO）

- [ ] **EPのバランス調整**: 上記の数値でいいか合意
- [ ] **アンロック報酬の内容**: レベルで何を解放するか決定
- [ ] **MushroomForestSpawner改修**: 生成したキノコに WindSway を自動付与するコード追加
- [ ] **UI実装担当**: EP表示・レベルバーのUI作成
- [ ] **テスト**: オーブが正常に出現・収集・EP加算されるか確認

---

*作成: Claude (NeuroBurst AI コンサルタント) / 2026-07-30*

---

## ✅ 実装完了報告（2026-07-31・10人チームによる完成対応）

前回作成された本提案書のスクリプト群は、**シーン内のどのGameObjectにも
アタッチされておらず実際には一切動作していなかった**ことが判明したため、
今回は「配線」を最優先で対応した上で、チームTO-DO・セクションBを全項目実装した。
詳細な進捗は `TEAM_BACKLOG.md` を参照。

- **mushroom-systems-engineer**: `GameSystemsBootstrap.cs`（新規）で
  PointSystem/OrbSpawner/ForestAwakening/FireflySystem/EnvironmentSetup/
  BloomSetup/PuddleReflectionをPlay時に自動生成・配線。
  `StoneTabletSpawner.cs`（新規）で石碑5個をプロシージャル配置。
  MushroomForestSpawnerにWindSway自動付与、キノコの弾む反応を強調、
  踏んだ後の胞子パーティクルを追加。
- **game-designer**: EP日次上限800を導入(インフレ防止)、レベル報酬は
  「キノコの色」アンロック方式に決定、ポイントリセットは非公開のまま維持。
- **ui-ux-engineer**: `PointSystemUI.cs`（新規）でEP/レベルバー/
  レベルアップバナーをコード生成、手動Canvas配置は不要に。
- **gameplay-programmer**: Shift走り・Spaceジャンプ・着地スクワット・
  ソフトシャドウを`PlayerController.cs`に追加。
- **audio-designer**: `FootstepSystem.cs`に走行時テンポアップと
  着地の強弱に応じた音量/音程変化を追加。
- **environment-artist**: `PuddleReflection.cs`（新規）で水たまり反射を追加、
  ForestAwakeningのステージ進行と連動。
- **qa-tester**: 静的レビュー実施、`QA_CHECKLIST.md`（新規）で手動確認観点を整理。
- **build-engineer**: git衛生チェック（私物ファイル混在を指摘・削除はせず）、
  パフォーマンス設定は妥当と確認。
- **technical-writer**: 本セクション、`SETUP_GUIDE.md`、`UNITY_SETUP_STEPS.md`を更新。
