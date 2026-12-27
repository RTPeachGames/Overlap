"""Offline Web build and HTTP checks. No Editor build, sockets or browser required."""
import gzip
from io import BytesIO
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import Mock, patch

import smoke
import web


def make_player(root):
    build = root / "Build"
    build.mkdir(parents=True)
    (root / "index.html").write_text('<head></head><body><div id="unity-fullscreen-container"></div></body>')
    (build / "Game.loader.js").write_bytes(b"loader")
    (build / "Game.framework.js.br").write_bytes(b"encoded framework")
    (build / "Game.data").write_bytes(b"data")
    (build / "Game.wasm.gz").write_bytes(gzip.compress(b"wasm"))


class WebTests(unittest.TestCase):
    def setUp(self):
        output = patch("builtins.print")
        output.start()
        self.addCleanup(output.stop)
        temp = smoke.ROOT / "Temp"
        temp.mkdir(exist_ok=True)
        sandbox = tempfile.TemporaryDirectory(dir=temp)
        self.addCleanup(sandbox.cleanup)
        self.root = Path(sandbox.name)
        self.project = self.root / "Overlap"
        self.player = self.root / "Temp/web-test/Web"
        for folder in ("Assets", "Packages", "ProjectSettings", "Library"):
            (self.project / folder).mkdir(parents=True)
        context = patch.multiple(smoke, ROOT=self.root, PROJECT=self.project)
        context.start()
        self.addCleanup(context.stop)

    def test_build_uses_fresh_project_and_preserves_scene_settings(self):
        settings = Path("ProjectSettings/EditorBuildSettings.asset")
        original = self.project / settings
        original.write_text("Scene order")
        editor = self.root / "Unity.app/Contents/MacOS/Unity"

        def run(args):
            copy = args[args.index("-projectPath") + 1]
            player = copy.parent / "Web"
            self.assertEqual(args[args.index("-executeMethod") + 1], "OverlapWebBuild.Build")
            self.assertNotIn("-build", args)
            driver = Path("Assets/Editor/OverlapWebBuild.cs")
            self.assertIn("BuildPipeline.BuildPlayer", (copy / driver).read_text())
            self.assertFalse((self.project / driver).exists())
            self.assertEqual(args[args.index("-buildTarget") + 1], "WebGL")
            self.assertEqual(args[args.index("-logFile") + 1], copy.parent / "build.log")
            self.assertEqual(player, copy.parent / "Web")
            self.assertEqual(copy.parent.parent, self.root / "Temp")
            self.assertEqual({p.name for p in copy.iterdir()}, {"Assets", "Packages", "ProjectSettings"})
            self.assertEqual((copy / settings).read_text(), "Scene order")
            (copy / settings).write_text("import rewrite")
            make_player(player)
            return Mock(returncode=0)

        with patch("web.subprocess.run", side_effect=run):
            web.build(editor)
            web.build(editor)
        self.assertEqual(original.read_text(), "Scene order")
        self.assertEqual(len(list((self.root / "Temp").glob("web-*"))), 2)

    def test_desktop_fit_preserves_fullscreen_and_does_not_duplicate_styles(self):
        make_player(self.player)
        web.fit_desktop_player(self.player)
        web.fit_desktop_player(self.player)
        page = (self.player / "index.html").read_text()
        self.assertEqual(page.count('id="overlap-layout"'), 1)
        self.assertIn("100vw", page)
        self.assertIn("100dvh - 38px", page)
        self.assertIn(":not(:fullscreen)", page)
        self.assertIn("aspect-ratio: 8 / 5", page)

    def test_missing_module(self):
        with patch("smoke.checked_editor", return_value=self.root / "Unity.app/Contents/MacOS/Unity"):
            with self.assertRaisesRegex(SystemExit, "Web Build Support"):
                web.web_editor()

    def test_bad_editor_path_or_version(self):
        (self.project / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.7.1f1")
        (self.project / "Packages/manifest.json").write_text('{"dependencies":{}}')
        (self.project / "Packages/packages-lock.json").write_text('{"dependencies":{}}')
        with patch.dict("os.environ", U=str(self.root / "missing")):
            with self.assertRaisesRegex(SystemExit, "Set U"):
                web.web_editor()
        with patch.dict("os.environ", U=sys.executable), patch("subprocess.check_output", return_value="2021.1.16f1"):
            with self.assertRaisesRegex(SystemExit, "Expected Unity 6000.7.1f1"):
                web.web_editor()

    def test_failed_or_incomplete_build(self):
        with patch("web.subprocess.run") as run:
            run.return_value.returncode = 1
            with self.assertRaisesRegex(SystemExit, "exited 1.*build.log"):
                web.build("Unity")
            run.return_value.returncode = 0
            with self.assertRaisesRegex(SystemExit, "loader.js.*data.*wasm.*index.html"):
                web.build("Unity")
        make_player(self.player)
        (self.player / "Build/Game.wasm.gz").write_bytes(b"")
        with self.assertRaisesRegex(SystemExit, "Missing .wasm"):
            web.check_player(self.player)

    def test_loopback_only_and_reject_project_root(self):
        make_player(self.player)
        with patch("web.ThreadingHTTPServer") as server:
            with self.assertRaisesRegex(SystemExit, "Temp/web-"):
                web.serve(self.project, 8080)
            server.assert_not_called()
            web.serve(self.player, 8080)
            server.assert_called_once_with(("127.0.0.1", 8080), web.PlayerHandler)
            self.assertEqual(server.return_value.__enter__.return_value.player, self.player)

    def request(self, path, method="GET"):
        # Exercise the actual HTTP parser, headers and body without binding a port.
        client = Mock()
        client.makefile.return_value = BytesIO(f"{method} {path} HTTP/1.0\r\n\r\n".encode())
        output = BytesIO()
        client.sendall.side_effect = output.write
        with patch.object(web.PlayerHandler, "log_message"):
            web.PlayerHandler(client, ("127.0.0.1", 1234), Mock(player=self.player))
        return output.getvalue().split(b"\r\n\r\n", 1)

    def test_mime_encoding_and_body(self):
        make_player(self.player)
        for name, mime, encoding in [
            ("Game.loader.js", "application/javascript", None),
            ("Game.framework.js.br", "application/javascript", "br"),
            ("Game.data", "application/octet-stream", None),
            ("Game.wasm.gz", "application/wasm", "gzip"),
            ("Game.wasm.br", "application/wasm", "br"),
            ("Game.wasm", "application/wasm", None),
            ("Game.data.gz", "application/octet-stream", "gzip"),
        ]:
            with self.subTest(name=name):
                file = self.player / "Build" / name
                if not file.exists():
                    file.write_bytes(b"fixture")
                headers, body = self.request("/Build/" + name + "?v=1")
                self.assertIn(b"200 OK", headers)
                self.assertIn(f"Content-Type: {mime}".encode(), headers)
                self.assertEqual(body, file.read_bytes())
                self.assertIn(f"Content-Length: {len(body)}".encode(), headers)
                if encoding:
                    self.assertIn(f"Content-Encoding: {encoding}".encode(), headers)
                else:
                    self.assertNotIn(b"Content-Encoding", headers)
        self.assertEqual(self.request("/")[1], (self.player / "index.html").read_bytes())
        headers, body = self.request("/Build/Game.wasm.gz", "HEAD")
        self.assertIn(b"Content-Encoding: gzip", headers)
        self.assertEqual(body, b"")

    def test_no_directory_listing_or_escape(self):
        make_player(self.player)
        log = self.player.parent / "build.log"
        log.write_text("private")
        (self.player / "link").symlink_to(log)
        for path in ("/Build/", "/missing", "/%2e%2e/build.log", "/link"):
            self.assertIn(b"404", self.request(path)[0])


if __name__ == "__main__":
    unittest.main()
