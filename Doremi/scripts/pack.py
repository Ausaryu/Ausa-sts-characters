#!/usr/bin/env python3
"""Assemble un dossier en archive Godot 4 (.pck, format 2, non chiffré) sous res://<nom du dossier>/.

Usage : pack.py <dossier> <sortie.pck>
Les PNG sont convertis au format de texture importée de Godot (.ctex WebP + .import), les autres fichiers
sont copiés tels quels.
"""
import hashlib, io, struct, sys
from pathlib import Path

from PIL import Image

ALIGN = 32

def pad(n: int, align: int) -> int:
    return -n % align

def texture(name: str, path: Path) -> list[tuple[str, bytes]]:
    """Équivalent de l'import « Lossless » de Godot : en-tête GST2 puis une image WebP sans perte."""
    img = Image.open(path).convert("RGBA")
    webp = io.BytesIO()
    if "/cards/" in name:       # illustrations opaques : compression avec perte, 5 fois plus légère
        img.save(webp, "WEBP", quality=92)
    else:
        img.save(webp, "WEBP", lossless=True, exact=True)
    data, (w, h) = webp.getvalue(), img.size
    ctex = (b"GST2" + struct.pack("<IIIIi3I", 1, w, h, 0x0D000000, -1, 0, 0, 0)
            + struct.pack("<IHHII", 2, w, h, 0, 5) + struct.pack("<I", len(data)) + data)   # 2 = WebP, 5 = RGBA8
    target = f".godot/imported/{path.name}-{hashlib.md5(('res://' + name).encode()).hexdigest()}.ctex"
    remap = (f'[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\npath="res://{target}"\n'
             'metadata={\n"vram_texture": false\n}\n')
    return [(name + ".import", remap.encode()), (target, ctex)]


def main() -> None:
    src, out = Path(sys.argv[1]), Path(sys.argv[2])
    files = sorted(p for p in src.rglob("*") if p.is_file())
    if not files:
        sys.exit(f"pack.py : aucun fichier dans {src}")
    contents: list[tuple[str, bytes]] = []
    for path in files:
        name = f"{src.name}/{path.relative_to(src).as_posix()}"
        contents += texture(name, path) if path.suffix == ".png" else [(name, path.read_bytes())]
    entries, blobs, offset = [], [], 0
    for text_name, data in contents:
        name = text_name.encode()
        name += b"\0" * pad(len(name), 4)
        entries.append(struct.pack("<I", len(name)) + name
                       + struct.pack("<QQ", offset, len(data)) + hashlib.md5(data).digest() + struct.pack("<I", 0))
        blobs.append(data + b"\0" * pad(len(data), ALIGN))
        offset += len(blobs[-1])
    directory = struct.pack("<I", len(entries)) + b"".join(entries)
    header_size = 4 + 28 + 64
    base = header_size + len(directory)
    base += pad(base, ALIGN)
    # Magie, version de format, moteur 4.5.1, drapeau « décalages relatifs », début des données, 16 mots réservés.
    header = b"GDPC" + struct.pack("<5IQ", 2, 4, 5, 1, 2, base) + b"\0" * 64
    body = header + directory
    out.write_bytes(body + b"\0" * (base - len(body)) + b"".join(blobs))
    print(f"{out.name} : {len(contents)} fichiers, {out.stat().st_size} octets")

if __name__ == "__main__":
    main()
