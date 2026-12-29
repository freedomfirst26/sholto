"""A throwaway repository with a made-up library and Rust source."""
import contextlib
import io
import os
import subprocess
import tempfile
import unittest

import engine_lib


class EngineLibTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = folder.name
        self.git("init", "-q")
        self.file("native/sholto-dsp/src/lib.rs", "one")
        self.file(engine_lib.LIBRARY, "library")
        self.git("add", "-A")

    def git(self, *args):
        subprocess.run(["git", *args], cwd=self.root, check=True, capture_output=True)

    def file(self, path, text):
        full = os.path.join(self.root, path)
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(full, "w", encoding="utf-8") as handle:
            handle.write(text)

    def ask(self, command):
        output = io.StringIO()
        with contextlib.redirect_stdout(output):
            code = engine_lib.main([command], self.root)
        return code, output.getvalue()

    def test_without_a_lock(self):
        self.assertEqual(1, self.ask("check")[0])

    def test_an_updated_lock_passes(self):
        self.assertEqual(0, self.ask("update")[0])
        self.assertEqual((0, ""), self.ask("check"))

    def test_another_file_fails(self):
        self.ask("update")
        self.file(engine_lib.LIBRARY, "another")
        code, output = self.ask("check")
        self.assertEqual(1, code)
        self.assertIn("is not the file", output)

    def test_changed_source_fails(self):
        self.ask("update")
        self.file("native/sholto-dsp/src/lib.rs", "two")
        self.git("add", "-A")
        code, output = self.ask("check")
        self.assertEqual(1, code)
        self.assertIn("sources changed", output)


if __name__ == "__main__":
    unittest.main()
