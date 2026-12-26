// Guarda la IP del servidor y la página de encenderlo cifradas con una contraseña. Sin ella no se puede leer, aunque el archivo sea público.
// PBKDF2-SHA256 (lento a propósito, contra quien pruebe contraseñas) + AES-256 + HMAC-SHA256. Lo usan el programa y poner-clave.ps1.
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

public class Sobre { public int vueltas; public string sal, iv, datos, sello; }

public static class Clave {
    public const int VUELTAS = 600000, MINIMO = 12;
    static byte[] Azar(int n) { var b = new byte[n]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return b; }
    static byte[] Llaves(string clave, byte[] sal, int v) { using (var k = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(clave.Trim().Normalize(NormalizationForm.FormC)), sal, v, HashAlgorithmName.SHA256)) return k.GetBytes(64); }
    static byte[] Sella(byte[] ll, byte[] sal, byte[] iv, byte[] d) { using (var h = new HMACSHA256(ll.Skip(32).ToArray())) return h.ComputeHash(sal.Concat(iv).Concat(d).ToArray()); }
    static Aes Caja(byte[] ll, byte[] iv) { var a = Aes.Create(); a.Mode = CipherMode.CBC; a.Padding = PaddingMode.PKCS7; a.Key = ll.Take(32).ToArray(); a.IV = iv; return a; }
    public static Sobre Cierra(string texto, string clave) {
        byte[] sal = Azar(16), iv = Azar(16), ll = Llaves(clave, sal, VUELTAS), d, t = Encoding.UTF8.GetBytes(texto.PadRight(400)); // siempre igual de largo: ni el tamaño dice nada
        using (var a = Caja(ll, iv)) using (var c = a.CreateEncryptor()) d = c.TransformFinalBlock(t, 0, t.Length);
        return new Sobre { vueltas = VUELTAS, sal = Convert.ToBase64String(sal), iv = Convert.ToBase64String(iv), datos = Convert.ToBase64String(d), sello = Convert.ToBase64String(Sella(ll, sal, iv, d)) };
    }
    /// null si la contraseña no es la correcta.
    public static string Abre(Sobre s, string clave) {
        if (string.IsNullOrWhiteSpace(clave) || s.vueltas < 100000 || s.vueltas > 5000000) return null;
        byte[] sal = Convert.FromBase64String(s.sal), iv = Convert.FromBase64String(s.iv), d = Convert.FromBase64String(s.datos), m = Convert.FromBase64String(s.sello), ll = Llaves(clave, sal, s.vueltas), b = Sella(ll, sal, iv, d);
        int x = b.Length ^ m.Length; for (int i = 0; i < Math.Min(b.Length, m.Length); i++) x |= b[i] ^ m[i]; if (x != 0) return null;
        using (var a = Caja(ll, iv)) using (var c = a.CreateDecryptor()) return Encoding.UTF8.GetString(c.TransformFinalBlock(d, 0, d.Length)).Trim();
    }
}
