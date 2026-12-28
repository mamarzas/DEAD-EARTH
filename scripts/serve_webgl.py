#!/usr/bin/env python3
"""Serve the Unity WebGL build with correct Brotli and WebAssembly headers."""
from __future__ import annotations

import argparse
import mimetypes
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BUILD_DIR = ROOT / "Web" / "Build"
mimetypes.add_type("application/wasm", ".wasm")
mimetypes.add_type("application/javascript", ".js")


class UnityWebGLHandler(SimpleHTTPRequestHandler):
    def guess_type(self, path: str) -> str:
        # The compressed file ends in .br; select the MIME type of its inner asset.
        uncompressed_path = path[:-3] if path.endswith(".br") else path
        return super().guess_type(uncompressed_path) or "application/octet-stream"

    def end_headers(self) -> None:
        request_path = self.path.partition("?")[0]
        if request_path.endswith(".br"):
            self.send_header("Content-Encoding", "br")
        if request_path == "/" or request_path.endswith("/index.html"):
            self.send_header("Cache-Control", "no-cache, no-store, must-revalidate")
        elif "/Build/" in request_path:
            self.send_header("Cache-Control", "public, max-age=31536000, immutable")
        self.send_header("X-Content-Type-Options", "nosniff")
        super().end_headers()


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8080)
    args = parser.parse_args()

    if not (BUILD_DIR / "index.html").is_file():
        parser.error(
            f"No Unity WebGL build found at {BUILD_DIR}. Open Unity 6000.7.1f1, "
            "install Web Build Support and run DEAD-EARTH > Build Web release (WebGL)."
        )

    handler = partial(UnityWebGLHandler, directory=str(BUILD_DIR))
    server = ThreadingHTTPServer((args.host, args.port), handler)
    print(f"DEAD-EARTH WebGL preview: http://{args.host}:{args.port}/")
    print("Press Ctrl+C to stop.")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("\nStopping preview server.")
    finally:
        server.server_close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
