#!/usr/bin/env python3
"""Generuje kadry komiksu (intro i wstawki) przez workflow n8n „Mars Colony – kadry intro (Gemini)”.

Użycie:
    MARS_INTRO_TOKEN=... python3 Tools/Cutscenes/generate_panels.py intro.json            # brakujące kadry
    MARS_INTRO_TOKEN=... python3 Tools/Cutscenes/generate_panels.py crash_ares2.json 02_failure  # tylko te (nadpisuje)

Workflow musi być opublikowany w n8n (webhook produkcyjny) – po generowaniu wyłącz go.
Styl i opis załogi: common.json. Wstawka: <plik>.json (id, foldery, kadry).
 - referencePanel – kadr tej wstawki robiony jako pierwszy i dawany jako wzór pozostałym,
 - cast – postacie z common.json („nora”), których opis trafia do kadru,
 - references – gotowe kadry innych wstawek („intro/02_crew”) jako wzór stylu i postaci
   (kadr może mieć własne „references” – zastępują te ze wstawki, np. gdy wzór podsuwa złe szczegóły).
Oryginały PNG trafiają do Tools/Cutscenes/out/<id>/, lekkie JPG 1280×720 (wymiary podzielne przez 4 –
kompresja tekstur w Unity) do folderu „textures”.
"""
import base64
import json
import os
import subprocess
import sys
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT_ROOT = os.path.join(HERE, "out")
WEBHOOK = "https://eve311-20311.mikrus.cloud/webhook/mars-colony-intro-panel"


def call_webhook(prompt, ref_images, token, aspect_ratio="16:9"):
    body = json.dumps({"prompt": prompt, "refImages": ref_images, "aspectRatio": aspect_ratio}).encode()
    req = urllib.request.Request(WEBHOOK, data=body, method="POST", headers={
        "Content-Type": "application/json",
        "x-intro-token": token,
        # Proxy przed n8n odrzuca domyślny User-Agent Pythona (403).
        "User-Agent": "mars-colony-intro/1.0",
    })
    with urllib.request.urlopen(req, timeout=300) as resp:
        data = json.loads(resp.read())
    for cand in data.get("candidates", []):
        for part in cand.get("content", {}).get("parts", []):
            inline = part.get("inlineData") or part.get("inline_data")
            if inline and inline.get("data"):
                return base64.b64decode(inline["data"])
    raise RuntimeError("Brak obrazu w odpowiedzi: " + json.dumps(data)[:500])


def save_png(img, png):
    if img[:8] == b"\x89PNG\r\n\x1a\n":
        with open(png, "wb") as out:
            out.write(img)
        return
    # Gemini czasem oddaje JPEG – zapisujemy jako prawdziwy PNG (workflow wysyła wzory jako image/png).
    raw = png + ".src"
    with open(raw, "wb") as out:
        out.write(img)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", raw, png], check=True)
    os.remove(raw)


def to_jpg(png_path, jpg_path):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", png_path,
                    "-vf", "scale=1280:720", "-q:v", "3", jpg_path], check=True)


def b64(path):
    with open(path, "rb") as f:
        return base64.b64encode(f.read()).decode()


def main():
    token = os.environ.get("MARS_INTRO_TOKEN")
    if not token:
        sys.exit("Ustaw MARS_INTRO_TOKEN (nagłówek x-intro-token z workflow w n8n).")
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    with open(os.path.join(HERE, "common.json"), encoding="utf-8") as f:
        common = json.load(f)
    with open(os.path.join(HERE, sys.argv[1]), encoding="utf-8") as f:
        cfg = json.load(f)
    only = set(sys.argv[2:])
    out_dir = os.path.join(OUT_ROOT, cfg["id"])
    asset_dir = os.path.join(ROOT, cfg["textures"])
    os.makedirs(out_dir, exist_ok=True)
    os.makedirs(asset_dir, exist_ok=True)

    def ref_paths(refs):
        paths = [os.path.join(OUT_ROOT, ref + ".png") for ref in refs]
        for path in paths:
            if not os.path.exists(path):
                sys.exit(f"Brak wzoru {path} – najpierw wygeneruj tamten kadr.")
        return paths

    ref_id = cfg.get("referencePanel") or ""
    # Kadr-wzór tej wstawki idzie pierwszy, żeby pozostałe mogły go dostać.
    panels = sorted(cfg["panels"], key=lambda p: p["id"] != ref_id)
    for panel in panels:
        pid = panel["id"]
        png = os.path.join(out_dir, pid + ".png")
        if only and pid not in only:
            continue
        if not only and os.path.exists(png):
            print(f"= {pid} (jest)")
            continue

        refs = [b64(p) for p in ref_paths(panel.get("references", cfg.get("references", [])))]
        own_ref = os.path.join(out_dir, ref_id + ".png") if ref_id else ""
        if own_ref and pid != ref_id and os.path.exists(own_ref):
            refs.append(b64(own_ref))

        prompt = common["style"] + "\n\n"
        if refs:
            prompt += ("Match the art style, line work and colour palette of the attached reference images exactly"
                       + (", and keep the four astronauts looking exactly like in them" if panel["useCrew"] else "")
                       + ". Do not copy their composition – draw the new scene described below.\n\n")
        if panel["useCrew"]:
            prompt += common["crew"] + "\n\n"
        for name in panel.get("cast", []):  # inne postacie z common.json → cast (np. „nora”)
            prompt += common["cast"][name] + "\n\n"
        prompt += "Scene: " + panel["prompt"]
        print(f"> {pid} ...", flush=True)
        save_png(call_webhook(prompt, refs, token), png)
        to_jpg(png, os.path.join(asset_dir, pid + ".jpg"))
        print(f"  zapisano {pid}")


if __name__ == "__main__":
    main()
