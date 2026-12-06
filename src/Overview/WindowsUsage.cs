using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace Overview;

/// <summary>
/// What Windows itself knows about which apps you use: the launch counts and last-launch times it
/// keeps for Start, the taskbar, the desktop and File Explorer (the "UserAssist" registry key, the
/// same data Start's "most used" comes from). Search uses it next to what Overview learns on its own,
/// so apps you use a lot rank first from day one, not only after you've used Overview for a while.
/// Read-only and local: it never leaves your PC.
/// </summary>
internal static class WindowsUsage
{
    readonly record struct Use(int Count, DateTime Last);

    static volatile Dictionary<string, Use> _byKey = new(StringComparer.OrdinalIgnoreCase);
    static int _loading;
    static DateTime _loadedAt = DateTime.MinValue;

    // Executables, and shortcuts (.lnk) started from the shell.
    static readonly string[] Guids = { "{CEBFF5CD-ACE2-4F4F-9178-9926F41749EA}", "{F4E57C4B-2036-45F0-A9AB-443BCFE33D9F}" };
    static readonly TimeSpan HalfLife = TimeSpan.FromDays(7);

    /// <summary>Points for how much you use this app according to Windows; same scale as Usage's (0–15).</summary>
    public static double Bonus(string key)
    {
        if (!_byKey.TryGetValue(key, out var u) || u.Count <= 0) return 0;
        double recency = u.Last == DateTime.MinValue ? 0
            : Math.Pow(0.5, Math.Max(0, (DateTime.UtcNow - u.Last).TotalHours) / HalfLife.TotalHours);
        return Math.Min(15, 5 * Math.Log2(1 + u.Count)) * (0.3 + 0.7 * recency);
    }

    /// <summary>Reads it again in the background if it's over a few minutes old.</summary>
    public static void RefreshIfStale()
    {
        if (DateTime.UtcNow - _loadedAt > TimeSpan.FromMinutes(5)) Refresh();
    }

    public static void Refresh()
    {
        if (Interlocked.Exchange(ref _loading, 1) == 1) return;
        _loadedAt = DateTime.UtcNow;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try { _byKey = Load(); }
            catch (Exception e) { Log.Write("windows usage: " + e.Message); }
            finally { Interlocked.Exchange(ref _loading, 0); }
        });
    }

    static Dictionary<string, Use> Load()
    {
        var map = new Dictionary<string, Use>(StringComparer.OrdinalIgnoreCase);
        void Add(string? key, Use u)
        {
            if (string.IsNullOrEmpty(key)) return;
            // An app started both as exe and through its shortcut counts as its busiest one.
            if (map.TryGetValue(key, out var old))
                u = new Use(Math.Max(old.Count, u.Count), old.Last > u.Last ? old.Last : u.Last);
            map[key] = u;
        }

        int entries = 0;
        foreach (var guid in Guids)
        {
            using var key = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist\{guid}\Count");
            if (key == null) continue;
            foreach (var valueName in key.GetValueNames())
            {
                if (key.GetValue(valueName) is not byte[] data || data.Length < 68) continue;
                string name = Rot13(valueName);
                if (name.StartsWith("UEME_", StringComparison.Ordinal)) continue; // bookkeeping, not an app
                int count = BitConverter.ToInt32(data, 4);
                long ft = BitConverter.ToInt64(data, 60);
                DateTime last = ft > 0 ? SafeFileTime(ft) : DateTime.MinValue;
                if (count <= 0 && last == DateTime.MinValue) continue;
                var use = new Use(Math.Max(count, 1), last);
                entries++;

                // Store apps are listed by their app id, the same id the app list uses.
                Add(name, use);
                string path = ExpandKnownFolder(name);
                if (!ReferenceEquals(path, name)) Add(path, use);
                if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    Add(AppCatalog.KeyFor(null, path), use); // the installed app that exe belongs to
            }
        }
        Log.Write($"windows usage: {entries} entries");
        return map;
    }

    static DateTime SafeFileTime(long ft)
    {
        try { return DateTime.FromFileTimeUtc(ft); } catch { return DateTime.MinValue; }
    }

    static string Rot13(string s)
    {
        var c = s.ToCharArray();
        for (int i = 0; i < c.Length; i++)
        {
            char ch = c[i];
            if (ch is >= 'a' and <= 'z') c[i] = (char)('a' + (ch - 'a' + 13) % 26);
            else if (ch is >= 'A' and <= 'Z') c[i] = (char)('A' + (ch - 'A' + 13) % 26);
        }
        return new string(c);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);

    static readonly Dictionary<Guid, string?> Folders = new();

    /// <summary>"{6D809377-…}\Google\Chrome\Application\chrome.exe" → "C:\Program Files\Google\…".
    /// Returns the same string if it doesn't start with a known folder.</summary>
    static string ExpandKnownFolder(string name)
    {
        if (name.Length < 40 || name[0] != '{' || name[37] != '}' || !Guid.TryParse(name.AsSpan(0, 38), out var id)) return name;
        string? root;
        lock (Folders)
        {
            if (!Folders.TryGetValue(id, out root))
            {
                root = null;
                var g = id;
                if (SHGetKnownFolderPath(ref g, 0, IntPtr.Zero, out var p) == 0 && p != IntPtr.Zero)
                {
                    try { root = Marshal.PtrToStringUni(p); }
                    finally { Marshal.FreeCoTaskMem(p); }
                }
                Folders[id] = root;
            }
        }
        if (root == null) return name;
        return Path.Combine(root, name.Substring(38).TrimStart('\\'));
    }
}
