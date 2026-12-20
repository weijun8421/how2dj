using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using Microsoft.Win32;

namespace SeratoBuddy
{
    /// <summary>Rekordbox 6/7 locations and the SQLCipher key shipped with the client.</summary>
    public static class RekordboxEnvironment
    {
        // Rekordbox 6/7 store master.db with SQLCipher.  This is the key the
        // community-documented tooling (pyrekordbox) uses for local libraries.
        public const string SqlcipherKey =
            "402fd482c38817c35ffa8ffb8c7d93143b749e7d315df7a81732a1ff43608497";

        public static string PioneerDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Pioneer");
        }

        public static string LegacyDir()
        {
            return Path.Combine(PioneerDir(), "rekordbox");
        }

        public static string SettingsDir()
        {
            return Path.Combine(PioneerDir(), "rekordbox6");
        }

        public static string OptionsPath()
        {
            return Path.Combine(PioneerDir(), "rekordboxAgent", "storage", "options.json");
        }

        public static string DefaultDbPath()
        {
            Dictionary<string, string> opt = ReadOptions();
            string p;
            if (opt.TryGetValue("db-path", out p) && !string.IsNullOrEmpty(p)) return p;
            return Path.Combine(LegacyDir(), "master.db");
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);

        public static bool IsRunning()
        {
            try
            {
                if (Process.GetProcessesByName("rekordbox").Length > 0) return true;
            }
            catch { }
            try { return FindWindow(null, "rekordbox") != IntPtr.Zero; }
            catch { return false; }
        }

        public static string InstallDir()
        {
            Dictionary<string, string> opt = ReadOptions();
            string lang;
            if (opt.TryGetValue("lang-path", out lang) && !string.IsNullOrEmpty(lang))
            {
                string dir = CandidateInstallDir(lang);
                if (dir.Length > 0) return dir;
            }

            for (int i = 0; i < 2; i++)
            {
                string name = i == 0 ? "rekordbox" : "rekordboxAgent";
                try
                {
                    foreach (Process p in Process.GetProcessesByName(name))
                    {
                        try
                        {
                            string exe = p.MainModule.FileName;
                            string dir = Path.GetDirectoryName(exe);
                            string found = CandidateInstallDir(dir);
                            if (found.Length > 0) return found;
                        }
                        catch { }
                    }
                }
                catch { }
            }

            string reg = RegistryInstallDir();
            if (reg.Length > 0) return reg;

            string[] common =
            {
                @"C:\Program Files\rekordbox",
                @"C:\Program Files (x86)\rekordbox",
                @"C:\Program Files\AlphaTheta\rekordbox",
                @"C:\Program Files\Pioneer\rekordbox",
                @"C:\Program Files\Pioneer\rekordbox 6",
                @"C:\Program Files\Pioneer\rekordbox 7"
            };
            foreach (string c in common)
            {
                string found = CandidateInstallDir(c);
                if (found.Length > 0) return found;
            }
            return "";
        }

        private static string RegistryInstallDir()
        {
            try
            {
                RegistryKey[] bases = { Registry.LocalMachine, Registry.CurrentUser };
                string[] paths =
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                };
                foreach (RegistryKey b in bases)
                {
                    foreach (string sub in paths)
                    {
                        using (RegistryKey root = b.OpenSubKey(sub))
                        {
                            if (root == null) continue;
                            foreach (string name in root.GetSubKeyNames())
                            {
                                using (RegistryKey k = root.OpenSubKey(name))
                                {
                                    if (k == null) continue;
                                    object dn = k.GetValue("DisplayName");
                                    if (dn == null || dn.ToString().IndexOf("rekordbox", StringComparison.OrdinalIgnoreCase) < 0) continue;
                                    object loc = k.GetValue("InstallLocation");
                                    if (loc != null)
                                    {
                                        string dir = CandidateInstallDir(loc.ToString().Trim());
                                        if (dir.Length > 0) return dir;
                                    }
                                    object icon = k.GetValue("DisplayIcon");
                                    if (icon != null)
                                    {
                                        string dir = CandidateInstallDir(icon.ToString().Trim().Trim('"'));
                                        if (dir.Length > 0) return dir;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        private static string CandidateInstallDir(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            try
            {
                string[] candidates = new string[4];
                if (File.Exists(path))
                {
                    candidates[0] = Path.GetDirectoryName(path);
                    candidates[1] = Path.GetDirectoryName(candidates[0]);
                }
                else if (Directory.Exists(path))
                {
                    candidates[0] = path;
                }
                for (int i = 0; i < candidates.Length; i++)
                {
                    string d = candidates[i];
                    if (string.IsNullOrEmpty(d)) continue;
                    if (File.Exists(Path.Combine(d, "sqlite3.dll")))
                    {
                        // rekordboxAgent-win32-x64 lives one level below the install root.
                        if (File.Exists(Path.Combine(d, "rekordbox.exe"))) return d;
                    }
                }
                for (int i = 0; i < candidates.Length; i++)
                {
                    string d = candidates[i];
                    if (string.IsNullOrEmpty(d)) continue;
                    if (File.Exists(Path.Combine(d, "sqlite3.dll")) && File.Exists(Path.Combine(d, "rekordbox.exe"))) return d;
                }
                if (!string.IsNullOrEmpty(candidates[0]) && Directory.Exists(candidates[0]))
                {
                    string[] children = Directory.GetDirectories(candidates[0], "rekordbox*");
                    foreach (string ch in children)
                    {
                        if (File.Exists(Path.Combine(ch, "sqlite3.dll")) && File.Exists(Path.Combine(ch, "rekordbox.exe"))) return ch;
                    }
                }
            }
            catch { }
            return "";
        }

        private static Dictionary<string, string> ReadOptions()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string path = OptionsPath();
                if (!File.Exists(path)) return result;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> d = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
                if (d == null) return result;
                object v;
                if (!d.TryGetValue("options", out v)) return result;
                IList arr = v as IList;
                if (arr == null) return result;
                foreach (object o in arr)
                {
                    IList pair = o as IList;
                    if (pair == null || pair.Count < 2 || pair[0] == null || pair[1] == null) continue;
                    result[pair[0].ToString()] = pair[1].ToString();
                }
            }
            catch { }
            return result;
        }
    }

    /// <summary>Read-only access to Rekordbox's SQLCipher-encrypted master.db.</summary>
    public static class RekordboxSqlite
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OpenV2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int KeyFn(IntPtr db, byte[] key, int nKey);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int BusyTimeout(IntPtr db, int ms);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int PrepareV2(IntPtr db, byte[] sql, int nByte, out IntPtr stmt, IntPtr tail);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Step(IntPtr stmt);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr ColumnText(IntPtr stmt, int col);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int ColumnBytes(IntPtr stmt, int col);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int ColumnCount(IntPtr stmt);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FinalizeFn(IntPtr stmt);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CloseFn(IntPtr db);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr ErrMsg(IntPtr db);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
        private static extern IntPtr LoadLibraryExW(string path, IntPtr hFile, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);

        private static readonly object Sync = new object();
        private static IntPtr _module;
        private static OpenV2 _open;
        private static KeyFn _key;
        private static BusyTimeout _busy;
        private static PrepareV2 _prepare;
        private static Step _step;
        private static ColumnText _columnText;
        private static ColumnBytes _columnBytes;
        private static ColumnCount _columnCount;
        private static FinalizeFn _finalize;
        private static CloseFn _close;
        private static ErrMsg _errmsg;
        private static string _lastLoadError = "";

        public static string LastLoadError { get { return _lastLoadError; } }

        private static void EnsureLoaded()
        {
            if (_open != null) return;
            lock (Sync)
            {
                if (_open != null) return;
                string dll = Environment.GetEnvironmentVariable("HOW2DJ_SQLITE3");
                if (string.IsNullOrEmpty(dll) || !File.Exists(dll))
                {
                    string install = RekordboxEnvironment.InstallDir();
                    if (install.Length > 0) dll = Path.Combine(install, "sqlite3.dll");
                }
                if (string.IsNullOrEmpty(dll) || !File.Exists(dll))
                {
                    try
                    {
                        dll = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "sqlite3.dll");
                    }
                    catch { }
                }
                if (string.IsNullOrEmpty(dll) || !File.Exists(dll))
                {
                    _lastLoadError = Lang.S("找不到 Rekordbox 的 sqlite3.dll", "Rekordbox sqlite3.dll not found");
                    throw new InvalidOperationException(_lastLoadError);
                }
                // Rekordbox's sqlite3.dll depends on other DLLs next to it, so
                // resolve dependencies relative to the DLL itself.
                IntPtr lib = LoadLibraryExW(dll, IntPtr.Zero, 8);
                if (lib == IntPtr.Zero)
                {
                    _lastLoadError = Lang.S("无法加载 Rekordbox 的 sqlite3.dll", "Cannot load Rekordbox sqlite3.dll");
                    throw new InvalidOperationException(_lastLoadError);
                }
                _module = lib;
                _open = (OpenV2)DelegateFor(lib, "sqlite3_open_v2", typeof(OpenV2));
                _key = (KeyFn)DelegateFor(lib, "sqlite3_key", typeof(KeyFn));
                _busy = (BusyTimeout)DelegateFor(lib, "sqlite3_busy_timeout", typeof(BusyTimeout));
                _prepare = (PrepareV2)DelegateFor(lib, "sqlite3_prepare_v2", typeof(PrepareV2));
                _step = (Step)DelegateFor(lib, "sqlite3_step", typeof(Step));
                _columnText = (ColumnText)DelegateFor(lib, "sqlite3_column_text", typeof(ColumnText));
                _columnBytes = (ColumnBytes)DelegateFor(lib, "sqlite3_column_bytes", typeof(ColumnBytes));
                _columnCount = (ColumnCount)DelegateFor(lib, "sqlite3_column_count", typeof(ColumnCount));
                _finalize = (FinalizeFn)DelegateFor(lib, "sqlite3_finalize", typeof(FinalizeFn));
                _close = (CloseFn)DelegateFor(lib, "sqlite3_close", typeof(CloseFn));
                _errmsg = (ErrMsg)DelegateFor(lib, "sqlite3_errmsg", typeof(ErrMsg));
            }
        }

        private static Delegate DelegateFor(IntPtr lib, string name, Type type)
        {
            IntPtr p = GetProcAddress(lib, name);
            if (p == IntPtr.Zero) throw new InvalidOperationException("Missing sqlite export: " + name);
            return Marshal.GetDelegateForFunctionPointer(p, type);
        }

        public static List<string[]> Query(string path, string sql)
        {
            EnsureLoaded();
            List<string[]> rows = new List<string[]>();
            IntPtr db;
            byte[] file = Encoding.UTF8.GetBytes(path + "\0");
            int rc = _open(file, out db, 1, IntPtr.Zero); // SQLITE_OPEN_READONLY
            if (rc != 0)
            {
                if (db != IntPtr.Zero) try { _close(db); } catch { }
                throw new Exception(Lang.S("无法打开 Rekordbox 数据库 (", "Cannot open Rekordbox database (") + rc + ")");
            }
            try
            {
                byte[] key = Encoding.UTF8.GetBytes(RekordboxEnvironment.SqlcipherKey);
                rc = _key(db, key, key.Length);
                if (rc != 0) throw new Exception(Lang.S("Rekordbox 数据库解密失败 (", "Rekordbox database key failed (") + rc + ")");
                try { _busy(db, 800); } catch { }
                IntPtr st;
                byte[] sqlBytes = Encoding.UTF8.GetBytes(sql + "\0");
                rc = _prepare(db, sqlBytes, -1, out st, IntPtr.Zero);
                if (rc != 0) throw new Exception(Lang.S("查询 Rekordbox 失败 (", "Rekordbox query failed (") + rc + ")");
                try
                {
                    int cols = _columnCount(st);
                    while (_step(st) == 100) // SQLITE_ROW
                    {
                        string[] row = new string[cols];
                        for (int i = 0; i < cols; i++)
                        {
                            IntPtr p = _columnText(st, i);
                            if (p == IntPtr.Zero) { row[i] = null; continue; }
                            int len = _columnBytes(st, i);
                            byte[] buf = new byte[len];
                            Marshal.Copy(p, buf, 0, len);
                            row[i] = Encoding.UTF8.GetString(buf);
                        }
                        rows.Add(row);
                    }
                }
                finally { _finalize(st); }
            }
            finally { _close(db); }
            return rows;
        }
    }

    public class RbDeckState
    {
        public int Index;
        public string Title = "";
        public string Artist = "";
        public string BpmText = "";
        public string KeyText = "";
        public string ElapsedText = "";
        public string ElapsedRaw = "";
        public double ElapsedSec;
        public bool HasTrack;
        public bool Playing;
        public long PlayOrder;
        public long LastChangeTick;
    }

    public class RbUiSnapshot
    {
        public List<RbDeckState> Decks = new List<RbDeckState>();
        public string Error = "";
        public bool Available;
    }

    /// <summary>
    /// Reads the two deck headers from Rekordbox's JUCE accessibility tree.
    /// Rekordbox's database only records a track after it has played for 60s,
    /// so the accessibility tree is used for live "now playing" detection.
    /// </summary>
    public static class RekordboxNowPlaying
    {
        private class TextItem
        {
            public string Name;
            public double Left, Top, Right, Bottom;
        }

        private class ParsedDeck
        {
            public RbDeckState State = new RbDeckState();
            public double Left;
            public double Top;
        }

        private static readonly object Sync = new object();
        private static bool _started;
        private static RbUiSnapshot _snapshot = new RbUiSnapshot();
        private static List<RbDeckState> _lastDecks = new List<RbDeckState>();
        private static long _nextOrder;
        private static readonly Regex TimeRx = new Regex(@"^-?\d{1,3}:\d{2}(?::\d{2})?$");
        private static readonly Regex BpmRx = new Regex(@"^\s*\d+(?:\.\d+)?\s*$");
        private static readonly Regex KeyRx = new Regex(@"^[A-G](?:#|b)?m?$");

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);

        public static void EnsureStarted()
        {
            lock (Sync)
            {
                if (_started) return;
                _started = true;
                Thread t = new Thread(Loop);
                t.IsBackground = true;
                t.Name = "HOW2DJ-RekordboxUIA";
                try { t.SetApartmentState(ApartmentState.STA); } catch { }
                t.Start();
            }
        }

        public static RbUiSnapshot GetSnapshot()
        {
            lock (Sync)
            {
                RbUiSnapshot src = _snapshot;
                RbUiSnapshot dst = new RbUiSnapshot();
                dst.Error = src.Error;
                dst.Available = src.Available;
                foreach (RbDeckState d in src.Decks)
                {
                    RbDeckState c = new RbDeckState();
                    c.Index = d.Index;
                    c.Title = d.Title;
                    c.Artist = d.Artist;
                    c.BpmText = d.BpmText;
                    c.KeyText = d.KeyText;
                    c.ElapsedText = d.ElapsedText;
                    c.ElapsedRaw = d.ElapsedRaw;
                    c.ElapsedSec = d.ElapsedSec;
                    c.HasTrack = d.HasTrack;
                    c.Playing = d.Playing;
                    c.PlayOrder = d.PlayOrder;
                    c.LastChangeTick = d.LastChangeTick;
                    dst.Decks.Add(c);
                }
                return dst;
            }
        }

        private static void Loop()
        {
            while (true)
            {
                try
                {
                    PollOnce();
                    Thread.Sleep(140);
                }
                catch (Exception ex)
                {
                    lock (Sync)
                    {
                        RbUiSnapshot s = new RbUiSnapshot();
                        s.Error = ex.Message;
                        s.Available = false;
                        _snapshot = s;
                    }
                    try { Thread.Sleep(1000); } catch { }
                }
            }
        }

        private static void PollOnce()
        {
            IntPtr hwnd = FindRekordboxWindow();
            if (hwnd == IntPtr.Zero)
            {
                lock (Sync)
                {
                    _lastDecks = new List<RbDeckState>();
                    _snapshot = new RbUiSnapshot();
                }
                return;
            }

            AutomationElement root;
            try { root = AutomationElement.FromHandle(hwnd); }
            catch { return; }
            if (root == null) return;

            var rootRect = root.Current.BoundingRectangle;

            Condition wanted = new OrCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
            AutomationElementCollection elements = root.FindAll(TreeScope.Descendants, wanted);
            List<AutomationElement> texts = new List<AutomationElement>();
            List<AutomationElement> buttons = new List<AutomationElement>();
            for (int i = 0; i < elements.Count; i++)
            {
                try
                {
                    ControlType ct = elements[i].Current.ControlType;
                    if (ct == ControlType.Text) texts.Add(elements[i]);
                    else if (ct == ControlType.Button) buttons.Add(elements[i]);
                }
                catch { }
            }
            List<AutomationElement> syncs = new List<AutomationElement>();
            for (int i = 0; i < buttons.Count; i++)
            {
                try
                {
                    string n = (buttons[i].Current.Name ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
                    StringBuilder compact = new StringBuilder();
                    bool lastSpace = false;
                    for (int k = 0; k < n.Length; k++)
                    {
                        char c = n[k];
                        if (char.IsWhiteSpace(c))
                        {
                            if (!lastSpace) compact.Append(' ');
                            lastSpace = true;
                        }
                        else
                        {
                            compact.Append(c);
                            lastSpace = false;
                        }
                    }
                    if (string.Equals(compact.ToString(), "BEAT SYNC", StringComparison.OrdinalIgnoreCase)) syncs.Add(buttons[i]);
                }
                catch { }
            }
            if (syncs.Count == 0)
            {
                lock (Sync)
                {
                    RbUiSnapshot s = new RbUiSnapshot();
                    s.Error = Lang.S("没有找到 Rekordbox 的 Deck 控件", "No Rekordbox deck controls found");
                    s.Available = false;
                    _snapshot = s;
                }
                return;
            }

            List<TextItem> items = new List<TextItem>();
            for (int i = 0; i < texts.Count; i++)
            {
                try
                {
                    var r = texts[i].Current.BoundingRectangle;
                    if (r.IsEmpty) continue;
                    TextItem ti = new TextItem();
                    ti.Name = (texts[i].Current.Name ?? "").Trim();
                    ti.Left = r.Left; ti.Top = r.Top; ti.Right = r.Right; ti.Bottom = r.Bottom;
                    if (ti.Name.Length > 0) items.Add(ti);
                }
                catch { }
            }

            List<ParsedDeck> parsed = new List<ParsedDeck>();
            HashSet<string> seenDecks = new HashSet<string>();
            // Export mode stacks two full-width decks; Performance mode puts
            // them side by side.  The BEAT SYNC buttons reveal the layout.
            bool sideBySide = false;
            if (syncs.Count >= 2)
            {
                try
                {
                    double minX = double.MaxValue, maxX = double.MinValue;
                    double minY = double.MaxValue, maxY = double.MinValue;
                    for (int i = 0; i < syncs.Count; i++)
                    {
                        var r0 = syncs[i].Current.BoundingRectangle;
                        if (r0.IsEmpty) continue;
                        if (r0.Left < minX) minX = r0.Left;
                        if (r0.Left > maxX) maxX = r0.Left;
                        if (r0.Top < minY) minY = r0.Top;
                        if (r0.Top > maxY) maxY = r0.Top;
                    }
                    sideBySide = (maxX - minX) > 200 && (maxY - minY) < 80;
                }
                catch { }
            }
            for (int i = 0; i < syncs.Count; i++)
            {
                try
                {
                    var br = syncs[i].Current.BoundingRectangle;
                    if (br.IsEmpty) continue;
                    double regionLeft = rootRect.Left;
                    double regionRight = rootRect.Right;
                    if (sideBySide)
                    {
                        int rank = 0;
                        for (int j = 0; j < syncs.Count; j++)
                        {
                            try
                            {
                                var rj = syncs[j].Current.BoundingRectangle;
                                if (!rj.IsEmpty && rj.Left < br.Left - 0.5) rank++;
                            }
                            catch { }
                        }
                        regionLeft = rootRect.Left + rootRect.Width * rank / syncs.Count;
                        regionRight = rootRect.Left + rootRect.Width * (rank + 1) / syncs.Count;
                    }
                    // The deck header (title, artist, BPM/key and the two time
                    // readouts) sits in the band around its BEAT SYNC button.
                    // This also works when Rekordbox merges both decks into one
                    // accessibility container.
                    double bandTop = br.Top - 12;
                    double bandBottom = br.Top + 48;
                    List<TextItem> band = new List<TextItem>();
                    for (int k = 0; k < items.Count; k++)
                    {
                        TextItem t = items[k];
                        if (t.Top >= bandTop && t.Bottom <= bandBottom &&
                            t.Left >= regionLeft - 1 && t.Right <= regionRight + 1)
                            band.Add(t);
                    }
                    string key = string.Format(CultureInfo.InvariantCulture, "{0:0}:{1:0}", br.Left, br.Top);
                    if (seenDecks.Contains(key)) continue;
                    seenDecks.Add(key);
                    ParsedDeck pd = ParseDeck(band, regionLeft, br.Top, regionRight - regionLeft, rootRect.Height);
                    if (pd != null) parsed.Add(pd);
                }
                catch { }
            }

            if (parsed.Count == 0)
            {
                lock (Sync)
                {
                    RbUiSnapshot s = new RbUiSnapshot();
                    s.Error = Lang.S("没有解析到 Rekordbox 的 Deck 信息", "No Rekordbox deck data parsed");
                    s.Available = false;
                    _snapshot = s;
                }
                return;
            }

            parsed.Sort(delegate(ParsedDeck a, ParsedDeck b)
            {
                int c = a.Top.CompareTo(b.Top);
                if (c != 0) return c;
                return a.Left.CompareTo(b.Left);
            });

            long now = Environment.TickCount;
            List<RbDeckState> current = new List<RbDeckState>();
            for (int i = 0; i < parsed.Count; i++)
            {
                RbDeckState d = parsed[i].State;
                d.Index = i;
                RbDeckState prev = null;
                if (i < _lastDecks.Count) prev = _lastDecks[i];

                bool sameTrack = prev != null && prev.HasTrack && d.HasTrack &&
                    string.Equals(prev.Title, d.Title, StringComparison.Ordinal) &&
                    string.Equals(prev.Artist, d.Artist, StringComparison.Ordinal);

                bool changed = sameTrack && !string.Equals(prev.ElapsedRaw, d.ElapsedRaw, StringComparison.Ordinal);
                bool playing = false;
                long order = 0;
                if (sameTrack)
                {
                    if (changed)
                    {
                        playing = true;
                        order = prev.PlayOrder;
                    }
                    else if (prev.Playing && (now - prev.LastChangeTick) < 1200)
                    {
                        playing = true;
                        order = prev.PlayOrder;
                    }
                }
                if (playing)
                {
                    bool newPlay = (prev == null) || !prev.Playing || !sameTrack ||
                        (d.ElapsedSec + 1.0 < prev.ElapsedSec);
                    if (newPlay || order == 0)
                    {
                        order = ++_nextOrder;
                        d.PlayOrder = order;
                    }
                }
                else if (sameTrack && prev != null)
                {
                    order = prev.PlayOrder;
                }
                d.PlayOrder = order;
                d.Playing = playing;
                if (d.Playing && changed) d.LastChangeTick = now;
                else if (d.Playing && prev != null && prev.Playing) d.LastChangeTick = prev.LastChangeTick;
                current.Add(d);
            }

            lock (Sync)
            {
                _lastDecks = current;
                RbUiSnapshot s = new RbUiSnapshot();
                s.Available = true;
                s.Error = "";
                s.Decks = current;
                _snapshot = s;
            }
        }

        private static ParsedDeck ParseDeck(List<TextItem> items, double left, double top, double width, double height)
        {
            double mid = left + width * 0.5;
            TextItem title = null;
            TextItem artist = null;
            TextItem bpm = null;
            TextItem key = null;
            TextItem elapsed = null;
            TextItem remaining = null;
            for (int i = 0; i < items.Count; i++)
            {
                TextItem t = items[i];
                if (TimeRx.IsMatch(t.Name)) continue;
                if (t.Left >= left + 24)
                {
                    if (title == null || t.Top < title.Top - 0.5 || (Math.Abs(t.Top - title.Top) <= 0.5 && t.Left < title.Left))
                        title = t;
                }
            }
            if (title == null) return null;
            for (int i = 0; i < items.Count; i++)
            {
                TextItem t = items[i];
                if (TimeRx.IsMatch(t.Name)) continue;
                if (t.Left >= left + 24 && t.Left < mid && t.Top > title.Top + 5 && t.Bottom > title.Bottom)
                {
                    if (artist == null || t.Top < artist.Top - 0.5 || (Math.Abs(t.Top - artist.Top) <= 0.5 && t.Left < artist.Left)) artist = t;
                }
            }
            double beatTop = artist != null ? artist.Top : title.Top + 20;
            for (int i = 0; i < items.Count; i++)
            {
                TextItem t = items[i];
                if (TimeRx.IsMatch(t.Name))
                {
                    if (t.Name.StartsWith("-"))
                    {
                        if (remaining == null || t.Left < remaining.Left) remaining = t;
                    }
                    else
                    {
                        if (elapsed == null || t.Left < elapsed.Left) elapsed = t;
                    }
                }
                else if (t.Top > title.Top + 5)
                {
                    if (t.Left >= left + 24 && BpmRx.IsMatch(t.Name))
                    {
                        if (bpm == null || Math.Abs(t.Top - beatTop) < Math.Abs(bpm.Top - beatTop)) bpm = t;
                    }
                    else if (t.Left >= left + 24 && KeyRx.IsMatch(t.Name))
                    {
                        if (key == null || Math.Abs(t.Top - beatTop) < Math.Abs(key.Top - beatTop)) key = t;
                    }
                }
            }
            if (elapsed == null && remaining == null) return null;

            ParsedDeck pd = new ParsedDeck();
            pd.Left = left;
            pd.Top = top;
            RbDeckState d = pd.State;
            d.Title = title.Name;
            d.Artist = artist != null ? artist.Name : "";
            d.BpmText = bpm != null ? bpm.Name.Trim() : "";
            d.KeyText = key != null ? key.Name.Trim() : "";
            d.HasTrack = d.Title.Length > 0 && d.Title != "-";
            if (elapsed != null)
            {
                d.ElapsedText = elapsed.Name;
                d.ElapsedSec = ParseTime(elapsed.Name);
                d.ElapsedRaw = elapsed.Name;
                for (int i = 0; i < items.Count; i++)
                {
                    TextItem t = items[i];
                    if (t.Name.Length == 2 && t.Name[0] == '.' &&
                        t.Left > elapsed.Left && t.Left < elapsed.Left + 40 &&
                        Math.Abs(t.Top - elapsed.Top) < 6)
                    {
                        d.ElapsedRaw += t.Name;
                        break;
                    }
                }
            }
            if (!d.HasTrack) return null;
            return pd;
        }

        private static double ParseTime(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            string t = s.Trim();
            bool neg = t.StartsWith("-");
            if (neg) t = t.Substring(1);
            string[] p = t.Split(':');
            double v = 0;
            try
            {
                if (p.Length == 2) v = double.Parse(p[0], CultureInfo.InvariantCulture) * 60 + double.Parse(p[1], CultureInfo.InvariantCulture);
                else if (p.Length == 3) v = double.Parse(p[0], CultureInfo.InvariantCulture) * 3600 + double.Parse(p[1], CultureInfo.InvariantCulture) * 60 + double.Parse(p[2], CultureInfo.InvariantCulture);
            }
            catch { }
            return neg ? -v : v;
        }

        private static IntPtr FindRekordboxWindow()
        {
            try
            {
                IntPtr h = FindWindow(null, "rekordbox");
                if (h != IntPtr.Zero) return h;
            }
            catch { }
            try
            {
                foreach (Process p in Process.GetProcessesByName("rekordbox"))
                {
                    if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle;
                }
            }
            catch { }
            return IntPtr.Zero;
        }
    }
}
