using System;
using System.Collections.Generic;
using System.IO;

static class Rutas {
    static readonly string directorio = AppDomain.CurrentDomain.BaseDirectory;
    static readonly bool portable = File.Exists(Path.Combine(directorio, "portable.flag"));
    static readonly string datos = portable ? Path.Combine(directorio, "data") :
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Linde");

    public static string Reglas { get { return Path.Combine(datos, "anclajes.xml"); } }
    public static string Ajustes { get { return Path.Combine(datos, "ajustes.xml"); } }
    public static string Disposicion { get { return Path.Combine(datos, "disposicion.xml"); } }
    public static string Log { get { return Path.Combine(portable ? datos : Path.GetTempPath(), "linde.log"); } }
    public static string Comprobacion { get { return Path.Combine(datos, "actualizaciones.txt"); } }   // last day the releases were checked

    public static string Historial { get { return Path.Combine(datos, "historial"); } }   // earlier automatic layouts

    // Layouts the user saved under a name, one file each.
    static string DirectorioNombradas { get { return Path.Combine(datos, "disposiciones"); } }

    // A name that is safe as a file name: no path or reserved characters, no trailing dots or spaces.
    public static string NombreLimpio(string nombre) {
        var sb = new System.Text.StringBuilder();
        foreach (char c in (nombre ?? "").Trim())
            sb.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c);
        string limpio = sb.ToString().TrimEnd('.', ' ');
        return limpio.Length > 60 ? limpio.Substring(0, 60).TrimEnd('.', ' ') : limpio;
    }

    public static string DisposicionNombrada(string nombre) {
        return Path.Combine(DirectorioNombradas, NombreLimpio(nombre) + ".xml");
    }

    public static List<string> NombresDisposiciones() {
        var nombres = new List<string>();
        try {
            if (Directory.Exists(DirectorioNombradas))
                foreach (string f in Directory.GetFiles(DirectorioNombradas, "*.xml")) nombres.Add(Path.GetFileNameWithoutExtension(f));
        } catch (Exception) { }
        nombres.Sort(StringComparer.CurrentCultureIgnoreCase);
        return nombres;
    }

    // Copies the rules and settings kept under the previous name; the old folder stays untouched.
    static void Migrar() {
        string anteriores = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "fijar-ventanas");
        if (portable || !Directory.Exists(anteriores)) return;
        foreach (string nombre in new[] { "anclajes.xml", "ajustes.xml" }) {
            string origen = Path.Combine(anteriores, nombre), destino = Path.Combine(datos, nombre);
            if (File.Exists(origen) && !File.Exists(destino)) File.Copy(origen, destino);
        }
    }

    public static void Preparar() {
        Directory.CreateDirectory(datos);
        Migrar();
        if (!portable) return;
        // Test writes here before importing existing pins or accepting shortcut commands.
        using (new FileStream(Path.Combine(datos, Path.GetRandomFileName()), FileMode.CreateNew,
            FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
    }
}
