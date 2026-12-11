import argparse
import os
import re


def search(root_dir: str, terms: list[str], exact: bool = False, case_sensitive: bool = False, max_hits: int = 100) -> None:
    if exact:
        parts = [rf"\b{re.escape(t)}\b" for t in terms]
    else:
        parts = [re.escape(t) for t in terms]
    flags = 0 if case_sensitive else re.IGNORECASE
    pattern = re.compile("|".join(parts), flags)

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
    parser = argparse.ArgumentParser(description="Search text/XML files extracted from RPF archives.")
    parser.add_argument("extracted_dir", help="Folder containing extracted XML/text files")
    parser.add_argument("terms", nargs="+", help="One or more terms to search")
    parser.add_argument("-e", "--exact", action="store_true", help="Match whole words only (\\bword\\b)")
    parser.add_argument("-c", "--case", action="store_true", help="Case-sensitive search")
    parser.add_argument("-m", "--max", type=int, default=100, help="Maximum hits to print (default: 100)")
    args = parser.parse_args()
    search(args.extracted_dir, args.terms, exact=args.exact, case_sensitive=args.case, max_hits=args.max)
