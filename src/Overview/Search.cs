using System;
using System.Collections.Generic;
using System.Text;

namespace Overview;

/// <summary>Small fuzzy matcher: exact > prefix > word-start > acronym > substring > subsequence.</summary>
internal static class Search
{
    public static string[] Tokenize(string query) =>
        Fold(query.Trim()).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Without accents, like Start compares: "cafe" finds "Café", "pokemon" finds "Pokémon".
    /// Letters that are their own letter (ø, æ) stay as they are.</summary>
    public static string Fold(string s)
    {
        bool plain = true;
        foreach (char c in s) if (c > 0x7F) { plain = false; break; }
        if (plain) return s;
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (char c in d)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Only letters and digits: "7-Zip" → "7zip", "BeamNG.drive" → "beamngdrive".</summary>
    static string Compact(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(c);
        return sb.ToString();
    }

    /// <summary>Every token must match somewhere; returns 0 for no match.</summary>
    public static double Score(string[] tokens, string? text)
    {
        if (tokens.Length == 0 || string.IsNullOrEmpty(text)) return 0;
        string t = Fold(text).ToLowerInvariant();
        double total = 0;
        foreach (var q in tokens)
        {
            double s = TokenScore(q, t);
            if (s <= 0) return 0;
            total += s;
        }
        return total / tokens.Length;
    }

    static double TokenScore(string q, string t)
    {
        if (t == q) return 100;
        if (t.StartsWith(q, StringComparison.Ordinal)) return 90 - Math.Min(15, (t.Length - q.Length) * 0.2);

        int idx = t.IndexOf(q, StringComparison.Ordinal);
        if (idx > 0)
        {
            for (int i = idx; i > 0; i = t.IndexOf(q, i + 1, StringComparison.Ordinal))
            {
                if (!char.IsLetterOrDigit(t[i - 1])) return 72 - Math.Min(12, i * 0.25);
            }
        }

        if (q.Length >= 2 && Acronym(t).StartsWith(q, StringComparison.Ordinal)) return 62;
        if (idx > 0) return 45 - Math.Min(12, idx * 0.25);
        if (q.Length >= 3 && Subsequence(q, t, out int spread)) return Math.Max(5, 28 - spread * 0.6);
        return 0;
    }

    /// <summary>
    /// How a text matches, the way Start's search judges it. Tier 0: the text, or a word in it, starts
    /// with what's typed ("chrome" → Google Chrome, "drive" → OneDrive). Tier 1: initials or the
    /// middle of a word ("vsc" → Visual Studio Code). Tier 2: letters in order ("ptsh" → Photoshop). Tier 3: a typing slip (only when asked for).
    /// Every typed word must match; the worst word decides the tier. Tier -1 means no match.
    /// </summary>
    public static (int Tier, double Score) Match(string[] tokens, string? text, bool typos = false)
    {
        if (tokens.Length == 0 || string.IsNullOrEmpty(text)) return (-1, 0);
        string folded = Fold(text);
        var starts = WordStarts(folded);
        string t = folded.ToLowerInvariant();
        int tier = 0;
        double total = 0;
        bool all = true;
        foreach (var q in tokens)
        {
            var (qt, qs) = TokenMatch(q, t, starts, typos);
            if (qt < 0) { all = false; break; }
            tier = Math.Max(tier, qt);
            total += qs;
        }
        var result = all ? (tier, total / tokens.Length) : (-1, 0.0);

        // Typed without the spaces or symbols: "7zip" → 7-Zip, "beamngdrive" → BeamNG.drive, "one drive" → OneDrive.
        if (result.Item1 != 0)
        {
            string q = Compact(string.Concat(tokens));
            if (q.Length >= 3 && Compact(t).StartsWith(q, StringComparison.Ordinal)) return (0, 84);
        }
        return result;
    }

    static (int, double) TokenMatch(string q, string t, List<int> starts, bool typos)
    {
        if (t == q) return (0, 100);
        if (t.StartsWith(q, StringComparison.Ordinal)) return (0, 90 - Math.Min(15, (t.Length - q.Length) * 0.2));
        for (int k = 1; k < starts.Count; k++)
        {
            int i = starts[k];
            if (string.CompareOrdinal(t, i, q, 0, q.Length) == 0) return (0, 76 - Math.Min(10, k * 2));
        }
        if (q.Length >= 2 && Acronym(t).StartsWith(q, StringComparison.Ordinal)) return (1, 62);
        int idx = q.Length >= 2 ? t.IndexOf(q, StringComparison.Ordinal) : -1;
        if (idx > 0) return (1, 45 - Math.Min(12, idx * 0.25));
        if (q.Length >= 3 && Subsequence(q, t, out int spread)) return (2, Math.Max(5, 28 - spread * 0.6));
        if (typos && q.Length >= 4 && Typo(q, t, starts)) return (3, 22);
        return (-1, 0);
    }

    /// <summary>
    /// A typing slip: a word starts with what's typed but for one wrong, missing, extra or swapped
    /// letter ("dsicord" → Discord, "chorme" → Chrome); two slips for 8 letters or more. Shown only
    /// when nothing matches properly.
    /// </summary>
    static bool Typo(string q, string t, List<int> starts)
    {
        int max = q.Length >= 8 ? 2 : 1;
        foreach (int i in starts)
        {
            if (t[i] != q[0]) continue; // slips are rarely in the first letter ("weather" isn't "Feather")
            for (int len = q.Length - 1; len <= q.Length + 1; len++)
            {
                if (len < 3 || i + len > t.Length) continue;
                if (Distance(q, t, i, len, max) <= max) return true;
            }
        }
        return false;
    }

    /// <summary>Edit distance (with swapped neighbours) between q and t[start, start+len), capped.</summary>
    static int Distance(string q, string t, int start, int len, int cap)
    {
        int n = q.Length, m = len;
        if (Math.Abs(n - m) > cap) return cap + 1;
        var d = new int[n + 1, m + 1];
        for (int i = 0; i <= n; i++) d[i, 0] = i;
        for (int j = 0; j <= m; j++) d[0, j] = j;
        for (int i = 1; i <= n; i++)
        {
            int rowMin = int.MaxValue;
            for (int j = 1; j <= m; j++)
            {
                int cost = q[i - 1] == t[start + j - 1] ? 0 : 1;
                int v = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && q[i - 1] == t[start + j - 2] && q[i - 2] == t[start + j - 1])
                    v = Math.Min(v, d[i - 2, j - 2] + 1);
                d[i, j] = v;
                rowMin = Math.Min(rowMin, v);
            }
            if (rowMin > cap) return cap + 1;
        }
        return d[n, m];
    }

    /// <summary>Where words start: after a space or symbol, at a capital inside a word ("One|Drive",
    /// "Power|Shell") and where digits begin ("Windows |11").</summary>
    static List<int> WordStarts(string text)
    {
        var list = new List<int>();
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (!char.IsLetterOrDigit(c)) continue;
            if (i == 0) { list.Add(i); continue; }
            char p = text[i - 1];
            if (!char.IsLetterOrDigit(p) ||
                (char.IsUpper(c) && char.IsLower(p)) ||
                (char.IsDigit(c) && !char.IsDigit(p)))
                list.Add(i);
        }
        return list;
    }

    static string Acronym(string t)
    {
        var sb = new StringBuilder();
        bool start = true;
        foreach (char c in t)
        {
            bool word = char.IsLetterOrDigit(c);
            if (word && start) sb.Append(c);
            start = !word;
        }
        return sb.ToString();
    }

    static bool Subsequence(string q, string t, out int spread)
    {
        spread = 0;
        int pos = -1, first = -1;
        foreach (char c in q)
        {
            pos = t.IndexOf(c, pos + 1);
            if (pos < 0) return false;
            if (first < 0) first = pos;
        }
        spread = pos - first + 1 - q.Length;
        return true;
    }
}
