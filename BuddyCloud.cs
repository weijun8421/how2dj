using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace SeratoBuddy
{
    public static class CloudConfig
    {
        public const string Url = "https://uuvmgmguuinwchulhodi.supabase.co";
        public const string AnonKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InV1dm1nbWd1dWlud2NodWxob2RpIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTgxOTUxNDYsImV4cCI6MjExMzc3MTE0Nn0.DXsR61u3Sey1P6rMlurSK5LD_CfWPu6AnZak-FvgvUY";
    }

    public static class CloudSecrets
    {
        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(plain);
                byte[] enc = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
                return "dpapi:" + Convert.ToBase64String(enc);
            }
            catch
            {
                return "b64:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(plain));
            }
        }

        public static string Unprotect(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            try
            {
                if (value.StartsWith("dpapi:", StringComparison.Ordinal))
                {
                    byte[] enc = Convert.FromBase64String(value.Substring(6));
                    byte[] data = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                    return Encoding.UTF8.GetString(data);
                }
                if (value.StartsWith("b64:", StringComparison.Ordinal))
                    return Encoding.UTF8.GetString(Convert.FromBase64String(value.Substring(4)));
                return value;
            }
            catch { return ""; }
        }
    }

    public class CloudAuthResult
    {
        public bool Ok;
        public bool NeedsConfirmation;
        public string Error = "";
        public string AccessToken = "";
        public string RefreshToken = "";
        public long ExpiresAtUnix;
        public string UserId = "";
        public string Email = "";
    }

    public class CloudSettingsResult
    {
        public bool Ok;
        public bool Found;
        public string Error = "";
        public Dictionary<string, object> Config;
        public long UpdatedAtUnix;
        public string UpdatedAtRaw = "";
    }

    public class CloudRecItem
    {
        public string NextTrackKey = "";
        public string Title = "";
        public string Artist = "";
        public double Bpm;
        public string Key = "";
        public long Count;
        public long DjCount;
        public double Share;
        public double AvgSeconds;
    }

    public class CloudSetInfo
    {
        public string Id = "";
        public string Title = "";
        public string Description = "";
        public string Style = "";
        public string AuthorName = "";
        public bool IsPublic;
        public List<SetItem> Items = new List<SetItem>();
        public string UpdatedAtRaw = "";
        public long UpdatedAtUnix;
        public string PublishedAtRaw = "";
    }

    public class CloudClient
    {
        private readonly string url;
        private readonly string anonKey;
        private readonly string accessToken;

        static CloudClient()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        }

        public CloudClient()
            : this(CloudConfig.Url, CloudConfig.AnonKey, null) { }

        public CloudClient(string accessToken)
            : this(CloudConfig.Url, CloudConfig.AnonKey, accessToken) { }

        public CloudClient(string url, string anonKey, string accessToken)
        {
            this.url = (url ?? CloudConfig.Url).TrimEnd('/');
            this.anonKey = anonKey ?? CloudConfig.AnonKey;
            this.accessToken = accessToken ?? "";
        }

        private static JavaScriptSerializer NewSer()
        {
            JavaScriptSerializer s = new JavaScriptSerializer();
            s.MaxJsonLength = int.MaxValue;
            return s;
        }

        private static Dictionary<string, object> Dict(object o) { return o as Dictionary<string, object>; }
        private static IList ListObj(object o) { return o as IList; }
        private static string Str(Dictionary<string, object> d, string key)
        {
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return "";
            return v.ToString();
        }
        private static long ToLong(object v, long def)
        {
            if (v == null) return def;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); } catch { return def; }
        }
        private static double ToDouble(object v, double def)
        {
            if (v == null) return def;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return def; }
        }
        private static bool ToBool(object v)
        {
            if (v is bool) return (bool)v;
            if (v == null) return false;
            return v.ToString() == "true" || v.ToString() == "True";
        }

        private static string ExtractError(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "网络请求失败";
            try
            {
                Dictionary<string, object> d = NewSer().Deserialize<Dictionary<string, object>>(raw);
                if (d != null)
                {
                    string[] keys = { "error_description", "msg", "message", "error", "hint" };
                    foreach (string key in keys)
                    {
                        object v;
                        if (d.TryGetValue(key, out v) && v != null)
                        {
                            string s = v.ToString();
                            if (s.Length > 0 && s != "invalid_grant" && s != "Bad Request" && s != "Unauthorized") return s;
                        }
                    }
                }
            }
            catch { }
            return raw.Length > 300 ? raw.Substring(0, 300) : raw;
        }

        private string Send(string method, string path, object body, bool auth,
            Dictionary<string, string> extraHeaders, out string error, out int status, int timeoutMs = 30000)
        {
            error = "";
            status = 0;
            string raw = "";
            try
            {
                string json = null;
                if (body != null)
                    json = body is string ? (string)body : NewSer().Serialize(body);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url + path);
                req.Method = method;
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.ContentType = "application/json; charset=utf-8";
                req.Accept = "application/json";
                req.UserAgent = "HOW2DJ/2.0";
                req.ServicePoint.Expect100Continue = false;
                req.Headers["apikey"] = anonKey;
                if (auth && !string.IsNullOrEmpty(accessToken))
                    req.Headers["Authorization"] = "Bearer " + accessToken;
                if (extraHeaders != null)
                    foreach (KeyValuePair<string, string> kv in extraHeaders)
                        req.Headers[kv.Key] = kv.Value;
                if (json != null)
                {
                    byte[] data = Encoding.UTF8.GetBytes(json);
                    req.ContentLength = data.Length;
                    using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                }
                HttpWebResponse resp = (HttpWebResponse)req.GetResponse();
                status = (int)resp.StatusCode;
                using (Stream s = resp.GetResponseStream())
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                    raw = r.ReadToEnd();
                resp.Close();
                return raw;
            }
            catch (WebException ex)
            {
                HttpWebResponse resp = ex.Response as HttpWebResponse;
                if (resp != null)
                {
                    status = (int)resp.StatusCode;
                    try
                    {
                        using (Stream s = resp.GetResponseStream())
                        using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                            raw = r.ReadToEnd();
                    }
                    catch { }
                    error = ExtractError(raw);
                    resp.Close();
                }
                else
                {
                    error = ex.Message;
                }
                return raw;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return raw;
            }
        }

        private static CloudAuthResult ParseAuth(string raw, int status, string error, bool signup)
        {
            CloudAuthResult res = new CloudAuthResult();
            if (status < 200 || status >= 300)
            {
                res.Error = string.IsNullOrEmpty(error) ? ExtractError(raw) : error;
                return res;
            }
            try
            {
                Dictionary<string, object> d = NewSer().Deserialize<Dictionary<string, object>>(raw);
                if (d == null) { res.Error = "空响应"; return res; }
                object v;
                string at = d.TryGetValue("access_token", out v) && v != null ? v.ToString() : "";
                string rt = d.TryGetValue("refresh_token", out v) && v != null ? v.ToString() : "";
                Dictionary<string, object> user = d.TryGetValue("user", out v) ? Dict(v) : null;
                if (at.Length == 0 && signup && user != null)
                {
                    res.Ok = true;
                    res.NeedsConfirmation = true;
                    res.UserId = Str(user, "id");
                    res.Email = Str(user, "email");
                    return res;
                }
                if (at.Length == 0) { res.Error = "未返回访问令牌"; return res; }
                res.Ok = true;
                res.AccessToken = at;
                res.RefreshToken = rt;
                long expiresAt = 0;
                if (d.TryGetValue("expires_at", out v) && v != null) expiresAt = ToLong(v, 0);
                if (expiresAt <= 0)
                {
                    long expiresIn = d.TryGetValue("expires_in", out v) && v != null ? ToLong(v, 3600) : 3600;
                    expiresAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + expiresIn - 30;
                }
                res.ExpiresAtUnix = expiresAt;
                if (user != null)
                {
                    res.UserId = Str(user, "id");
                    res.Email = Str(user, "email");
                }
                return res;
            }
            catch (Exception ex)
            {
                res.Error = "响应解析失败: " + ex.Message;
                return res;
            }
        }

        public static CloudAuthResult SignUp(string email, string password)
        {
            CloudClient c = new CloudClient();
            string err; int status;
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["email"] = email;
            body["password"] = password;
            string raw = c.Send("POST", "/auth/v1/signup", body, false, null, out err, out status);
            return ParseAuth(raw, status, err, true);
        }

        public static CloudAuthResult SignIn(string email, string password)
        {
            CloudClient c = new CloudClient();
            string err; int status;
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["email"] = email;
            body["password"] = password;
            string raw = c.Send("POST", "/auth/v1/token?grant_type=password", body, false, null, out err, out status);
            return ParseAuth(raw, status, err, false);
        }

        public static CloudAuthResult Refresh(string refreshToken)
        {
            CloudClient c = new CloudClient();
            string err; int status;
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["refresh_token"] = refreshToken;
            string raw = c.Send("POST", "/auth/v1/token?grant_type=refresh_token", body, false, null, out err, out status);
            return ParseAuth(raw, status, err, false);
        }

        public bool SignOut(out string error)
        {
            int status;
            Send("POST", "/auth/v1/logout", new Dictionary<string, object>(), true, null, out error, out status);
            return status >= 200 && status < 300;
        }

        public CloudSettingsResult GetSettings(string userId)
        {
            CloudSettingsResult res = new CloudSettingsResult();
            string err; int status;
            string raw = Send("GET", "/rest/v1/user_settings?select=config,updated_at&user_id=eq." + Uri.EscapeDataString(userId), null, true, null, out err, out status);
            if (status < 200 || status >= 300) { res.Error = err; return res; }
            try
            {
                IList arr = ListObj(NewSer().DeserializeObject(raw));
                if (arr == null || arr.Count == 0) { res.Ok = true; res.Found = false; return res; }
                Dictionary<string, object> row = Dict(arr[0]);
                if (row == null) { res.Ok = true; return res; }
                res.Ok = true;
                res.Found = true;
                object v;
                res.Config = row.TryGetValue("config", out v) ? Dict(v) : null;
                res.UpdatedAtRaw = Str(row, "updated_at");
                DateTimeOffset dto;
                if (DateTimeOffset.TryParse(res.UpdatedAtRaw, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dto))
                    res.UpdatedAtUnix = dto.ToUnixTimeSeconds();
                return res;
            }
            catch (Exception ex) { res.Error = ex.Message; return res; }
        }

        public bool PutSettings(string userId, Dictionary<string, object> config, out string error)
        {
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["user_id"] = userId;
            body["config"] = config ?? new Dictionary<string, object>();
            Dictionary<string, string> extra = new Dictionary<string, string>();
            extra["Prefer"] = "resolution=merge-duplicates,return=representation";
            int status;
            Send("POST", "/rest/v1/user_settings?on_conflict=user_id", body, true, extra, out error, out status);
            return status >= 200 && status < 300;
        }

        public int IngestEvents(List<Dictionary<string, object>> events, List<Dictionary<string, object>> tracks, out string error)
        {
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["p_events"] = events ?? new List<Dictionary<string, object>>();
            body["p_tracks"] = tracks ?? new List<Dictionary<string, object>>();
            int status;
            string raw = Send("POST", "/rest/v1/rpc/ingest_play_events", body, true, null, out error, out status);
            if (status < 200 || status >= 300) return -1;
            try { return (int)ToLong(NewSer().DeserializeObject(raw), 0); }
            catch { return 0; }
        }

        public List<CloudRecItem> GetRecommendations(string trackKey, int limit, out string error)
        {
            List<CloudRecItem> list = new List<CloudRecItem>();
            error = "";
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["p_track"] = trackKey;
            body["p_limit"] = limit;
            int status;
            string raw = Send("POST", "/rest/v1/rpc/next_track_recommendations", body, true, null, out error, out status);
            if (status < 200 || status >= 300) return list;
            try
            {
                IList arr = ListObj(NewSer().DeserializeObject(raw));
                if (arr != null)
                {
                    foreach (object o in arr)
                    {
                        Dictionary<string, object> d = Dict(o);
                        if (d == null) continue;
                        CloudRecItem item = new CloudRecItem();
                        item.NextTrackKey = Str(d, "next_track_key");
                        item.Title = Str(d, "title");
                        item.Artist = Str(d, "artist");
                        object v;
                        item.Bpm = d.TryGetValue("bpm", out v) ? ToDouble(v, 0) : 0;
                        item.Key = Str(d, "key");
                        item.Count = d.TryGetValue("n", out v) ? ToLong(v, 0) : 0;
                        item.DjCount = d.TryGetValue("dj_count", out v) ? ToLong(v, 0) : 0;
                        item.Share = d.TryGetValue("share", out v) ? ToDouble(v, 0) : 0;
                        item.AvgSeconds = d.TryGetValue("avg_seconds", out v) ? ToDouble(v, -1) : -1;
                        if (item.NextTrackKey.Length > 0) list.Add(item);
                    }
                }
            }
            catch (Exception ex) { error = ex.Message; }
            return list;
        }

        private static List<Dictionary<string, object>> SerializeSetItems(List<SetItem> items)
        {
            List<Dictionary<string, object>> res = new List<Dictionary<string, object>>();
            if (items == null) return res;
            foreach (SetItem it in items)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["track_key"] = it.TrackKey ?? "";
                d["title"] = it.Title ?? "";
                d["artist"] = it.Artist ?? "";
                d["album"] = it.Album ?? "";
                d["bpm"] = it.Bpm;
                d["key"] = it.Key ?? "";
                d["length_seconds"] = it.LengthSeconds;
                d["play_seconds"] = it.PlaySeconds;
                res.Add(d);
            }
            return res;
        }

        private static List<SetItem> ParseSetItems(object value)
        {
            List<SetItem> res = new List<SetItem>();
            IList arr = ListObj(value);
            if (arr == null) return res;
            foreach (object o in arr)
            {
                Dictionary<string, object> d = Dict(o);
                if (d == null) continue;
                SetItem it = new SetItem();
                it.TrackKey = Str(d, "track_key");
                it.Title = Str(d, "title");
                it.Artist = Str(d, "artist");
                it.Album = Str(d, "album");
                object v;
                it.Bpm = d.TryGetValue("bpm", out v) ? ToDouble(v, 0) : 0;
                it.Key = Str(d, "key");
                it.LengthSeconds = d.TryGetValue("length_seconds", out v) ? ToDouble(v, 0) : 0;
                it.PlaySeconds = d.TryGetValue("play_seconds", out v) ? ToDouble(v, 180) : 180;
                if (it.TrackKey.Length == 0 && it.Title.Length == 0) continue;
                res.Add(it);
            }
            return res;
        }

        private static CloudSetInfo ParseSet(Dictionary<string, object> d)
        {
            if (d == null) return null;
            CloudSetInfo s = new CloudSetInfo();
            s.Id = Str(d, "id");
            s.Title = Str(d, "title");
            s.Description = Str(d, "description");
            s.Style = Str(d, "style");
            s.AuthorName = Str(d, "author_name");
            object v;
            s.IsPublic = d.TryGetValue("is_public", out v) && ToBool(v);
            s.Items = ParseSetItems(d.TryGetValue("items", out v) ? v : null);
            s.UpdatedAtRaw = Str(d, "updated_at");
            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(s.UpdatedAtRaw, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dto))
                s.UpdatedAtUnix = dto.ToUnixTimeSeconds();
            s.PublishedAtRaw = Str(d, "published_at");
            return s;
        }

        private const string SetSelect = "id,title,description,style,author_name,is_public,items,updated_at,published_at";

        public string PublishSet(MixSet set, string userId, out string error)
        {
            error = "";
            Dictionary<string, object> body = new Dictionary<string, object>();
            body["title"] = set.Title ?? "";
            body["description"] = set.Description ?? "";
            body["style"] = set.Style ?? "";
            body["author_name"] = set.Author ?? "";
            body["is_public"] = set.IsPublic;
            body["items"] = SerializeSetItems(set.Items);
            body["published_at"] = set.IsPublic ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) : null;
            bool update = !string.IsNullOrEmpty(set.CloudId);
            if (!update) body["user_id"] = userId;
            Dictionary<string, string> extra = new Dictionary<string, string>();
            extra["Prefer"] = "return=representation";
            int status;
            string raw = Send(update ? "PATCH" : "POST",
                update ? "/rest/v1/sets?id=eq." + Uri.EscapeDataString(set.CloudId) : "/rest/v1/sets",
                body, true, extra, out error, out status);
            if (status < 200 || status >= 300) return "";
            try
            {
                IList arr = ListObj(NewSer().DeserializeObject(raw));
                if (arr != null && arr.Count > 0)
                {
                    Dictionary<string, object> d = Dict(arr[0]);
                    return Str(d, "id");
                }
            }
            catch { }
            return update ? set.CloudId : "";
        }

        public bool DeleteSet(string cloudId, out string error)
        {
            int status;
            Send("DELETE", "/rest/v1/sets?id=eq." + Uri.EscapeDataString(cloudId), null, true, null, out error, out status);
            return status >= 200 && status < 300;
        }

        public List<CloudSetInfo> ListPublicSets(int limit, out string error)
        {
            List<CloudSetInfo> res = new List<CloudSetInfo>();
            string err; int status;
            string raw = Send("GET", "/rest/v1/sets?select=" + SetSelect + "&is_public=eq.true&order=updated_at.desc&limit=" +
                Math.Max(1, Math.Min(limit, 100)), null, true, null, out err, out status);
            error = status >= 200 && status < 300 ? "" : err;
            if (status < 200 || status >= 300) return res;
            try
            {
                IList arr = ListObj(NewSer().DeserializeObject(raw));
                if (arr != null)
                    foreach (object o in arr)
                    {
                        CloudSetInfo s = ParseSet(Dict(o));
                        if (s != null) res.Add(s);
                    }
            }
            catch (Exception ex) { error = ex.Message; }
            return res;
        }

        public List<CloudSetInfo> ListMySets(string userId, out string error)
        {
            List<CloudSetInfo> res = new List<CloudSetInfo>();
            string err; int status;
            string raw = Send("GET", "/rest/v1/sets?select=" + SetSelect + "&user_id=eq." +
                Uri.EscapeDataString(userId) + "&order=updated_at.desc", null, true, null, out err, out status);
            error = status >= 200 && status < 300 ? "" : err;
            if (status < 200 || status >= 300) return res;
            try
            {
                IList arr = ListObj(NewSer().DeserializeObject(raw));
                if (arr != null)
                    foreach (object o in arr)
                    {
                        CloudSetInfo s = ParseSet(Dict(o));
                        if (s != null) res.Add(s);
                    }
            }
            catch (Exception ex) { error = ex.Message; }
            return res;
        }
    }
}
