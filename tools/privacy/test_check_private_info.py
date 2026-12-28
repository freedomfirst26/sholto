"""Invented values only. Anything the checker would flag is assembled at run time, so this file passes it."""
import json
import os
import subprocess
import sys
import tempfile
import unittest

import check_private_info as privacy

SCRIPT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "check_private_info.py")
TERM = "Zorblax"
FULL_TERM = "Quillon Vantrey"
PHONE = "+1 " + "(555) 014-2288"
TERMS = "\n".join([TERM, FULL_TERM, PHONE])
HOME = "/".join(["", "home", "zed", "music"])
ADDRESS = "someone" + "@" + "invented-domain.org"
TOKEN = "ghp" + "_" + "A1b2" * 9
KEY = "-----BEGIN " + "OPENSSH PRIVATE KEY-----"


class KindsTests(unittest.TestCase):
    def setUp(self):
        self.checker = privacy.Checker(TERMS)

    def assertKinds(self, text, *kinds):
        self.assertEqual(list(kinds), self.checker.kinds(text), text)

    def test_term_in_any_case_and_between_punctuation(self):
        for text in (TERM, TERM.upper(), "by " + TERM.lower() + ".", "notes_" + TERM + "-v2.md"):
            self.assertKinds(text, privacy.TERM)

    def test_two_word_term_with_other_separators(self):
        for text in (FULL_TERM, "quillon   vantrey", "quillon-vantrey"):
            self.assertKinds(text, privacy.TERM)

    def test_whole_words_only(self):
        self.assertKinds("the Zorblaxian and aZorblax and Zorblax2")

    def test_phone_is_compared_on_digits(self):
        for text in ("5550142288", "555-014-2288", "555.014.2288", "1 (555) 014 2288", "call 42 555 014 2288 now"):
            self.assertKinds(text, privacy.TERM)
        self.assertKinds("555-014-2289")
        self.assertKinds("95550142288")

    def test_general_patterns_need_no_terms(self):
        checker = privacy.Checker("")
        for text, kind in ((HOME, privacy.HOME), ("C:" + "\\Users" + "\\zed\\x", privacy.HOME), (KEY, privacy.KEY),
                           (TOKEN, privacy.TOKEN), (ADDRESS, privacy.EMAIL)):
            self.assertEqual([kind], checker.kinds(text), kind)

    def test_allowed_text_passes(self):
        for text in ("/home/user/Music", "/home/runner/work", "/Users/<user>/Music", "/home/$USER/x",
                     "https://site.org/home/page", "git@github.com:o/r.git", "noreply@anthropic.com",
                     "1+x@users.noreply.github.com", "dj@example.com", "icon@2x.png", "actions/checkout@v4"):
            self.assertKinds(text)


class HookTests(unittest.TestCase):
    def run_hook(self, tool, tool_input, terms=TERMS):
        data = {"session_id": "s", "cwd": "/work/repo", "hook_event_name": "PreToolUse",
                "tool_name": tool, "tool_input": tool_input}
        env = dict(os.environ, CLAUDE_PROJECT_DIR="/work/repo", SHOLTO_PRIVATE_TERMS=terms)
        return subprocess.run([sys.executable, SCRIPT, "hook"], input=json.dumps(data), env=env,
                              capture_output=True, text=True)

    def assertBlocked(self, tool, tool_input, **kwargs):
        result = self.run_hook(tool, tool_input, **kwargs)
        self.assertEqual(2, result.returncode, tool_input)
        self.assertIn("BLOCKED", result.stderr)
        for secret in (TERM.lower(), "vantrey", "0142288", "zed", "invented-domain", TOKEN.lower()):
            self.assertNotIn(secret, (result.stdout + result.stderr).lower())

    def assertAllowed(self, tool, tool_input, **kwargs):
        result = self.run_hook(tool, tool_input, **kwargs)
        self.assertEqual((0, ""), (result.returncode, result.stderr), tool_input)

    def test_bash(self):
        self.assertBlocked("Bash", {"command": "echo " + TERM, "description": "x"})
        self.assertBlocked("Bash", {"command": 'git commit -m "for %s"' % FULL_TERM})
        self.assertBlocked("Bash", {"command": 'git commit -am "moved %s"' % HOME})
        self.assertBlocked("Bash", {"command": 'cd x && gh pr create --title t --body "see %s"' % HOME})
        self.assertBlocked("Bash", {"command": "gh pr comment 1 --body \"$(cat <<'EOF'\nit's in %s\nEOF\n)\"" % HOME})
        self.assertBlocked("Bash", {"command": "cat > notes.md <<EOF\n%s\nEOF" % HOME})
        self.assertBlocked("Bash", {"command": "echo %s >> notes.md" % HOME})
        self.assertBlocked("Bash", {"command": "curl -d 'p=%s' https://x.test" % HOME})

    def test_bash_that_only_reads_a_home_path(self):
        for command in ("ls " + HOME, "cat %s/a > /tmp/out" % HOME, "cd %s && git commit -m tidy" % HOME,
                        "git -C %s commit -m tidy" % HOME, "python3 - <<EOF\nopen('%s')\nEOF" % HOME,
                        "gh pr view 1 > " + HOME, "ls /work/repo/src"):
            self.assertAllowed("Bash", {"command": command})

    def test_bash_body_file_is_read(self):
        with tempfile.NamedTemporaryFile("w", suffix=".md") as body:
            body.write("path " + HOME)
            body.flush()
            self.assertBlocked("Bash", {"command": "gh pr create --body-file " + body.name})
            self.assertBlocked("Bash", {"command": "git commit -F " + body.name})

    def test_write(self):
        self.assertBlocked("Write", {"file_path": "/work/repo/a.md", "content": "path " + HOME})
        self.assertBlocked("Write", {"file_path": "/work/repo/%s.md" % TERM, "content": "ok"})
        self.assertAllowed("Write", {"file_path": "/work/repo/a.md", "content": "path /home/user/music"})
        self.assertAllowed("Write", {"file_path": "/tmp/scratch.md", "content": "path " + HOME})

    def test_edit_checks_only_the_new_text(self):
        path = "/work/repo/a.md"
        self.assertBlocked("Edit", {"file_path": path, "old_string": "x", "new_string": "by " + TERM})
        self.assertAllowed("Edit", {"file_path": path, "old_string": "by " + TERM, "new_string": "by the maintainer"})
        self.assertBlocked("MultiEdit", {"file_path": path, "edits": [{"old_string": "x", "new_string": HOME}]})
        self.assertBlocked("NotebookEdit", {"notebook_path": "/work/repo/a.ipynb", "new_source": ADDRESS})

    def test_messages_and_github_tools(self):
        self.assertBlocked("Agent", {"description": "d", "prompt": "ask " + TERM})
        self.assertAllowed("Agent", {"description": "d", "prompt": "work in " + HOME})
        self.assertBlocked("SendMessage", {"to": "a", "message": "token " + TOKEN})
        self.assertBlocked("mcp__github__add_issue_comment", {"body": "see " + HOME})
        self.assertBlocked("mcp__github__push_files", {"files": [{"path": "a", "content": TERM}]})

    def test_without_the_variable_general_patterns_still_apply(self):
        self.assertAllowed("Bash", {"command": "echo " + TERM}, terms="")
        self.assertBlocked("Bash", {"command": "echo " + TOKEN}, terms="")


class DiffTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.git("init", "-q")
        self.commit("start", {"a.txt": "one\n" + HOME + "\n"})

    def git(self, *args):
        return subprocess.run(["git", "-c", "user.name=t", "-c", "user.email=t@example.com",
                               "-c", "commit.gpgsign=false", "-c", "core.hooksPath=/dev/null", *args],
                              cwd=self.folder.name, check=True, capture_output=True, text=True).stdout.strip()

    def commit(self, message, files):
        for name, text in files.items():
            with open(os.path.join(self.folder.name, name), "w") as handle:
                handle.write(text)
        self.git("add", "-A")
        self.git("commit", "-qm", message)
        return self.git("rev-parse", "HEAD")

    def diff(self, base, head, terms=TERMS, title="", body=""):
        env = dict(os.environ, SHOLTO_PRIVATE_TERMS=terms, PR_TITLE=title, PR_BODY=body, GITHUB_ACTIONS="true")
        return subprocess.run([sys.executable, SCRIPT, "diff", base, head], cwd=self.folder.name, env=env,
                              capture_output=True, text=True)

    def test_every_place_is_checked_and_nothing_is_echoed(self):
        base = self.git("rev-parse", "HEAD")
        head = self.commit("by " + TERM, {"a.txt": "one\n" + HOME + "\n++ " + TERM + "\n", TERM + ".md": "x\n"})
        result = self.diff(base, head, title="for " + TERM, body="ok\n" + PHONE)
        self.assertEqual(1, result.returncode, result.stderr)
        for expected in ("a.txt:3: private term", "new file name #1", "message line 1: private term",
                         "PR title line 1: private term", "PR body line 2: private term"):
            self.assertIn(expected, result.stdout)
        self.assertNotIn(TERM.lower(), result.stdout.lower())
        self.assertNotIn("014", result.stdout.replace(head[:7], "").replace(base[:7], ""))

    def test_old_lines_pass_and_a_missing_variable_warns(self):
        base = self.git("rev-parse", "HEAD")
        head = self.commit("more", {"a.txt": "one\n" + HOME + "\ntwo\n"})
        result = self.diff(base, head, terms="")
        self.assertEqual(0, result.returncode, result.stdout)
        self.assertIn("::warning::", result.stdout)

    def test_a_vendored_file_may_hold_an_address_and_nothing_else(self):
        base = self.git("rev-parse", "HEAD")
        vendored = "native/vendor/miniaudio/miniaudio.h"
        os.makedirs(os.path.join(self.folder.name, os.path.dirname(vendored)))
        head = self.commit("vendor", {vendored: ADDRESS + "\n" + TERM + "\n", "other.h": ADDRESS + "\n"})
        result = self.diff(base, head)
        self.assertIn("other.h:1: email address", result.stdout)
        self.assertIn(vendored + ":2: private term", result.stdout)
        self.assertNotIn(vendored + ":1:", result.stdout)


if __name__ == "__main__":
    unittest.main()
