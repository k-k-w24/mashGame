#!/bin/bash
# フォルダ整理スクリプト
# 実行方法: bash ~/My3DGame/Assets/organize.sh

DOWNLOADS=~/Downloads
DESKTOP=~/Desktop
TRASH=~/.Trash

echo "🗂️  整理開始..."

# === デスクトップのスクリーンショットをゴミ箱へ ===
echo "📸 デスクトップのスクリーンショットをゴミ箱へ..."
find "$DESKTOP" -maxdepth 1 -name "スクリーンショット*.png" -exec mv {} "$TRASH/" \;
find "$DESKTOP" -maxdepth 1 -name "Screenshot*.png" -exec mv {} "$TRASH/" \;

# === Downloadsフォルダにサブフォルダを作成 ===
echo "📁 サブフォルダを作成中..."
mkdir -p "$DOWNLOADS/求職書類"
mkdir -p "$DOWNLOADS/個人写真"
mkdir -p "$DOWNLOADS/Unity"
mkdir -p "$DOWNLOADS/書類"
mkdir -p "$DOWNLOADS/スクリーンショット"

# === 求職書類 ===
echo "📄 求職書類を整理中..."
for f in "$DOWNLOADS"/resume*.docx "$DOWNLOADS"/resume*.pdf "$DOWNLOADS"/resume*.doc \
          "$DOWNLOADS"/技術経歴書*.pdf "$DOWNLOADS"/履歴書*.pdf \
          "$DOWNLOADS"/職務経歴書*.pdf; do
  [ -f "$f" ] && mv "$f" "$DOWNLOADS/求職書類/"
done

# === 個人写真 ===
echo "🖼️  個人写真を整理中..."
for f in "$DOWNLOADS"/IMG_*.jpg "$DOWNLOADS"/IMG_*.jpeg "$DOWNLOADS"/IMG_*.HEIC \
          "$DOWNLOADS"/IMG_*.HEIC.zip "$DOWNLOADS"/passport.jpeg \
          "$DOWNLOADS"/IMG_*.png; do
  [ -f "$f" ] && mv "$f" "$DOWNLOADS/個人写真/"
done

# === Unityファイル ===
echo "🎮 Unityファイルを整理中..."
for f in "$DOWNLOADS"/UnityHub*.dmg "$DOWNLOADS"/Unity*.dmg \
          "$DOWNLOADS"/HornedHelmet*.obj "$DOWNLOADS"/HornedHelmet*.zip; do
  [ -f "$f" ] && mv "$f" "$DOWNLOADS/Unity/"
done

# === 書類PDF ===
echo "📑 書類を整理中..."
for f in "$DOWNLOADS"/*FreeStyle*.pdf "$DOWNLOADS"/*FreStyle*.pdf \
          "$DOWNLOADS"/bank.PNG "$DOWNLOADS"/neuroburst_team_prompts.md; do
  [ -f "$f" ] && mv "$f" "$DOWNLOADS/書類/"
done

# === Downloads内のスクリーンショット ===
echo "🗑️  Downloads内のスクリーンショットをゴミ箱へ..."
find "$DOWNLOADS" -maxdepth 1 -name "スクリーンショット*.png" -exec mv {} "$TRASH/" \;
find "$DOWNLOADS" -maxdepth 1 -name "Screenshot*.png" -exec mv {} "$TRASH/" \;

echo "✅ 整理完了！"
echo ""
echo "📊 結果:"
echo "  求職書類: $(ls "$DOWNLOADS/求職書類" 2>/dev/null | wc -l | tr -d ' ') 件"
echo "  個人写真: $(ls "$DOWNLOADS/個人写真" 2>/dev/null | wc -l | tr -d ' ') 件"
echo "  Unity:   $(ls "$DOWNLOADS/Unity" 2>/dev/null | wc -l | tr -d ' ') 件"
echo "  書類:    $(ls "$DOWNLOADS/書類" 2>/dev/null | wc -l | tr -d ' ') 件"
echo "  ゴミ箱へ移動したスクリーンショット: デスクトップ + Downloads内"
