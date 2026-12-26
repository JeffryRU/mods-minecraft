// Instala MegaWorld desde cero, con los mismos pasos que INSTALAR.bat de la 3.0:
// Java, Forge, mods, configuraciones, opciones de video, servidor y perfil del launcher oficial.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

class Trozo { public string ruta, url, sha256; public long tam; }
class Receta { public string forge, libreria, servidor, ip; public Sobre ipCifrada; /* dentro: la IP y la página de encender */ public Trozo instalador, ajustes; public List<Trozo> extras = new List<Trozo>(); }

static class Instalador {
    public static bool prueba; public static string java;   // solo para las pruebas: ni procesos abiertos ni ajustes de Windows
    static string Mc { get { return Motor.De("tl"); } }
    public static int Ram() { try { return (int)Math.Round(new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory / 1073741824.0); } catch (Exception) { return 8; } }
    public static int Xmx() { int r = Ram(); return r >= 12 ? 6 : r >= 8 ? 5 : 4; }

    public static void Haz(Lista l, Plan p, bool oficial, Action<string, long, long> di, Func<bool> para) {
        var r = l.instalar; string juega = "Abre tu launcher, juega una vez la versión 1.20.1 normal hasta llegar al menú, ciérralo todo y dale otra vez.";
        if (!Directory.Exists(Mc)) throw new Aviso("No encuentro la carpeta de Minecraft. " + juega);
        string lp = Path.Combine(Mc, "launcher_profiles.json"), lt = Path.Combine(Mc, "launcher_profiles_microsoft_store.json");
        if (oficial && !File.Exists(lp) && !File.Exists(lt)) throw new Aviso("No encuentro el launcher oficial. Ábrelo una vez, inicia sesión, ciérralo y dale otra vez.");
        if (!prueba) { var ab = Process.GetProcesses().Select(x => x.ProcessName).Where(x => Regex.IsMatch(x, "^(MinecraftLauncher|Minecraft|TLauncher|SKlauncher|LegacyLauncher|javaw|java)$", RegexOptions.IgnoreCase)).Distinct().ToList(); if (ab.Count > 0) throw new Aviso("Cierra Minecraft y tu launcher (" + string.Join(", ", ab) + ") y dale otra vez. Si no ves nada abierto, reinicia el PC."); }
        string cola = Path.Combine(p.dir, ".megaworld-descargas"); Directory.CreateDirectory(cola); Directory.CreateDirectory(Path.Combine(p.dir, "mods"));
        di("Buscando Java...", 0, 0); var javas = Javas(); string j = java ?? javas.OrderBy(x => Regex.IsMatch(x, "gamma|17") ? 0 : 1).FirstOrDefault(x => Version(x) >= 17); if (j == null) throw new Aviso("No encuentro Java 17. " + juega);
        if (!ConForge(r)) {
            if (!File.Exists(lp)) File.WriteAllText(lp, "{\"profiles\":{},\"settings\":{},\"version\":3}"); // Forge lo necesita y algunos launchers no lo crean
            Forge(r, j, Trae(r.instalador, cola, ".jar", "Bajando Forge", di, para), di, para);
        }
        string aj = Trae(r.ajustes, cola, ".zip", "Bajando las configuraciones", di, para); var ex = r.extras.Select(x => new { x.ruta, f = Trae(x, cola, ".extra", "Bajando shaders", di, para) }).ToList();
        // los mods se bajan primero; lo demas se cambia justo antes de ponerlos, y la version se apunta al final de todo
        Motor.Aplica(l, p, di, para, () => {
            di("Poniendo las configuraciones...", 0, 0); string c = Path.Combine(p.dir, "config"), ca = Path.Combine(p.dir, "config_antes_de_megaworld"); if (Directory.Exists(c) && !Directory.Exists(ca)) Copia(c, ca);
            using (var z = ZipFile.OpenRead(aj)) foreach (var e in z.Entries) { if (e.FullName.EndsWith("/")) continue; string d = Dentro(p.dir, e.FullName); Directory.CreateDirectory(Path.GetDirectoryName(d)); e.ExtractToFile(d, true); }
            foreach (var x in ex) { string d = Dentro(p.dir, x.ruta); Directory.CreateDirectory(Path.GetDirectoryName(d)); File.Copy(x.f, d, true); }
            Opciones(Path.Combine(p.dir, "options.txt"), p.debil); if (!string.IsNullOrEmpty(r.ip)) Servidor(Path.Combine(p.dir, "servers.dat"), r.servidor, r.ip);
            if (oficial) foreach (var f in new[] { lp, lt }) if (File.Exists(f)) Perfil(f, r.forge, p.dir);
            if (!prueba) Grafica(javas);
        });
    }
    /// Una ruta de la lista nunca puede salirse de la carpeta del juego.
    static string Dentro(string dir, string ruta) { string b = Path.GetFullPath(dir).TrimEnd('\\') + "\\", d = Path.GetFullPath(Path.Combine(b, ruta.Replace('/', '\\'))); if (!d.StartsWith(b, StringComparison.OrdinalIgnoreCase)) throw new Aviso("La lista trae un archivo raro. No se cambió nada."); return d; }
    static string Trae(Trozo t, string cola, string fin, string texto, Action<string, long, long> di, Func<bool> para) { string f = Path.Combine(cola, t.sha256 + fin); if (File.Exists(f) && Motor.Sha(f) == t.sha256) return f; long va = 0; Motor.Descarga(t.url, f, t.sha256, t.tam, n => { va += n; di(texto, va, t.tam); }, para); return f; }
    static void Copia(string a, string b) { Directory.CreateDirectory(b); foreach (var f in Directory.GetFiles(a)) File.Copy(f, Path.Combine(b, Path.GetFileName(f))); foreach (var d in Directory.GetDirectories(a)) Copia(d, Path.Combine(b, Path.GetFileName(d))); }

    // ---- Java y Forge
    static IEnumerable<string> Busca(string d, int hondo) { string[] f = null, s = null; try { f = Directory.GetFiles(d, "java.exe"); s = hondo > 0 ? Directory.GetDirectories(d) : new string[0]; } catch (Exception) { yield break; } foreach (var x in f) yield return x; foreach (var x in s) foreach (var y in Busca(x, hondo - 1)) yield return y; }
    static List<string> Javas() {
        Func<Environment.SpecialFolder, string> k = Environment.GetFolderPath; string lo = k(Environment.SpecialFolder.LocalApplicationData), pf = Environment.GetEnvironmentVariable("ProgramW6432") ?? k(Environment.SpecialFolder.ProgramFiles), px = k(Environment.SpecialFolder.ProgramFilesX86), ap = Motor.Datos;
        var r = new[] { Mc + @"\runtime", lo + @"\Packages\Microsoft.4297127D64EC6_8wekyb3d8bbwe\LocalCache\Local\runtime", px + @"\Minecraft Launcher\runtime", pf + @"\Minecraft Launcher\runtime", ap + @"\.tlauncher", Mc + @"\jre", Mc + @"\java", ap + @"\.sklauncher", ap + @"\SKlauncher", lo + @"\SKlauncher", pf + @"\Java", px + @"\Java", pf + @"\Eclipse Adoptium", pf + @"\Zulu", pf + @"\Microsoft", lo + @"\Programs" }.SelectMany(d => Busca(d, 7)).ToList();
        foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';')) try { string f = Path.Combine(d.Trim('"', ' '), "java.exe"); if (File.Exists(f)) r.Add(f); } catch (Exception) { } return r.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    static int Corre(string exe, string args, string dir, int espera, StringBuilder sale, Func<bool> para) {
        using (var q = new Process { StartInfo = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = dir } }) {
            DataReceivedEventHandler h = (o, e) => { if (e.Data != null) lock (sale) sale.AppendLine(e.Data); }; q.OutputDataReceived += h; q.ErrorDataReceived += h; q.Start(); q.BeginOutputReadLine(); q.BeginErrorReadLine();
            for (int t = 0; !q.WaitForExit(500); t += 500) if (para() || t > espera) { try { q.Kill(); } catch (Exception) { } if (para()) throw new OperationCanceledException(); return -1; } q.WaitForExit(); return q.ExitCode;
        }
    }
    static int Version(string exe) { try { var s = new StringBuilder(); Corre(exe, "-version", Path.GetTempPath(), 15000, s, () => false); var m = Regex.Match(s.ToString(), "version \"(\\d+)(?:\\.(\\d+))?"); if (!m.Success) return 0; int v = int.Parse(m.Groups[1].Value); return v == 1 && m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : v; } catch (Exception) { return 0; } }
    static bool ConForge(Receta r) { return File.Exists(Path.Combine(Mc, "versions", r.forge, r.forge + ".json")) && Directory.Exists(Path.Combine(Mc, "libraries", r.libreria.Replace('/', '\\'))); }
    static void Forge(Receta r, string j, string jar, Action<string, long, long> di, Func<bool> para) {
        di("Instalando Forge. Tarda unos minutos...", 0, 0); string t = Path.Combine(Path.GetTempPath(), "megaworld-forge-" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(t); var s = new StringBuilder();
        try { int c = Corre(j, "-jar \"" + jar + "\" --installClient \"" + Mc + "\"", t, 15 * 60000, s, para); if (c != 0 || !ConForge(r)) { try { Directory.CreateDirectory(Motor.Casa); File.WriteAllText(Path.Combine(Motor.Casa, "forge.txt"), s.ToString()); } catch (Exception) { } throw new Aviso("Forge no se instaló bien. Revisa tu internet y dale otra vez."); } }
        finally { try { Directory.Delete(t, true); } catch (Exception) { } }
    }

    // ---- ajustes del juego
    static void Opciones(string f, bool debil) {
        var q = (debil ? "renderDistance:6|simulationDistance:5|graphicsMode:0|particles:2|entityShadows:false|biomeBlendRadius:0|renderClouds:\"false\"|mipmapLevels:0|ao:false|entityDistanceScaling:0.5|enableVsync:false|maxFps:60" : "renderDistance:8|simulationDistance:6|entityShadows:false|biomeBlendRadius:1|renderClouds:\"false\"|enableVsync:false").Split('|');
        bool ya = File.Exists(f); var L = ya ? File.ReadAllLines(f).ToList() : new List<string> { "lang:es_es" }; if (ya) File.Copy(f, f + ".antes-de-megaworld", true);
        foreach (var o in q) { string k = o.Substring(0, o.IndexOf(':') + 1); int i = L.FindIndex(x => x.StartsWith(k)), n; if (i < 0) { L.Add(o); continue; } if (debil || !ya) { L[i] = o; continue; } if (k.EndsWith("Distance:") && int.TryParse(L[i].Substring(k.Length), out n) && n > 12) L[i] = o; } // en un PC normal se respeta lo que ya tenia
        File.WriteAllLines(f, L, new UTF8Encoding(false));
    }
    static void Servidor(string f, string nombre, string ip) {
        if (File.Exists(f)) return; // ya tiene su lista: se le dice la direccion al final
        using (var m = new MemoryStream()) { Action<int> b = x => m.WriteByte((byte)x); Action<string> s = x => { var y = Encoding.UTF8.GetBytes(x); b(y.Length >> 8); b(y.Length & 255); m.Write(y, 0, y.Length); }; b(10); s(""); b(9); s("servers"); b(10); b(0); b(0); b(0); b(1); b(8); s("name"); s(nombre); b(8); s("ip"); s(ip); b(0); b(0); File.WriteAllBytes(f, m.ToArray()); }
    }
    public static bool ServidorPuesto(string dir, string ip) { try { return Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(dir, "servers.dat"))).Contains(ip); } catch (Exception) { return false; } }
    static void Perfil(string f, string forge, string dir) {
        var J = new JavaScriptSerializer { MaxJsonLength = 1 << 26 }; var t = J.Deserialize<Dictionary<string, object>>(File.ReadAllText(f)); object o; if (t == null) t = new Dictionary<string, object>(); var ps = t.TryGetValue("profiles", out o) ? o as Dictionary<string, object> : null; if (ps == null) t["profiles"] = ps = new Dictionary<string, object>();
        string ya = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"), jvm = "-Xmx" + Xmx() + "G -XX:+UseG1GC -XX:+ParallelRefProcEnabled -XX:MaxGCPauseMillis=50 -XX:+UnlockExperimentalVMOptions -XX:+DisableExplicitGC -XX:G1NewSizePercent=30 -XX:G1MaxNewSizePercent=40 -XX:G1HeapRegionSize=8M -XX:G1ReservePercent=20 -XX:G1MixedGCCountTarget=4 -XX:InitiatingHeapOccupancyPercent=15 -XX:G1MixedGCLiveThresholdPercent=90 -XX:SurvivorRatio=32 -XX:MaxTenuringThreshold=1";
        ps["megaworld"] = new Dictionary<string, object> { { "name", "MegaWorld" }, { "type", "custom" }, { "lastVersionId", forge }, { "gameDir", dir }, { "javaArgs", jvm }, { "icon", "Grass" }, { "created", ya }, { "lastUsed", ya } };
        File.Copy(f, f + ".antes-de-megaworld", true); File.WriteAllText(f, J.Serialize(t), new UTF8Encoding(false));
    }
    /// En portatiles con dos tarjetas, que Java use la buena.
    static void Grafica(List<string> javas) { try { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences")) foreach (var j in javas) foreach (var x in new[] { j, Path.Combine(Path.GetDirectoryName(j), "javaw.exe") }) if (File.Exists(x)) k.SetValue(x, "GpuPreference=2;"); } catch (Exception) { } }
}
