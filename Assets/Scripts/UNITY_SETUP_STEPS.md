# 🍄 光るキノコの音楽会 — Unity セットアップ手順（詳細版）

## ① シーンを作る（2分）

1. Unity エディターを開く（My3DGame プロジェクト）
2. Hierarchy の空白部分を右クリック →「Create Empty」
3. 名前を `GameSetup` に変更
4. Inspector の「Add Component」→「Mushroom Game Setup」を選択
5. Inspector で「Mushroom Game Setup (Script)」を右クリック
6. **「Setup Mushroom Scene」をクリック**
   → キノコ8本・プレイヤー・カメラ・蛍が自動生成される

---

## ② メロディチャレンジを追加する（1分）

1. 同じ `GameSetup` オブジェクトを選択した状態で
2. Inspector で「Mushroom Game Setup (Script)」を右クリック
3. **「Setup Melody Challenge」をクリック**
   → `GameLogic`・`GameCanvas` オブジェクトが自動生成される

---

## ③ Game Manager を追加する（30秒）

1. Hierarchy →「Create Empty」→ 名前を `GameManager` にする
2. Inspector → Add Component → 「Game Manager」を選択
3. （オプション）`Max Mistakes` を 3 のまま or お好みで変更

---

## ④ High Score Manager を追加する（30秒）

1. `GameManager` オブジェクトに Add Component → 「High Score Manager」
   （同じ GameObject でもOK）

---

## ⑤ Progress UI を追加する（1分）

1. Hierarchy で `GameCanvas` を展開
2. `GameCanvas` の中に「Create Empty」→ 名前を `ProgressUI`
3. `ProgressUI` に Add Component → 「Melody Progress UI」
4. `ProgressUI` の RectTransform:
   - Anchors: Top Center
   - Pos Y: -80（画面上部に配置）

---

## ⑥ Play！

▶ を押す

**最初の動作：**
- 蛍がふわふわ飛ぶ
- 2秒後にキノコが順番に光る（お題のメロディ）
- WASDでプレイヤーを動かしてキノコに近づく
- 光ったキノコの順番通りに踏む！
- 全部正解 → 虹色エフェクト＋ファンファーレ🌈

---

## トラブルシューティング

| 症状 | 原因 | 解決方法 |
|---|---|---|
| 音が鳴らない | AudioListener なし | Main Camera に AudioListener があるか確認 |
| キノコが反応しない | Player タグ未設定 | Player オブジェクトのTag が「Player」か確認 |
| マゼンタ（ピンク）の素材 | URP シェーダーが見つからない | 「Setup Mushroom Scene」をもう一度実行 |
| エラー「Tag: Mushroom is not defined」 | Mushroom タグ未登録 | Edit→Project Settings→Tags→+→「Mushroom」追加 |
| MelodyChallenge が動かない | GameLogic が見つからない | 「Setup Melody Challenge」を再実行 |

---

## 難易度の変更

1. Hierarchy → `GameLogic` を選択
2. Inspector → 「Melody Challenge (Script)」
3. `Difficulty` を `Easy` / `Normal` / `Hard` から選択

| 難易度 | お題の速さ |
|---|---|
| Easy | ゆっくり（初心者向け）|
| Normal | 標準 |
| Hard | 速い（上級者向け）|
