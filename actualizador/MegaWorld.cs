// MegaWorld: revisa que el modpack este al dia y lo actualiza. Un solo exe, sin instalar nada (usa el .NET que ya trae Windows 10 y 11).
// Solo toca los .jar de la carpeta mods que son del pack: ni mundos, ni controles, ni opciones, ni los mods que haya puesto cada uno.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("MegaWorld")]
[assembly: System.Reflection.AssemblyProduct("MegaWorld")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

class Aviso : Exception { public Aviso(string m) : base(m) { } }

class Mod { public string id, nombre, archivo, sha256, url; public long tam; public bool opcional; }
class Programa { public int version; public string url, sha256; }
class Lista { public int formato; public string version, minimo, web; public List<string> novedades = new List<string>(), anteriores = new List<string>(), conserva = new List<string>(); public List<Mod> mods = new List<Mod>(); public Programa programa; public Receta instalar; }
class Ajustes { public string tipo, carpeta, launcher, web; public Dictionary<string, bool> debil = new Dictionary<string, bool>(); }

class Plan {
    public string dir; public List<Mod> bajar = new List<Mod>(); public List<string> quitar = new List<string>(); public int tuyos; public bool debil, instala; public string tenia;
    public bool AlDia { get { return bajar.Count == 0 && quitar.Count == 0; } }
    public long Peso { get { return bajar.Sum(m => m.tam); } }
}

static class Motor {
    public const int VERSION = 10; public const int FORMATO = 1;
    public static string Casa = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MegaWorld"), Datos = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    static readonly JavaScriptSerializer J = new JavaScriptSerializer { MaxJsonLength = 1 << 26 };

    // ---- internet
    public static Uri Segura(Uri u) { if (u.Scheme == "https" || (u.IsLoopback && u.Scheme == "http")) return u; throw new Aviso("La lista apunta a un sitio que no es seguro. No se cambió nada."); }
    static HttpWebRequest Pide(Uri u) { var r = (HttpWebRequest)WebRequest.Create(Segura(u)); r.UserAgent = "MegaWorld-actualizador/" + VERSION; r.Timeout = 20000; r.ReadWriteTimeout = 30000; r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate; return r; }
    public static Lista Baja(string url) {
        string t; try { var r = Pide(new Uri(url + (url.Contains("?") ? "&" : "?") + "t=" + DateTime.UtcNow.Ticks)); r.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore); using (var a = r.GetResponse()) using (var s = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) t = s.ReadToEnd(); }
        catch (WebException) { throw new Aviso("No pude conectarme para ver si hay versión nueva. Revisa tu internet y prueba otra vez."); }
        Lista l; try { l = J.Deserialize<Lista>(t); } catch (Exception) { throw new Aviso("La lista de mods llegó dañada. Prueba otra vez en un rato."); }
        if (l == null || l.mods == null || l.mods.Count == 0 || l.formato > FORMATO) throw new Aviso("La lista de mods no se entiende con esta versión del programa. Pide el MegaWorld.exe nuevo.");
        var b = new Uri(url); foreach (var m in l.mods) { if (!Nombre(m.archivo) || !Regex.IsMatch(m.sha256 ?? "", "^[0-9a-f]{64}$")) throw new Aviso("La lista de mods trae un archivo raro. No se cambió nada."); m.url = Segura(new Uri(b, m.url)).ToString(); if (string.IsNullOrEmpty(m.nombre)) m.nombre = m.archivo; }
        if (l.programa != null && !string.IsNullOrEmpty(l.programa.url)) l.programa.url = Segura(new Uri(b, l.programa.url)).ToString();
        if (l.instalar != null) foreach (var t2 in l.instalar.extras.Concat(new[] { l.instalar.instalador, l.instalar.ajustes })) { if (!Regex.IsMatch(t2.sha256 ?? "", "^[0-9a-f]{64}$")) throw new Aviso("La lista de mods trae un archivo raro. No se cambió nada."); t2.url = Segura(new Uri(b, t2.url)).ToString(); }
        return l;
    }
    /// Solo un nombre de archivo .jar normal: nada de carpetas ni rutas.
    static bool Nombre(string f) { return !string.IsNullOrEmpty(f) && f.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) && f.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && f == Path.GetFileName(f) && !f.StartsWith("."); }
    public static string Sha(string f) { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20)) using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }
    public static void Descarga(string url, string destino, string sha, long tam, Action<long> suma, Func<bool> para) {
        for (int v = 1; ; v++) {
            long hecho = 0;
            try {
                using (var a = Pide(new Uri(url)).GetResponse()) using (var s = a.GetResponseStream()) using (var o = new FileStream(destino + ".parte", FileMode.Create, FileAccess.Write)) {
                    var b = new byte[1 << 16]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { if (para()) throw new OperationCanceledException(); o.Write(b, 0, n); hecho += n; suma(n); if (tam > 0 && hecho > tam) break; }
                }
                if (Sha(destino + ".parte") != sha) throw new IOException("llegó dañado");
                if (File.Exists(destino)) File.Delete(destino); File.Move(destino + ".parte", destino); return;
            } catch (OperationCanceledException) { throw; }
            catch (Exception e) { suma(-hecho); if (!(e is WebException || e is IOException)) throw; if (v >= 4) throw new Aviso("No se pudo bajar " + Path.GetFileName(new Uri(url).LocalPath) + ". Revisa tu internet y dale otra vez: lo ya bajado no se pierde."); Thread.Sleep(900 * v); }
        }
    }

    // ---- ajustes de este PC
    public static Ajustes Lee() { try { return J.Deserialize<Ajustes>(File.ReadAllText(Path.Combine(Casa, "ajustes.json"))) ?? new Ajustes(); } catch (Exception) { return new Ajustes(); } }
    public static void Guarda(Ajustes a) { try { Directory.CreateDirectory(Casa); File.WriteAllText(Path.Combine(Casa, "ajustes.json"), J.Serialize(a)); } catch (Exception) { } }

    // ---- donde esta el pack
    public static bool Es(string dir) { try { string m = Path.Combine(dir, "mods"); return Directory.Exists(m) && (File.Exists(Path.Combine(m, ".megaworld-version")) || (Directory.GetFiles(m, "epic-fight-*.jar").Length > 0 && Directory.GetFiles(m, "IceAndFireCE-*.jar").Length > 0)); } catch (Exception) { return false; } }
    public static string Busca(Ajustes a) {
        if (a.carpeta != null && Es(a.carpeta)) return a.carpeta;
        return new[] { "tl", "oficial" }.Where(t => a.tipo == null || a.tipo == t).Select(De).Where(Es).OrderByDescending(d => File.GetLastWriteTime(Path.Combine(d, "mods"))).FirstOrDefault();
    }
    /// Donde lo pone el instalador segun el launcher: los no premium juegan en .minecraft y el oficial en un perfil con su propia carpeta.
    public static string De(string tipo) { return Path.Combine(Datos, tipo == "oficial" ? ".megaworld" : ".minecraft"); }
    /// La instancia de Prism que lleva la marca de MegaWorld. Si hay varias, la ultima cambiada.
    public static string DePrism(string minimo) {
        try { string pr = Prism(); return Directory.GetDirectories(pr).SelectMany(d => new[] { Path.Combine(d, "minecraft"), Path.Combine(d, ".minecraft") }).Where(d => Tiene(d) != null && !Menor(Tiene(d), minimo)).OrderByDescending(d => File.GetLastWriteTime(Path.Combine(d, "mods", ".megaworld-version"))).FirstOrDefault(); } catch (Exception) { return null; }
    }
    public static string Prism() { string b = Path.Combine(Datos, "PrismLauncher"), i = "instances"; try { var l = File.ReadAllLines(Path.Combine(b, "prismlauncher.cfg")).FirstOrDefault(x => x.StartsWith("InstanceDir=")); if (l != null && l.Length > 12) i = l.Substring(12).Trim(); } catch (Exception) { } return Path.Combine(b, i); }
    /// Busca un programa por su nombre en el menu Inicio (tambien los de la tienda de Windows).
    public static string EnInicio(string patron) {
        try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); foreach (dynamic i in sh.NameSpace("shell:AppsFolder").Items()) if (Regex.IsMatch((string)i.Name, patron, RegexOptions.IgnoreCase)) return "shell:AppsFolder\\" + (string)i.Path; } catch (Exception) { }
        return null;
    }
    /// Si eligen la carpeta mods o la de la instancia de Prism, se entiende igual.
    public static string Ajusta(string d) { foreach (var c in new[] { d, Path.GetDirectoryName(d), Path.Combine(d, ".minecraft"), Path.Combine(d, "minecraft") }) if (c != null && Es(c)) return c; return null; }
    public static string Tiene(string dir) { try { return File.ReadAllText(Path.Combine(dir, "mods", ".megaworld-version")).Trim(); } catch (Exception) { return null; } }
    static int[] Num(string v) { return (v ?? "").Split('.').Select(x => { int n; return int.TryParse(x, out n) ? n : 0; }).ToArray(); }
    public static bool Menor(string a, string b) { var x = Num(a); var y = Num(b); for (int i = 0; i < Math.Max(x.Length, y.Length); i++) { int p = i < x.Length ? x[i] : 0, q = i < y.Length ? y[i] : 0; if (p != q) return p < q; } return false; }

    // ---- que hay y que falta
    static string Id(string jar) { try { using (var z = ZipFile.OpenRead(jar)) { var e = z.GetEntry("META-INF/mods.toml"); if (e == null) return ""; using (var s = new StreamReader(e.Open())) { string t = s.ReadToEnd(); int i = t.IndexOf("[[mods]]"); if (i < 0) return ""; var m = Regex.Match(t.Substring(i), "^\\s*modId\\s*=\\s*[\"']([^\"']+)[\"']", RegexOptions.Multiline); return m.Success ? m.Groups[1].Value : ""; } } } catch (Exception) { return ""; } }
    class Visto { public string sha, id; }
    static Dictionary<string, Visto> memoria; static string Ficha(FileInfo f) { return f.FullName.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks; }
    public static Plan Mira(Lista l, string dir, bool? debil, bool instala = false) {
        var p = new Plan { dir = dir, tenia = Tiene(dir), instala = instala };
        if (!instala && !string.IsNullOrEmpty(l.minimo) && Menor(p.tenia, l.minimo)) throw new Aviso("Tienes un MegaWorld anterior a la " + l.minimo + ". Desde esa carpeta no lo puedo pasar solo: elige TLauncher o Minecraft normal y te instalo la nueva.");
        string mods = Path.Combine(dir, "mods"), guarda = Path.Combine(Casa, "vistos.json"); if (memoria == null) try { memoria = J.Deserialize<Dictionary<string, Visto>>(File.ReadAllText(guarda)); } catch (Exception) { } if (memoria == null) memoria = new Dictionary<string, Visto>();
        // leer 850 MB cada vez seria lento: lo que no ha cambiado se recuerda
        var hay = new List<KeyValuePair<FileInfo, Visto>>(); var nueva = new Dictionary<string, Visto>(); bool cambio = false;
        foreach (var f in Directory.Exists(mods) ? new DirectoryInfo(mods).GetFiles("*.jar") : new FileInfo[0]) { if (!f.Name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)) continue; Visto v; if (!memoria.TryGetValue(Ficha(f), out v) || v == null || v.sha == null) { v = new Visto { sha = Sha(f.FullName), id = Id(f.FullName) }; cambio = true; } nueva[Ficha(f)] = v; hay.Add(new KeyValuePair<FileInfo, Visto>(f, v)); }
        foreach (var k in memoria) if (!k.Key.StartsWith(mods.ToLowerInvariant() + "\\") && nueva.Count < 4000) nueva[k.Key] = k.Value; memoria = nueva; if (cambio) try { Directory.CreateDirectory(Casa); File.WriteAllText(guarda, J.Serialize(memoria)); } catch (Exception) { }
        var ops = new HashSet<string>(l.mods.Where(m => m.opcional).Select(m => m.id)); p.debil = debil ?? !instala && !hay.Any(h => ops.Contains(h.Value.id));
        var quiero = l.mods.Where(m => !(m.opcional && p.debil)).ToList(); var ids = new HashSet<string>(l.mods.Select(m => m.id).Where(x => !string.IsNullOrEmpty(x))); var viejos = new HashSet<string>(l.anteriores ?? new List<string>(), StringComparer.OrdinalIgnoreCase); foreach (var m in l.mods) viejos.Add(m.archivo);
        var bien = new HashSet<string>(); foreach (var m in quiero) { var c = hay.Where(h => h.Value.sha == m.sha256).OrderBy(h => h.Key.Name.Equals(m.archivo, StringComparison.OrdinalIgnoreCase) ? 0 : 1).FirstOrDefault(); if (c.Key != null) bien.Add(c.Key.FullName); else p.bajar.Add(m); }
        foreach (var h in hay) if (!bien.Contains(h.Key.FullName)) { if (instala && !(l.conserva ?? new List<string>()).Contains(h.Value.id) || viejos.Contains(h.Key.Name) || ids.Contains(h.Value.id)) p.quitar.Add(h.Key.FullName); else if (l.conserva == null || !l.conserva.Contains(h.Value.id)) p.tuyos++; }
        return p;
    }

    // ---- cambiarlo
    /// Un antivirus lo puede tener cogido un momento: solo si sigue asi es que Minecraft esta abierto.
    static bool Libre(string f) { for (int i = 0; ; i++) try { using (new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.None)) return true; } catch (IOException) { if (i == 5) return false; Thread.Sleep(300); } catch (Exception) { return false; } }
    /// Primero se baja y comprueba todo; solo entonces se cambia. Si algo falla a medias, vuelve a quedar como estaba.
    public static void Aplica(Lista l, Plan p, Action<string, long, long> di, Func<bool> para, Action antes = null) {
        string mods = Path.Combine(p.dir, "mods"), cola = Path.Combine(p.dir, ".megaworld-descargas"); var jars = Directory.GetFiles(mods, "*.jar");
        if (p.quitar.Concat(jars.Take(3)).Any(f => !Libre(f))) throw new Aviso("Minecraft está abierto. Ciérralo (y tu launcher también) y dale otra vez. No se cambió nada.");
        Directory.CreateDirectory(cola); long total = p.Peso, va = 0; try { var u = new DriveInfo(Path.GetPathRoot(p.dir)); if (u.AvailableFreeSpace < total + (200L << 20)) throw new Aviso("No hay espacio en el disco: hacen falta " + Mb(total + (200L << 20)) + " libres."); } catch (ArgumentException) { }
        var faltan = new Queue<Mod>(p.bajar); Exception mal = null; int listos = 0; object llave = new object(); Func<Mod, string> lugar = m => Path.Combine(cola, m.sha256 + ".jar");
        Action obrero = () => { while (true) { Mod m; lock (llave) { if (mal != null || faltan.Count == 0) return; m = faltan.Dequeue(); } try { if (File.Exists(lugar(m)) && Sha(lugar(m)) == m.sha256) Interlocked.Add(ref va, m.tam); else Descarga(m.url, lugar(m), m.sha256, m.tam, n => { long q = Interlocked.Add(ref va, n); di("Bajando " + m.nombre, q, total); }, () => mal != null || para()); int k = Interlocked.Increment(ref listos); di("Bajados " + k + " de " + p.bajar.Count, Interlocked.Read(ref va), total); } catch (Exception e) { lock (llave) if (mal == null) mal = e; return; } } };
        var hilos = Enumerable.Range(0, 4).Select(i => { var t = new Thread(() => obrero()) { IsBackground = true }; t.Start(); return t; }).ToList(); foreach (var t in hilos) t.Join(); if (mal != null) { if (mal is Aviso || mal is OperationCanceledException) throw mal; throw new Aviso("No se pudo bajar todo: " + mal.Message); }
        di("Cambiando los mods...", total, total); if (p.quitar.Any(f => File.Exists(f) && !Libre(f))) throw new Aviso("Minecraft se abrió mientras bajaba. Ciérralo y dale otra vez: lo bajado no se pierde.");
        if (antes != null) try { antes(); } catch (Aviso) { throw; } catch (Exception e) { throw new Aviso("No se pudieron poner las configuraciones (" + e.Message + "). Los mods no se tocaron."); }
        string aparte = Path.Combine(p.dir, "mods-viejos-megaworld-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")); var movidos = new List<string[]>(); var puestos = new List<string>();
        try {
            foreach (var f in p.quitar) { Directory.CreateDirectory(aparte); string a = Path.Combine(aparte, Path.GetFileName(f)); File.Move(f, a); movidos.Add(new[] { a, f }); }
            foreach (var m in p.bajar) { string d = Path.Combine(mods, m.archivo); if (File.Exists(d)) throw new IOException("ya hay otro " + m.archivo); File.Move(lugar(m), d); puestos.Add(d); }
            File.WriteAllText(Path.Combine(mods, ".megaworld-version"), l.version + "\r\n", Encoding.ASCII);
        } catch (Exception e) { foreach (var f in puestos) try { File.Delete(f); } catch (Exception) { } foreach (var x in movidos) try { File.Move(x[0], x[1]); } catch (Exception) { } throw new Aviso("No se pudo cambiar los mods (" + e.Message + "). Los dejé como estaban."); }
        try { Directory.Delete(cola, true); } catch (Exception) { }
    }
    public static string Mb(long b) { return b >= 1L << 30 ? (b / 1073741824.0).ToString("0.0") + " GB" : b >= 1 << 20 ? (b >> 20) + " MB" : Math.Max(1, b >> 10) + " KB"; }

    // ---- el programa se cambia a si mismo
    public static bool renovado; // recien cambiado: no se vuelve a intentar, o podria quedarse dando vueltas
    public static bool Renueva(Lista l) {
        if (renovado || l.programa == null || l.programa.version <= VERSION || string.IsNullOrEmpty(l.programa.url)) return false; string yo = Application.ExecutablePath, n = yo + ".nuevo", v = yo + ".viejo";
        try { Descarga(l.programa.url, n, l.programa.sha256, 0, x => { }, () => false); if (File.Exists(v)) File.Delete(v); File.Move(yo, v); try { File.Move(n, yo); } catch (Exception) { File.Move(v, yo); throw; } return true; } catch (Exception) { try { File.Delete(n); } catch (Exception) { } return false; }
    }
    public static void Barre() { try { string v = Application.ExecutablePath + ".viejo"; if (File.Exists(v)) File.Delete(v); } catch (Exception) { } }
}

/// Boton plano con luz al pasar.
class Boton : Control {
    public Color fondo = Color.FromArgb(63, 163, 77), letra = Color.White; public string sub; bool encima, baja;
    public Boton() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true); SetStyle(ControlStyles.StandardDoubleClick, false); Cursor = Cursors.Hand; TabStop = true; }
    protected override void OnMouseEnter(EventArgs e) { encima = true; Invalidate(); base.OnMouseEnter(e); } protected override void OnMouseLeave(EventArgs e) { encima = baja = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { baja = true; Focus(); Invalidate(); base.OnMouseDown(e); } protected override void OnMouseUp(MouseEventArgs e) { baja = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); } protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); } protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; var c = !Enabled ? Color.FromArgb(58, 62, 74) : baja ? ControlPaint.Dark(fondo, .05f) : encima ? ControlPaint.Light(fondo, .35f) : fondo; int b = Math.Max(2, Height / 14); using (var s = new SolidBrush(c)) g.FillRectangle(s, ClientRectangle);
        if (Enabled) { using (var s = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillRectangle(s, 0, 0, Width, b); using (var s = new SolidBrush(Color.FromArgb(80, 0, 0, 0))) g.FillRectangle(s, 0, Height - b, Width, b); }
        if (Focused && Enabled) using (var p = new Pen(Color.FromArgb(150, 255, 255, 255))) g.DrawRectangle(p, 1, 1, Width - 3, Height - 3);
        if (sub != null) { int m = Height / 4, h = Height / 2; TextRenderer.DrawText(g, Text, Font, new Rectangle(m, b, Width - 2 * m, h), letra, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine); using (var f = new Font("Segoe UI", 9.5f)) TextRenderer.DrawText(g, sub, f, new Rectangle(m, h, Width - 2 * m, h - 2 * b), Color.FromArgb(215, 220, 232), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis); return; }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? letra : Color.FromArgb(150, 155, 168), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}
class Barra : Control {
    double v; public double Valor { set { v = Math.Max(0, Math.Min(1, value)); Invalidate(); } }
    public Barra() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; using (var s = new SolidBrush(Color.FromArgb(38, 42, 54))) g.FillRectangle(s, ClientRectangle); int w = (int)(Width * v); if (w < 1) return; var r = new Rectangle(0, 0, w, Height); using (var s = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Color.FromArgb(63, 163, 77), Color.FromArgb(126, 217, 87), 0f)) g.FillRectangle(s, r); using (var s = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(s, 0, 0, w, Math.Max(1, Height / 4)); }
}

class Ventana : Form {
    readonly string url; readonly Ajustes a = Motor.Lee(); Lista lista; Plan plan; float s; readonly Label grande = new Label(), chico = new Label(), pie = new Label(); readonly TextBox nuevo = new TextBox(); readonly Boton boton = new Boton(), carpeta = new Boton(), encender = new Boton(), otra = new Boton(); readonly Boton[] menu = { new Boton(), new Boton(), new Boton() }; readonly CheckBox debil = new CheckBox(); readonly Barra barra = new Barra(); Image arte; bool ocupado, poniendo; volatile bool cierra; Action hace; long pintado; string dicho;
    int P(double x) { return (int)Math.Round(x * s); }
    static readonly Color F = Color.FromArgb(22, 24, 32), T = Color.FromArgb(236, 238, 244), G = Color.FromArgb(160, 167, 184);
    public Ventana(string u, string dir) {
        url = u; if (dir != null) a.carpeta = dir; using (var g = CreateGraphics()) s = g.DpiX / 96f; Text = "MegaWorld"; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(P(640), P(500)); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = F; ForeColor = T; DoubleBuffered = true; Font = new Font("Segoe UI", 9.5f); try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        var r = typeof(Ventana).Assembly.GetManifestResourceStream("arte.png"); if (r != null) arte = Image.FromStream(r);
        Action<Control, double, double, double, double> pon = (c, x, y, w, h) => { c.SetBounds(P(x), P(y), P(w), P(h)); Controls.Add(c); };
        grande.Font = new Font("Segoe UI Semibold", 15f); grande.AutoEllipsis = true; pon(grande, 24, 172, 484, 32); chico.ForeColor = G; pon(chico, 25, 206, 590, 42); pon(barra, 26, 252, 588, 10); barra.Visible = false;
        nuevo.Multiline = true; nuevo.ReadOnly = true; nuevo.BorderStyle = BorderStyle.None; nuevo.BackColor = Color.FromArgb(29, 32, 42); nuevo.ForeColor = Color.FromArgb(205, 210, 222); nuevo.TabStop = false; nuevo.Cursor = Cursors.Default; pon(nuevo, 26, 274, 588, 104);
        boton.Font = new Font("Segoe UI Semibold", 14f); pon(boton, 26, 394, 588, 50); boton.Click += (o, e) => { if (hace != null && !ocupado) hace(); };
        debil.Text = "PC débil (sin mods pesados de imagen y sonido)"; debil.ForeColor = G; debil.FlatStyle = FlatStyle.Flat; debil.Cursor = Cursors.Hand; pon(debil, 27, 456, 312, 26); debil.CheckedChanged += (o, e) => { if (poniendo || ocupado || plan == null) return; a.debil[plan.dir.ToLowerInvariant()] = debil.Checked; Motor.Guarda(a); Revisa(); };
        foreach (var b in new[] { carpeta, encender, otra }) { b.fondo = Color.FromArgb(48, 53, 68); b.letra = T; b.Font = new Font("Segoe UI", 9f); } carpeta.Text = "Cambiar launcher"; pon(carpeta, 482, 455, 132, 28); carpeta.Click += (o, e) => { if (!ocupado) Pregunta(); }; encender.Text = "Encender servidor"; pon(encender, 342, 455, 132, 28); encender.Visible = false; encender.Click += (o, e) => { if (lista == null || ocupado) return; try { if (string.IsNullOrEmpty(lista.web) && a.web == null) using (var d = new Pide(lista.instalar.ipCifrada, s, Icon, "Cancelar")) { if (d.ShowDialog(this) != DialogResult.Yes) return; Sabe(d); } Process.Start(Motor.Segura(new Uri(string.IsNullOrEmpty(lista.web) ? a.web : lista.web)).ToString()); } catch (Exception) { a.web = null; } };
        otra.Text = "Revisar"; pon(otra, 514, 175, 100, 28); otra.Click += (o, e) => Otra(); KeyPreview = true; KeyDown += (o, e) => { if (e.KeyCode == Keys.F5 && otra.Visible) Otra(); };
        var tt = new[] { "TLauncher", "Minecraft normal", "Prism u otro" }; var ss = new[] { "También SKLauncher, Legacy Launcher y otros sin cuenta comprada", "El launcher oficial, con cuenta comprada", "Lo busco en Prism. Si no está, eliges tú la carpeta" }; var kk = new[] { "tl", "oficial", "otro" };
        for (int i = 0; i < 3; i++) { string k = kk[i]; var b = menu[i]; b.Text = tt[i]; b.sub = ss[i]; b.fondo = i == 0 ? Verde : i == 1 ? Azul : Color.FromArgb(66, 72, 92); b.Font = new Font("Segoe UI Semibold", 13f); b.Visible = false; pon(b, 26, 252 + 68 * i, 588, 60); b.Click += (o, e) => Usa(k); }
        debil.Visible = false; Load += (o, e) => { Activate(); if (a.tipo == null && a.carpeta == null) Pregunta(); else Revisa(); }; FormClosing += (o, e) => { cierra = true; };
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; int h = P(156); if (arte != null) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(arte, new Rectangle(0, 0, ClientSize.Width, h)); }
        using (var f = new Font("Segoe UI Black", 30f)) { TextRenderer.DrawText(g, "MEGAWORLD", f, new Point(P(20) + P(2), P(14) + P(3)), Color.FromArgb(20, 16, 34)); TextRenderer.DrawText(g, "MEGAWORLD", f, new Point(P(20), P(14)), Color.White); }
    }
    void Ui(Action x) { try { if (!IsDisposed) BeginInvoke(x); } catch (Exception) { } }
    void Dice(string a1, string b) { grande.Text = a1; chico.Text = b; }
    void Pone(string t, bool on, Color c, Action h) { boton.fondo = c; boton.Text = t; boton.Enabled = on; hace = h; }
    static readonly Color Verde = Color.FromArgb(63, 163, 77), Azul = Color.FromArgb(58, 110, 196), Gris = Color.FromArgb(84, 90, 110);
    void Hilo(Action x) { ocupado = true; debil.Enabled = carpeta.Enabled = otra.Enabled = false; new Thread(() => { try { x(); } catch (OperationCanceledException) { } catch (Exception e) { string m = e is Aviso ? e.Message : "Algo salió mal: " + e.Message; Ui(() => { barra.Visible = false; Dice("No se pudo", m); Pone("Probar otra vez", true, Gris, Revisa); }); } finally { Ui(() => { ocupado = false; debil.Enabled = carpeta.Enabled = otra.Enabled = true; }); } }) { IsBackground = true }.Start(); }
    /// Mira otra vez la lista sin cerrar el programa.
    public void Otra() { if (ocupado) return; Motor.renovado = false; Revisa(); }
    public void Pulsa() { if (hace != null && !ocupado) hace(); }
    public void Falla(string m) { barra.Visible = false; Dice("Algo salió mal", m); Pone("Probar otra vez", true, Gris, Revisa); }
    /// El menu: con que launcher juega. Sale la primera vez y con "Cambiar launcher".
    void Pregunta() { VeMenu(true); Dice("¿Con qué abres Minecraft?", "Solo te lo pregunto esta vez. Luego puedes cambiarlo."); menu[0].Focus(); }
    void VeMenu(bool on) { foreach (var b in menu) b.Visible = on; nuevo.Visible = boton.Visible = carpeta.Visible = otra.Visible = !on; if (on) { barra.Visible = debil.Visible = encender.Visible = false; } }
    public void Usa(string k) { if (ocupado) return; if (k == "otro") { string pr = a.tipo == "otro" ? null : Motor.DePrism("3.0"); if (pr == null) { Elige(); return; } a.tipo = k; a.carpeta = pr; a.launcher = null; Motor.Guarda(a); Revisa(); return; } a.tipo = k; a.carpeta = a.launcher = null; Motor.Guarda(a); Revisa(); }
    static string Nom(string k) { return k == "oficial" ? "Minecraft normal" : k == "tl" ? "TLauncher" : "otro launcher"; }
    void Revisa() {
        VeMenu(false);
        Dice("Revisando...", "Mirando si hay versión nueva."); Pone("Revisando...", false, Gris, null); barra.Visible = false;
        Hilo(() => {
            Motor.Barre(); lista = Motor.Baja(url); if (Motor.Renueva(lista)) { Process.Start(Application.ExecutablePath, "--renovado"); Ui(Close); return; }
            string d = Motor.Busca(a); Ui(() => { nuevo.Text = "Novedades de la " + lista.version + "\r\n" + string.Join("\r\n", (lista.novedades ?? new List<string>()).Select(x => "•  " + x)); nuevo.ScrollBars = nuevo.GetLineFromCharIndex(nuevo.TextLength) > 5 ? ScrollBars.Vertical : ScrollBars.None; encender.Visible = !string.IsNullOrEmpty(lista.web) || (lista.instalar != null && lista.instalar.ipCifrada != null); });
            string otro = a.tipo == "tl" ? "oficial" : a.tipo == "oficial" ? "tl" : null; if (d == null && otro != null && dicho != a.tipo && Motor.Es(Motor.De(otro))) { dicho = a.tipo; Ui(() => { plan = null; debil.Visible = false; Dice("Tu MegaWorld está en " + Nom(otro), "Al instalarlo elegiste " + Nom(otro) + ", no " + Nom(a.tipo) + ". Si lo quieres también en " + Nom(a.tipo) + ", vuelve a elegirlo en \"Cambiar launcher\"."); Pone("Usar " + Nom(otro), true, Azul, () => Usa(otro)); }); return; }
            if (otro != null && lista.instalar != null && (d == null || Motor.Menor(Motor.Tiene(d), lista.minimo))) { string aqui = Motor.De(a.tipo); bool q2; var pi = Motor.Mira(lista, aqui, a.debil.TryGetValue(aqui.ToLowerInvariant(), out q2) && q2, true); bool vieja = d != null; Ui(() => MuestraInstalar(pi, vieja)); return; }
            if (d == null) { Ui(() => { plan = null; debil.Visible = false; Dice("No encuentro MegaWorld", "Si ya lo tienes, dime en qué carpeta está. Si no, elige TLauncher o Minecraft normal en \"Cambiar launcher\" y te lo instalo."); Pone("Elegir carpeta", true, Azul, Elige); }); return; }
            bool q; bool? de = a.debil.TryGetValue(d.ToLowerInvariant(), out q) ? q : (bool?)null; var p = Motor.Mira(lista, d, de); Ui(() => Muestra(p));
        });
    }
    void MuestraInstalar(Plan p, bool vieja) {
        plan = p; poniendo = true; debil.Checked = p.debil; poniendo = false; debil.Visible = true;
        Dice(vieja ? "Pasar tu MegaWorld a la " + lista.version : "Instalar MegaWorld " + lista.version, "Son " + Motor.Mb(p.Peso) + " para " + Nom(a.tipo) + ". Tus mundos y controles no se tocan" + (p.quitar.Count > 0 ? " y los mods que tienes ahora se guardan aparte." : ".") + " Tu PC tiene " + Instalador.Ram() + " GB de RAM."); Pone("Instalar", true, Azul, Instala);
    }
    /// Con la contraseña buena: la IP se usa al instalar y la página se recuerda en este PC.
    void Sabe(Pide d) { lista.instalar.ip = d.ip; if (!string.IsNullOrEmpty(d.web)) { a.web = d.web; Motor.Guarda(a); } }
    void Instala() {
        if (lista.instalar.ipCifrada != null && string.IsNullOrEmpty(lista.instalar.ip)) using (var d = new Pide(lista.instalar.ipCifrada, s, Icon, "Instalar sin servidor")) { var x = d.ShowDialog(this); if (x == DialogResult.Cancel) return; if (x == DialogResult.Yes) Sabe(d); }
        var p = plan; bool of = a.tipo == "oficial"; Dice("Instalando...", "No abras Minecraft hasta que termine."); Pone("Instalando...", false, Gris, null); barra.Valor = 0; barra.Visible = true;
        Hilo(() => { Instalador.Haz(lista, p, of, Avanza, () => cierra); var n = Motor.Mira(lista, p.dir, p.debil); Ui(() => { barra.Visible = false; Muestra(n); if (!n.AlDia) return; grande.Text = "¡Listo! MegaWorld " + lista.version + " instalado"; nuevo.ScrollBars = ScrollBars.None; nuevo.Text = Pasos(lista, p.dir, of); }); });
    }
    public static string Pasos(Lista l, string dir, bool of) {
        var r = l.instalar; string s = of ? "1. En el launcher elige el perfil MegaWorld, abajo a la izquierda." : "1. En tu launcher elige la versión " + r.forge + " y pon " + Instalador.Xmx() + " GB de RAM.";
        s += "\r\n2. El primer arranque tarda de 5 a 10 minutos. No lo cierres."; s += string.IsNullOrEmpty(r.ip) ? "\r\n3. En Multijugador agrega el servidor con la IP que te pasen." : Instalador.ServidorPuesto(dir, r.ip) ? "\r\n3. El servidor " + r.servidor + " ya sale en Multijugador." : "\r\n3. En Multijugador agrega el servidor: " + r.ip;
        return s + "\r\n4. Al entrar, la primera vez: /register contraseña contraseña (8 letras o más).\r\n    Después: /login contraseña";
    }
    void Avanza(string t, long va, long de) { long y = Environment.TickCount; if (de > 0 && Math.Abs(y - Interlocked.Read(ref pintado)) < 80 && va < de) return; Interlocked.Exchange(ref pintado, y); Ui(() => { chico.Text = t + (de > 0 ? "\r\n" + Motor.Mb(va) + " de " + Motor.Mb(de) : ""); barra.Valor = de > 0 ? (double)va / de : 0; }); }
    void Muestra(Plan p) {
        plan = p; poniendo = true; debil.Checked = p.debil; poniendo = false; debil.Visible = lista.mods.Any(m => m.opcional); string extra = p.tuyos > 0 ? " Tienes " + p.tuyos + (p.tuyos == 1 ? " mod tuyo" : " mods tuyos") + ": no se toca" + (p.tuyos == 1 ? "." : "n.") : "";
        if (p.AlDia) { Dice("Todo al día: MegaWorld " + lista.version, "Revisado a las " + DateTime.Now.ToString("HH:mm") + "." + extra + "\r\n" + (a.tipo == "tl" || a.tipo == "oficial" ? Nom(a.tipo) + ": " : "") + p.dir); Pone("Jugar", true, Verde, Juega); }
        else { Dice(p.tenia == lista.version ? "Hay mods que arreglar" : "Hay una versión nueva: MegaWorld " + lista.version, (p.bajar.Count > 0 ? (p.bajar.Count == 1 ? "Falta 1 mod" : "Faltan " + p.bajar.Count + " mods") + " (" + Motor.Mb(p.Peso) + ")." : "Sobran " + p.quitar.Count + " mods viejos.") + " Tus mundos y controles no se tocan." + extra); Pone("Actualizar", true, Azul, Actualiza); }
    }
    void Actualiza() {
        var p = plan; Dice("Actualizando...", "No abras Minecraft hasta que termine."); Pone("Actualizando...", false, Gris, null); barra.Valor = 0; barra.Visible = true;
        Hilo(() => { Motor.Aplica(lista, p, Avanza, () => cierra); bool q; bool? de2 = a.debil.TryGetValue(p.dir.ToLowerInvariant(), out q) ? q : p.debil; var n = Motor.Mira(lista, p.dir, de2); Ui(() => { barra.Visible = false; Muestra(n); if (n.AlDia) grande.Text = "¡Listo! Ya tienes MegaWorld " + lista.version; }); });
    }
    void Elige() { using (var d = new FolderBrowserDialog { Description = "Elige la carpeta donde está tu MegaWorld (la que tiene dentro la carpeta \"mods\").", ShowNewFolderButton = false }) { string pr = Motor.Prism(); if (Directory.Exists(pr)) d.SelectedPath = pr; if (d.ShowDialog(this) != DialogResult.OK) return; string c = Motor.Ajusta(d.SelectedPath); if (c == null) { VeMenu(false); plan = null; Dice("Ahí no está MegaWorld", "Busca la carpeta que tiene dentro \"mods\" con los mods del pack."); Pone("Elegir otra carpeta", true, Azul, Elige); return; } a.carpeta = c; a.tipo = "otro"; a.launcher = null; Motor.Guarda(a); } Revisa(); }
    void Juega() {
        string x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), l = a.launcher != null && File.Exists(a.launcher) ? a.launcher : null; bool of = a.tipo == "oficial" || (a.tipo == null && plan.dir.EndsWith(".megaworld", StringComparison.OrdinalIgnoreCase)), prism = plan.dir.IndexOf("PrismLauncher", StringComparison.OrdinalIgnoreCase) >= 0;
        if (l == null && a.tipo != "otro") l = (of ? new[] { Path.Combine(x86, "Minecraft Launcher", "MinecraftLauncher.exe"), @"C:\XboxGames\Minecraft Launcher\Content\Minecraft.exe" } : new[] { Path.Combine(Motor.Datos, ".minecraft", "TLauncher.exe"), Path.Combine(Motor.Datos, ".tlauncher", "TLauncher.exe") }).FirstOrDefault(File.Exists);
        if (l == null && (a.tipo != "otro" || prism)) l = Motor.EnInicio(prism ? "^Prism ?Launcher$" : of ? "^Minecraft Launcher$" : "^(TLauncher|SK ?launcher|Legacy ?Launcher)\\b");
        if (l == null) using (var d = new OpenFileDialog { Title = "Elige el programa con el que abres Minecraft (solo la primera vez)", Filter = "Programas|*.exe;*.jar;*.lnk", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), DereferenceLinks = false }) { if (d.ShowDialog(this) != DialogResult.OK) return; l = d.FileName; a.launcher = l; Motor.Guarda(a); }
        try { if (l.StartsWith("shell:")) Process.Start("explorer.exe", l); else Process.Start(new ProcessStartInfo(l) { WorkingDirectory = Path.GetDirectoryName(l), UseShellExecute = true }); Close(); } catch (Exception) { a.launcher = null; Motor.Guarda(a); Dice("No pude abrir tu launcher", "Dale otra vez y elige el programa con el que abres Minecraft."); }
    }
}

/// Pregunta la clave del modpack: la que descifra la IP y la página, no la de encender el servidor. Yes: correcta. No: instala sin el servidor.
class Pide : Form {
    public string ip, web; readonly TextBox t = new TextBox(); readonly Label m = new Label(); readonly Boton si = new Boton(), no = new Boton(); bool prueba;
    public Pide(Sobre so, float s, Icon ic, string sin) {
        Func<double, int> P = x => (int)Math.Round(x * s); Text = "MegaWorld"; Icon = ic; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(P(430), P(196)); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent; BackColor = Color.FromArgb(22, 24, 32); ForeColor = Color.FromArgb(236, 238, 244); Font = new Font("Segoe UI", 9.5f);
        var g = new Label { Text = "Clave del modpack", Font = new Font("Segoe UI Semibold", 13f) }; g.SetBounds(P(20), P(14), P(390), P(28)); m.Text = "Te la da quien te pasó el modpack. No es la de la página."; m.ForeColor = Color.FromArgb(160, 167, 184); m.SetBounds(P(21), P(46), P(390), P(22));
        t.UseSystemPasswordChar = true; t.Font = new Font("Segoe UI", 12f); t.BackColor = Color.FromArgb(38, 42, 54); t.ForeColor = ForeColor; t.BorderStyle = BorderStyle.FixedSingle; t.SetBounds(P(22), P(78), P(386), P(30));
        si.Text = "Continuar"; si.Font = new Font("Segoe UI Semibold", 10.5f); si.SetBounds(P(238), P(136), P(170), P(38)); no.Text = sin; no.fondo = Color.FromArgb(48, 53, 68); no.Font = new Font("Segoe UI", 9.5f); no.SetBounds(P(22), P(136), P(170), P(38));
        Controls.AddRange(new Control[] { g, m, t, si, no }); no.Click += (o, e) => { if (!prueba) DialogResult = DialogResult.No; }; Action va = () => {
            if (prueba || t.Text.Trim() == "") return; string c = t.Text; prueba = true; si.Enabled = no.Enabled = t.Enabled = false; m.ForeColor = Color.FromArgb(160, 167, 184); m.Text = "Comprobando...";
            new Thread(() => { string r = null; try { r = Clave.Abre(so, c); } catch (Exception) { } try { BeginInvoke((Action)(() => { prueba = false; si.Enabled = no.Enabled = t.Enabled = true; if (r != null) { var q = r.Split('\n'); ip = q[0].Trim(); web = q.Length > 1 ? q[1].Trim() : null; DialogResult = DialogResult.Yes; return; } m.ForeColor = Color.FromArgb(240, 130, 110); m.Text = "Esa no es la clave. Revisa mayúsculas y espacios."; t.SelectAll(); t.Focus(); })); } catch (Exception) { } }) { IsBackground = true }.Start(); };
        si.Click += (o, e) => va(); t.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; va(); } }; Shown += (o, e) => t.Focus();
    }
}

static class Entrada {
    [STAThread] static int Main(string[] x) {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; ServicePointManager.DefaultConnectionLimit = 8; string url = "@SITIO@", dir = null, foto = null, elige = null, clave = null; int espera = 4000; bool otra = false, inst = false, pulsa = false, solo = false, mira = false; bool? debil = null; for (int i = 0; i < x.Length; i++) { if (x[i] == "--lista") url = x[++i]; else if (x[i] == "--carpeta") dir = x[++i]; else if (x[i] == "--callado") solo = true; else if (x[i] == "--mirar") solo = mira = true; else if (x[i] == "--debil") debil = true; else if (x[i] == "--normal") debil = false; else if (x[i] == "--foto") foto = x[++i]; else if (x[i] == "--pulsar") pulsa = true; else if (x[i] == "--elige") elige = x[++i]; else if (x[i] == "--otra") otra = true; else if (x[i] == "--instalar") inst = true; else if (x[i] == "--espera") espera = int.Parse(x[++i]); else if (x[i] == "--clave") clave = x[++i]; else if (x[i] == "--java") Instalador.java = x[++i]; else if (x[i] == "--raiz") { Instalador.prueba = true; Motor.Datos = Path.GetFullPath(x[++i]); Motor.Casa = Path.Combine(Motor.Datos, "MegaWorld"); } }
        if (solo) return Callado(url, dir, mira, debil, elige, inst, clave);
        bool primero; using (var m = new Mutex(true, "MegaWorldActualizador", out primero)) { if (!primero && foto == null && !Instalador.prueba && !x.Contains("--renovado")) { MessageBox.Show("MegaWorld ya está abierto.", "MegaWorld"); return 0; }
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += (o, e) => { var w = Application.OpenForms.OfType<Ventana>().FirstOrDefault(); if (foto != null) Environment.Exit(9); if (w != null) w.Falla(e.Exception.Message); }; Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Motor.renovado = x.Contains("--renovado"); var v = new Ventana(url, dir); if (foto != null) { var t = new System.Windows.Forms.Timer { Interval = espera }; t.Tick += (o, e) => { if (elige != null) { v.Usa(elige); elige = null; return; } if (otra) { otra = false; v.Otra(); return; } if (pulsa) { pulsa = false; v.Pulsa(); return; } t.Stop(); var w = Application.OpenForms[Application.OpenForms.Count - 1]; using (var b = new Bitmap(w.Width, w.Height)) { w.DrawToBitmap(b, new Rectangle(0, 0, w.Width, w.Height)); b.Save(foto); } Environment.Exit(0); }; v.Shown += (o, e) => t.Start(); } Application.Run(v); }
        return 0;
    }
    /// Sin ventana, para las pruebas: escribe lo que haria (o lo hace) y sale con 0 si queda al dia.
    static int Callado(string url, string dir, bool mira, bool? debil, string tipo, bool inst, string clave) {
        try { var l = Motor.Baja(url); if (inst) { if (clave != null && l.instalar.ipCifrada != null) { l.instalar.ip = Clave.Abre(l.instalar.ipCifrada, clave); if (l.instalar.ip == null) throw new Aviso("Esa no es la clave del modpack."); l.instalar.ip = l.instalar.ip.Split('\n')[0].Trim(); } string di = Motor.De(tipo); var pi = Motor.Mira(l, di, debil, true); string u = null; Instalador.Haz(l, pi, tipo == "oficial", (a, b, c) => { if (c == 0 && a != u) Console.WriteLine(u = a); }, () => false); pi = Motor.Mira(l, di, pi.debil); Console.WriteLine((pi.AlDia ? "INSTALADO " + l.version : "SIGUE MAL") + "\r\n" + Ventana.Pasos(l, di, tipo == "oficial")); return pi.AlDia ? 0 : 3; } var aj = Motor.Lee(); if (tipo != null) { aj.tipo = tipo; aj.carpeta = null; } dir = dir ?? Motor.Busca(aj); if (dir == null || !Motor.Es(dir)) throw new Aviso("No encuentro MegaWorld"); var p = Motor.Mira(l, dir, debil); Console.WriteLine("tenia " + p.tenia + " bajar " + p.bajar.Count + " (" + Motor.Mb(p.Peso) + ") quitar " + p.quitar.Count + " tuyos " + p.tuyos + " debil " + p.debil); foreach (var m in p.bajar) Console.WriteLine("  + " + m.archivo); foreach (var f in p.quitar) Console.WriteLine("  - " + Path.GetFileName(f)); if (mira) return p.AlDia ? 0 : 2; if (!p.AlDia) Motor.Aplica(l, p, (a, b, c) => { }, () => false); p = Motor.Mira(l, dir, p.debil); Console.WriteLine(p.AlDia ? "AL DIA " + l.version : "SIGUE MAL"); return p.AlDia ? 0 : 3; }
        catch (Aviso e) { Console.WriteLine("AVISO: " + e.Message); return 1; }
    }
}
