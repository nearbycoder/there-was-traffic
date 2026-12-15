"""
soundtrack - the score as a record to listen to, made from the masters that music.py leaves in build/audio.

    art/.venv/bin/python art/audio/soundtrack.py <folder>      # writes five numbered .mp3 files with cover and titles (needs ffmpeg)

In the game a lane adds its instrument when it opens. Here the lanes open by themselves, eight bars at a time.
"""
import os
import subprocess
import sys
import tempfile

import numpy as np
import soundfile as sf

from music import BARS, LOOP, OGG, ROOT, WAV
from music_check import lufs
from music_synth import SR, db, edges, tame

BAR = LOOP / BARS
BIKE, ROAD, RAIL, WATER, RUNWAY, STARS, TUNE = "m1_bike", "m2_road", "m3_rail", "m4_water", "m5_runway", "m6_stars", "m_melody"
ALBUM, COVER = "There Was Traffic", os.path.join(ROOT, "game", "Assets", "Icons", "icon.png")


def master(name):
    path = os.path.join(WAV, name + ".wav")
    if not os.path.exists(path): subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "music.py"), name], check=True)
    return sf.read(path)[0]


def street(bars, parts, fade=0):
    """parts: which layer plays from bar a up to bar b, counted from 0. A layer arrives within one beat and leaves within two bars."""
    out = np.zeros((round(bars * BAR), 2))
    for name, a, b in parts:
        x = master(name); x = np.tile(x, (int(np.ceil(bars / BARS)), 1))[:len(out)]
        at = np.arange(len(out)) / BAR
        level = np.clip((at - a) * 4 + 1, 0, 1) if a else np.ones(len(out))
        if b < bars: level = level * np.clip(1 - (at - b) / 2, 0, 1)
        out += x * (level ** 2)[:, None]
    if fade:
        at = np.arange(len(out)) / BAR; out *= (np.clip((bars - at) / fade, 0, 1) ** 1.6)[:, None]
    return out


def six_lanes():
    return street(124, [(BIKE, 0, 124), (ROAD, 8, 112), (RAIL, 16, 116), (TUNE, 24, 124), (WATER, 32, 104), (RUNWAY, 48, 108), (STARS, 64, 100)], fade=10)


def in_the_shell():
    x = np.tile(master("m_shell"), (4, 1)); at = np.arange(len(x)) / SR; end = len(x) / SR
    return x * np.clip(at / 3, 0, 1)[:, None] ** 1.5 * np.clip((end - at) / 12, 0, 1)[:, None] ** 1.5


def no_hurry():
    return street(64, [(BIKE, 0, 64), (WATER, 8, 56), (STARS, 16, 60), (RAIL, 32, 48)], fade=8)


TRACKS = [
    ("There Was Traffic", lambda: master("m_title"), -16),
    ("Six Lanes", six_lanes, -15.5),
    ("At Home, in the Shell", in_the_shell, -19),
    ("No Hurry, Honestly", no_hurry, -17.5),
    ("Right of Way", lambda: master("m_finale"), -15.5),
]


def main(folder):
    os.makedirs(folder, exist_ok=True)
    for i, (title, play, loud) in enumerate(TRACKS, 1):
        x = play(); x = x * db(loud - lufs(x)); x = edges(tame(x, db(-3.5), db(-1.2)), .003, .05)
        with tempfile.TemporaryDirectory() as tmp:
            wav = os.path.join(tmp, "track.wav"); sf.write(wav, x, SR, subtype="PCM_24"); out = os.path.join(folder, f"{i:02d} {title}.mp3")
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-i", COVER, "-map", "0:a", "-map", "1:v", "-vf", "scale=1000:1000", "-c:a", "libmp3lame", "-q:a", "0", "-c:v", "mjpeg", "-q:v", "3",
                            "-disposition:v", "attached_pic", "-id3v2_version", "3", "-metadata", f"title={title}", "-metadata", f"album={ALBUM}", "-metadata", "artist=Nearbycoder", "-metadata", f"track={i}/{len(TRACKS)}",
                            "-metadata", "genre=Soundtrack", "-metadata", "date=2026", "-metadata:s:v", "title=Album cover", "-metadata:s:v", "comment=Cover (front)", out], check=True)
        print(f"{i:02d} {title:<24}{len(x) / SR // 60:3.0f}:{len(x) / SR % 60:04.1f}   {lufs(x):6.1f} LUFS   {os.path.getsize(out) / 1e6:.1f} MB")


if __name__ == "__main__":
    main(sys.argv[1])
