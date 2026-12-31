using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

// Shared with the game's F5 panel. All numeric indexes here follow graphics_settings.cpp.
internal sealed class GraphicsOptions {
    public static readonly int[] Samples = { 1, 2, 4, 8 };
    public static readonly int[] Rates = { 0, 60, 90, 120, 144 };
    public int width = 1280, height = 720, scale = 3, aspect, filter = 2, msaa, fps;
    public bool fullscreen, vsync = true, threePoint = true;

    static int Number(Dictionary<string, object> map, string key, int fallback, int min, int max) {
        object raw;
        if (!map.TryGetValue(key, out raw) || !(raw is int)) return fallback;
        int n = (int)raw;
        return min <= n && n <= max ? n : fallback;
    }

    static bool Flag(Dictionary<string, object> map, string key, bool fallback) {
        object raw;
        return map.TryGetValue(key, out raw) && raw is bool ? (bool)raw : fallback;
    }

    public static GraphicsOptions Read(string path) {
        Dictionary<string,object> m = SettingsStore.Read(path);
        return new GraphicsOptions {
            width = Number(m, "window_width", 1280, 640, 7680),
            height = Number(m, "window_height", 720, 480, 4320),
            scale = Number(m, "render_scale", 3, 0, 6),
            aspect = Number(m, "aspect_ratio", 0, 0, 3),
            filter = Number(m, "output_filter", 2, 0, 2),
            msaa = Math.Max(0, Array.IndexOf(Samples, Number(m, "msaa_samples", 1, 1, 8))),
            fps = Math.Max(0, Array.IndexOf(Rates, Number(m, "render_fps", 0, 0, 144))),
            fullscreen = Flag(m, "fullscreen", false),
            vsync = Flag(m, "vsync", true),
            threePoint = Flag(m, "three_point_filtering", true)
        };
    }

    public void Write(string path) {
        var m = SettingsStore.Read(path);
        m["version"] = 1;
        m["window_width"] = width;
        m["window_height"] = height;
        m["render_scale"] = scale;
        m["aspect_ratio"] = aspect;
        m["output_filter"] = filter;
        m["msaa_samples"] = Samples[msaa];
        m["render_fps"] = Rates[fps];
        m["fullscreen"] = fullscreen;
        m["vsync"] = vsync;
        m["three_point_filtering"] = threePoint;
        SettingsStore.Save(path, m);
    }
}

internal static class SettingsStore {
    public static Dictionary<string,object> Read(string path) {
        if (!File.Exists(path)) return new Dictionary<string,object>();
        try {
            return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(path))
                ?? new Dictionary<string,object>();
        } catch (Exception error) {
            throw new InvalidDataException("Could not read " + path + ". Check the file or rename it to reset settings.", error);
        }
    }

    public static void Save(string path, Dictionary<string,object> data) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(data) + Environment.NewLine, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        } finally {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}

internal sealed class Session {
    public const string GameName = "DuckDodgers.exe";
    public static readonly string[] GuideNames = { "Xbox", "PS5", "N64" };
    public const string Hash = "2BBFE0CFC6AFF7B623AE53673B8F91E9008CC5749FE07920712E0D0F9ABE3FC5";
    public string game, rom = "";
    public int guide;
    public int leftZone=15,rightZone=15;
    static int Zone(Dictionary<string,object> m,string key){
        object n;
        return m.TryGetValue(key,out n)&& n is int?Math.Min(50,Math.Max(0,(int)n)):15;
    }
    public bool upscale;
    public readonly HashSet<string> packs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public string Mods {get{return Path.Combine(Folder,"Mods");}}
    public List<string> Installed() {
        var list=new List<string>();
        if(!Directory.Exists(Mods))return list;
        foreach(string p in Directory.EnumerateFileSystemEntries(Mods)){
            var ext=Path.GetExtension(p).ToLowerInvariant();
            if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0) continue;
            if(File.Exists(Path.Combine(p,"rt64.json")) || (File.Exists(p) && (ext==".rtz" || ext==".zip")))
                list.Add(Path.GetFileName(p));
        }
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }
    public GraphicsOptions graphics = new GraphicsOptions();
    readonly string root, prefs;
    public string Folder { get { return Path.GetDirectoryName(game); } }
    public string Data {
        get {
            string overrideDir = Environment.GetEnvironmentVariable("DUCK_USER_DATA");
            return String.IsNullOrEmpty(overrideDir) ? Path.Combine(Folder, "userdata") :
                Path.GetFullPath(Path.Combine(Folder, overrideDir));
        }
    }
    public string GraphicsFile { get { return Path.Combine(Data, "graphics.json"); } }
    public string Log { get { return Path.Combine(Folder, "game.log"); } }
    public bool HasGame { get { return File.Exists(game); } }
    public bool HasRom { get { return File.Exists(rom); } }

    public Session(string directory) {
        root = Path.GetFullPath(directory);
        game = Path.Combine(root, GameName);
        prefs = Path.Combine(root, "launcher.json");
    }
    public static bool Supported(string candidate) {
        try {
            if (!String.Equals(Path.GetExtension(candidate), ".z64", StringComparison.OrdinalIgnoreCase)
                || !File.Exists(candidate) || new FileInfo(candidate).Length != 0x1000000) return false;
            using (var input = File.OpenRead(candidate))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "") == Hash;
        } catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public void Load() {
        var saved = SettingsStore.Read(prefs);
        object val;
        if (saved.TryGetValue("guide", out val)) guide = Math.Max(0, Array.IndexOf(GuideNames, val as string));
        leftZone=Zone(saved,"leftZone"); rightZone=Zone(saved,"rightZone");
        upscale=saved.TryGetValue("upscale4k",out val) && val is bool && (bool)val;
        if(saved.TryGetValue("packs",out val) && val is System.Collections.IEnumerable && !(val is string))
            foreach(object id in (System.Collections.IEnumerable)val) if(id is string)packs.Add((string)id);
        if (saved.TryGetValue("rom", out val) && val is string && Supported((string)val)) rom = (string)val;
        LoadGame();
    }

    public void LoadGame() {
        if (!HasRom) {
            string dir = Path.Combine(Folder, "roms");
            if (Directory.Exists(dir)) {
                foreach (string f in Directory.EnumerateFiles(dir, "*.z64")) {
                    if (Supported(f)) { rom = f; break; }
                }
            }
        }
        graphics = GraphicsOptions.Read(GraphicsFile);
    }

    public void Save() {
        var saved = new Dictionary<string,object>();
        saved["guide"] = GuideNames[guide];
        saved["leftZone"]=leftZone;saved["rightZone"]=rightZone;
        saved["upscale4k"]=upscale;
        saved["packs"]=new List<string>(packs);
        if (!String.IsNullOrEmpty(rom)) saved["rom"] = rom;
        graphics.Write(GraphicsFile);
        SettingsStore.Save(prefs, saved);
    }

    public ProcessStartInfo Command() {
        if (!HasGame) throw new FileNotFoundException("Keep DuckDodgers.exe together with DuckLauncher.exe. Extract the full ZIP into one folder.");
        if (!Supported(rom)) throw new InvalidDataException("Choose the original USA multilingual 16 MiB .z64 file.");
        return VerifiedCommand();
    }
    // Launcher has already verified this ROM on a worker thread.
    internal ProcessStartInfo VerifiedCommand() {
        var info = new ProcessStartInfo(game, "\"" + Path.GetFullPath(rom) + "\"") {
            WorkingDirectory = Folder,
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true
        };
        // Pass per-process options only. Never change the global environment.
        foreach(string key in new[]{"DUCK_TRACE","DUCK_TEXTURE_4K","DUCK_PACKS"})info.EnvironmentVariables.Remove(key);
        info.EnvironmentVariables["DUCK_LEFT_ZONE"]=leftZone.ToString();
        info.EnvironmentVariables["DUCK_RIGHT_ZONE"]=rightZone.ToString();
        if(upscale)info.EnvironmentVariables["DUCK_TEXTURE_4K"]="1";
        var enabled=Installed().FindAll(packs.Contains);
        if(enabled.Count>64)throw new InvalidOperationException("Enable at most 64 texture packs at once.");
        if(enabled.Count>0)info.EnvironmentVariables["DUCK_PACKS"]=String.Join("|",enabled);
        return info;
    }
}
