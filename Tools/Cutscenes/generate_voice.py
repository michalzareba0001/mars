#!/usr/bin/env python3
"""Nagrywa lektora intro i wstawek (ElevenLabs, głos „Alice” – Marta z Kontroli Misji).

Użycie:
    python3 Tools/Cutscenes/generate_voice.py                       # brakujące nagrania wszystkich wstawek
    python3 Tools/Cutscenes/generate_voice.py intro.json            # brakujące nagrania jednej wstawki
    python3 Tools/Cutscenes/generate_voice.py intro.json 05_window  # tylko te (nadpisuje – zużywa kredyty)

Klucz: zmienna ELEVENLABS_API_KEY (ta sama co dla głosów transmisji). Surowe MP3 trafiają do
Tools/Cutscenes/out/<id>/, gotowe .ogg (mono, wyrównana głośność, bez efektu radia) do folderu „audio” wstawki.
Potem w Unity: Mars Colony → Dane: intro i wstawki.
"""
import glob
import json
import os
import subprocess
import sys
import urllib.error
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT_ROOT = os.path.join(HERE, "out")
VOICE_ID = "Xb7hH8MSUJpSbSDYk0k2"  # „Alice” – jak Marta w StoryVoiceSetup.cs
MODEL = "eleven_multilingual_v2"


def tts(text, key):
    body = json.dumps({"text": text, "model_id": MODEL, "language_code": "pl"}).encode()
    req = urllib.request.Request(
        f"https://api.elevenlabs.io/v1/text-to-speech/{VOICE_ID}?output_format=mp3_44100_128",
        data=body, method="POST", headers={
            "Content-Type": "application/json",
            "Accept": "audio/mpeg",
            "xi-api-key": key,
            "User-Agent": "mars-colony-intro/1.0",
        })
    try:
        with urllib.request.urlopen(req, timeout=120) as resp:
            return resp.read()
    except urllib.error.HTTPError as e:
        # np. 401 quota_exceeded – brak kredytów (ElevenLabs zgłasza to jak błąd autoryzacji)
        sys.exit(f"ElevenLabs {e.code}: {e.read().decode(errors='replace')[:400]}")


def record(cfg_file, only, key):
    with open(cfg_file, encoding="utf-8") as f:
        cfg = json.load(f)
    out_dir = os.path.join(OUT_ROOT, cfg["id"])
    asset_dir = os.path.join(ROOT, cfg["audio"])
    os.makedirs(out_dir, exist_ok=True)
    os.makedirs(asset_dir, exist_ok=True)
    for panel in cfg["panels"]:
        pid = panel["id"]
        text = panel.get("narration", "").strip()
        ogg = os.path.join(asset_dir, pid + ".ogg")
        if not text or (only and pid not in only):
            continue
        if not only and os.path.exists(ogg):
            print(f"= {cfg['id']}/{pid} (jest)")
            continue
        print(f"> {cfg['id']}/{pid}: {text}", flush=True)
        audio = tts(text, key)  # najpierw nagranie, potem plik – błąd nie zostawia pustego MP3
        mp3 = os.path.join(out_dir, pid + ".mp3")
        with open(mp3, "wb") as out:
            out.write(audio)
        encode(mp3, ogg)


def encode(mp3, ogg):
    """MP3 → .ogg dla Unity. Dwa przebiegi (najpierw WAV): przy kodowaniu od razu z loudnorm plik .ogg podaje
    złą długość i Unity ostrzega „source file was truncated”."""
    wav = os.path.splitext(mp3)[0] + ".wav"
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", mp3,
                    "-af", "loudnorm=I=-16:TP=-1.5:LRA=11,aresample=44100", "-ac", "1", wav], check=True)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav,
                    "-c:a", "libvorbis", "-q:a", "4", ogg], check=True)
    os.remove(wav)


def main():
    key = os.environ.get("ELEVENLABS_API_KEY")
    if not key:
        sys.exit("Ustaw ELEVENLABS_API_KEY.")
    if len(sys.argv) > 1:
        record(os.path.join(HERE, sys.argv[1]), set(sys.argv[2:]), key)
        return
    for cfg_file in sorted(glob.glob(os.path.join(HERE, "*.json"))):
        if os.path.basename(cfg_file) != "common.json":
            record(cfg_file, set(), key)


if __name__ == "__main__":
    main()
