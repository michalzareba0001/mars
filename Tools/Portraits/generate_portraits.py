#!/usr/bin/env python3
"""Generuje portrety załogi (okno załogi → szczegóły osoby) przez workflow n8n „Mars Colony – kadry intro (Gemini)”.

Użycie:
    MARS_INTRO_TOKEN=... python3 Tools/Portraits/generate_portraits.py                  # brakujące portrety
    MARS_INTRO_TOKEN=... python3 Tools/Portraits/generate_portraits.py "Ewa Kowalska"   # tylko te (nadpisuje)

Workflow musi być opublikowany w n8n (webhook produkcyjny) – po generowaniu wyłącz go.
Opisy postaci i styl: portraits.json (czwórka z pierwszej misji i Nora – jak we wstawkach, z kadrem-wzorem).
Pierwszy powstaje portret „referencePortrait” – pozostałe dostają go jako wzór stylu (nie twarzy).
Oryginały PNG: Tools/Portraits/out/, lekkie JPG 512×512 do Assets/Art/Portraits/ (nazwa pliku = imię i nazwisko;
dzieci – Children/, kolonistów bez zdjęcia – Pool/). Potem w Unity: Mars Colony → Dane: portrety załogi.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
CUTSCENES = os.path.join(ROOT, "Tools", "Cutscenes")
sys.path.insert(0, CUTSCENES)
from generate_panels import call_webhook, save_png, b64  # noqa: E402  (ten sam webhook co wstawki)

import subprocess  # noqa: E402

OUT = os.path.join(HERE, "out")
ASSETS = os.path.join(ROOT, "Assets", "Art", "Portraits")


def to_jpg(png_path, jpg_path):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", png_path,
                    "-vf", "scale=512:512", "-q:v", "3", jpg_path], check=True)


def main():
    token = os.environ.get("MARS_INTRO_TOKEN")
    if not token:
        sys.exit("Ustaw MARS_INTRO_TOKEN (nagłówek x-intro-token z workflow w n8n).")
    with open(os.path.join(HERE, "portraits.json"), encoding="utf-8") as f:
        cfg = json.load(f)
    only = set(sys.argv[1:])
    os.makedirs(OUT, exist_ok=True)

    groups = [("", cfg["people"]), ("Pool", cfg["pool"]), ("Children", cfg["children"])]
    ref_name = cfg["referencePortrait"]
    jobs = []
    for folder, people in groups:
        for person in people:
            jobs.append((folder, person))
    # Portret-wzór pierwszy.
    jobs.sort(key=lambda j: j[1]["name"] != ref_name)
    ref_png = os.path.join(OUT, ref_name + ".png")

    for folder, person in jobs:
        name = person["name"]
        png = os.path.join(OUT, name + ".png")
        if only and name not in only:
            continue
        if not only and os.path.exists(png):
            print(f"= {name} (jest)")
            continue

        refs = [b64(os.path.join(CUTSCENES, "out", r + ".png")) for r in person.get("refs", [])]
        prompt = cfg["style"] + "\n\n"
        if refs:
            prompt += ("The attached images are scenes from the same story: draw this person so they look exactly like the "
                       "matching character in them (same face, hair and age), in the same art style.\n\n")
        if name != ref_name and os.path.exists(ref_png):
            refs.append(b64(ref_png))
            prompt += ("The last attached image is another portrait from the same series: match its art style, framing, "
                       "lighting and background exactly, but draw a completely different person as described below.\n\n")
        if person["spec"] != "child":
            prompt += cfg["suit"].replace("{color}", cfg["colors"][person["spec"]]) + "\n\n"
        prompt += "The person: " + person["look"] + "."

        print(f"> {name} ...", flush=True)
        save_png(call_webhook(prompt, refs, token, aspect_ratio="1:1"), png)
        dest = os.path.join(ASSETS, folder)
        os.makedirs(dest, exist_ok=True)
        to_jpg(png, os.path.join(dest, name + ".jpg"))
        print(f"  zapisano {name}")


if __name__ == "__main__":
    main()
