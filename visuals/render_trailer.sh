#!/usr/bin/env bash
# Render the README banner and trailer into docs/media/.
#   visuals/render_trailer.sh
# Needs the same tools as render.sh: manim, ffmpeg, gifsicle.
set -euo pipefail
cd "$(dirname "$0")"
MANIM="${MANIM:-manim}"
TMP="${TMPDIR:-/tmp}/course-trailer"
dest=../docs/media
mkdir -p "$dest"

"$MANIM" render -r 1600,900 -s --media_dir "$TMP" --disable_caching -v WARNING --progress_bar none trailer.py Banner
ffmpeg -v error -y -i "$TMP/images/trailer/Banner_ManimCE_"*.png -vf "crop=1600:400:0:250" "$dest/banner.png"

"$MANIM" render -r 1280,720 --fps 24 --media_dir "$TMP" --disable_caching -v WARNING --progress_bar none trailer.py Trailer
mp4="$TMP/videos/trailer/720p24/Trailer.mp4"
ffmpeg -v error -y -i "$mp4" -c:v libx264 -preset veryslow -crf 24 -tune animation -pix_fmt yuv420p -movflags +faststart -an "$dest/trailer.mp4"
ffmpeg -v error -y -i "$mp4" \
  -vf "fps=10,scale=880:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=96:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle" \
  "$TMP/trailer.gif"
gifsicle -O3 --lossy=60 "$TMP/trailer.gif" -o "$dest/trailer.gif"
du -h "$dest"/*
