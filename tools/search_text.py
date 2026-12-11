import os
import re
import sys


def search(root_dir: str, terms: list[str], max_hits: int = 100) -> None:
    pattern = re.compile("|".join(re.escape(t) for t in terms), re.IGNORECASE)
    total_files = 0
    total_hits = 0

    for dirpath, _, filenames in os.walk(root_dir):
        for fname in sorted(filenames):
            fpath = os.path.join(dirpath, fname)
            try:
                with open(fpath, "r", encoding="utf-8", errors="ignore") as f:
                    text = f.read()
            except Exception:
                continue
            matches = list(pattern.finditer(text))
            if not matches:
                continue
            total_files += 1
            rel = os.path.relpath(fpath, root_dir)
            for m in matches:
                total_hits += 1
                if total_hits <= max_hits:
                    line_no = text.count("\n", 0, m.start()) + 1
                    line_start = text.rfind("\n", 0, m.start()) + 1
                    line_end = text.find("\n", m.end())
                    if line_end == -1:
                        line_end = len(text)
                    snippet = text[line_start:line_end].strip()
                    if len(snippet) > 160:
                        snippet = snippet[:160] + "..."
                    print(f"[{rel}:{line_no}] {snippet}")

    print(f"\n--- Total: {total_hits} matches in {total_files} files ---")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        print("Usage: python search_text.py <extracted_dir> <term1> [term2 ...]")
        sys.exit(1)
    search(sys.argv[1], sys.argv[2:])
