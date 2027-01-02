#!/usr/bin/env bash
# Rebuilds the decode-golden fixtures: one second of the CC0 drum loop (tests/golden-corpus/song/loops/dnb-a.wav,
# 48 kHz mono) cut and encoded to every format TrackScanner accepts (see src/Sholto.App.Library/TrackScanner.cs).
# MP3 is read in-process by NLayer, WAV/AIFF by NAudio; FLAC, M4A, AAC and MP4 are ffmpeg only.
# Needs ffmpeg with libmp3lame. Commit the files it writes; the tests read them without ffmpeg.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
loop="$here/../../../golden-corpus/song/loops/dnb-a.wav"
cut=(-v error -y -ss 2 -t 1 -i "$loop" -map_metadata -1 -fflags +bitexact)
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a pcm_s16le "$here/dnb-44100-stereo.wav"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a pcm_s16be "$here/dnb-44100-stereo.aiff"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a pcm_s16be "$here/dnb-44100-stereo.aif"
ffmpeg "${cut[@]}" -ac 1 -ar 22050 -c:a pcm_s16le "$here/dnb-22050-mono.wav"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a libmp3lame -b:a 128k "$here/dnb-44100-128k.mp3"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a libmp3lame -q:a 4 "$here/dnb-44100-vbr.mp3"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a flac "$here/dnb-44100.flac"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a aac -b:a 128k "$here/dnb-44100.m4a"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a aac -b:a 128k -f adts "$here/dnb-44100.aac"
ffmpeg "${cut[@]}" -ac 2 -ar 44100 -c:a aac -b:a 128k -f mp4 "$here/dnb-44100.mp4"
