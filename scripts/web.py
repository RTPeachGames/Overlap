#!/usr/bin/env python3
"""Build a disposable Overlap Web player or serve one on loopback."""
import argparse
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import mimetypes
from pathlib import Path
import shutil
import subprocess
from urllib.parse import unquote

import smoke

ENCODINGS = {".gz": "gzip", ".br": "br"}
TYPES = {".wasm": "application/wasm", ".js": "application/javascript",
         ".data": "application/octet-stream"}


def web_editor():
    editor = smoke.checked_editor()
    # Hub puts PlaybackEngines beside Unity.app on macOS.
    module = editor.parents[3] / "PlaybackEngines/WebGLSupport"
    if not (module / "UnityEditor.WebGL.Extensions.dll").is_file() or not (module / "BuildTools").is_dir():
        raise SystemExit(f"Install Web Build Support for this Editor in Hub. Expected {module}")
    print(f"WebGL Support found in {module}")
    return editor


def payload(path):
    return path.with_suffix("") if path.suffix in ENCODINGS else path


def check_player(root):
    files = [payload(p).name for p in (root / "Build").glob("*") if p.is_file() and p.stat().st_size]
    missing = [suffix for suffix in (".loader.js", ".framework.js", ".data", ".wasm")
               if not any(name.endswith(suffix) for name in files)]
    index = root / "index.html"
    if not index.is_file() or not index.stat().st_size:
        missing.append("index.html")
    if missing:
        raise SystemExit(f"Incomplete Web player in {root}. Missing {', '.join(missing)}. "
                         f"Check {root.parent / 'build.log'} and the Web template/compression settings.")


def fit_desktop_player(root):
    # Unity sets inline dimensions on the fullscreen wrapper. Reserve the
    # 38-pixel footer and keep the whole board inside a narrow desktop panel.
    index = root / "index.html"
    page = index.read_text(encoding="utf-8")
    if 'id="overlap-layout"' in page:
        return
    if "</head>" not in page or 'id="unity-fullscreen-container"' not in page:
        raise SystemExit("Unexpected Unity Web template. Check the desktop canvas wrapper.")
    style = """<style id="overlap-layout">
      body { background: #0b0b26; color: #fffaee }
      #unity-container.unity-desktop {
        width: min(100vw, calc((100vh - 38px) * 1.6));
        width: min(100vw, calc((100dvh - 38px) * 1.6));
      }
      .unity-desktop #unity-fullscreen-container:not(:fullscreen) {
        width: 100% !important;
        height: auto !important;
        aspect-ratio: 8 / 5;
      }
      .unity-desktop #unity-footer { height: 38px }
    </style>
  """
    index.write_text(page.replace("</head>", style + "</head>", 1), encoding="utf-8")


def build(editor):
    out, project = smoke.copy_project("web-")
    player, log = out / "Web", out / "build.log"
    # This Editor rejects -build without an active build profile. Keep the
    # entry point in the temporary copy so no profile or .meta changes leak.
    driver = project / "Assets/Editor/OverlapWebBuild.cs"
    driver.parent.mkdir(exist_ok=True)
    shutil.copyfile(Path(__file__).with_name("OverlapWebBuild.cs.txt"), driver)
    result = subprocess.run([editor, "-batchmode", "-quit", "-projectPath", project,
                             "-buildTarget", "WebGL", "-executeMethod", "OverlapWebBuild.Build", "-logFile", log])
    if result.returncode:
        raise SystemExit(f"Unity Web build exited {result.returncode}. Inspect {log} for "
                         "license, package, compiler or build errors.")
    check_player(player)
    fit_desktop_player(player)
    print(f"python3 scripts/web.py serve {player.relative_to(smoke.ROOT)}")


class PlayerHandler(BaseHTTPRequestHandler):
    def do_GET(self):
        self.send_file()

    def do_HEAD(self):
        self.send_file()

    def send_file(self):
        root = self.server.player
        name = unquote(self.path.partition("?")[0]).lstrip("/") or "index.html"
        try:
            path = (root / name).resolve()
            if not path.is_relative_to(root) or not path.is_file():
                return self.send_error(404)
            stream = path.open("rb")
        except (OSError, ValueError, RuntimeError):
            return self.send_error(404)

        with stream:
            plain = payload(path)
            mime = TYPES.get(plain.suffix) or mimetypes.guess_type(str(plain))[0]
            self.send_response(200)
            self.send_header("Content-Type", mime or "application/octet-stream")
            self.send_header("Content-Length", str(path.stat().st_size))
            self.send_header("Cache-Control", "no-store")
            if path.suffix in ENCODINGS:
                self.send_header("Content-Encoding", ENCODINGS[path.suffix])
            self.end_headers()
            if self.command == "GET":
                shutil.copyfileobj(stream, self.wfile)


def serve(player, port):
    root = player.resolve()
    if root.parent.parent != smoke.ROOT / "Temp" or not root.match("web-*/Web"):
        raise SystemExit("Use the Temp/web-.../Web directory printed by the build command.")
    check_player(root)
    with ThreadingHTTPServer(("127.0.0.1", port), PlayerHandler) as server:
        server.player = root
        print(f"Open http://127.0.0.1:{server.server_port}/ (Ctrl-C to stop)", flush=True)
        server.serve_forever()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("check", help="check the Editor, package pins and Web module only")
    commands.add_parser("build", help="build into a fresh Temp/web-*/Web directory")
    local = commands.add_parser("serve", help="serve a completed player on 127.0.0.1")
    local.add_argument("player", type=Path)
    local.add_argument("--port", type=int, default=0, help="default: choose an available port")
    args = parser.parse_args()
    if args.command == "serve":
        if not 0 <= args.port <= 65535:
            parser.error("port must be between 0 and 65535")
        serve(args.player, args.port)
    else:
        editor = web_editor()
        if args.command == "build":
            build(editor)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        raise SystemExit(130)
    except (OSError, subprocess.CalledProcessError) as error:
        raise SystemExit(f"Web tooling failed: {error}")
