using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace SeratoBuddy
{
    /// <summary>Tiny two-language string helper (Chinese default, English optional).</summary>
    public static class Lang
    {
        public static bool En = false;

        public static string S(string zh, string en)
        {
            return En ? en : zh;
        }

        public static string StyleName(string style)
        {
            if (!En) return style;
            if (style == Styles.Electronic) return "Electronic/Dance";
            if (style == Styles.Band) return "Rock/Band";
            if (style == Styles.Indie) return "Indie/Folk";
            if (style == Styles.Other) return "Other";
            return style;
        }
    }

    public class Track
    {
        public long Id;
        public string Name = "";
        public string Artist = "";
        public string Album = "";
        public string Key = "";
        public string Camelot = "";
        public double Bpm;
        public long LengthMs;
        public int PlayCount;
        public long TimeAdded;
        public string PortableId = "";
        public string Genre = "";
        public string FilePath = "";
        public string Style = "";
        public string Isrc = "";
        public string CloudKey = "";
    }

    public class Rec
    {
        public Track Track;
        public string Sub = "";
        public string Right = "";
        public double Score;
        public double KeyScore;
        public double BpmScore;
        public int HistoryCount;
    }

    public class Occurrence
    {
        public long SessionId;
        public long TrackId;
        public long PrevId;
        public long NextId;
        public long TimeUnix;
    }

    public class LocalPlay
    {
        public long TrackId;
        public long Time;
        public int Session;
    }

    public class SetItem
    {
        public string TrackKey = "";
        public long LocalTrackId;
        public string Title = "";
        public string Artist = "";
        public string Album = "";
        public double Bpm;
        public string Key = "";
        public double LengthSeconds;
        public double PlaySeconds = 180;
    }

    public class MixSet
    {
        public string LocalId = "";
        public string CloudId = "";
        public string Title = "";
        public string Description = "";
        public string Style = "";
        public string Author = "";
        public bool IsPublic;
        public long UpdatedAt;
        public string PublishedAt = "";
        public List<SetItem> Items = new List<SetItem>();
    }

    public class HistoryStore
    {
        public Dictionary<string, int> Transitions = new Dictionary<string, int>();
        public List<Occurrence> Occurrences = new List<Occurrence>();
        public Dictionary<long, List<Occurrence>> ByTrack = new Dictionary<long, List<Occurrence>>();
    }

    public class Snapshot
    {
        public bool HasData;
        public string Error = "";
        public bool Playing;
        public Track Current;
        public long CurrentEntry;
        public long CurrentAsset;
        public int PlayingDecks;
        public HashSet<long> SessionPlayed = new HashSet<long>();
    }

    public static class Sqlite
    {
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_open_v2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int nByte, out IntPtr stmt, IntPtr tail);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_step(IntPtr stmt);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_bytes(IntPtr stmt, int col);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_count(IntPtr stmt);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_close(IntPtr db);

        private const int SQLITE_OK = 0;
        private const int SQLITE_ROW = 100;
        private const int SQLITE_OPEN_READONLY = 1;
        private const int SQLITE_OPEN_URI = 0x40;

        public static List<string[]> Query(string path, string sql)
        {
            // Serato 曲库使用 WAL 日志。Serato 没运行时 -wal / -shm 通常不存在，
            // 普通只读连接在部分环境下会以 SQLITE_CANTOPEN (14) 打开失败。
            // 没有活动日志时用 immutable=1 只读主库；有日志时正常只读，失败再回退。
            bool immutable = !(File.Exists(path + "-wal") && File.Exists(path + "-shm"));
            int lastRc = 0;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                string target = path;
                int flags = SQLITE_OPEN_READONLY;
                if (immutable)
                {
                    try
                    {
                        target = new Uri(Path.GetFullPath(path)).AbsoluteUri + "?mode=ro&immutable=1";
                        flags |= SQLITE_OPEN_URI;
                    }
                    catch { immutable = false; target = path; flags = SQLITE_OPEN_READONLY; }
                }

                IntPtr db;
                int rc = sqlite3_open_v2(Encoding.UTF8.GetBytes(target + "\0"), out db, flags, IntPtr.Zero);
                if (rc == SQLITE_OK)
                {
                    try
                    {
                        List<string[]> rows = new List<string[]>();
                        IntPtr st;
                        rc = sqlite3_prepare_v2(db, Encoding.UTF8.GetBytes(sql + "\0"), -1, out st, IntPtr.Zero);
                        if (rc == SQLITE_OK)
                        {
                            try
                            {
                                int cols = sqlite3_column_count(st);
                                while (sqlite3_step(st) == SQLITE_ROW)
                                {
                                    string[] row = new string[cols];
                                    for (int i = 0; i < cols; i++)
                                    {
                                        IntPtr p = sqlite3_column_text(st, i);
                                        if (p == IntPtr.Zero) { row[i] = null; continue; }
                                        int len = sqlite3_column_bytes(st, i);
                                        byte[] buf = new byte[len];
                                        Marshal.Copy(p, buf, 0, len);
                                        row[i] = Encoding.UTF8.GetString(buf);
                                    }
                                    rows.Add(row);
                                }
                            }
                            finally { sqlite3_finalize(st); }
                            return rows;
                        }
                    }
                    finally { sqlite3_close(db); }
                }
                lastRc = rc;
                immutable = !immutable;
            }
            throw new Exception(Lang.S("查询失败 (", "Query failed (") + lastRc + ")");
        }
    }

    public static class Harmony
    {
        private static readonly Dictionary<string, string> Map = BuildMap();

        private static Dictionary<string, string> BuildMap()
        {
            Dictionary<string, string> m = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] keys = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
            string[] major = { "8B", "3B", "10B", "5B", "12B", "7B", "2B", "9B", "4B", "11B", "6B", "1B" };
            string[] minor = { "5A", "12A", "7A", "2A", "9A", "4A", "11A", "6A", "1A", "8A", "3A", "10A" };
            for (int i = 0; i < keys.Length; i++)
            {
                m["M:" + keys[i]] = major[i];
                m["m:" + keys[i]] = minor[i];
            }
            return m;
        }

        public static string ToCamelot(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string k = key.Trim();
            if (Regex.IsMatch(k, @"^\d{1,2}[ABab]$")) return k.ToUpperInvariant();
            bool minor = false;
            if (k.EndsWith("m", StringComparison.OrdinalIgnoreCase)) { minor = true; k = k.Substring(0, k.Length - 1); }
            if (k.Length == 0) return "";
            k = k.Replace("Db", "C#").Replace("Eb", "D#").Replace("Gb", "F#").Replace("Ab", "G#").Replace("Bb", "A#");
            k = k.Replace("Cb", "B").Replace("Fb", "E").Replace("E#", "F").Replace("B#", "C");
            k = k.Replace("♯", "#").Replace("♭", "b");
            k = char.ToUpperInvariant(k[0]) + k.Substring(1).ToLowerInvariant();
            string cam;
            if (Map.TryGetValue((minor ? "m:" : "M:") + k, out cam)) return cam;
            return "";
        }

        public static bool TryParse(string cam, out int num, out char letter)
        {
            num = 0; letter = 'A';
            if (string.IsNullOrEmpty(cam)) return false;
            cam = cam.Trim().ToUpperInvariant();
            if (cam.Length < 2) return false;
            letter = cam[cam.Length - 1];
            if (letter != 'A' && letter != 'B') return false;
            if (!int.TryParse(cam.Substring(0, cam.Length - 1), out num)) return false;
            return num >= 1 && num <= 12;
        }

        /// <summary>0..1 harmonic compatibility; 0 when unknown.</summary>
        public static double KeyScore(string a, string b)
        {
            int na, nb; char la, lb;
            if (!TryParse(a, out na, out la) || !TryParse(b, out nb, out lb)) return 0;
            if (na == nb && la == lb) return 1.0;
            if (na == nb) return 0.9;
            int d = Math.Abs(na - nb);
            if (d > 6) d = 12 - d;
            if (la == lb)
            {
                if (d == 1) return 0.8;
                if (d == 2) return 0.6;
                if (d == 3) return 0.4;
            }
            return 0.15;
        }

        /// <summary>0..1 tempo compatibility, including half/double time.</summary>
        public static double BpmScore(double a, double b)
        {
            if (a <= 0 || b <= 0) return 0;
            double r1 = Math.Abs(b - a) / a;
            double r2 = Math.Abs(b - 2 * a) / (2 * a);
            double r3 = Math.Abs(b - a / 2) / (a / 2);
            double r = Math.Min(r1, Math.Min(r2, r3));
            double score;
            if (r <= 0.012) score = 1.0;
            else if (r <= 0.025) score = 0.92;
            else if (r <= 0.045) score = 0.78;
            else if (r <= 0.07) score = 0.58;
            else if (r <= 0.10) score = 0.38;
            else score = Math.Max(0.05, 1 - r * 3);
            // Half/double-time candidates stay usable, but same-range tempos
            // (within ~7%) rank above them so close BPMs come first.
            if (BpmRelation(a, b) != 0) score *= 0.55;
            return score;
        }

        /// <summary>How b relates to a: 0 = same range, -1 = b is half of a, +1 = b is double a.</summary>
        public static int BpmRelation(double a, double b)
        {
            if (a <= 0 || b <= 0) return 0;
            double r1 = Math.Abs(b - a) / a;
            double r2 = Math.Abs(b - 2 * a) / (2 * a);
            double r3 = Math.Abs(b - a / 2) / (a / 2);
            if (r1 <= r2 && r1 <= r3) return 0;
            return r3 < r2 ? -1 : 1;
        }
    }

    public class BuddyData
    {
        public string DbPath;
        public string StatePath;
        public string SeratoDbPath;
        public string RekordboxDbPath;
        public string SourceMode = "auto";
        public string Source = "serato";
        public string LastError = "";
        public List<Track> Library = new List<Track>();
        public Dictionary<long, Track> ById = new Dictionary<long, Track>();
        public HistoryStore SeratoHistory = new HistoryStore();
        public HistoryStore RekordboxHistory = new HistoryStore();
        public Dictionary<string, List<double>> Mix = new Dictionary<string, List<double>>();
        public Dictionary<string, long> Obs = new Dictionary<string, long>();
        public Dictionary<string, long> LastTarget = new Dictionary<string, long>();
        public Dictionary<string, double> LastSec = new Dictionary<string, double>();
        public Dictionary<string, int> RbMixCount = new Dictionary<string, int>();
        public Dictionary<string, long> RbMixTime = new Dictionary<string, long>();
        public List<LocalPlay> RbPlays = new List<LocalPlay>();
        public int RbNextSession = 1;
        public Dictionary<long, long> EntryAsset = new Dictionary<long, long>();
        public List<MixSet> Sets = new List<MixSet>();
        public string ActiveSetId = "";
        public long ActiveSetStartUnix;
        public string CloudAccessTokenEnc = "";
        public string CloudRefreshTokenEnc = "";
        public long CloudExpiresAt;
        public string CloudUserId = "";
        public string CloudEmail = "";
        public string CloudDisplayName = "";
        public long CloudConfigUpdatedAt;
        public long CloudLastSyncUnix;
        public bool TopMost = true;
        public bool LightTheme = false;
        public string Language = "zh";
        public string DefaultDbPath = "";
        public int PosX = -1;
        public int PosY = -1;
        public int WinW = 0;
        public int WinH = 0;
        public int DataVersion = 0;
        public Dictionary<string, string> StyleOverride = new Dictionary<string, string>();
        private Dictionary<long, string> _locationRoots = new Dictionary<long, string>();

        private HashSet<long> _prevPlaying = new HashSet<long>();
        private long _prevPrimaryEntry;
        private long _prevPrimaryAsset;
        private Dictionary<string, Track> _byTitleArtist = new Dictionary<string, Track>();
        private Dictionary<string, Track> _byTitleOnly = new Dictionary<string, Track>();
        private Dictionary<string, Track> _byCloudKey = new Dictionary<string, Track>();
        private HashSet<long> _rbSessionPlayed = new HashSet<long>();
        private long _rbLastHistoryTrackId;
        private Track _rbLastTrack;
        private long _rbLastEntry;
        private long _rbLastPlayOrderSeen;
        private double _rbLastPrimaryElapsed;
        private long _lastLibLoad;
        private int _libTick;
        private long _dbStamp;
        private int _seratoSilentTicks;
        public string DefaultStatePath = "";

        public bool IsRekordbox
        {
            get { return Source == "rekordbox"; }
        }

        public HistoryStore History
        {
            get { return IsRekordbox ? RekordboxHistory : SeratoHistory; }
        }

        public Dictionary<string, int> HistoryTrans
        {
            get { return History.Transitions; }
        }

        public List<Occurrence> Occurrences
        {
            get { return History.Occurrences; }
        }

        public Dictionary<long, List<Occurrence>> OccByTrack
        {
            get { return History.ByTrack; }
        }

        public string SourceName
        {
            get { return IsRekordbox ? "Rekordbox" : "Serato"; }
        }

        private static bool CanWriteDir(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, "w.tmp");
                File.WriteAllText(probe, "x");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        // fixed bootstrap directory that also holds location.txt (pointer to a custom data directory)
        public static string DefaultDataDir()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dir = Path.Combine(local, "SeratoBuddy");
            if (CanWriteDir(dir)) return dir;
            try
            {
                string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                string fallback = Path.Combine(Path.GetDirectoryName(exe), "SeratoBuddyData");
                if (CanWriteDir(fallback)) return fallback;
            }
            catch { }
            return dir;
        }

        public static string ResolveDataDir()
        {
            string def = DefaultDataDir();
            try
            {
                string ptr = Path.Combine(def, "location.txt");
                if (File.Exists(ptr))
                {
                    string custom = File.ReadAllText(ptr).Trim();
                    if (custom.Length > 0 && CanWriteDir(custom)) return custom;
                }
            }
            catch { }
            return def;
        }

        private static long FileStamp(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists) return -1;
                return fi.Length * 31L + fi.LastWriteTimeUtc.Ticks;
            }
            catch { return -1; }
        }

        private long ComputeDbStamp()
        {
            long stamp = FileStamp(DbPath);
            // Rekordbox keeps recent changes in master.db-wal until a checkpoint.
            long wal = FileStamp(DbPath + "-wal");
            if (wal != -1) stamp = stamp * 31L + wal;
            return stamp;
        }

        public static string SeratoDefaultDbPath()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(local, "Serato", "Library", "master.sqlite");
        }

        public BuddyData()
        {
            SeratoDbPath = SeratoDefaultDbPath();
            RekordboxDbPath = RekordboxEnvironment.DefaultDbPath();
            DbPath = SeratoDbPath;
            DefaultDbPath = SeratoDbPath;
            DefaultStatePath = Path.Combine(DefaultDataDir(), "state.json");
            StatePath = Path.Combine(ResolveDataDir(), "state.json");
        }

        public void Load()
        {
            LoadState();
            string target = (SourceMode == "serato" || SourceMode == "rekordbox") ? SourceMode : ResolveAutoSource(true);
            ApplySourceFields(target);
            LoadLibrary();
            LoadHistoryTransitions();
            LoadOccurrences();
            _dbStamp = ComputeDbStamp();
            if (IsRekordbox) RekordboxNowPlaying.EnsureStarted();
        }

        private static bool IsSeratoRunning()
        {
            try
            {
                foreach (Process p in Process.GetProcesses())
                {
                    string n;
                    try { n = p.ProcessName.ToLowerInvariant(); } catch { continue; }
                    if (n.StartsWith("serato")) return true;
                }
            }
            catch { }
            return false;
        }

        private static bool IsRekordboxRunning()
        {
            try
            {
                if (Process.GetProcessesByName("rekordbox").Length > 0) return true;
            }
            catch { }
            return RekordboxEnvironment.IsRunning();
        }

        private string ResolveAutoSource(bool keepCurrent)
        {
            bool rb = IsRekordboxRunning();
            bool serato = IsSeratoRunning();
            if (rb && !serato) return "rekordbox";
            if (serato && !rb) return "serato";
            if (keepCurrent && (Source == "serato" || Source == "rekordbox")) return Source;
            bool hasS = File.Exists(SeratoDbPath);
            bool hasR = File.Exists(RekordboxDbPath);
            if (hasR && !hasS) return "rekordbox";
            return "serato";
        }

        private void ApplySourceFields(string source)
        {
            Source = source == "rekordbox" ? "rekordbox" : "serato";
            if (IsRekordbox)
            {
                if (string.IsNullOrEmpty(RekordboxDbPath)) RekordboxDbPath = RekordboxEnvironment.DefaultDbPath();
                DbPath = RekordboxDbPath;
                DefaultDbPath = RekordboxEnvironment.DefaultDbPath();
            }
            else
            {
                if (string.IsNullOrEmpty(SeratoDbPath)) SeratoDbPath = SeratoDefaultDbPath();
                DbPath = SeratoDbPath;
                DefaultDbPath = SeratoDefaultDbPath();
            }
        }

        private void SwitchSource(string source)
        {
            if (source != "rekordbox" && source != "serato") return;
            if (source == Source) return;
            ApplySourceFields(source);
            _prevPlaying.Clear();
            _prevPrimaryEntry = 0;
            _prevPrimaryAsset = 0;
            _rbLastTrack = null;
            _rbLastEntry = 0;
            _rbLastPlayOrderSeen = 0;
            _rbLastPrimaryElapsed = 0;
            _rbLastHistoryTrackId = 0;
            _rbSessionPlayed.Clear();
            LoadLibrary();
            LoadHistoryTransitions();
            LoadOccurrences();
            _dbStamp = ComputeDbStamp();
            DataVersion++;
            if (IsRekordbox) RekordboxNowPlaying.EnsureStarted();
        }

        public void SetSourceMode(string mode)
        {
            if (mode != "auto" && mode != "serato" && mode != "rekordbox") mode = "auto";
            SourceMode = mode;
            if (mode == "auto") SwitchSource(ResolveAutoSource(true));
            else SwitchSource(mode);
            SaveState();
        }

        public void SetDbPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                path = IsRekordbox ? RekordboxEnvironment.DefaultDbPath() : SeratoDefaultDbPath();
            if (IsRekordbox) RekordboxDbPath = path; else SeratoDbPath = path;
            DbPath = path;
            DefaultDbPath = IsRekordbox ? RekordboxEnvironment.DefaultDbPath() : SeratoDefaultDbPath();
            LoadLibrary();
            LoadHistoryTransitions();
            LoadOccurrences();
            _dbStamp = ComputeDbStamp();
            DataVersion++;
            SaveState();
        }

        // Move the local history/settings file (state.json) to another folder.
        // A pointer file in the bootstrap folder remembers the custom location.
        public void SetDataDir(string dir)
        {
            try
            {
                string def = DefaultDataDir();
                if (string.IsNullOrEmpty(dir)) dir = def;
                dir = Path.GetFullPath(dir);
                Directory.CreateDirectory(dir);
                string target = Path.Combine(dir, "state.json");
                string current = Path.GetFullPath(StatePath);
                SaveState();
                if (!string.Equals(current, target, StringComparison.OrdinalIgnoreCase) && File.Exists(current))
                    File.Copy(current, target, true);
                string ptr = Path.Combine(def, "location.txt");
                if (string.Equals(dir, Path.GetFullPath(def), StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(ptr)) File.Delete(ptr);
                }
                else
                {
                    Directory.CreateDirectory(def);
                    File.WriteAllText(ptr, dir, Encoding.UTF8);
                }
                StatePath = target;
                if (File.Exists(target)) LoadState();
                SaveState();
            }
            catch { }
        }

        public void LoadLibrary()
        {
            List<Track> list = new List<Track>();
            Dictionary<long, Track> byId = new Dictionary<long, Track>();
            Dictionary<string, Track> byTitleArtist = new Dictionary<string, Track>();
            Dictionary<string, Track> byTitle = new Dictionary<string, Track>();
            Dictionary<string, Track> byCloudKey = new Dictionary<string, Track>();
            LastError = "";
            if (!IsRekordbox)
            {
                LoadLocationRoots();
                try
                {
                    List<string[]> rows = Sqlite.Query(DbPath,
                        "select cast(id as text), coalesce(name,''), coalesce(artist,''), coalesce(album,''), coalesce(key,''), " +
                        "cast(coalesce(bpm,0) as text), cast(coalesce(length_ms,0) as text), cast(coalesce(dj_play_count,0) as text), " +
                        "cast(coalesce(time_added,0) as text), coalesce(portable_id,''), coalesce(genre,''), cast(coalesce(location_id,0) as text) " +
                        "from asset where type='audio' and coalesce(is_missing,0)=0");
                    foreach (string[] r in rows)
                    {
                        Track t = new Track();
                        t.Id = ParseLong(r[0]);
                        t.Name = r[1] ?? "";
                        t.Artist = r[2] ?? "";
                        t.Album = r[3] ?? "";
                        t.Key = r[4] ?? "";
                        t.Bpm = ParseDouble(r[5]);
                        t.LengthMs = ParseLong(r[6]);
                        t.PlayCount = (int)ParseLong(r[7]);
                        t.TimeAdded = ParseLong(r[8]);
                        t.PortableId = r[9] ?? "";
                        t.Genre = r[10] ?? "";
                        long locId = ParseLong(r[11]);
                        t.Camelot = Harmony.ToCamelot(t.Key);
                        string root;
                        if (t.PortableId.Length > 0 && _locationRoots.TryGetValue(locId, out root))
                        {
                            string rel = t.PortableId.Replace('/', '\\');
                            if (rel.StartsWith("\\")) rel = rel.Substring(1);
                            t.FilePath = root + rel;
                        }
                        t.Style = Styles.Classify(t, StyleOverride);
                        if (t.Name.Length == 0 && t.PortableId.Length == 0) continue;
                        if (t.Name.Length == 0) t.Name = Path.GetFileNameWithoutExtension(t.PortableId);
                        t.Isrc = "";
                        t.CloudKey = CloudKeyFor(t);
                        list.Add(t);
                        byId[t.Id] = t;
                    }
                }
                catch (Exception ex) { LastError = ex.Message; }
            }
            else
            {
                try
                {
                    List<string[]> rows = RekordboxSqlite.Query(DbPath,
                        "select cast(c.ID as text), coalesce(c.Title,''), coalesce(ar.Name,''), coalesce(al.Name,''), " +
                        "coalesce(k.ScaleName,''), cast(coalesce(c.BPM,0) as text), cast(coalesce(c.Length,0) as text), " +
                        "cast(coalesce(c.DJPlayCount,0) as text), coalesce(c.DateCreated,''), coalesce(c.FolderPath,''), " +
                        "coalesce(c.FileNameL,''), coalesce(g.Name,''), coalesce(c.ISRC,'') " +
                        "from djmdContent c " +
                        "left join djmdArtist ar on ar.ID = c.ArtistID " +
                        "left join djmdAlbum al on al.ID = c.AlbumID " +
                        "left join djmdGenre g on g.ID = c.GenreID " +
                        "left join djmdKey k on k.ID = c.KeyID " +
                        "where coalesce(c.rb_local_deleted,0)=0 " +
                        "and coalesce(c.FileType,0)<>11 " +
                        "and coalesce(c.SamplerTrackInfo,0)=0");
                    foreach (string[] r in rows)
                    {
                        Track t = new Track();
                        t.Id = ParseLong(r[0]);
                        if (t.Id == 0) continue;
                        t.Name = r[1] ?? "";
                        t.Artist = r[2] ?? "";
                        t.Album = r[3] ?? "";
                        t.Key = r[4] ?? "";
                        t.Bpm = ParseDouble(r[5]) / 100.0;
                        t.LengthMs = ParseLong(r[6]) * 1000L;
                        t.PlayCount = (int)ParseLong(r[7]);
                        t.TimeAdded = ParseRekordboxDate(r[8]);
                        string folder = (r[9] ?? "").Replace('/', '\\');
                        string fileName = r[10] ?? "";
                        if (folder.Length > 0 && fileName.Length > 0)
                        {
                            if (folder.EndsWith(fileName, StringComparison.OrdinalIgnoreCase)) t.FilePath = folder;
                            else t.FilePath = Path.Combine(folder, fileName);
                        }
                        else if (folder.Length > 0) t.FilePath = folder;
                        else t.FilePath = fileName;
                        t.PortableId = fileName;
                        t.Genre = r[11] ?? "";
                        t.Isrc = (r[12] ?? "").Trim();
                        t.Camelot = Harmony.ToCamelot(t.Key);
                        t.Style = Styles.Classify(t, StyleOverride);
                        if (t.Name.Length == 0) t.Name = Path.GetFileNameWithoutExtension(t.FilePath);
                        if (t.Name.Length == 0) continue;
                        t.CloudKey = CloudKeyFor(t);
                        list.Add(t);
                        byId[t.Id] = t;
                    }
                    LoadRekordboxSessionPlayed();
                }
                catch (Exception ex) { LastError = ex.Message; }
            }
            foreach (Track t in list)
            {
                string nt = NormalizeText(t.Name);
                if (nt.Length == 0) continue;
                if (!byTitle.ContainsKey(nt)) byTitle[nt] = t;
                string na = NormalizeText(t.Artist);
                string k = nt + "\u0001" + na;
                if (!byTitleArtist.ContainsKey(k)) byTitleArtist[k] = t;
            }
            foreach (Track t in list)
            {
                if (!string.IsNullOrEmpty(t.CloudKey) && !byCloudKey.ContainsKey(t.CloudKey))
                    byCloudKey[t.CloudKey] = t;
            }
            Library = list;
            ById = byId;
            _byTitleArtist = byTitleArtist;
            _byTitleOnly = byTitle;
            _byCloudKey = byCloudKey;
            DataVersion++;
        }

        private static string NormalizeText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        public static string CloudKeyFor(string title, string artist)
        {
            string nt = NormalizeText(title);
            string na = NormalizeText(artist);
            if (nt.Length == 0 && na.Length == 0) return "";
            string raw = nt + "\u0001" + na;
            using (SHA1 sha = SHA1.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                StringBuilder sb = new StringBuilder(3 + hash.Length * 2);
                sb.Append("ht:");
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        public static string CloudKeyFor(Track t)
        {
            if (t == null) return "";
            return CloudKeyFor(t.Name, t.Artist);
        }

        private static long ParseRekordboxDate(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            DateTime dt;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt))
                return (long)(dt - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            return 0;
        }

        private void LoadLocationRoots()
        {
            Dictionary<long, string> roots = new Dictionary<long, string>();
            try
            {
                List<string[]> rows = Sqlite.Query(DbPath, "select cast(location_id as text), coalesce(database_uri,'') from connection");
                foreach (string[] r in rows)
                {
                    long lid = ParseLong(r[0]);
                    string uri = r[1] ?? "";
                    if (uri.Length >= 3 && uri[1] == ':')
                    {
                        roots[lid] = uri.Substring(0, 2) + "\\";
                    }
                }
            }
            catch { }
            _locationRoots = roots;
        }

        public void LoadHistoryTransitions()
        {
            Dictionary<string, int> trans = IsRekordbox ? BuildRekordboxTransitions() : BuildSeratoTransitions();
            History.Transitions = trans;
            DataVersion++;
        }

        private Dictionary<string, int> BuildRekordboxTransitions()
        {
            Dictionary<string, int> trans = new Dictionary<string, int>();
            try
            {
                List<string[]> rows = RekordboxSqlite.Query(DbPath,
                    "select cast(sh.HistoryID as text), cast(sh.ContentID as text), cast(coalesce(sh.TrackNo,0) as text) " +
                    "from djmdSongHistory sh left join djmdHistory h on h.ID = sh.HistoryID " +
                    "where coalesce(sh.rb_local_deleted,0)=0 and coalesce(h.rb_local_deleted,0)=0 " +
                    "order by cast(sh.HistoryID as integer) asc, cast(sh.TrackNo as integer) asc, cast(sh.ID as integer) asc");
                Dictionary<long, long> last = new Dictionary<long, long>();
                foreach (string[] r in rows)
                {
                    long sid = ParseLong(r[0]);
                    long aid = ParseLong(r[1]);
                    if (aid <= 0) continue;
                    long prev;
                    if (last.TryGetValue(sid, out prev) && prev > 0 && prev != aid)
                    {
                        string key = prev + ">" + aid;
                        int c;
                        trans.TryGetValue(key, out c);
                        trans[key] = c + 1;
                    }
                    last[sid] = aid;
                }
                // Rekordbox only writes HISTORY after ~60s and not at all in
                // EXPORT mode.  Keep locally observed transitions as a
                // fallback so 常接歌曲/前后曲 update immediately.
                foreach (KeyValuePair<string, int> kv in RbMixCount)
                {
                    int c;
                    trans.TryGetValue(kv.Key, out c);
                    if (kv.Value > c) trans[kv.Key] = kv.Value;
                }
            }
            catch { }
            return trans;
        }

        private Dictionary<string, int> BuildSeratoTransitions()
        {
            Dictionary<string, int> trans = new Dictionary<string, int>();
            try
            {
                List<string[]> rows = Sqlite.Query(DbPath,
                    "select cast(session_id as text), cast(coalesce(asset_id,0) as text), cast(coalesce(end_time,0) as text) " +
                    "from history_entry where played=1 and end_time>0 order by session_id asc, end_time asc, id asc");
                Dictionary<long, long> last = new Dictionary<long, long>();
                foreach (string[] r in rows)
                {
                    long sid = ParseLong(r[0]);
                    long aid = ParseLong(r[1]);
                    if (aid <= 0) continue;
                    long prev;
                    if (last.TryGetValue(sid, out prev) && prev > 0 && prev != aid)
                    {
                        string key = prev + ">" + aid;
                        int c;
                        trans.TryGetValue(key, out c);
                        trans[key] = c + 1;
                    }
                    last[sid] = aid;
                }
                // Serato only finalises a history row after the track ends; include local
                // observations so the just-mixed transition appears immediately.
                foreach (KeyValuePair<string, List<double>> kv in Mix)
                {
                    int local = kv.Value != null ? kv.Value.Count : 0;
                    int c;
                    trans.TryGetValue(kv.Key, out c);
                    if (local > c) trans[kv.Key] = local;
                }
            }
            catch { }
            return trans;
        }

        private void LoadRekordboxSessionPlayed()
        {
            HashSet<long> set = new HashSet<long>();
            try
            {
                List<string[]> sess = RekordboxSqlite.Query(DbPath,
                    "select cast(ID as text) from djmdHistory where coalesce(rb_local_deleted,0)=0 " +
                    "order by DateCreated desc, cast(ID as integer) desc limit 1");
                if (sess.Count > 0)
                {
                    long sid = ParseLong(sess[0][0]);
                    List<string[]> rows = RekordboxSqlite.Query(DbPath,
                        "select distinct cast(ContentID as text) from djmdSongHistory " +
                        "where HistoryID=" + sid.ToString(CultureInfo.InvariantCulture) +
                        " and coalesce(rb_local_deleted,0)=0");
                    foreach (string[] r in rows)
                    {
                        long id = ParseLong(r[0]);
                        if (id > 0) set.Add(id);
                    }
                    List<string[]> lastRows = RekordboxSqlite.Query(DbPath,
                        "select cast(ContentID as text) from djmdSongHistory " +
                        "where HistoryID=" + sid.ToString(CultureInfo.InvariantCulture) +
                        " and coalesce(rb_local_deleted,0)=0 " +
                        "order by cast(TrackNo as integer) desc, cast(ID as integer) desc limit 1");
                    if (lastRows.Count > 0) _rbLastHistoryTrackId = ParseLong(lastRows[0][0]);
                    else _rbLastHistoryTrackId = 0;
                }
                else _rbLastHistoryTrackId = 0;
            }
            catch { }
            _rbSessionPlayed = set;
        }

        public List<Occurrence> GetOccurrences(long trackId)
        {
            List<Occurrence> list;
            if (OccByTrack.TryGetValue(trackId, out list)) return list;
            return new List<Occurrence>();
        }

        public void LoadOccurrences()
        {
            List<Occurrence> all = new List<Occurrence>();
            Dictionary<long, List<Occurrence>> by = new Dictionary<long, List<Occurrence>>();
            try
            {
                if (IsRekordbox) ReadRekordboxOccurrences(all, by);
                else ReadSeratoOccurrences(all, by);
            }
            catch { }
            if (IsRekordbox) MergeRekordboxLocalOccurrences(all, by);
            all.Sort(delegate(Occurrence a, Occurrence b) { return a.TimeUnix.CompareTo(b.TimeUnix); });
            foreach (List<Occurrence> list in by.Values)
            {
                list.Sort(delegate(Occurrence a, Occurrence b) { return a.TimeUnix.CompareTo(b.TimeUnix); });
            }
            History.Occurrences = all;
            History.ByTrack = by;
            DataVersion++;
        }

        private void ReadRekordboxOccurrences(List<Occurrence> all, Dictionary<long, List<Occurrence>> by)
        {
            List<string[]> rows = RekordboxSqlite.Query(DbPath,
                "select cast(sh.HistoryID as text), cast(sh.ContentID as text), " +
                "coalesce(nullif(sh.created_at,''), h.DateCreated, '') " +
                "from djmdSongHistory sh left join djmdHistory h on h.ID = sh.HistoryID " +
                "where coalesce(sh.rb_local_deleted,0)=0 and coalesce(h.rb_local_deleted,0)=0 " +
                "order by cast(sh.HistoryID as integer) asc, cast(sh.TrackNo as integer) asc, cast(sh.ID as integer) asc");
            long curSid = long.MinValue;
            List<long[]> seq = new List<long[]>();
            foreach (string[] r in rows)
            {
                long sid = ParseLong(r[0]);
                if (sid != curSid)
                {
                    FlushOccurrences(curSid, seq, all, by);
                    curSid = sid;
                    seq = new List<long[]>();
                }
                long[] item = new long[3];
                item[0] = ParseLong(r[1]);
                item[1] = ParseRekordboxDate(r[2]);
                item[2] = 0;
                if (item[0] <= 0) continue;
                seq.Add(item);
            }
            FlushOccurrences(curSid, seq, all, by);
        }

        private void ReadSeratoOccurrences(List<Occurrence> all, Dictionary<long, List<Occurrence>> by)
        {
            List<string[]> rows = Sqlite.Query(DbPath,
                "select cast(session_id as text), cast(coalesce(asset_id,0) as text), " +
                "cast(coalesce(end_time,0) as text), cast(coalesce(start_time,0) as text) " +
                "from history_entry where played=1 and coalesce(asset_id,0)>0 " +
                "order by session_id asc, " +
                "case when coalesce(end_time,0)>0 then 0 else 1 end asc, " +
                "case when coalesce(end_time,0)>0 then end_time else start_time end asc, id asc");
            long curSid = long.MinValue;
            List<long[]> seq = new List<long[]>();
            foreach (string[] r in rows)
            {
                long sid = ParseLong(r[0]);
                if (sid != curSid)
                {
                    FlushOccurrences(curSid, seq, all, by);
                    curSid = sid;
                    seq = new List<long[]>();
                }
                long[] item = new long[3];
                item[0] = ParseLong(r[1]);
                item[1] = ParseLong(r[2]);
                item[2] = ParseLong(r[3]);
                if (item[0] <= 0) continue;
                seq.Add(item);
            }
            FlushOccurrences(curSid, seq, all, by);
        }

        private void MergeRekordboxLocalOccurrences(List<Occurrence> all, Dictionary<long, List<Occurrence>> by)
        {
            if (RbPlays.Count == 0) return;
            Dictionary<int, List<LocalPlay>> sessions = new Dictionary<int, List<LocalPlay>>();
            foreach (LocalPlay p in RbPlays)
            {
                if (p.TrackId <= 0) continue;
                List<LocalPlay> list;
                if (!sessions.TryGetValue(p.Session, out list)) { list = new List<LocalPlay>(); sessions[p.Session] = list; }
                list.Add(p);
            }
            HashSet<string> dbExact = new HashSet<string>();
            foreach (Occurrence o in all) dbExact.Add(o.TrackId + "|" + o.PrevId + "|" + o.NextId);
            foreach (List<LocalPlay> session in sessions.Values)
            {
                session.Sort(delegate(LocalPlay a, LocalPlay b) { return a.Time.CompareTo(b.Time); });
                for (int i = 0; i < session.Count; i++)
                {
                    long prev = i > 0 ? session[i - 1].TrackId : 0;
                    long next = i < session.Count - 1 ? session[i + 1].TrackId : 0;
                    if (prev == 0 && next == 0) continue;
                    long id = session[i].TrackId;
                    string signature = id + "|" + prev + "|" + next;
                    if (dbExact.Contains(signature)) continue;
                    Occurrence o2 = new Occurrence();
                    o2.SessionId = -session[i].Session;
                    o2.TrackId = id;
                    o2.PrevId = prev;
                    o2.NextId = next;
                    o2.TimeUnix = session[i].Time;
                    AddOccurrence(all, by, o2);
                }
            }
        }

        private static void AddOccurrence(List<Occurrence> all, Dictionary<long, List<Occurrence>> by, Occurrence o)
        {
            all.Add(o);
            List<Occurrence> list;
            if (!by.TryGetValue(o.TrackId, out list)) { list = new List<Occurrence>(); by[o.TrackId] = list; }
            list.Add(o);
        }

        private void FlushOccurrences(long sid, List<long[]> seq, List<Occurrence> all, Dictionary<long, List<Occurrence>> by)
        {
            if (seq == null || seq.Count == 0) return;
            for (int i = 0; i < seq.Count; i++)
            {
                long id = seq[i][0];
                long prev = i > 0 ? seq[i - 1][0] : 0;
                long next = i < seq.Count - 1 ? seq[i + 1][0] : 0;
                if (prev == 0 && next == 0) continue;
                Occurrence o = new Occurrence();
                o.SessionId = sid;
                o.TrackId = id;
                o.PrevId = prev;
                o.NextId = next;
                o.TimeUnix = seq[i][1] > 0 ? seq[i][1] : seq[i][2];
                all.Add(o);
                List<Occurrence> list;
                if (!by.TryGetValue(id, out list)) { list = new List<Occurrence>(); by[id] = list; }
                list.Add(o);
            }
        }

        public List<Track> Search(string q, int max)
        {
            List<Track> res = new List<Track>();
            if (string.IsNullOrEmpty(q)) return res;
            string s = q.Trim().ToLowerInvariant();
            if (s.Length == 0) return res;
            foreach (Track t in Library)
            {
                string n = (t.Name ?? "").ToLowerInvariant();
                string a = (t.Artist ?? "").ToLowerInvariant();
                string al = (t.Album ?? "").ToLowerInvariant();
                if (n.Contains(s) || a.Contains(s) || al.Contains(s))
                {
                    res.Add(t);
                    if (res.Count >= max) break;
                }
            }
            return res;
        }

        public Track FindByCloudKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            Track t;
            if (_byCloudKey.TryGetValue(key, out t)) return t;
            return null;
        }

        public double SuggestedPlaySeconds(Track t)
        {
            if (t == null) return 180;
            string id = t.Id.ToString(CultureInfo.InvariantCulture);
            double sec;
            if (LastSec.TryGetValue(id, out sec) && sec >= 20 && sec < 3600) return Math.Round(sec);
            double len = t.LengthMs / 1000.0;
            if (len <= 0) return 180;
            double guess = Math.Min(180, Math.Max(45, len * 0.5));
            return Math.Round(guess);
        }

        public string CloudAccessToken
        {
            get { return CloudSecrets.Unprotect(CloudAccessTokenEnc); }
        }

        public string CloudRefreshToken
        {
            get { return CloudSecrets.Unprotect(CloudRefreshTokenEnc); }
        }

        public bool IsCloudLoggedIn
        {
            get { return !string.IsNullOrEmpty(CloudRefreshTokenEnc) && !string.IsNullOrEmpty(CloudUserId); }
        }

        public void CloudStoreSession(CloudAuthResult r)
        {
            if (r == null || !r.Ok || string.IsNullOrEmpty(r.AccessToken)) return;
            CloudAccessTokenEnc = CloudSecrets.Protect(r.AccessToken);
            CloudRefreshTokenEnc = CloudSecrets.Protect(r.RefreshToken);
            CloudExpiresAt = r.ExpiresAtUnix;
            if (!string.IsNullOrEmpty(r.UserId)) CloudUserId = r.UserId;
            if (!string.IsNullOrEmpty(r.Email)) CloudEmail = r.Email;
            if (string.IsNullOrEmpty(CloudDisplayName) && CloudEmail.Length > 0)
            {
                int at = CloudEmail.IndexOf('@');
                CloudDisplayName = at > 0 ? CloudEmail.Substring(0, at) : CloudEmail;
            }
            SaveState();
        }

        public bool CloudEnsureToken(out string error)
        {
            error = "";
            if (!IsCloudLoggedIn)
            {
                error = Lang.S("请先登录云端账号", "Please sign in first");
                return false;
            }
            if (!string.IsNullOrEmpty(CloudAccessTokenEnc) && CloudExpiresAt > UnixNow() + 60) return true;
            string refresh = CloudRefreshToken;
            if (string.IsNullOrEmpty(refresh))
            {
                error = Lang.S("登录状态已失效，请重新登录", "Session expired — please sign in again");
                return false;
            }
            CloudAuthResult r = CloudClient.Refresh(refresh);
            if (!r.Ok)
            {
                error = r.Error;
                return false;
            }
            CloudStoreSession(r);
            return true;
        }

        public void CloudLogout(out string error)
        {
            error = "";
            string token = CloudAccessToken;
            if (!string.IsNullOrEmpty(token))
            {
                CloudClient c = new CloudClient(token);
                c.SignOut(out error);
            }
            CloudAccessTokenEnc = "";
            CloudRefreshTokenEnc = "";
            CloudExpiresAt = 0;
            CloudUserId = "";
            CloudEmail = "";
            SaveState();
        }

        public Dictionary<string, object> BuildCloudConfig()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["version"] = 1;
            d["light"] = LightTheme;
            d["lang"] = Language;
            d["topMost"] = TopMost;
            d["sourceMode"] = SourceMode;
            d["winW"] = WinW;
            d["winH"] = WinH;
            d["styles"] = new Dictionary<string, string>(StyleOverride);
            return d;
        }

        public void ApplyCloudConfig(Dictionary<string, object> cfg)
        {
            if (cfg == null) return;
            object v;
            if (cfg.TryGetValue("light", out v) && v is bool) LightTheme = (bool)v;
            if (cfg.TryGetValue("lang", out v) && v != null)
            {
                string lang = v.ToString();
                if (lang == "en" || lang == "zh") Language = lang;
            }
            if (cfg.TryGetValue("topMost", out v) && v is bool) TopMost = (bool)v;
            if (cfg.TryGetValue("winW", out v) && v != null) WinW = (int)Convert.ToInt64(v, CultureInfo.InvariantCulture);
            if (cfg.TryGetValue("winH", out v) && v != null) WinH = (int)Convert.ToInt64(v, CultureInfo.InvariantCulture);
            bool stylesChanged = false;
            if (cfg.TryGetValue("styles", out v) && v is Dictionary<string, object>)
            {
                StyleOverride.Clear();
                foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)v)
                    if (kv.Value != null) StyleOverride[kv.Key] = kv.Value.ToString();
                stylesChanged = true;
            }
            string newSourceMode = SourceMode;
            if (cfg.TryGetValue("sourceMode", out v) && v != null)
            {
                string sm = v.ToString();
                if (sm == "auto" || sm == "serato" || sm == "rekordbox") newSourceMode = sm;
            }
            bool sourceModeChanged = newSourceMode != SourceMode;
            if (sourceModeChanged) SetSourceMode(newSourceMode);
            else if (stylesChanged) LoadLibrary();
            SaveState();
        }

        public bool CloudUploadConfig(out string error)
        {
            error = "";
            if (!CloudEnsureToken(out error)) return false;
            CloudClient c = new CloudClient(CloudAccessToken);
            if (!c.PutSettings(CloudUserId, BuildCloudConfig(), out error)) return false;
            CloudConfigUpdatedAt = UnixNow();
            SaveState();
            return true;
        }

        public bool CloudDownloadConfig(out string error)
        {
            error = "";
            if (!CloudEnsureToken(out error)) return false;
            CloudClient c = new CloudClient(CloudAccessToken);
            CloudSettingsResult r = c.GetSettings(CloudUserId);
            if (!r.Ok) { error = r.Error; return false; }
            if (!r.Found)
            {
                error = Lang.S("云端还没有保存过配置", "No settings saved in the cloud yet");
                return false;
            }
            ApplyCloudConfig(r.Config);
            CloudConfigUpdatedAt = r.UpdatedAtUnix;
            SaveState();
            return true;
        }

        private static string IsoFromUnix(long unix)
        {
            if (unix <= 0) unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime.ToString("o", CultureInfo.InvariantCulture);
        }

        private static void PutCloudTrack(Dictionary<string, Dictionary<string, object>> tracks,
            string key, string title, string artist, string album, double bpm, string keyName, string isrc, double lengthMs, string source)
        {
            if (string.IsNullOrEmpty(key)) return;
            Dictionary<string, object> d;
            if (!tracks.TryGetValue(key, out d))
            {
                d = new Dictionary<string, object>();
                d["track_key"] = key;
                d["title"] = "";
                d["artist"] = "";
                d["album"] = "";
                d["bpm"] = 0.0;
                d["key"] = "";
                d["isrc"] = "";
                d["duration_ms"] = 0.0;
                d["source"] = "";
                tracks[key] = d;
            }
            if (!string.IsNullOrEmpty(title)) d["title"] = title;
            if (!string.IsNullOrEmpty(artist)) d["artist"] = artist;
            if (!string.IsNullOrEmpty(album)) d["album"] = album;
            if (bpm > 0) d["bpm"] = bpm;
            if (!string.IsNullOrEmpty(keyName)) d["key"] = keyName;
            if (!string.IsNullOrEmpty(isrc)) d["isrc"] = isrc;
            if (lengthMs > 0) d["duration_ms"] = lengthMs;
            if (!string.IsNullOrEmpty(source)) d["source"] = source;
        }

        private static Dictionary<string, object> MakeCloudEvent(string id, string source,
            string fromKey, string toKey, double seconds, long timeUnix, string sessionId)
        {
            Dictionary<string, object> e = new Dictionary<string, object>();
            e["client_event_id"] = id;
            e["track_key"] = fromKey;
            e["next_track_key"] = toKey;
            e["transition_seconds"] = Math.Round(seconds, 2);
            e["played_at"] = IsoFromUnix(timeUnix);
            e["session_id"] = sessionId ?? "";
            e["source"] = source ?? "";
            return e;
        }

        private int BuildSeratoCloudHistory(List<Dictionary<string, object>> events,
            Dictionary<string, Dictionary<string, object>> tracks)
        {
            if (!File.Exists(SeratoDbPath)) return 0;
            int added = 0;
            try
            {
                List<string[]> rows = Sqlite.Query(SeratoDbPath,
                    "select cast(id as text), cast(coalesce(session_id,0) as text), cast(coalesce(asset_id,0) as text), " +
                    "cast(coalesce(start_time,0) as text), cast(coalesce(end_time,0) as text), coalesce(name,''), " +
                    "coalesce(artist,''), coalesce(album,''), cast(coalesce(bpm,0) as text), coalesce(key,'') " +
                    "from history_entry where played=1 and coalesce(asset_id,0)>0 " +
                    "order by session_id asc, case when coalesce(start_time,0)>0 then start_time else end_time end asc, id asc");
                string curSid = null;
                string[] prev = null;
                foreach (string[] r in rows)
                {
                    string sid = r[1] ?? "";
                    if (sid != curSid)
                    {
                        curSid = sid;
                        prev = null;
                    }
                    if (prev != null)
                    {
                        long prevStart = ParseLong(prev[3]);
                        long curStart = ParseLong(r[3]);
                        if (curStart > 0)
                        {
                            double sec = curStart - prevStart;
                            if (sec <= 0)
                            {
                                long prevEnd = ParseLong(prev[4]);
                                if (prevEnd > prevStart) sec = prevEnd - prevStart;
                            }
                            if (sec > 0)
                            {
                                string fromKey = CloudKeyFor(prev[5], prev[6]);
                                string toKey = CloudKeyFor(r[5], r[6]);
                                if (fromKey.Length > 0 && toKey.Length > 0 && prev[2] != r[2])
                                {
                                    PutCloudTrack(tracks, fromKey, prev[5], prev[6], prev[7], ParseDouble(prev[8]), prev[9], "", 0, "serato");
                                    PutCloudTrack(tracks, toKey, r[5], r[6], r[7], ParseDouble(r[8]), r[9], "", 0, "serato");
                                    string id = "serato:" + sid + ":" + prev[0] + ":" + r[0];
                                    events.Add(MakeCloudEvent(id, "serato", fromKey, toKey, sec, curStart, "serato-" + sid));
                                    added++;
                                }
                            }
                        }
                    }
                    prev = r;
                }
            }
            catch { }
            return added;
        }

        private Dictionary<long, Track> LoadRekordboxMetaForIds(HashSet<long> ids)
        {
            Dictionary<long, Track> map = new Dictionary<long, Track>();
            if (ids == null || ids.Count == 0) return map;
            if (IsRekordbox)
            {
                foreach (long id in ids)
                {
                    Track t;
                    if (ById.TryGetValue(id, out t)) map[id] = t;
                }
            }
            if (File.Exists(RekordboxDbPath))
            {
                List<long> list = new List<long>();
                foreach (long id in ids) if (!map.ContainsKey(id)) list.Add(id);
                for (int start = 0; start < list.Count; start += 500)
                {
                    StringBuilder inList = new StringBuilder();
                    for (int i = start; i < list.Count && i < start + 500; i++)
                    {
                        if (inList.Length > 0) inList.Append(',');
                        inList.Append(list[i].ToString(CultureInfo.InvariantCulture));
                    }
                    try
                    {
                        List<string[]> rows = RekordboxSqlite.Query(RekordboxDbPath,
                            "select cast(c.ID as text), coalesce(c.Title,''), coalesce(ar.Name,''), coalesce(al.Name,''), " +
                            "cast(coalesce(c.BPM,0) as text), coalesce(k.ScaleName,''), coalesce(c.ISRC,'') " +
                            "from djmdContent c left join djmdArtist ar on ar.ID=c.ArtistID " +
                            "left join djmdAlbum al on al.ID=c.AlbumID left join djmdKey k on k.ID=c.KeyID " +
                            "where c.ID in (" + inList.ToString() + ")");
                        foreach (string[] r in rows)
                        {
                            Track t = new Track();
                            t.Id = ParseLong(r[0]);
                            t.Name = r[1] ?? "";
                            t.Artist = r[2] ?? "";
                            t.Album = r[3] ?? "";
                            t.Bpm = ParseDouble(r[4]) / 100.0;
                            t.Key = r[5] ?? "";
                            t.Isrc = (r[6] ?? "").Trim();
                            t.CloudKey = CloudKeyFor(t);
                            if (t.CloudKey.Length > 0) map[t.Id] = t;
                        }
                    }
                    catch { }
                }
            }
            return map;
        }

        private int BuildRekordboxCloudHistory(List<Dictionary<string, object>> events,
            Dictionary<string, Dictionary<string, object>> tracks)
        {
            if (RbPlays.Count < 2) return 0;
            HashSet<long> ids = new HashSet<long>();
            foreach (LocalPlay p in RbPlays) if (p.TrackId > 0) ids.Add(p.TrackId);
            Dictionary<long, Track> meta = LoadRekordboxMetaForIds(ids);
            Dictionary<int, List<LocalPlay>> sessions = new Dictionary<int, List<LocalPlay>>();
            foreach (LocalPlay p in RbPlays)
            {
                List<LocalPlay> list;
                if (!sessions.TryGetValue(p.Session, out list)) { list = new List<LocalPlay>(); sessions[p.Session] = list; }
                list.Add(p);
            }
            int added = 0;
            foreach (KeyValuePair<int, List<LocalPlay>> kv in sessions)
            {
                List<LocalPlay> seq = kv.Value;
                seq.Sort(delegate(LocalPlay a, LocalPlay b) { return a.Time.CompareTo(b.Time); });
                for (int i = 1; i < seq.Count; i++)
                {
                    LocalPlay from = seq[i - 1];
                    LocalPlay to = seq[i];
                    if (from.TrackId == to.TrackId) continue;
                    double sec = to.Time - from.Time;
                    if (sec <= 0) continue;
                    Track ft, tt;
                    if (!meta.TryGetValue(from.TrackId, out ft) || !meta.TryGetValue(to.TrackId, out tt)) continue;
                    if (ft.CloudKey.Length == 0 || tt.CloudKey.Length == 0) continue;
                    PutCloudTrack(tracks, ft.CloudKey, ft.Name, ft.Artist, ft.Album, ft.Bpm, ft.Key, ft.Isrc, ft.LengthMs, "rekordbox");
                    PutCloudTrack(tracks, tt.CloudKey, tt.Name, tt.Artist, tt.Album, tt.Bpm, tt.Key, tt.Isrc, tt.LengthMs, "rekordbox");
                    string id = "rekordbox:" + kv.Key + ":" + i + ":" + from.TrackId + ":" + to.TrackId + ":" + to.Time;
                    events.Add(MakeCloudEvent(id, "rekordbox", ft.CloudKey, tt.CloudKey, sec, to.Time, "rb-" + kv.Key));
                    added++;
                }
            }
            return added;
        }

        public int CloudUploadHistory(out int totalEvents, out string error)
        {
            totalEvents = 0;
            error = "";
            if (!CloudEnsureToken(out error)) return 0;
            List<Dictionary<string, object>> events = new List<Dictionary<string, object>>();
            Dictionary<string, Dictionary<string, object>> tracks = new Dictionary<string, Dictionary<string, object>>();
            BuildRekordboxCloudHistory(events, tracks);
            BuildSeratoCloudHistory(events, tracks);
            totalEvents = events.Count;
            if (events.Count == 0)
            {
                CloudLastSyncUnix = UnixNow();
                SaveState();
                return 0;
            }
            CloudClient c = new CloudClient(CloudAccessToken);
            int inserted = 0;
            const int batchSize = 150;
            for (int start = 0; start < events.Count; start += batchSize)
            {
                List<Dictionary<string, object>> batch = events.GetRange(start, Math.Min(batchSize, events.Count - start));
                HashSet<string> keys = new HashSet<string>();
                foreach (Dictionary<string, object> e in batch)
                {
                    string fk = e.ContainsKey("track_key") ? e["track_key"].ToString() : "";
                    string tk = e.ContainsKey("next_track_key") ? e["next_track_key"].ToString() : "";
                    if (fk.Length > 0) keys.Add(fk);
                    if (tk.Length > 0) keys.Add(tk);
                }
                List<Dictionary<string, object>> batchTracks = new List<Dictionary<string, object>>();
                foreach (string key in keys)
                {
                    Dictionary<string, object> tr;
                    if (tracks.TryGetValue(key, out tr)) batchTracks.Add(tr);
                }
                string err;
                int n = c.IngestEvents(batch, batchTracks, out err);
                if (n < 0)
                {
                    error = err;
                    break;
                }
                inserted += n;
            }
            if (error.Length == 0)
            {
                CloudLastSyncUnix = UnixNow();
                SaveState();
            }
            return inserted;
        }

        public void LoadState()
        {
            try
            {
                if (!File.Exists(StatePath)) return;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> d = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(StatePath, Encoding.UTF8));
                if (d == null) return;
                object v;
                if (d.TryGetValue("mix", out v) && v is Dictionary<string, object>)
                {
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)v)
                    {
                        IList arr = kv.Value as IList;
                        if (arr == null) continue;
                        List<double> list = new List<double>();
                        foreach (object o in arr) { try { list.Add(Convert.ToDouble(o, CultureInfo.InvariantCulture)); } catch { } }
                        Mix[kv.Key] = list;
                    }
                }
                if (d.TryGetValue("lastTarget", out v) && v is Dictionary<string, object>)
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)v) LastTarget[kv.Key] = Convert.ToInt64(kv.Value, CultureInfo.InvariantCulture);
                if (d.TryGetValue("lastSec", out v) && v is Dictionary<string, object>)
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)v) LastSec[kv.Key] = Convert.ToDouble(kv.Value, CultureInfo.InvariantCulture);
                if (d.TryGetValue("rbMixCount", out v) && v is Dictionary<string, object>)
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)v)
                        RbMixCount[kv.Key] = (int)Convert.ToInt64(kv.Value, CultureInfo.InvariantCulture);
                if (d.TryGetValue("rbMixTime", out v) && v is Dictionary<string, object>)
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)v)
                        RbMixTime[kv.Key] = Convert.ToInt64(kv.Value, CultureInfo.InvariantCulture);
                RbPlays.Clear();
                if (d.TryGetValue("rbPlays", out v) && v is IList)
                {
                    foreach (object item in (IList)v)
                    {
                        Dictionary<string, object> o = item as Dictionary<string, object>;
                        if (o == null) continue;
                        object x;
                        LocalPlay p = new LocalPlay();
                        if (o.TryGetValue("TrackId", out x) && x != null) p.TrackId = Convert.ToInt64(x, CultureInfo.InvariantCulture);
                        if (o.TryGetValue("Time", out x) && x != null) p.Time = Convert.ToInt64(x, CultureInfo.InvariantCulture);
                        if (o.TryGetValue("Session", out x) && x != null) p.Session = (int)Convert.ToInt64(x, CultureInfo.InvariantCulture);
                        if (p.TrackId > 0) RbPlays.Add(p);
                    }
                }
                if (d.TryGetValue("rbNextSession", out v) && v != null)
                    RbNextSession = (int)Convert.ToInt64(v, CultureInfo.InvariantCulture);
                MigrateRbMixToPlays();
                int maxSession = 0;
                foreach (LocalPlay p in RbPlays) if (p.Session > maxSession) maxSession = p.Session;
                if (RbNextSession <= maxSession) RbNextSession = maxSession + 1;
                if (d.TryGetValue("topMost", out v) && v is bool) TopMost = (bool)v;
                if (d.TryGetValue("light", out v) && v is bool) LightTheme = (bool)v;
                if (d.TryGetValue("lang", out v) && v != null && v.ToString() == "en") Language = "en";
                if (d.TryGetValue("dbPath", out v) && v != null && v.ToString().Trim().Length > 0) SeratoDbPath = v.ToString();
                if (d.TryGetValue("rbDbPath", out v) && v != null && v.ToString().Trim().Length > 0) RekordboxDbPath = v.ToString();
                if (d.TryGetValue("sourceMode", out v) && v != null)
                {
                    string sm = v.ToString();
                    if (sm == "auto" || sm == "serato" || sm == "rekordbox") SourceMode = sm;
                }
                if (d.TryGetValue("posX", out v)) PosX = (int)Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("posY", out v)) PosY = (int)Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("winW", out v)) WinW = (int)Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("winH", out v)) WinH = (int)Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("styles", out v) && v is Dictionary<string, object>)
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)v)
                        if (kv.Value != null) StyleOverride[kv.Key] = kv.Value.ToString();
                if (d.TryGetValue("cloudAccess", out v) && v != null) CloudAccessTokenEnc = v.ToString();
                if (d.TryGetValue("cloudRefresh", out v) && v != null) CloudRefreshTokenEnc = v.ToString();
                if (d.TryGetValue("cloudExpires", out v) && v != null) CloudExpiresAt = Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("cloudUser", out v) && v != null) CloudUserId = v.ToString();
                if (d.TryGetValue("cloudEmail", out v) && v != null) CloudEmail = v.ToString();
                if (d.TryGetValue("cloudName", out v) && v != null) CloudDisplayName = v.ToString();
                if (d.TryGetValue("cloudConfigAt", out v) && v != null) CloudConfigUpdatedAt = Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("cloudLastSync", out v) && v != null) CloudLastSyncUnix = Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("activeSetId", out v) && v != null) ActiveSetId = v.ToString();
                if (d.TryGetValue("activeSetStart", out v) && v != null) ActiveSetStartUnix = Convert.ToInt64(v, CultureInfo.InvariantCulture);
                if (d.TryGetValue("setsJson", out v) && v != null && v.ToString().Length > 0)
                {
                    try
                    {
                        List<MixSet> loaded = ser.Deserialize<List<MixSet>>(v.ToString());
                        if (loaded != null) Sets = loaded;
                    }
                    catch { }
                }
            }
            catch { }
        }

        public void SaveState()
        {
            try
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["mix"] = Mix;
                d["lastTarget"] = LastTarget;
                d["lastSec"] = LastSec;
                d["rbMixCount"] = RbMixCount;
                d["rbMixTime"] = RbMixTime;
                d["rbPlays"] = RbPlays;
                d["rbNextSession"] = RbNextSession;
                d["topMost"] = TopMost;
                d["light"] = LightTheme;
                d["lang"] = Language;
                d["dbPath"] = SeratoDbPath;
                d["rbDbPath"] = RekordboxDbPath;
                d["sourceMode"] = SourceMode;
                d["posX"] = PosX;
                d["posY"] = PosY;
                d["winW"] = WinW;
                d["winH"] = WinH;
                d["styles"] = StyleOverride;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                d["cloudAccess"] = CloudAccessTokenEnc;
                d["cloudRefresh"] = CloudRefreshTokenEnc;
                d["cloudExpires"] = CloudExpiresAt;
                d["cloudUser"] = CloudUserId;
                d["cloudEmail"] = CloudEmail;
                d["cloudName"] = CloudDisplayName;
                d["cloudConfigAt"] = CloudConfigUpdatedAt;
                d["cloudLastSync"] = CloudLastSyncUnix;
                d["activeSetId"] = ActiveSetId;
                d["activeSetStart"] = ActiveSetStartUnix;
                d["setsJson"] = ser.Serialize(Sets);
                File.WriteAllText(StatePath, ser.Serialize(d), Encoding.UTF8);
            }
            catch { }
        }

        private void AddMix(long fromAsset, long toAsset, double sec)
        {
            if (fromAsset <= 0 || toAsset <= 0 || fromAsset == toAsset) return;
            string key = fromAsset + ">" + toAsset;
            List<double> list;
            if (!Mix.TryGetValue(key, out list)) { list = new List<double>(); Mix[key] = list; }
            list.Add(Math.Round(sec, 1));
            if (list.Count > 20) list.RemoveAt(0);
            LastTarget[fromAsset.ToString(CultureInfo.InvariantCulture)] = toAsset;
            LastSec[fromAsset.ToString(CultureInfo.InvariantCulture)] = Math.Round(sec, 1);
            if (IsRekordbox)
            {
                int c;
                RbMixCount.TryGetValue(key, out c);
                RbMixCount[key] = c + 1;
                RbMixTime[key] = UnixNow();
                RecordRbPlay(fromAsset, toAsset, sec);
            }
            DataVersion++;
            SaveState();
        }

        private void RecordRbPlay(long fromAsset, long toAsset, double sec)
        {
            long now = UnixNow();
            long fromStart = now - (long)Math.Round(Math.Max(0, sec));
            if (RbPlays.Count > 0)
            {
                LocalPlay last = RbPlays[RbPlays.Count - 1];
                if (last.TrackId == fromAsset && now - last.Time < 6 * 3600)
                {
                    LocalPlay next = new LocalPlay();
                    next.TrackId = toAsset;
                    next.Time = now;
                    next.Session = last.Session;
                    RbPlays.Add(next);
                    TrimRbPlays();
                    return;
                }
            }
            int session = RbNextSession++;
            LocalPlay first = new LocalPlay();
            first.TrackId = fromAsset;
            first.Time = fromStart;
            first.Session = session;
            RbPlays.Add(first);
            LocalPlay second = new LocalPlay();
            second.TrackId = toAsset;
            second.Time = now;
            second.Session = session;
            RbPlays.Add(second);
            TrimRbPlays();
        }

        private void TrimRbPlays()
        {
            if (RbPlays.Count > 2000) RbPlays.RemoveRange(0, 200);
        }

        private void MigrateRbMixToPlays()
        {
            if (RbPlays.Count > 0 || RbMixTime.Count == 0) return;
            List<KeyValuePair<string, long>> items = new List<KeyValuePair<string, long>>(RbMixTime);
            items.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b)
            {
                return a.Value.CompareTo(b.Value);
            });
            List<List<LocalPlay>> sessions = new List<List<LocalPlay>>();
            foreach (KeyValuePair<string, long> kv in items)
            {
                int gt = kv.Key.IndexOf('>');
                if (gt <= 0) continue;
                long from = ParseLong(kv.Key.Substring(0, gt));
                long to = ParseLong(kv.Key.Substring(gt + 1));
                if (from <= 0 || to <= 0) continue;
                long t = kv.Value;
                List<LocalPlay> target = null;
                for (int i = sessions.Count - 1; i >= 0; i--)
                {
                    List<LocalPlay> s = sessions[i];
                    if (s.Count > 0 && s[s.Count - 1].TrackId == from && t - s[s.Count - 1].Time < 6 * 3600)
                    {
                        target = s;
                        break;
                    }
                }
                if (target != null)
                {
                    LocalPlay p = new LocalPlay();
                    p.TrackId = to;
                    p.Time = t;
                    p.Session = target[0].Session;
                    target.Add(p);
                }
                else
                {
                    int session = RbNextSession++;
                    LocalPlay a = new LocalPlay();
                    a.TrackId = from;
                    a.Time = t - 1;
                    a.Session = session;
                    LocalPlay b = new LocalPlay();
                    b.TrackId = to;
                    b.Time = t;
                    b.Session = session;
                    List<LocalPlay> s = new List<LocalPlay>();
                    s.Add(a);
                    s.Add(b);
                    sessions.Add(s);
                }
            }
            for (int i = 0; i < sessions.Count; i++)
                for (int j = 0; j < sessions[i].Count; j++) RbPlays.Add(sessions[i][j]);
            TrimRbPlays();
        }

        public Snapshot Poll()
        {
            Snapshot s = new Snapshot();
            s.HasData = true;
            try
            {
                if (SourceMode == "auto")
                {
                    string target = ResolveAutoSource(true);
                    if (target != Source) SwitchSource(target);
                }
                _libTick++;
                int reloadTicks = IsRekordbox ? 100 : 30;
                if (_libTick >= reloadTicks)
                {
                    _libTick = 0;
                    long stamp = ComputeDbStamp();
                    if (stamp != _dbStamp)
                    {
                        _dbStamp = stamp;
                        LoadLibrary();
                        LoadHistoryTransitions();
                        LoadOccurrences();
                    }
                }
                if (IsRekordbox)
                {
                    PollRekordbox(s);
                    return s;
                }
                List<string[]> sess = Sqlite.Query(DbPath, "select cast(id as text) from history_session order by start_time desc limit 1");
                if (sess.Count == 0) { _prevPlaying.Clear(); _prevPrimaryEntry = 0; return s; }
                long sid = ParseLong(sess[0][0]);
                List<string[]> rows = Sqlite.Query(DbPath,
                    "select cast(id as text), cast(coalesce(asset_id,0) as text), coalesce(name,''), coalesce(artist,''), " +
                    "cast(coalesce(bpm,0) as text), coalesce(key,''), cast(coalesce(end_time,0) as text), " +
                    "cast(coalesce(played,0) as text), cast(coalesce(start_time,0) as text) " +
                    "from history_entry where session_id=" + sid + " order by id asc");

                List<long> playing = new List<long>();
                Dictionary<long, string[]> byEntry = new Dictionary<long, string[]>();
                Dictionary<long, long> entryAsset = new Dictionary<long, long>();
                long now = UnixNow();
                foreach (string[] r in rows)
                {
                    long id = ParseLong(r[0]);
                    long aid = ParseLong(r[1]);
                    long end = ParseLong(r[6]);
                    long played = ParseLong(r[7]);
                    byEntry[id] = r;
                    entryAsset[id] = aid;
                    if (played == 1 && aid > 0) s.SessionPlayed.Add(aid);
                    if (played == 1 && end <= 0) playing.Add(id);
                }
                EntryAsset = entryAsset;

                // A paused deck keeps played=1 / end_time=-1 in Serato's history table.
                // Use Serato's own audio meter to tell real output from a paused/stale entry.
                long pausedEntry = 0;
                if (playing.Count > 0)
                {
                    float peak;
                    bool found;
                    bool meterOk = SeratoAudio.TryGetPeak(out peak, out found);
                    if (meterOk)
                    {
                        if (peak > 0.00001f) _seratoSilentTicks = 0;
                        else
                        {
                            _seratoSilentTicks++;
                            if (_seratoSilentTicks >= 2)
                            {
                                long latestStart = long.MinValue;
                                foreach (long id in playing)
                                {
                                    long start = ParseLong(byEntry[id][8]);
                                    if (start > latestStart) { latestStart = start; pausedEntry = id; }
                                }
                                playing.Clear();
                            }
                        }
                    }
                    else _seratoSilentTicks = 0;
                }
                else _seratoSilentTicks = 0;

                // observation: remember when we first saw each track playing
                foreach (long id in playing)
                {
                    string k = id.ToString(CultureInfo.InvariantCulture);
                    if (!Obs.ContainsKey(k)) Obs[k] = now;
                }

                // detect newly started tracks -> transitions
                bool transitionAdded = false;
                if (_prevPrimaryEntry != 0)
                {
                    foreach (long id in playing)
                    {
                        if (_prevPlaying.Contains(id) || id == _prevPrimaryEntry) continue;
                        long toAsset = entryAsset[id];
                        string ok = _prevPrimaryEntry.ToString(CultureInfo.InvariantCulture);
                        long ps;
                        if (Obs.TryGetValue(ok, out ps) && now > ps && toAsset > 0)
                        {
                            double sec = now - ps;
                            if (sec > 0 && sec < 6 * 3600) AddMix(_prevPrimaryAsset, toAsset, sec);
                            transitionAdded = true;
                        }
                    }
                }
                if (transitionAdded)
                {
                    LoadHistoryTransitions();
                    LoadOccurrences();
                }

                // primary = playing entry with the most recent play start
                long bestEntry = 0, bestAsset = 0, bestObs = long.MinValue, bestStart = long.MinValue;
                foreach (long id in playing)
                {
                    long o;
                    Obs.TryGetValue(id.ToString(CultureInfo.InvariantCulture), out o);
                    long start = ParseLong(byEntry[id][8]);
                    if (o > bestObs || (o == bestObs && start > bestStart))
                    {
                        bestObs = o; bestStart = start; bestEntry = id; bestAsset = entryAsset[id];
                    }
                }

                // if nothing is playing, fall back to the most recently finished track
                if (bestEntry == 0)
                {
                    if (pausedEntry != 0)
                    {
                        bestEntry = pausedEntry;
                        bestAsset = entryAsset[pausedEntry];
                    }
                    long bestEnd = long.MinValue;
                    if (bestEntry == 0) foreach (string[] r in rows)
                    {
                        if (ParseLong(r[7]) != 1) continue;
                        long end = ParseLong(r[6]);
                        if (end > bestEnd) { bestEnd = end; bestEntry = ParseLong(r[0]); bestAsset = ParseLong(r[1]); }
                    }
                    if (bestEntry != 0) s.Playing = false;
                }
                else s.Playing = true;

                s.PlayingDecks = playing.Count;
                if (bestEntry != 0)
                {
                    Track t;
                    if (!ById.TryGetValue(bestAsset, out t))
                    {
                        string[] r = byEntry[bestEntry];
                        t = new Track();
                        t.Id = bestAsset;
                        t.Name = r[2] ?? "";
                        t.Artist = r[3] ?? "";
                        t.Bpm = ParseDouble(r[4]);
                        t.Key = r[5] ?? "";
                        t.Camelot = Harmony.ToCamelot(t.Key);
                        t.CloudKey = CloudKeyFor(t);
                    }
                    s.Current = t;
                    s.CurrentEntry = bestEntry;
                    s.CurrentAsset = bestAsset;
                }

                // prune stale observations
                List<string> stale = new List<string>();
                foreach (KeyValuePair<string, long> kv in Obs)
                {
                    long eid = ParseLong(kv.Key);
                    if (!playing.Contains(eid) && now - kv.Value > 6 * 3600) stale.Add(kv.Key);
                }
                foreach (string k in stale) Obs.Remove(k);

                _prevPlaying = new HashSet<long>(playing);
                _prevPrimaryEntry = bestEntry;
                _prevPrimaryAsset = bestAsset;
            }
            catch (Exception ex)
            {
                s.Error = ex.Message;
            }
            return s;
        }

        private void PollRekordbox(Snapshot s)
        {
            RekordboxNowPlaying.EnsureStarted();
            s.SessionPlayed = new HashSet<long>(_rbSessionPlayed);
            RbUiSnapshot ui = RekordboxNowPlaying.GetSnapshot();
            bool transitionAdded = false;
            int playingCount = 0;
            RbDeckState bestDeck = null;
            Track bestTrack = null;
            if (ui.Available)
            {
                for (int i = 0; i < ui.Decks.Count; i++)
                {
                    RbDeckState d = ui.Decks[i];
                    if (!d.HasTrack) continue;
                    Track t = ResolveUiTrack(d);
                    if (t == null) continue;
                    s.SessionPlayed.Add(t.Id);
                    if (d.Playing)
                    {
                        playingCount++;
                        if (bestDeck == null || d.PlayOrder > bestDeck.PlayOrder)
                        {
                            bestDeck = d;
                            bestTrack = t;
                        }
                    }
                }
            }

            if (bestDeck != null && bestTrack != null)
            {
                bool newPlay = bestDeck.PlayOrder > _rbLastPlayOrderSeen;
                if (newPlay)
                {
                    if (_rbLastTrack != null && _rbLastTrack.Id != bestTrack.Id)
                    {
                        double cue = _rbLastPrimaryElapsed;
                        if (cue < 0) cue = 0;
                        AddMix(_rbLastTrack.Id, bestTrack.Id, cue);
                        transitionAdded = true;
                    }
                    _rbLastPlayOrderSeen = bestDeck.PlayOrder;
                }
                s.Playing = true;
                s.PlayingDecks = playingCount;
                s.Current = bestTrack;
                s.CurrentEntry = bestDeck.PlayOrder;
                s.CurrentAsset = bestTrack.Id;
                _rbLastTrack = bestTrack;
                _rbLastEntry = bestDeck.PlayOrder;
                _rbLastPrimaryElapsed = bestDeck.ElapsedSec;
            }
            else
            {
                s.Playing = false;
                s.PlayingDecks = 0;
                if (_rbLastTrack != null)
                {
                    s.Current = _rbLastTrack;
                    s.CurrentEntry = _rbLastEntry;
                    s.CurrentAsset = _rbLastTrack.Id;
                }
                if (s.Current == null && ui.Error.Length > 0) s.Error = ui.Error;
            }
            if (s.Current == null && _rbLastHistoryTrackId > 0 && ById.ContainsKey(_rbLastHistoryTrackId))
            {
                s.Current = ById[_rbLastHistoryTrackId];
                s.CurrentAsset = _rbLastHistoryTrackId;
                s.CurrentEntry = -_rbLastHistoryTrackId;
            }
            if (transitionAdded)
            {
                LoadHistoryTransitions();
                LoadOccurrences();
            }
            if (Library.Count == 0 && LastError.Length > 0) s.Error = LastError;
        }

        private Track ResolveUiTrack(RbDeckState d)
        {
            string nt = NormalizeText(d.Title);
            string na = NormalizeText(d.Artist);
            Track t;
            if (_byTitleArtist.TryGetValue(nt + "\u0001" + na, out t)) return t;
            if (_byTitleOnly.TryGetValue(nt, out t)) return t;
            Track synthetic = new Track();
            synthetic.Id = SyntheticTrackId(d.Title, d.Artist);
            synthetic.Name = d.Title;
            synthetic.Artist = d.Artist;
            synthetic.Bpm = ParseDouble(d.BpmText);
            synthetic.Key = d.KeyText;
            synthetic.Camelot = Harmony.ToCamelot(synthetic.Key);
            synthetic.Style = Styles.Classify(synthetic, StyleOverride);
            return synthetic;
        }

        private static long SyntheticTrackId(string title, string artist)
        {
            string s = NormalizeText(title) + "\u0001" + NormalizeText(artist);
            ulong h = 14695981039346656037UL;
            foreach (char c in s)
            {
                h ^= (byte)c;
                h *= 1099511628211UL;
            }
            long id = (long)(h & 0x7FFFFFFFFFFFFFFFUL);
            if (id == 0) id = 1;
            return -id;
        }

        public long UnixNow()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        public static long ParseLong(string s)
        {
            long v;
            if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        public static double ParseDouble(string s)
        {
            double v;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        public static string FormatSec(long sec)
        {
            if (sec < 0) return "--:--";
            long m = sec / 60;
            long s = sec % 60;
            return m + ":" + s.ToString("00");
        }

        public long MixSecondsAvg(string key)
        {
            List<double> list;
            if (!Mix.TryGetValue(key, out list) || list.Count == 0) return -1;
            double sum = 0;
            foreach (double d in list) sum += d;
            return (long)Math.Round(sum / list.Count);
        }

        public void SetStyle(long assetId, string style)
        {
            string key = assetId.ToString(CultureInfo.InvariantCulture);
            if (string.IsNullOrEmpty(style)) StyleOverride.Remove(key);
            else StyleOverride[key] = style;
            Track t;
            if (ById.TryGetValue(assetId, out t)) t.Style = Styles.Classify(t, StyleOverride);
            DataVersion++;
            SaveState();
        }

        public List<Rec> Recommend(int tab, Track cur, ref int page, HashSet<long> sessionPlayed, bool sameStyle, int pageSize)
        {
            if (pageSize < 1) pageSize = 1;
            List<Rec> all = new List<Rec>();
            if (cur == null) return all;
            if (tab == 0)
            {
                // 常接歌曲
                string prefix = cur.Id + ">";
                foreach (KeyValuePair<string, int> kv in HistoryTrans)
                {
                    if (!kv.Key.StartsWith(prefix)) continue;
                    string[] parts = kv.Key.Split('>');
                    long toId = ParseLong(parts[1]);
                    if (toId == cur.Id) continue;
                    Track t;
                    if (!ById.TryGetValue(toId, out t)) continue;
                    Rec r = MakeRec(t, cur, sessionPlayed);
                    r.HistoryCount = kv.Value;
                    r.Score = kv.Value * 10 + r.BpmScore + r.KeyScore;
                    r.Sub = Lang.S("接过 " + kv.Value + " 次", "Mixed in " + kv.Value + "×");
                    long avg = MixSecondsAvg(kv.Key);
                    if (avg >= 0) r.Sub += Lang.S(" · 平均 " + FormatSec(avg) + " 接入", " · avg " + FormatSec(avg));
                    all.Add(r);
                }
                all.Sort(delegate(Rec a, Rec b) { return b.Score.CompareTo(a.Score); });
            }
            else if (tab == 1)
            {
                // 新歌
                List<Track> sorted = new List<Track>(Library);
                sorted.Sort(delegate(Track a, Track b) { return b.TimeAdded.CompareTo(a.TimeAdded); });
                foreach (Track t in sorted)
                {
                    if (t.Id == cur.Id) continue;
                    if (sameStyle && t.Style != cur.Style) continue;
                    Rec r = MakeRec(t, cur, sessionPlayed);
                    r.Score = t.TimeAdded;
                    r.Sub = Lang.S("新加入", "New");
                    if (!sameStyle) r.Sub = Lang.StyleName(t.Style) + " · " + r.Sub;
                    all.Add(r);
                    if (all.Count > 60) break;
                }
            }
            else if (tab == 3)
            {
                // 久未播放
                List<Track> sorted = new List<Track>(Library);
                sorted.Sort(delegate(Track a, Track b)
                {
                    int c = a.PlayCount.CompareTo(b.PlayCount);
                    if (c != 0) return c;
                    return b.TimeAdded.CompareTo(a.TimeAdded);
                });
                foreach (Track t in sorted)
                {
                    if (t.Id == cur.Id) continue;
                    if (sameStyle && t.Style != cur.Style) continue;
                    Rec r = MakeRec(t, cur, sessionPlayed);
                    r.Score = -t.PlayCount;
                    r.Sub = Lang.S("播放 " + t.PlayCount + " 次", "Played " + t.PlayCount + " times");
                    if (!sameStyle) r.Sub = Lang.StyleName(t.Style) + " · " + r.Sub;
                    all.Add(r);
                    if (all.Count > 60) break;
                }
            }
            else
            {
                // 下一首：按 BPM / 调性 / 历史评分
                foreach (Track t in Library)
                {
                    if (t.Id == cur.Id) continue;
                    if (sameStyle && t.Style != cur.Style) continue;
                    // A 0 BPM row has not been analysed yet; showing it in the
                    // "next track" list is not useful and can push good matches down.
                    if (t.Bpm <= 0) continue;
                    Rec r = MakeRec(t, cur, sessionPlayed);
                    r.Score = 0.45 * r.KeyScore + 0.40 * r.BpmScore + 0.15 * (r.HistoryCount > 0 ? Math.Min(1.0, 0.35 + 0.15 * (r.HistoryCount - 1)) : 0);
                    if (sessionPlayed != null && sessionPlayed.Contains(t.Id)) r.Score *= 0.55;
                    if (!sameStyle) r.Sub = Lang.StyleName(t.Style) + " · " + r.Sub;
                    all.Add(r);
                }
                all.Sort(delegate(Rec a, Rec b) { return b.Score.CompareTo(a.Score); });
            }

            int start = page * pageSize;
            if (start >= all.Count) { page = 0; start = 0; }
            List<Rec> pageList = new List<Rec>();
            for (int i = start; i < start + pageSize && i < all.Count; i++) pageList.Add(all[i]);
            return pageList;
        }

        private Rec MakeRec(Track t, Track cur, HashSet<long> sessionPlayed)
        {
            Rec r = new Rec();
            r.Track = t;
            r.Right = string.Format("{0:0.#} BPM · {1}", t.Bpm, string.IsNullOrEmpty(t.Camelot) ? t.Key : t.Camelot);
            r.KeyScore = Harmony.KeyScore(cur.Camelot, t.Camelot);
            r.BpmScore = Harmony.BpmScore(cur.Bpm, t.Bpm);
            string key = cur.Id + ">" + t.Id;
            int c;
            if (HistoryTrans.TryGetValue(key, out c)) r.HistoryCount = c;
            double d = t.Bpm - cur.Bpm;
            string bpmTxt = string.Format("{0}{1:0.0}", d >= 0 ? "+" : "", d);
            string keyTxt;
            if (r.KeyScore >= 0.99) keyTxt = Lang.S("同调", "Same key");
            else if (r.KeyScore >= 0.75) keyTxt = Lang.S("调性相邻", "Near key");
            else if (r.KeyScore >= 0.5) keyTxt = Lang.S("调性相近", "Close key");
            else if (r.KeyScore <= 0 || string.IsNullOrEmpty(t.Camelot)) keyTxt = Lang.S("调性未知", "Unknown key");
            else keyTxt = Lang.S("调性偏差", "Off key");
            r.Sub = "BPM " + bpmTxt + " · " + keyTxt;
            int bpmRel = Harmony.BpmRelation(cur.Bpm, t.Bpm);
            if (bpmRel < 0) r.Sub = Lang.S("半速兼容 · BPM ÷2 · " + keyTxt, "Half-time · BPM ÷2 · " + keyTxt);
            else if (bpmRel > 0) r.Sub = Lang.S("倍速兼容 · BPM ×2 · " + keyTxt, "Double-time · BPM ×2 · " + keyTxt);
            if (r.HistoryCount > 0) r.Sub += Lang.S(" · 接过 " + r.HistoryCount + " 次", " · " + r.HistoryCount + "× before");
            return r;
        }
    }

    /// <summary>Loose style tags for the user's local library. Default is Hip-Hop/Rap;
    /// known non-hip-hop artists are listed explicitly. Manual overrides win.</summary>
    public static class Styles
    {
        public const string HipHop = "Hip-Hop/Rap";
        public const string Pop = "Pop";
        public const string Electronic = "电子/舞曲";
        public const string Band = "摇滚/乐队";
        public const string Indie = "独立/民谣";
        public const string Other = "其他";
        public static readonly string[] All = { HipHop, Pop, Electronic, Band, Indie, Other };

        private static readonly Dictionary<string, string> Map = BuildMap();

        private static void Add(Dictionary<string, string> m, string style, params string[] names)
        {
            foreach (string n in names) m[n.Trim()] = style;
        }

        private static Dictionary<string, string> BuildMap()
        {
            Dictionary<string, string> m = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            Add(m, Pop,
                "Kiri T", "By2", "陈奕迅", "eason and the duo band", "徐佳莹", "小霞", "卫兰",
                "G.E.M.邓紫棋", "陶喆", "郭采洁", "曾沛慈", "张月", "Trang Pháp", "薛凯琪", "蔡健雅",
                "王菲", "王心凌", "张惠妹", "周慧敏", "余佳运", "moon tang", "黄小琥", "黄丽玲",
                "项睿娴", "韦雄", "韦礼安", "钟嘉欣", "郭静", "闻人听書_", "邓寓君（等什么君）",
                "许嵩", "朱婷婷", "袁娅维TIA RAY", "萨顶顶", "莫文蔚", "范玮琪", "汪苏泷",
                "王贰浪", "沈雁", "江语晨", "林洁心", "林忆莲", "杨坤", "杨千嬅", "杨丞琳",
                "李遐怡", "JENNIE", "李玖哲", "李佳薇", "朱婧汐Akini Jing", "方大同", "戴佩妮",
                "徐若瑄", "尚雯婕", "王濛", "陈瑶", "官恩娜", "孙燕姿", "华晨宇", "何洁",
                "MC 张天赋", "AGA", "Dizzy Dizzo (蔡诗芸)", "蔡诗芸", "Gordon Flanders", "Gareth.T",
                "王赫野", "张靓颖", "张碧晨", "曾柯淳", "卡西恩Cacien", "step.jad依加",
                "Frank Ocean", "The Weeknd", "Justin Bieber", "Jason Derulo", "JVKE",
                "Nicky Youre", "hey daisy", "24kGoldn", "Becky G", "Burna Boy", "George Michael",
                "Patti Austin", "LISA", "aespa", "XG", "FIFTY FIFTY", "YELLOW黄宣", "9m88",
                "350Ton-Xll！", "2z2");

            Add(m, Electronic,
                "2hollis", "Tiffany Day", "slayr", "Jane Remover", "Xanemusic", "Marc Benjamin",
                "RayRay", "Castion", "Sweet Harmony", "Aaron Smith", "Luvli", "Krono", "SURA",
                "Cyber Foxx", "Mola Oddity", "FKA twigs", "Krimsonn");

            Add(m, Band,
                "Imagine Dragons", "Blitz Kids", "Mr.", "Fine乐团", "RADWIMPS", "Tame Impala");

            Add(m, Indie,
                "宋冬野", "陈粒", "陈绮贞", "卢广仲");

            Add(m, Other,
                "Serato", "VALORANT", "Stella Mwangi", "Quadrant Shield Music", "V.A.",
                "坂本龍一", "澤野弘之", "R!N", "Gemie", "悠太", "リナダ", "Mithoon", "Arijit Singh",
                "TENI", "Olamide", "Gordinho Bolado", "CACAU CHUU", "Selphius", "BeMax",
                "BabyWay", "Altajmusic", "Yoanko Futura", "MIKOLAS", "地下少女樂隊");

            // well-known rap acts explicitly tagged so collaborations keep their style
            Add(m, HipHop,
                "Don Toliver", "Kanye West", "Ye", "Playboi Carti", "Kendrick Lamar", "Drake",
                "Gunna", "Lil Baby", "Young Thug", "A$AP Rocky", "Skepta", "Central Cee", "Dave",
                "JID", "21 Savage", "Lil Uzi Vert", "NLE Choppa", "Kodak Black", "CJ",
                "Juice WRLD", "Eminem", "XXXTENTACION", "PnB Rock", "Trippie Redd", "Nicki Minaj",
                "Ice Spice", "MC HotDog 热狗", "GAI周延", "KnowKnow", "Melo", "PSY.P", "GALI",
                "ICE杨长青", "KEY.L刘聪", "功夫胖KUNGFU-PEN", "法老", "艾热 AIR", "艾福杰尼",
                "邓典果DDG", "谢帝", "王以太", "李佳隆", "李大奔BENZO", "杨和苏KeyNG", "马思唯",
                "艾志恒Asen", "蛋堡", "国蛋", "顽童MJ116", "YoungQueenz", "Dough-Boy", "TizzyT",
                "Slick Rick", "Nujabes", "McKinley Dixon");
            return m;
        }

        public static string Classify(Track t, Dictionary<string, string> overrides)
        {
            string ov;
            if (overrides != null && overrides.TryGetValue(t.Id.ToString(CultureInfo.InvariantCulture), out ov) && !string.IsNullOrEmpty(ov))
                return ov;
            string g = (t.Genre ?? "").Trim();
            if (g.Length > 0)
            {
                string gl = g.ToLowerInvariant();
                if (gl.Contains("hip") || gl.Contains("rap") || gl.Contains("trap")) return HipHop;
                if (gl.Contains("pop")) return Pop;
                if (gl.Contains("house") || gl.Contains("electronic") || gl.Contains("dance") || gl.Contains("edm") || gl.Contains("techno") || gl.Contains("dnb")) return Electronic;
                if (gl.Contains("rock")) return Band;
                if (gl.Contains("folk") || gl.Contains("indie") || gl.Contains("country")) return Indie;
                return Other;
            }
            string artist = (t.Artist ?? "").Trim();
            if (artist.Length == 0) return Other;
            string[] parts = artist.Split(new char[] { '/', '&', ',', ';', '、', '，' }, StringSplitOptions.RemoveEmptyEntries);
            string s;
            if (parts.Length > 0 && Map.TryGetValue(parts[0].Trim(), out s)) return s;
            foreach (string p in parts) if (Map.TryGetValue(p.Trim(), out s)) return s;
            return HipHop;
        }
    }

    /// <summary>Reads the embedded cover from ID3v2 (MP3) or FLAC and returns a square bitmap.</summary>
    public static class CoverArt
    {
        public static Bitmap LoadSquare(string path, int size)
        {
            if (string.IsNullOrEmpty(path)) return null;
            byte[] data = null;
            try
            {
                if (!File.Exists(path)) return null;
                if (path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) data = ReadMp3Cover(path);
                else data = ReadFlacCover(path);
            }
            catch { return null; }
            if (data == null || data.Length == 0) return null;
            try
            {
                using (MemoryStream ms = new MemoryStream(data))
                using (Image img = Image.FromStream(ms))
                {
                    Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        float scale = Math.Max((float)size / img.Width, (float)size / img.Height);
                        float w = img.Width * scale, h = img.Height * scale;
                        g.DrawImage(img, (size - w) / 2f, (size - h) / 2f, w, h);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        private static int Synchsafe(byte[] b, int off)
        {
            return ((b[off] & 0x7F) << 21) | ((b[off + 1] & 0x7F) << 14) | ((b[off + 2] & 0x7F) << 7) | (b[off + 3] & 0x7F);
        }

        private static byte[] ReadMp3Cover(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] h = new byte[10];
                if (fs.Read(h, 0, 10) < 10) return null;
                if (h[0] != 'I' || h[1] != 'D' || h[2] != '3') return null;
                int ver = h[3];
                int flags = h[5];
                int tagSize = Synchsafe(h, 6);
                if (tagSize <= 0 || tagSize > 32 * 1024 * 1024) return null;
                byte[] tag = new byte[tagSize];
                int read = 0;
                while (read < tagSize)
                {
                    int n = fs.Read(tag, read, tagSize - read);
                    if (n <= 0) break;
                    read += n;
                }
                int pos = 0;
                if ((flags & 0x40) != 0)
                {
                    if (ver >= 4) pos = Synchsafe(tag, 0);
                    else pos = 4 + ((tag[0] << 24) | (tag[1] << 16) | (tag[2] << 8) | tag[3]);
                }
                while (pos + 10 <= tag.Length)
                {
                    byte c0 = tag[pos];
                    if (!((c0 >= 'A' && c0 <= 'Z') || (c0 >= '0' && c0 <= '9'))) break;
                    string id = Encoding.ASCII.GetString(tag, pos, 4);
                    int size = ver >= 4
                        ? Synchsafe(tag, pos + 4)
                        : ((tag[pos + 4] << 24) | (tag[pos + 5] << 16) | (tag[pos + 6] << 8) | tag[pos + 7]);
                    pos += 10;
                    if (size <= 0 || pos + size > tag.Length) break;
                    if (id == "APIC") return ParseApic(tag, pos, size);
                    pos += size;
                }
            }
            return null;
        }

        private static byte[] ParseApic(byte[] t, int off, int size)
        {
            int end = off + size;
            if (end > t.Length) end = t.Length;
            int enc = t[off];
            int p = off + 1;
            while (p < end && t[p] != 0) p++; // mime
            p++;
            p++; // picture type
            if (enc == 1 || enc == 2)
            {
                while (p + 1 < end && !(t[p] == 0 && t[p + 1] == 0)) p += 2;
                p += 2;
            }
            else
            {
                while (p < end && t[p] != 0) p++;
                p++;
            }
            for (int i = p; i < end; i++)
            {
                if (i + 2 < end && t[i] == 0xFF && t[i + 1] == 0xD8 && t[i + 2] == 0xFF)
                {
                    byte[] r = new byte[end - i];
                    Buffer.BlockCopy(t, i, r, 0, r.Length);
                    return r;
                }
                if (i + 3 < end && t[i] == 0x89 && t[i + 1] == 0x50 && t[i + 2] == 0x4E && t[i + 3] == 0x47)
                {
                    byte[] r = new byte[end - i];
                    Buffer.BlockCopy(t, i, r, 0, r.Length);
                    return r;
                }
            }
            return null;
        }

        private static byte[] ReadFlacCover(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] head = new byte[4];
                if (fs.Read(head, 0, 4) < 4 || head[0] != 'f' || head[1] != 'L' || head[2] != 'a' || head[3] != 'C') return null;
                // walk metadata blocks
                byte b = 0x80;
                while ((b & 0x80) == 0)
                {
                    byte[] bh = new byte[4];
                    if (fs.Read(bh, 0, 4) < 4) break;
                    b = bh[0];
                    int type = bh[0] & 0x7F;
                    int len = (bh[1] << 16) | (bh[2] << 8) | bh[3];
                    if (type == 6)
                    {
                        byte[] data = new byte[len];
                        int read = 0;
                        while (read < len) { int n = fs.Read(data, read, len - read); if (n <= 0) break; read += n; }
                        int p = 4;
                        int mimeLen = (data[p] << 24) | (data[p + 1] << 16) | (data[p + 2] << 8) | data[p + 3]; p += 4 + mimeLen;
                        p += 4; // desc len
                        int descLen = (data[p] << 24) | (data[p + 1] << 16) | (data[p + 2] << 8) | data[p + 3]; p += 4 + descLen;
                        p += 16; // width height depth colors
                        int imgLen = (data[p] << 24) | (data[p + 1] << 16) | (data[p + 2] << 8) | data[p + 3]; p += 4;
                        if (imgLen > 0 && p + imgLen <= data.Length)
                        {
                            byte[] r = new byte[imgLen];
                            Buffer.BlockCopy(data, p, r, 0, imgLen);
                            return r;
                        }
                        return null;
                    }
                    fs.Seek(len, SeekOrigin.Current);
                }
            }
            return null;
        }
    }
}
