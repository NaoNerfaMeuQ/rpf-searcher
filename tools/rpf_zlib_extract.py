import os
import sys
import zlib


def extract_text_blocks(rpf_path: str, out_dir: str) -> None:
    os.makedirs(out_dir, exist_ok=True)
    rpf_name = os.path.basename(rpf_path)
    with open(rpf_path, "rb") as f:
        data = f.read()

    pos = 0
    saved = 0
    total_zlib = 0
    while True:
        idx = data.find(b"\x78\x9c", pos)
        idx2 = data.find(b"\x78\xda", pos)
        if idx == -1 and idx2 == -1:
            break
        if idx == -1 or (idx2 != -1 and idx2 < idx):
            idx = idx2
        pos = idx + 2
        try:
            dec = zlib.decompressobj()
            out = dec.decompress(data[idx : idx + 524288])
            if len(out) >= 32:
                total_zlib += 1
                sample = out[:256]
                printable = sum(1 for b in sample if b in (9, 10, 13) or 32 <= b < 127)
                if printable / len(sample) >= 0.85:
                    ext = ".xml" if (b"<?xml" in sample or b"<" in sample[:32]) else ".txt"
                    fname = f"{rpf_name}_{idx:08X}{ext}"
                    with open(os.path.join(out_dir, fname), "wb") as out_f:
                        out_f.write(out)
                    saved += 1
        except Exception:
            pass

    print(f"{rpf_name}: total_zlib={total_zlib}, saved_text_blocks={saved} -> {out_dir}")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        print("Usage: python rpf_zlib_extract.py <file.rpf> <output_dir>")
        sys.exit(1)
    extract_text_blocks(sys.argv[1], sys.argv[2])
