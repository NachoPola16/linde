using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

// Earlier copies of the automatic layout, to go back to how the windows were.
static class Historial {
    const string Formato = "yyyyMMdd-HHmm";
    public const int Horarias = 24, Diarias = 7;

    // The copies of a folder, newest first. Files with any other name are left alone.
    public static List<KeyValuePair<DateTime, string>> Listar(string carpeta) {
        var copias = new List<KeyValuePair<DateTime, string>>();
        if (!Directory.Exists(carpeta)) return copias;
        foreach (string ruta in Directory.GetFiles(carpeta, "*.xml")) {
            DateTime cuando;
            if (DateTime.TryParseExact(Path.GetFileNameWithoutExtension(ruta), Formato, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out cuando))
                copias.Add(new KeyValuePair<DateTime, string>(cuando, ruta));
        }
        copias.Sort((a, b) => b.Key.CompareTo(a.Key));
        return copias;
    }

    // Copies the layout unless the last copy is less than an hour old.
    public static void Archivar(string ruta, string carpeta, DateTime ahora) {
        if (!File.Exists(ruta)) return;
        var copias = Listar(carpeta);
        // A copy dated in the future (the clock was set back) must not stop the history for good.
        if (copias.Count > 0 && Math.Abs((ahora - copias[0].Key).TotalMinutes) < 60) return;
        Directory.CreateDirectory(carpeta);
        File.Copy(ruta, Path.Combine(carpeta, ahora.ToString(Formato, CultureInfo.InvariantCulture) + ".xml"), true);
        var todas = Listar(carpeta);
        var conservar = Conservar(todas.ConvertAll(c => c.Key));
        foreach (var copia in todas)
            if (!conservar.Contains(copia.Key)) File.Delete(copia.Value);
    }

    // Which copies stay: the newest ones, one per hour of use, and the last of each of the latest days.
    internal static HashSet<DateTime> Conservar(List<DateTime> fechas) {
        var orden = new List<DateTime>(fechas);
        orden.Sort((a, b) => b.CompareTo(a));
        var quedan = new HashSet<DateTime>();
        var dias = new HashSet<DateTime>();
        int recientes = 0;
        foreach (DateTime fecha in orden) {
            if (recientes++ < Horarias) quedan.Add(fecha);
            if (dias.Count < Diarias && dias.Add(fecha.Date)) quedan.Add(fecha);
        }
        return quedan;
    }
}
