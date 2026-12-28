#!/usr/bin/env python3
"""Stop personal details reaching the repo. Standard library only.

  hook                     Claude Code PreToolUse hook: reads the hook JSON on stdin, exit 2 blocks.
  diff BASE HEAD           CI: added lines, new file names and commit messages of BASE..HEAD, plus
                           the PR title and body from the PR_TITLE and PR_BODY variables.
  scan                     Every tracked file of the current checkout.

Private terms come from SHOLTO_PRIVATE_TERMS, one per line. Output names the place and the kind of
thing found, never the matched text or the term.
"""
import json
import os
import re
import shlex
import subprocess
import sys

TERMS_VARIABLE = "SHOLTO_PRIVATE_TERMS"

TERM = "private term"
HOME = "home folder path"
KEY = "private key"
TOKEN = "access token"
EMAIL = "email address"

# Placeholder, fixture and CI account names that may follow /home/ or /Users/.
ALLOWED_HOME_USERS = {"user", "username", "you", "yourname", "name", "me", "a", "u", "dj", "demo", "runner", "linuxbrew"}
# Addresses that are public for a good reason. Everything noreply or at an example domain is allowed too.
ALLOWED_EMAILS = {"git@github.com", "support@github.com"}  # SSH remote; Dependabot's sign-off
# Reserved or local-only domains, and file or unit suffixes that only look like a domain.
ALLOWED_EMAIL_SUFFIXES = (
    ".example", ".test", ".invalid", ".localhost", ".local",
    ".png", ".jpg", ".jpeg", ".webp", ".svg", ".gif",
    ".service", ".socket", ".timer",
)
EXAMPLE_DOMAINS = ("example.com", "example.org", "example.net")

HOME_PATTERN = re.compile(
    r"(?:(?<![\w.~-])/(?:home|Users)/|(?<![\w])[A-Za-z]:\\{1,2}Users\\{1,2})([A-Za-z0-9_][A-Za-z0-9_.-]*)")
KEY_PATTERN = re.compile(r"-----BEGIN (?:[A-Z0-9]+ )*PRIVATE KEY(?: BLOCK)?-----")
TOKEN_PATTERN = re.compile(
    r"(?<![A-Za-z0-9_-])(?:"
    r"gh[pousr]_[A-Za-z0-9]{36,}"
    r"|github_pat_[A-Za-z0-9_]{60,}"
    r"|sk-(?:ant-|proj-)[A-Za-z0-9_-]{24,}"
    r"|sk-[A-Za-z0-9]{40,}"
    r"|AKIA[0-9A-Z]{16}"
    r"|AIza[0-9A-Za-z_-]{35}"
    r"|xox[abprs]-[0-9A-Za-z-]{20,}"
    r"|glpat-[0-9A-Za-z_-]{20,}"
    r"|eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}"
    r")")
EMAIL_PATTERN = re.compile(r"(?<![A-Za-z0-9._%+-])[A-Za-z0-9._%+-]+@(?:[A-Za-z0-9-]+\.)+[A-Za-z]{2,}(?![A-Za-z0-9-])")
PHONE_TERM = re.compile(r"\+?[\d ().-]+")
PHONE_RUN = re.compile(r"\d(?:[\d ().+-]*\d)?")


def national(digits):
    """North American numbers compare the same with and without the leading 1."""
    return digits[1:] if len(digits) == 11 and digits.startswith("1") else digits


class Checker:
    def __init__(self, terms_text):
        words, phones = [], set()
        for term in (line.strip() for line in terms_text.splitlines()):
            if not term:
                continue
            digits = re.sub(r"\D", "", term)
            if PHONE_TERM.fullmatch(term) and len(digits) >= 7:
                phones.add(national(digits))
            else:
                words.append(r"[\s_.-]+".join(re.escape(part) for part in term.split()))
        self.has_terms = bool(words or phones)
        self.phones = phones
        # Whole words: no letter or digit on either side; an underscore or hyphen separates words.
        self.words = re.compile(r"(?<![^\W_])(?:" + "|".join(words) + r")(?![^\W_])", re.I) if words else None

    def _has_phone(self, text):
        for run in PHONE_RUN.findall(text):
            groups = re.findall(r"\d+", run)
            for start in range(len(groups)):
                joined = ""
                for group in groups[start:]:
                    joined += group
                    if len(joined) > 16:
                        break
                    if national(joined) in self.phones:
                        return True
        return False

    def kinds(self, text, home=True):
        """The kinds of personal information in one piece of text."""
        found = []
        if (self.words and self.words.search(text)) or (self.phones and self._has_phone(text)):
            found.append(TERM)
        if home and any(m.group(1).rstrip(".").lower() not in ALLOWED_HOME_USERS
                        for m in HOME_PATTERN.finditer(text)):
            found.append(HOME)
        if "PRIVATE KEY" in text and KEY_PATTERN.search(text):
            found.append(KEY)
        if TOKEN_PATTERN.search(text):
            found.append(TOKEN)
        if "@" in text and any(not self._allowed_email(m.group(0)) for m in EMAIL_PATTERN.finditer(text)):
            found.append(EMAIL)
        return found

    @staticmethod
    def _allowed_email(address):
        address = address.lower()
        local, _, domain = address.partition("@")
        return (address in ALLOWED_EMAILS
                or "noreply" in local or "no-reply" in local or "noreply" in domain
                or domain in EXAMPLE_DOMAINS or domain.endswith(tuple("." + d for d in EXAMPLE_DOMAINS))
                or domain.endswith(ALLOWED_EMAIL_SUFFIXES))


# ---- Claude Code hook -------------------------------------------------------------------------

HEREDOC = re.compile(r"<<-?[ \t]*([\"']?)([A-Za-z_]\w*)\1([^\n]*)\n(.*?)^[ \t]*\2[ \t]*$", re.M | re.S)
MESSAGE_FLAGS = {"-m", "--message", "--body", "--title", "-b", "-t", "--notes", "--subject", "--trailer",
                 "-f", "-F", "--field", "--raw-field", "-d", "--data", "--data-raw", "--data-binary",
                 "--data-urlencode", "--form", "--form-string"}
FILE_FLAGS = {"--body-file", "--notes-file", "--file"}
MAX_FILE_BYTES = 1_000_000


def publishes(words):
    """True when one simple command commits or posts text."""
    program = os.path.basename(words[0])
    rest = words[1:]
    if program == "git":
        return any(w in ("commit", "tag", "notes", "merge", "commit-tree") for w in rest)
    if program == "gh":
        if "api" in rest:
            return any(w.startswith(("-f", "-F", "--field", "--raw-field", "--input")) for w in rest)
        return any(w in ("create", "edit", "comment", "review", "merge", "close") for w in rest)
    if program in ("curl", "wget"):
        return any(w.startswith(("-d", "-F", "--data", "--form", "--post", "--json", "--body")) for w in rest)
    return program == "claude" and "--cloud" in rest


def simple_commands(command):
    lexer = shlex.shlex(command.replace("\\\n", " ").replace("\n", " ; "), posix=True, punctuation_chars=True)
    lexer.whitespace_split = True
    lexer.commenters = ""
    current = []
    for token in lexer:
        if token and set(token) <= set(";&|()"):
            if current:
                yield current
            current = []
        else:
            current.append(token)
    if current:
        yield current


def read_text_file(path, cwd):
    try:
        with open(os.path.join(cwd, os.path.expanduser(path)), "rb") as handle:
            return handle.read(MAX_FILE_BYTES).decode("utf-8", "replace")
    except OSError:
        return ""


def published_text(command, cwd):
    """The parts of a shell command that end up committed, posted or written to a file."""
    bodies = [m.group(4) for m in HEREDOC.finditer(command)]
    bare = HEREDOC.sub(lambda m: " " + m.group(3) + "\n", command)
    try:
        commands = list(simple_commands(bare))
    except ValueError:
        # Unbalanced quotes: take the whole command when it looks like it publishes.
        looks = re.search(r"\bgit\b.*\b(commit|tag)\b|\bgh\b|\bcurl\b|>|\btee\b", command)
        return [command] if looks else []

    out, any_output = [], False
    for words in commands:
        writes = any(w in (">", ">>", ">|") for w in words) or os.path.basename(words[0]) == "tee"
        if writes:
            any_output = True
            if os.path.basename(words[0]) in ("echo", "printf"):
                end = next((i for i, w in enumerate(words) if w.startswith(">")), len(words))
                out.extend(words[1:end])
        if not publishes(words):
            continue
        any_output = True
        git = os.path.basename(words[0]) == "git"
        for index, word in enumerate(words[1:], 1):
            value = words[index + 1] if index + 1 < len(words) else ""
            flag, joined, attached = word.partition("=")
            if flag in FILE_FLAGS or (word == "-F" and git):
                out.append(read_text_file(attached if joined else value, cwd))
            elif joined and (flag in MESSAGE_FLAGS or flag.startswith("--")):
                out.append(attached)
            elif word in MESSAGE_FLAGS or (git and re.fullmatch(r"-[a-zA-Z]*m", word)):
                # gh api -F body=@file posts the file.
                out.append(read_text_file(value.split("=@", 1)[1], cwd) if "=@" in value else value)
    if any_output:
        out.extend(bodies)
    return out


def strings(value):
    if isinstance(value, str):
        yield value
    elif isinstance(value, dict):
        for item in value.values():
            yield from strings(item)
    elif isinstance(value, list):
        for item in value:
            yield from strings(item)


def is_scratch(path):
    """Claude's own folder and temporary files never reach the repo, so home paths are normal there."""
    return path.startswith((os.path.join(os.path.expanduser("~"), ".claude", ""), "/tmp/"))


def hook_pieces(data):
    """(where, text, apply the home path pattern) for each piece of text the tool call writes or sends."""
    tool = data.get("tool_name", "")
    inp = data.get("tool_input") or {}
    cwd = data.get("cwd") or "."
    project = os.environ.get("CLAUDE_PROJECT_DIR") or cwd
    home_dir = os.path.expanduser("~")

    def shorten(text):
        # The path of this checkout is not something the call is publishing.
        for prefix, short in ((project, "."), (home_dir, "~")):
            if len(prefix) > 1:
                text = re.sub(re.escape(prefix) + r"(?![\w-])", short, text)
        return text

    if tool == "Bash":
        command = inp.get("command", "")
        yield "the command", shorten(command), False
        for text in published_text(command, cwd):
            yield "text being committed, posted or written", text, True
    elif tool in ("Write", "Edit", "MultiEdit", "NotebookEdit"):
        path = inp.get("file_path") or inp.get("notebook_path") or ""
        inside = path.startswith(os.path.join(project, ""))
        home = inside or not is_scratch(path)
        yield "the file name", os.path.relpath(path, project) if inside else os.path.basename(path), False
        # Only the new text: an edit that removes a private detail must go through.
        texts = [inp.get("content"), inp.get("new_string"), inp.get("new_source")]
        texts += [edit.get("new_string") for edit in inp.get("edits") or []]
        for text in texts:
            if text:
                yield "the text being written", text, home
    else:
        posted = tool.startswith("mcp__")
        for text in strings(inp):
            yield ("the text being posted" if posted else "the message being sent",
                   text if posted else shorten(text), posted)


def run_hook(checker):
    try:
        data = json.load(sys.stdin)
    except ValueError:
        return 0
    problems = []
    for where, text, home in hook_pieces(data):
        problems += [f"{kind} in {where}" for kind in checker.kinds(text, home)]
    if not problems:
        return 0
    print(f"BLOCKED by the privacy check: {'; '.join(dict.fromkeys(problems))}. "
          "Say 'the maintainer' instead of a name, and use a placeholder such as /home/user or "
          "name@example.com. The matched text is deliberately not shown.", file=sys.stderr)
    return 2


# ---- Repository checks ------------------------------------------------------------------------

# Third-party files kept unmodified, by exact path, and the only kind each may hold. miniaudio.h carries its author's
# published address. Only `diff` and `scan` read this; the hook and every other kind of finding are unchanged.
VENDORED = {"native/vendor/miniaudio/miniaudio.h": {EMAIL}}


def file_kinds(checker, path, text):
    return [kind for kind in checker.kinds(text) if kind not in VENDORED.get(path, ())]


def git_lines(*args):
    process = subprocess.Popen(["git", "-c", "core.quotepath=off", *args], stdout=subprocess.PIPE)
    for line in process.stdout:
        yield line.decode("utf-8", "replace").rstrip("\n")
    if process.wait() != 0:
        raise SystemExit(f"git {args[0]} failed")


def safe_path(checker, path):
    """A path that itself holds a private detail is not printed."""
    return "(file whose name is flagged)" if checker.kinds(path) else path


def check_diff(checker, base, head):
    changed = ("diff", "--no-color", "--no-ext-diff", "--no-textconv")
    span = f"{base}...{head}"
    for number, path in enumerate(git_lines(*changed, "--name-only", "--diff-filter=ACR", span), 1):
        for kind in checker.kinds(path):
            yield f"new file name #{number} of the diff: {kind}"

    name, path, line_number, in_hunk = "", "", 0, False
    for line in git_lines(*changed, "-U0", "--src-prefix=a/", "--dst-prefix=b/", span):
        if line.startswith("diff --git "):
            in_hunk = False
        elif not in_hunk and line.startswith("+++ "):
            name = line[6:].rstrip("\t")
            path = safe_path(checker, name)
        elif line.startswith("@@"):
            line_number, in_hunk = int(re.search(r"\+(\d+)", line).group(1)), True
        elif in_hunk and line.startswith("+"):
            for kind in file_kinds(checker, name, line[1:]):
                yield f"{path}:{line_number}: {kind}"
            line_number += 1

    log = subprocess.run(["git", "log", "--format=%h%x00%B%x00", f"{base}..{head}"],
                         capture_output=True, check=True).stdout.decode("utf-8", "replace").split("\0")
    for sha, message in zip(log[::2], log[1::2]):
        for number, line in enumerate(message.splitlines(), 1):
            for kind in checker.kinds(line):
                yield f"commit {sha.strip()} message line {number}: {kind}"

    for label, variable in (("PR title", "PR_TITLE"), ("PR body", "PR_BODY")):
        for number, line in enumerate(os.environ.get(variable, "").splitlines(), 1):
            for kind in checker.kinds(line):
                yield f"{label} line {number}: {kind}"


def check_tree(checker):
    for path in git_lines("ls-files"):
        shown = safe_path(checker, path)
        for kind in checker.kinds(path):
            yield f"a tracked file name: {kind}"
        try:
            with open(path, "rb") as handle:
                data = handle.read()
        except OSError:
            continue
        if b"\0" in data[:8000]:
            continue
        for number, line in enumerate(data.decode("utf-8", "replace").split("\n"), 1):
            for kind in file_kinds(checker, path, line):
                yield f"{shown}:{number}: {kind}"


def main(argv):
    checker = Checker(os.environ.get(TERMS_VARIABLE, ""))
    mode = argv[0] if argv else ""
    if mode == "hook":
        return run_hook(checker)
    if mode == "diff" and len(argv) == 3:
        hits = check_diff(checker, argv[1], argv[2])
    elif mode == "scan":
        hits = check_tree(checker)
    else:
        print(__doc__, file=sys.stderr)
        return 64
    if not checker.has_terms:
        prefix = "::warning::" if os.environ.get("GITHUB_ACTIONS") else "warning: "
        print(f"{prefix}{TERMS_VARIABLE} is not set: private terms were NOT checked, only the general patterns.")
    hits = list(hits)
    for hit in hits:
        print(hit)
    print(f"privacy check: {len(hits)} finding(s)")
    return 1 if hits else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
