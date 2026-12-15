using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Media;

namespace Overview;

/// <summary>What a search result is. Everything but App comes from <see cref="SearchSources"/>.</summary>
internal enum EntryKind { App, Setting, ControlPanel, Command, File, Folder, Power, Calc }

internal sealed class AppEntry
{
    public string Name = "";
    /// <summary>shell:AppsFolder id (AUMID or known-folder path) when IsShellApp, otherwise a .lnk path.
    /// For other kinds: a unique key for usage ranking ("ms-settings:…", "cp:…", "file:…").</summary>
    public string Id = "";
    public bool IsShellApp;
    public EntryKind Kind = EntryKind.App;
    /// <summary>What opens: an ms-settings: URI, a shell parsing name, or a file/folder/command path.</summary>
    public string? Target;
    /// <summary>Extra words it's found by (settings pages), matched by word start.</summary>
    public string? Keywords;
    /// <summary>The exe's name without ".exe" ("cmd", "regedit"), so typing it finds the app, like Start does.</summary>
    public string? ExeStem;
    /// <summary>Shown as the tooltip, e.g. a file's full path.</summary>
    public string? Detail;
    /// <summary>Found by search, but not listed in the app grid (Windows Tools and other hidden Start Menu shortcuts).</summary>
    public bool HiddenFromGrid;
}

/// <summary>
/// Every installed app, the same list Start's "All apps" shows (desktop and Store apps),
/// read from shell:AppsFolder on a background STA thread. Falls back to Start Menu shortcuts.
/// </summary>
internal static class AppCatalog
{
    sealed class Snapshot
    {
        public List<AppEntry> Apps = new();
        /// <summary>Read from apps.json at startup: names and ids only, exes not worked out yet.</summary>
        public bool FromCache;
        /// <summary>Searchable but not in the grid: hidden Start Menu shortcuts, Control Panel items.</summary>
        public List<AppEntry> Extras = new();
        public Dictionary<string, string> NameById = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>exe path → app id, so a window (or a launch from the taskbar) counts for its app in search.</summary>
        public Dictionary<string, string> ExeToId = new(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The key search usage is recorded under: the app's id when the window can be matched to an
    /// installed app (by Store app id or by exe), otherwise "exe:" + the exe path.
    /// </summary>
    public static string? KeyFor(string? exePath, string? aumid)
    {
        var snap = _snap;
        if (aumid != null && snap.NameById.ContainsKey(aumid)) return aumid;
        if (exePath == null) return null;
        return snap.ExeToId.TryGetValue(exePath, out var id) ? id : "exe:" + exePath.ToLowerInvariant();
    }

    static volatile Snapshot _snap = new();
    static int _busy;
    static DateTime _lastRefresh = DateTime.MinValue;

    public static IReadOnlyList<AppEntry> Apps => _snap.Apps;

    /// <summary>Things search finds besides the apps: Windows Tools and other Start Menu shortcuts
    /// that "All apps" hides, and every Control Panel item and task.</summary>
    public static IReadOnlyList<AppEntry> Extras => _snap.Extras;

    public static string? NameForId(string id) => _snap.NameById.TryGetValue(id, out var n) ? n : null;

    public static void RefreshIfStale()
    {
        if (DateTime.UtcNow - _lastRefresh > TimeSpan.FromMinutes(2)) StartRefresh();
    }

    /// <summary>Raised (on a background thread) when the list of apps has changed.</summary>
    public static event Action? Changed;

    /// <summary>
    /// For a search that found no app: maybe it was installed a moment ago. Reads the list again,
    /// at most every few seconds; <see cref="Changed"/> follows if something new turned up.
    /// </summary>
    public static void RefreshSoon()
    {
        if (DateTime.UtcNow - _lastRefresh > TimeSpan.FromSeconds(8)) StartRefresh();
    }

    static int _pending;
    static readonly List<FileSystemWatcher> Watchers = new();
    static Timer? _debounce;

    /// <summary>
    /// Notices new and removed apps as it happens, so a program you just installed is found the first
    /// time you search for it: watches the Start Menu folders (desktop programs put their shortcuts
    /// there) and your Packages folder (Microsoft Store and other packaged apps get a folder there).
    /// </summary>
    public static void StartWatching()
    {
        if (Watchers.Count > 0) return;
        _debounce = new Timer(_ => StartRefresh(), null, Timeout.Infinite, Timeout.Infinite);
        void Watch(string? dir, bool subdirs, NotifyFilters filters)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            try
            {
                var w = new FileSystemWatcher(dir) { IncludeSubdirectories = subdirs, NotifyFilter = filters, InternalBufferSize = 32768 };
                FileSystemEventHandler h = (_, _) => Soon();
                w.Created += h; w.Deleted += h; w.Changed += h;
                w.Renamed += (_, _) => Soon();
                w.Error += (_, e) => Log.Write("app watcher: " + e.GetException().Message);
                w.EnableRaisingEvents = true;
                Watchers.Add(w);
            }
            catch (Exception e) { Log.Write($"watch {dir}: {e.Message}"); }
        }
        var lnk = NotifyFilters.FileName | NotifyFilters.DirectoryName;
        Watch(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), true, lnk);
        Watch(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), true, lnk);
        Watch(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages"), false, NotifyFilters.DirectoryName);
        Log.Write($"watching {Watchers.Count} folders for new apps");
    }

    /// <summary>Installers write several files in a row: refresh once things have been quiet for a moment.</summary>
    static void Soon() => _debounce?.Change(1500, Timeout.Infinite);

    static long _busySinceTicks;

    public static void StartRefresh()
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1)
        {
            Interlocked.Exchange(ref _pending, 1); // something changed meanwhile: read it again after this one
            // A refresh is running. If it has hung in the shell for over a minute, give up on it
            // (it can finish or not on its own) and start a fresh one, so icons keep preloading.
            if (DateTime.UtcNow.Ticks - Interlocked.Read(ref _busySinceTicks) < TimeSpan.TicksPerMinute) return;
            Log.Write("app list refresh seemed stuck, starting a new one");
        }
        Interlocked.Exchange(ref _busySinceTicks, DateTime.UtcNow.Ticks);
        _lastRefresh = DateTime.UtcNow;
        var t = new Thread(() =>
        {
            try
            {
                // The full list of apps comes from the shell; if it hangs, the Start Menu shortcuts stand in.
                var list = RunWithTimeout(LoadShellApps, TimeSpan.FromSeconds(30), "the app list") ?? new();
                List<AppEntry> startMenu;
                try { startMenu = LoadStartMenu(); }
                catch (Exception e) { Log.Write(e); startMenu = new(); } // never at the cost of the apps
                if (list.Count == 0) { list = startMenu; startMenu = new(); }
                // The apps first, at once: nothing slower may hold them back.
                var extras = HiddenShortcuts(list, startMenu);
                Publish(list, extras.Concat(_slowExtras).ToList());
                // Then Control Panel and drives, each with a time limit: reading Control Panel loads
                // other companies' panels (graphics, sound drivers), and one that hangs must not stall search.
                var slow = LoadSlowExtras(list.Select(a => a.Name).Concat(extras.Select(e => e.Name)));
                if (slow != null) { _slowExtras = slow; Publish(list, extras.Concat(slow).ToList()); }
                Preload(list);
            }
            catch (Exception e)
            {
                Log.Write(e);
                try { Publish(LoadStartMenu(), new()); } catch (Exception e2) { Log.Write(e2); }
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
                if (Interlocked.Exchange(ref _pending, 0) == 1) StartRefresh();
            }
        })
        // Below normal: reading hundreds of apps and icons must never compete with what you're doing,
        // least of all right after signing in, when everything else is starting too.
        { IsBackground = true, Name = "Overview app catalog", Priority = ThreadPriority.BelowNormal };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    /// <summary>
    /// Start Menu shortcuts that "All apps" doesn't list (Windows Tools such as Services, Event Viewer
    /// and Registry Editor live there). Start's search finds these.
    /// </summary>
    static List<AppEntry> HiddenShortcuts(List<AppEntry> apps, List<AppEntry> startMenu)
    {
        var names = new HashSet<string>(apps.Select(a => a.Name), StringComparer.OrdinalIgnoreCase);
        var extras = new List<AppEntry>();
        foreach (var e in startMenu)
            if (names.Add(e.Name)) { e.HiddenFromGrid = true; extras.Add(e); }
        return extras;
    }

    static List<AppEntry> _slowExtras = new();
    static bool _controlPanelHung;

    /// <summary>Control Panel items and tasks, and places and drives, each on its own thread with a
    /// time limit. Null if nothing new could be read.</summary>
    static List<AppEntry>? LoadSlowExtras(IEnumerable<string> taken)
    {
        var names = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
        var result = new List<AppEntry>();
        bool any = false;
        if (!_controlPanelHung)
        {
            var cp = RunWithTimeout(SearchSources.LoadControlPanel, TimeSpan.FromSeconds(20), "Control Panel");
            if (cp == null) _controlPanelHung = true; // don't try again this session
            else { any = true; foreach (var e in cp) if (names.Add(e.Name)) result.Add(e); }
        }
        else result.AddRange(_slowExtras.Where(e => e.Kind == EntryKind.ControlPanel && names.Add(e.Name)));
        var places = RunWithTimeout(SearchSources.LoadPlaces, TimeSpan.FromSeconds(8), "places");
        if (places != null) { any = true; result.AddRange(places); }
        else result.AddRange(_slowExtras.Where(e => e.Kind != EntryKind.ControlPanel));
        return any ? result : null;
    }

    /// <summary>Runs <paramref name="load"/> on its own STA thread; gives up on it after <paramref name="limit"/>
    /// (the thread is left to finish or not on its own) and returns null then, or if it failed.</summary>
    static List<AppEntry>? RunWithTimeout(Func<List<AppEntry>> load, TimeSpan limit, string what)
    {
        List<AppEntry>? result = null;
        var t = new Thread(() =>
        {
            try { result = load(); }
            catch (Exception e) { Log.Write($"{what}: {e.Message}"); }
        })
        { IsBackground = true, Name = "Overview " + what, Priority = ThreadPriority.BelowNormal };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        if (t.Join(limit)) return result;
        Log.Write($"reading {what} took over {limit.TotalSeconds:0} s: skipped");
        return null;
    }

    // ------------------------------------------------------------------ saved list

    sealed record CachedApp(string Name, string Id, bool IsShellApp);
    static string CachePath => Path.Combine(Settings.DataDir, "apps.json");

    /// <summary>
    /// The app list from last time, so search has every app from the first second after signing in,
    /// before Windows has answered (and even if reading the list fails). The fresh list replaces it.
    /// </summary>
    public static void LoadCache()
    {
        try
        {
            if (!File.Exists(CachePath) || _snap.Apps.Count > 0) return;
            var cached = System.Text.Json.JsonSerializer.Deserialize<List<CachedApp>>(File.ReadAllText(CachePath));
            if (cached == null || cached.Count == 0) return;
            var list = cached.Select(c => new AppEntry { Name = c.Name, Id = c.Id, IsShellApp = c.IsShellApp }).ToList();
            var snap = new Snapshot { Apps = list, FromCache = true, ExeToId = new(StringComparer.OrdinalIgnoreCase) };
            foreach (var a in list) snap.NameById.TryAdd(a.Id, a.Name);
            if (_snap.Apps.Count == 0) _snap = snap;
            Log.Write($"app list from last time: {list.Count} apps");
        }
        catch (Exception e) { Log.Write("app cache: " + e.Message); }
    }

    static void SaveCache(List<AppEntry> list)
    {
        try
        {
            if (list.Count == 0) return;
            var data = list.Select(a => new CachedApp(a.Name, a.Id, a.IsShellApp)).ToList();
            Directory.CreateDirectory(Settings.DataDir);
            string tmp = CachePath + ".tmp";
            File.WriteAllText(tmp, System.Text.Json.JsonSerializer.Serialize(data));
            File.Move(tmp, CachePath, true);
        }
        catch (Exception e) { Log.Write("app cache: " + e.Message); }
    }

    static void Publish(List<AppEntry> list, List<AppEntry> extras)
    {
        // Same apps as before: keep the old list, so the app grid doesn't rebuild hundreds of tiles,
        // and only work out the exes of the extras again.
        var old = _snap;
        bool same = !old.FromCache && old.Apps.Count == list.Count;
        for (int i = 0; i < list.Count && same; i++)
            same = old.Apps[i].Id == list[i].Id && old.Apps[i].Name == list[i].Name;
        if (same) list = old.Apps;
        bool extrasChanged = old.Extras.Count != extras.Count;
        var snap = new Snapshot { Apps = list, Extras = extras, ExeToId = same ? old.ExeToId : new(StringComparer.OrdinalIgnoreCase) };
        foreach (var a in list) snap.NameById.TryAdd(a.Id, a.Name);
        foreach (var a in extras) snap.NameById.TryAdd(a.Id, a.Name);
        _snap = snap; // usable right away; the exe map follows
        try
        {
            var map = same ? new Dictionary<string, string>(old.ExeToId, StringComparer.OrdinalIgnoreCase)
                           : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            AddExes(same ? extras : list.Concat(extras), map);
            snap.ExeToId = map;
        }
        catch (Exception e) { Log.Write(e); }
        if (!same) SaveCache(list);
        if (!same || extrasChanged)
        {
            if (old.Apps.Count > 0) Log.Write($"app list changed: {old.Apps.Count} → {list.Count} apps");
            try { Changed?.Invoke(); } catch (Exception e) { Log.Write(e); }
        }
    }

    /// <summary>
    /// Which installed app each exe belongs to, and each app's exe name (so "cmd" finds Command
    /// Prompt). Shortcuts with arguments are skipped: those are web apps and the like (e.g. a
    /// YouTube app that runs chrome.exe), not the program itself. Runs on the catalog's background thread.
    /// </summary>
    static void AddExes(IEnumerable<AppEntry> list, Dictionary<string, string> map)
    {
        object? shell = null;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type != null) shell = Activator.CreateInstance(type);
            foreach (var a in list)
            {
                if (a.Kind != EntryKind.App || ShellActions.IsStoreApp(a)) continue; // Store apps are matched by their app id
                string? file = ShellActions.ResolveFile(a);
                if (file == null) continue;
                string? exe = file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? ShortcutTarget(shell, file) : file;
                if (exe == null) continue;
                string ext = Path.GetExtension(exe).ToLowerInvariant();
                if (ext is ".exe" or ".msc" or ".cpl") a.ExeStem = Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
                if (ext == ".exe") map.TryAdd(exe, a.Id);
            }
        }
        finally
        {
            if (shell != null) System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }
    }

    static string? ShortcutTarget(object? shell, string lnk)
    {
        if (shell == null) return null;
        object? link = null;
        try
        {
            dynamic sh = shell;
            link = sh.CreateShortcut(lnk);
            dynamic l = link!;
            string args = l.Arguments ?? "";
            if (args.Trim().Length > 0) return null;
            string target = l.TargetPath ?? "";
            return target.Length > 0 ? Environment.ExpandEnvironmentVariables(target) : null;
        }
        catch { return null; }
        finally
        {
            if (link != null) System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);
        }
    }

    /// <summary>
    /// Loads every icon the overview could need (app results, app grid, open windows) up front,
    /// so opening the overview or typing never waits on the disk. Runs on this STA thread.
    /// </summary>
    static void Preload(List<AppEntry> list)
    {
        try { WindowEnumerator.Enumerate(IntPtr.Zero, loadIcons: true); } // warms window icons + app descriptions
        catch (Exception e) { Log.Write(e); }
        try { WebSearch.BrowserIcon(); } catch { }
        foreach (var a in list)
        {
            try { Icon(a, 96); } catch { }
        }
    }

    static List<AppEntry> LoadShellApps()
    {
        var list = new List<AppEntry>();
        var type = Type.GetTypeFromProgID("Shell.Application");
        if (type == null) return list;
        dynamic shell = Activator.CreateInstance(type)!;
        dynamic folder = shell.NameSpace("shell:AppsFolder");
        if (folder == null) return list;
        dynamic items = folder.Items();
        int count = items.Count;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < count; i++)
        {
            try
            {
                dynamic item = items.Item(i);
                if (item == null) continue;
                string name = item.Name;
                string path = item.Path;
                if (!Keep(name, path)) continue;
                if (!seen.Add(name)) continue;
                list.Add(new AppEntry { Name = name, Id = path, IsShellApp = true });
            }
            catch { /* skip odd items */ }
        }
        return list;
    }

    static List<AppEntry> LoadStartMenu()
    {
        var list = new List<AppEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in new[]
                 {
                     Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                     Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
                 })
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
            try
            {
                foreach (var f in Directory.EnumerateFiles(root, "*.lnk", ShortcutSearch))
                {
                    string name = Path.GetFileNameWithoutExtension(f);
                    if (!Keep(name, f) || !seen.Add(name)) continue;
                    list.Add(new AppEntry { Name = name, Id = f, IsShellApp = false });
                }
            }
            catch (Exception e) { Log.Write($"start menu {root}: {e.Message}"); }
        }
        return list;
    }

    /// <summary>
    /// How to walk the Start Menu folders: skip folders we may not open, and skip junctions. Windows
    /// keeps old, locked junctions there in some languages (Norwegian "Programmer" → "Programs"),
    /// and reading one used to throw and lose the whole app list.
    /// </summary>
    public static readonly EnumerationOptions ShortcutSearch = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    static bool Keep(string? name, string? path)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(path)) return false;
        if (path.StartsWith("http:", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https:", StringComparison.OrdinalIgnoreCase)) return false;
        var n = name.ToLowerInvariant();
        return !(n.StartsWith("uninstall") || n.Contains("readme") || n.Contains("read me") || n.EndsWith(" uninstaller"));
    }

    public static string? ParsingName(AppEntry a) => a.Kind switch
    {
        EntryKind.App => a.IsShellApp ? @"shell:AppsFolder\" + a.Id : a.Id,
        EntryKind.Setting => SearchSources.SettingsAppParsingName,
        EntryKind.Power or EntryKind.Calc => null, // glyph only
        _ => a.Target ?? a.Id
    };

    public static ImageSource? Icon(AppEntry a, int px) => ParsingName(a) is string n ? IconLoader.ForParsingName(n, px) : null;

    public static void Launch(AppEntry a)
    {
        if (a.Kind != EntryKind.App) { SearchSources.Open(a); return; }
        try
        {
            string target = ParsingName(a)!;
            if (Unelevated.TryStart(target)) return;
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception e)
        {
            Log.Write(e);
            if (a.IsShellApp)
            {
                try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"shell:AppsFolder\\{a.Id}\"") { UseShellExecute = true }); }
                catch (Exception e2) { Log.Write(e2); }
            }
        }
    }
}
