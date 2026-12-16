#!/usr/bin/env bash
# Puts the website together: web/ with the browser version of the game under play/.
#
#   tools/site.sh               build/site
#   tools/site.sh publish       build/site -> branch gh-pages, which GitHub Pages serves
set -euo pipefail
cd "$(dirname "$0")/.."
site="$PWD/build/site" game="${GAME_BUILD_DIR:-$PWD/build/release}/web"
rm -rf "$site"; mkdir -p "$site/play"
rsync -a --exclude .DS_Store --exclude '*.psd' --exclude social.html web/ "$site/"   # social.html is only there to take the picture for links from
rsync -a --exclude .DS_Store "$game/" "$site/play/"
touch "$site/.nojekyll"
du -sh "$site" | cut -f1
[[ "${1:-}" == publish ]] || exit 0
origin=$(git remote get-url origin) from=$(git rev-parse --short HEAD)
# For ten minutes a browser may still have the last page, and that one asks for its own files. So they stay online until the next time.
if git fetch -q "$origin" gh-pages; then
  for file in $(git show FETCH_HEAD:play/index.html | grep -oE 'Build/[^"]+'); do
    for name in "$file" "$file.pack"; do
      [[ -e "$site/play/$name" ]] || git show "FETCH_HEAD:play/$name" > "$site/play/$name" 2> /dev/null || rm -f "$site/play/$name"
    done
  done
fi
git -C "$site" init -q -b gh-pages
git -C "$site" add -A
git -C "$site" -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "Site from $from" -m "$(git log -1 --format='%(trailers:only,unfold)')"   # the same authors as the last commit here
git -C "$site" push -q --force "$origin" gh-pages
rm -rf "$site/.git"
