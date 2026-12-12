#!/bin/bash
set -eu
project="$(cd "$(dirname "$0")" && pwd -P)"
if [[ "$(uname -s)" != Darwin ]]; then
  echo "请在 Mac 上运行。"
  exit 1
fi
if [[ ! -f "$project/Assets/Scenes/Court.unity" ]]; then
  echo "请完整解压工程，保留此文件在 UnityRally 文件夹中。"
  exit 1
fi
best=0
editor=''
for file in /Applications/Unity/Hub/Editor/6000.7.*f*/Unity.app/Contents/MacOS/Unity; do
  [[ -x "$file" ]] || continue
  version="${file#*/Editor/6000.7.}"
  patch="${version%%f*}"
  [[ "$patch" =~ ^[0-9]+$ ]] || continue
  if [[ "$patch" -ge "$best" ]] && /usr/bin/file -b "$file" | grep -q arm64; then
    editor="$file"
    best="$patch"
  fi
done
if [[ -n "$editor" ]]; then
  exec /usr/bin/open -a "${editor%/Contents/MacOS/Unity}" --args -projectPath "$project"
fi
if [[ -d "/Applications/Unity Hub.app" ]]; then
  echo "请在 Hub 安装 Unity 6.7 LTS Apple Silicon 版，完成后重新打开此文件。如果自定义了安装目录，直接在 Hub 中添加工程。"
  exec /usr/bin/open -a "Unity Hub"
fi
echo "请在官方页面下载并安装 Unity Hub。"
exec /usr/bin/open https://unity.com/download
