"""A made-up source tree and output folder with chosen dates."""
import contextlib
import io
import os
import tempfile
import unittest

import check_fresh


class FreshTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = folder.name
        self.file("src/Sholto.Host/Program.cs", 100)
        self.file("src/Sholto.Interface.MainUI/Views/DeckView.axaml", 100)
        self.output = "src/Sholto.Host/bin/Debug/net10.0/"

    def file(self, path, date):
        full = os.path.join(self.root, path)
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(full, "w", encoding="utf-8"):
            pass
        os.utime(full, (date, date))

    def ask(self):
        output = io.StringIO()
        with contextlib.redirect_stdout(output):
            code = check_fresh.main([], self.root)
        return code, output.getvalue()

    def test_no_build(self):
        code, output = self.ask()
        self.assertEqual(1, code)
        self.assertIn("There is no Debug build", output)

    def test_every_dll_newer_than_its_source(self):
        self.file(self.output + "Sholto.dll", 200)
        self.file(self.output + "Sholto.Interface.MainUI.dll", 200)
        self.assertEqual(0, self.ask()[0])

    def test_a_library_change_leaves_the_exe_dll_old_and_that_is_fine(self):
        self.file(self.output + "Sholto.dll", 200)
        self.file("src/Sholto.Interface.MainUI/Views/DeckView.axaml", 300)
        self.file(self.output + "Sholto.Interface.MainUI.dll", 400)
        self.assertEqual(0, self.ask()[0])

    def test_a_library_older_than_its_source(self):
        self.file(self.output + "Sholto.dll", 400)
        self.file("src/Sholto.Interface.MainUI/Views/DeckView.axaml", 300)
        self.file(self.output + "Sholto.Interface.MainUI.dll", 200)
        code, output = self.ask()
        self.assertEqual(1, code)
        self.assertIn("STALE  Sholto.Interface.MainUI.dll is older than src/Sholto.Interface.MainUI/Views/DeckView.axaml", output)


if __name__ == "__main__":
    unittest.main()
