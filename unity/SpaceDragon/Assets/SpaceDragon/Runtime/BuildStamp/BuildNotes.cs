using System;
using System.Collections.Generic;

namespace SpaceDragon.BuildStamp
{
    // The code word and the "What's new" list for one build, read from
    // Resources/SpaceDragonBuildNotes.txt. Plain C# with no engine calls, so the rules
    // run outside Unity (tools/unity/buildstamp/tests).
    //
    // File format, one item per line:
    //   # a note for whoever edits the file; never shown
    //   code word: COMET
    //   since: what this list is measured from
    //   earlier: ORBIT, NOVA        (code words already used, newest last)
    //   - one change, in plain words
    public sealed class BuildNotes
    {
        public const int MaxChanges = 12;
        public const int MaxChangeLength = 160;

        public string CodeWord { get; private set; }
        public string Since { get; private set; }
        public IReadOnlyList<string> Earlier { get; private set; }
        public IReadOnlyList<string> Changes { get; private set; }

        public static BuildNotes Parse(string text)
        {
            if (text == null) throw new FormatException("The build notes are empty.");
            string codeWord = null, since = "";
            var earlier = new List<string>();
            var changes = new List<string>();
            foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                if (line == "-" || line.StartsWith("- ", StringComparison.Ordinal))
                {
                    string change = line.Substring(1).Trim();
                    if (change.Length == 0) throw new FormatException("A change line is empty.");
                    if (change.Length > MaxChangeLength)
                        throw new FormatException($"Keep each change under {MaxChangeLength} characters: {change}");
                    changes.Add(change);
                    continue;
                }
                int colon = line.IndexOf(':');
                if (colon <= 0) throw new FormatException($"Unknown line in the build notes: {line}");
                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();
                switch (key)
                {
                    case "code word":
                        if (codeWord != null) throw new FormatException("Give one code word.");
                        codeWord = value;
                        break;
                    case "since":
                        since = value;
                        break;
                    case "earlier":
                        foreach (string word in value.Split(','))
                            if (word.Trim().Length > 0) earlier.Add(word.Trim());
                        break;
                    default:
                        throw new FormatException($"Unknown line in the build notes: {line}");
                }
            }
            if (!IsCodeWord(codeWord)) throw new FormatException("The code word must be one word of 3 to 12 capital letters.");
            foreach (string word in earlier)
            {
                if (!IsCodeWord(word)) throw new FormatException($"Earlier code word is not one capital word: {word}");
                if (word == codeWord) throw new FormatException($"{codeWord} was already used. Pick a new code word.");
            }
            if (changes.Count == 0) throw new FormatException("List at least one change.");
            if (changes.Count > MaxChanges) throw new FormatException($"List at most {MaxChanges} changes, so the panel fits on screen.");
            return new BuildNotes { CodeWord = codeWord, Since = since, Earlier = earlier, Changes = changes };
        }

        public static bool IsCodeWord(string word)
        {
            if (string.IsNullOrEmpty(word) || word.Length < 3 || word.Length > 12) return false;
            foreach (char c in word) if (c < 'A' || c > 'Z') return false;
            return true;
        }

        // The commit file is written by the Editor at build time. A missing or odd file
        // shows "local" rather than a made-up commit.
        public static string CleanCommit(string text)
        {
            string commit = (text ?? "").Trim();
            if (commit.Length < 7 || commit.Length > 40) return "local";
            foreach (char c in commit)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return "local";
            return commit.Substring(0, 7);
        }

        public static string Stamp(string codeWord, string commit) => $"{codeWord} · {commit} · F2 what's new";

        // Show the list by itself once per new code word, and never in a scripted run,
        // where it would cover what the capture or check is looking at.
        public static bool ShouldAnnounce(string lastSeen, string codeWord, bool scripted) =>
            !scripted && !string.Equals(lastSeen, codeWord, StringComparison.Ordinal);

        // WebGL has no player command line. Opt in only on the runner URL.
        // Never treat a fragment, filename or another parameter's value as a flag.
        public static bool IsWebCapture(string address)
        {
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Query.Length < 2) return false;
            return Array.IndexOf(uri.Query.Substring(1).Split('&'), "sdCapture=1") >= 0;
        }

        // Any dash argument means a script or a runner started the player: the play menu
        // and the desktop icon start it with none. Unity's own window settings don't count.
        public static bool IsScripted(string[] args)
        {
            if (args == null) return false;
            for (int i = 1; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg) || arg[0] != '-') continue;
                if (arg.StartsWith("-screen-", StringComparison.OrdinalIgnoreCase) ||
                    arg.StartsWith("-window-mode", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-popupwindow", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-monitor", StringComparison.OrdinalIgnoreCase))
                    continue;
                return true;
            }
            return false;
        }

        public static bool Hidden(string[] args) =>
            args != null && Array.IndexOf(args, "-noBuildStamp") >= 0;
    }
}
