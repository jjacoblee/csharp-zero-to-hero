#!/usr/bin/env bash
# Render the course animations with Manim Community and turn them into README GIFs.
#   visuals/render.sh                     render every module (concept clips and solution walkthroughs)
#   visuals/render.sh 07                  render one module
#   visuals/render.sh 07 M07E3            render one concept clip   (S07E3a: one solution walkthrough)
#   FILES=s07.py visuals/render.sh 07     only the solution walkthroughs of one module
# Output: modules/NN-*/media/exN.gif + exN.mp4     concept clips, from mNN.py
#         modules/NN-*/media/solN.gif + solN.mp4   solution walkthroughs, from sNN.py
#         visuals/out/*.mp4                        Manim's original renders (not committed)
# The .gif is what the README embeds; the .mp4 is the same clip as a small video you can pause.
# Needs: pip install manim, plus ffmpeg and gifsicle on PATH. See visuals/README.md.
set -euo pipefail
cd "$(dirname "$0")"
MANIM="${MANIM:-manim}"
TMP="${TMPDIR:-/tmp}/course-visuals"

for file in ${FILES:-m[0-9][0-9].py s[0-9][0-9].py}; do
  [ -e "$file" ] || continue
  nn="${file:1:2}"
  kind="${file:0:1}"   # m = concept clips (exN), s = solution walkthroughs (solN)
  if [ "$kind" = s ]; then prefix=S out=sol res=1280,720 dir=720p12 gifw=960; else prefix=M out=ex res=800,450 dir=450p12 gifw=720; fi
  [ -n "${1:-}" ] && [ "$((10#$1))" != "$((10#$nn))" ] && continue
  dest=$(ls -d ../modules/"$nn"-*/ | head -1)media
  mkdir -p "$dest"
  scenes=$(grep -oE "^class ${prefix}${nn}E[0-9]+[a-z]?" "$file" | sed 's/class //')
  if [ -n "${2:-}" ]; then
    [ "${2:0:1}" = "$prefix" ] || continue   # M07E3 is a concept clip, S07E3a a solution walkthrough
    scenes="$2"
  fi
  echo "== module $nn: $(echo $scenes | wc -w) clip(s)"
  # shellcheck disable=SC2086
  "$MANIM" render -ql -r "$res" --fps 12 --media_dir "$TMP" --disable_caching -v WARNING --progress_bar none "$file" $scenes
  for s in $scenes; do
    n=$(echo "$s" | sed -E 's/^[MS][0-9]+E//')
    mp4="$TMP/videos/${file%.py}/$dir/$s.mp4"
    mkdir -p out && cp "$mp4" "out/$s.mp4"
    ffmpeg -v error -y -i "$mp4" \
      -vf "fps=8,scale=$gifw:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=56:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle" \
      "$TMP/$s.gif"
    gifsicle -O3 --lossy=80 "$TMP/$s.gif" -o "$dest/$out$n.gif"
    ffmpeg -v error -y -i "$mp4" -c:v libx264 -preset veryslow -crf 28 -tune animation \
      -pix_fmt yuv420p -movflags +faststart -an "$dest/$out$n.mp4"
  done
done
du -ch ../modules/*/media/*.gif 2>/dev/null | tail -1
