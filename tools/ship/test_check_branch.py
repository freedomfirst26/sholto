"""Each rule is planted in a throwaway repository and must be reported; the clean branch must pass."""
import os
import subprocess
import sys
import tempfile
import unittest

SCRIPT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "check_branch.py")
NOREPLY = "1+dj@users.noreply.github.com"


class BranchTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.git("init", "-q", "-b", "develop")
        self.commit({"CHANGELOG.md": "# Changelog\n\n## Unreleased\n", "src/Deck.cs": "class Deck;\n"}, "first")
        self.git("switch", "-q", "-c", "fix/deck")

    def git(self, *args, email=NOREPLY):
        identity = ["-c", "user.name=dj", "-c", f"user.email={email}", "-c", "commit.gpgsign=false"]
        subprocess.run(["git", *identity, *args], cwd=self.folder.name, check=True, capture_output=True)

    def write(self, files):
        for path, text in files.items():
            full = os.path.join(self.folder.name, path)
            os.makedirs(os.path.dirname(full), exist_ok=True)
            with open(full, "w", encoding="utf-8") as handle:
                handle.write(text)

    def commit(self, files, message, email=NOREPLY):
        self.write(files)
        self.git("add", "-A", email=email)
        self.git("commit", "-q", "-m", message, email=email)

    def check(self):
        done = subprocess.run([sys.executable, SCRIPT, "develop"], cwd=self.folder.name, capture_output=True, text=True)
        self.assertEqual("", done.stderr)
        return done.returncode, done.stdout

    def assertStops(self, words):
        code, output = self.check()
        self.assertEqual(1, code, output)
        self.assertIn(words, "\n".join(line for line in output.split("\n") if line.startswith("STOP")))

    def assertLooks(self, words):
        code, output = self.check()
        self.assertEqual(0, code, output)
        self.assertIn(words, "\n".join(line for line in output.split("\n") if line.startswith("LOOK")))

    def fix(self, **extra):
        self.commit({"src/Deck.cs": "class Deck { }\n", "CHANGELOG.md": "# Changelog\n\n## Unreleased\n\n### Fixed\n\n- x\n", **extra},
                    "fix: the deck\n\n12 passed, 0 failed")

    def test_a_finished_branch_is_ready_without_a_word(self):
        self.fix()
        self.assertEqual((0, "ready: nothing here stops the branch from landing\n"), self.check())

    def test_develop_itself(self):
        self.git("switch", "-q", "develop")
        self.assertStops("you are on develop")

    def test_a_branch_that_has_merged(self):
        self.fix()
        self.git("switch", "-q", "develop")
        self.git("merge", "-q", "--no-ff", "-m", "merge", "fix/deck")
        self.git("switch", "-q", "fix/deck")
        self.assertStops("already in develop")

    def test_uncommitted_changes(self):
        self.fix()
        self.write({"src/Deck.cs": "class Deck { int x; }\n"})
        self.assertStops("uncommitted")

    def test_develop_moved_on(self):
        self.fix()
        self.git("switch", "-q", "develop")
        self.commit({"docs/a.md": "a\n"}, "docs: a")
        self.git("switch", "-q", "fix/deck")
        self.assertStops("has 1 commit(s) this branch lacks")

    def test_working_papers(self):
        for path in ("docs/plans/deck/plan.md", "BLOCKED.md", ".job/brief.md"):
            with self.subTest(path):
                self.fix(**{path: "notes\n"})
                self.assertStops(path)
                self.git("reset", "-q", "--hard", "develop")

    def test_claude_trailer(self):
        self.fix()
        self.commit({"docs/a.md": "a\n"}, "docs: a\n\nCo-Authored-By: Claude <noreply@anthropic.com>")
        self.assertStops("no Claude co-author trailer")

    def test_personal_email(self):
        self.fix()
        self.commit({"docs/a.md": "a\n"}, "docs: a", email="dj@example.com")
        self.assertStops("not a noreply one")

    def test_personal_details(self):
        self.fix(**{"docs/a.md": "Music is in " + "/".join(["", "home", "zed", "music"]) + "\n"})
        self.assertStops("personal details")

    def test_source_without_a_changelog_line_or_counts(self):
        self.commit({"src/Deck.cs": "class Deck { }\n"}, "fix: the deck")
        self.assertLooks("CHANGELOG.md did not")
        self.assertLooks("no commit says how the tests went")

    def test_new_feature_without_the_feature_list(self):
        self.fix(**{"CHANGELOG.md": "# Changelog\n\n## Unreleased\n\n### New\n\n- x\n"})
        self.assertLooks("docs/features.md")

    def test_gesture_without_the_guide(self):
        self.fix(**{"src/Sholto.Interface.Controller/Gestures/GestureRecognizer.cs": "class GestureRecognizer;\n"})
        self.assertLooks("on-screen guide")

    def test_screen_without_a_picture(self):
        self.fix(**{"src/Sholto.Interface.MainUI/Views/DeckView.axaml": "<UserControl/>\n"})
        self.assertLooks("no picture did")

    def test_package_without_its_licence(self):
        self.fix(**{"src/Deck.csproj": '<Project>\n<PackageReference Include="New" Version="1.0.0" />\n</Project>\n'})
        self.assertLooks("THIRD-PARTY-NOTICES.md")

    def test_branch_name(self):
        self.fix()
        self.git("branch", "-m", "my-stuff")
        self.assertLooks("branch name my-stuff")


if __name__ == "__main__":
    unittest.main()
