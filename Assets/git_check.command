#!/bin/bash
echo "=== Androidプロジェクト Git状況チェック ==="
echo ""

PROJECTS=(
  "$HOME/projectMain/project2026/mini_game_app"
  "$HOME/projectMain/project2026/RPG_game"
  "$HOME/projectMain/project2026/roulette"
  "$HOME/Documents/わろた_2026"
)

for dir in "${PROJECTS[@]}"; do
  name=$(basename "$dir")
  echo "📁 $name ($dir)"
  if [ ! -d "$dir" ]; then
    echo "   ❌ フォルダが存在しない"
  elif [ -d "$dir/.git" ]; then
    cd "$dir"
    remote=$(git remote get-url origin 2>/dev/null || echo "リモートなし")
    echo "   ✅ git初期化済み"
    echo "   🔗 remote: $remote"
    changed=$(git status --short | wc -l | tr -d ' ')
    echo "   📝 未コミット: $changed ファイル"
    git status --short | head -5
  else
    echo "   ⚠️  git未初期化"
  fi
  echo ""
done

echo "完了 — ウィンドウを閉じてください"
