#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
WP-06E 迁移完整性校验：逐文件比较源与目标的 大小 + SHA256。
只读，不修改任何文件。
"""
import hashlib
import json
import os
import sys
import time
from pathlib import Path

PAIRS = [
    ("pico-sdk", r"C:\Users\admin\AppData\Local\PICO\sdk", r"E:\XR-Dev\PICO\sdk"),
    ("android", r"C:\Users\admin\AppData\Local\Android", r"E:\XR-Dev\Android"),
    ("gradle", r"C:\Users\admin\.gradle", r"E:\XR-Dev\gradle"),
    ("pico-home", r"C:\Users\admin\.pico", r"E:\XR-Dev\pico-home"),
    ("pico-cli-cache", r"C:\Users\admin\.pico-cli", r"E:\XR-Dev\pico-cli-cache"),
]

OUT = Path(r"E:\XR-Dev\logs\verify-copy.json")


def sha256_file(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def scan(root):
    out = {}
    for dirpath, dirnames, filenames in os.walk(root):
        for name in filenames:
            fp = os.path.join(dirpath, name)
            rel = os.path.relpath(fp, root)
            try:
                if os.path.islink(fp):
                    out[rel] = {"size": -1, "link": True}
                    continue
                out[rel] = {"size": os.path.getsize(fp)}
            except OSError as exc:
                out[rel] = {"size": -2, "error": str(exc)}
    return out


def main():
    report = {"generatedAt": time.strftime("%Y-%m-%dT%H:%M:%S"), "pairs": []}
    overall_ok = True
    for name, src, dst in PAIRS:
        t0 = time.time()
        if not os.path.isdir(src) or not os.path.isdir(dst):
            report["pairs"].append({"name": name, "ok": False,
                                    "error": "目录缺失", "src": src, "dst": dst})
            overall_ok = False
            continue
        s = scan(src)
        d = scan(dst)
        missing = sorted(set(s) - set(d))
        extra = sorted(set(d) - set(s))
        size_mismatch = []
        hash_mismatch = []
        hashed = 0
        bytes_hashed = 0
        for rel in sorted(set(s) & set(d)):
            a, b = s[rel], d[rel]
            if a.get("size") != b.get("size"):
                size_mismatch.append({"path": rel, "src": a.get("size"), "dst": b.get("size")})
                continue
            if a.get("size", -1) < 0:
                continue
            pa = os.path.join(src, rel)
            pb = os.path.join(dst, rel)
            try:
                ha = sha256_file(pa)
                hb = sha256_file(pb)
            except OSError as exc:
                hash_mismatch.append({"path": rel, "error": str(exc)})
                continue
            hashed += 1
            bytes_hashed += a["size"]
            if ha != hb:
                hash_mismatch.append({"path": rel, "src": ha, "dst": hb})
        ok = not missing and not extra and not size_mismatch and not hash_mismatch
        overall_ok = overall_ok and ok
        entry = {
            "name": name,
            "src": src,
            "dst": dst,
            "srcFiles": len(s),
            "dstFiles": len(d),
            "srcBytes": sum(v["size"] for v in s.values() if v["size"] > 0),
            "dstBytes": sum(v["size"] for v in d.values() if v["size"] > 0),
            "hashedFiles": hashed,
            "hashedBytes": bytes_hashed,
            "missingInDst": missing[:50],
            "missingInDstCount": len(missing),
            "extraInDst": extra[:50],
            "extraInDstCount": len(extra),
            "sizeMismatch": size_mismatch[:50],
            "sizeMismatchCount": len(size_mismatch),
            "hashMismatch": hash_mismatch[:50],
            "hashMismatchCount": len(hash_mismatch),
            "seconds": round(time.time() - t0, 1),
            "ok": ok,
        }
        report["pairs"].append(entry)
        print(f"[{name}] ok={ok} src={len(s)} dst={len(d)} "
              f"missing={len(missing)} extra={len(extra)} "
              f"sizeMM={len(size_mismatch)} hashMM={len(hash_mismatch)} "
              f"hashed={hashed} {entry['seconds']}s", flush=True)

    report["ok"] = overall_ok
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print("OVERALL_OK" if overall_ok else "OVERALL_FAILED")
    return 0 if overall_ok else 1


if __name__ == "__main__":
    sys.exit(main())
