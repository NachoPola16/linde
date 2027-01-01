using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using Microsoft.Win32;

// Comportamientos que se pueden desactivar desde la ventana de Ajustes.
sealed class Ajustes {
    public bool Atajo = true, Orden = true, Monitores = true;
    public bool Colocar = true;     // put a window where it was saved when its app opens it again
    public bool AtajosDisposicion;   // Win+Alt+S saves the layout, Win+Alt+R restores it (off by default: shortcuts are shared)
    public bool Todas;      // also record and recover windows that are not pinned
    public bool SoloAlReabrir;   // place a window as it opens only when its program has just started
    public bool DevolverSiempre;   // send a window back to its desktop whenever it opens, not only after signing in
    public bool TodasAbiertas;   // the open windows of the panel: every desktop, not only the current one
    public string Idioma = "";   // code of the interface language; "" follows Windows
    public List<string> Excluidos = new List<string>();   // program names (exe) whose windows the saved layout never touches
    public bool Inicio;     // start with Windows; lives in the registry (see InicioWindows), not in ajustes.xml

    // A copy to change and hand to whoever saves it.
    public Ajustes Copia() {
        var copia = (Ajustes)MemberwiseClone();
        copia.Excluidos = new List<string>(Excluidos);
        return copia;
    }

    public static Ajustes Cargar(string ruta) {
        var ajustes = new Ajustes { Inicio = InicioWindows.Activo() };
        try {
            if (!File.Exists(ruta)) return ajustes;
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(ruta);
            ajustes.Atajo = doc.DocumentElement.GetAttribute("atajo") != "false";
            ajustes.Orden = doc.DocumentElement.GetAttribute("orden") != "false";
            ajustes.Monitores = doc.DocumentElement.GetAttribute("monitores") != "false";
            ajustes.Colocar = doc.DocumentElement.GetAttribute("colocar") != "false";
            ajustes.Todas = doc.DocumentElement.GetAttribute("todas") == "true";
            ajustes.AtajosDisposicion = doc.DocumentElement.GetAttribute("atajosDisposicion") == "true";
            ajustes.SoloAlReabrir = doc.DocumentElement.GetAttribute("soloAlReabrir") == "true";
            ajustes.DevolverSiempre = doc.DocumentElement.GetAttribute("devolver") == "true";
            ajustes.TodasAbiertas = doc.DocumentElement.GetAttribute("abiertas") == "todas";
            ajustes.Idioma = doc.DocumentElement.GetAttribute("idioma");
            foreach (XmlElement e in doc.DocumentElement.SelectNodes("excluido"))
                if (e.InnerText.Trim().Length > 0) ajustes.Excluidos.Add(e.InnerText.Trim());
        } catch (Exception ex) { Principal.Log("No se pudieron leer los ajustes: " + ex.Message); }
        return ajustes;
    }

    public void Guardar(string ruta) {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        var doc = new XmlDocument();
        var raiz = doc.CreateElement("ajustes");
        raiz.SetAttribute("atajo", XmlConvert.ToString(Atajo));
        raiz.SetAttribute("orden", XmlConvert.ToString(Orden));
        raiz.SetAttribute("monitores", XmlConvert.ToString(Monitores));
        raiz.SetAttribute("colocar", XmlConvert.ToString(Colocar));
        raiz.SetAttribute("todas", XmlConvert.ToString(Todas));
        raiz.SetAttribute("atajosDisposicion", XmlConvert.ToString(AtajosDisposicion));
        raiz.SetAttribute("soloAlReabrir", XmlConvert.ToString(SoloAlReabrir));
        raiz.SetAttribute("devolver", XmlConvert.ToString(DevolverSiempre));
        raiz.SetAttribute("abiertas", TodasAbiertas ? "todas" : "");
        raiz.SetAttribute("idioma", Idioma ?? "");
        foreach (string nombre in Excluidos) {
            var e = doc.CreateElement("excluido");
            e.InnerText = nombre;
            raiz.AppendChild(e);
        }
        doc.AppendChild(raiz);
        string temporal = ruta + ".tmp";
        doc.Save(temporal);
        if (File.Exists(ruta)) File.Replace(temporal, ruta, null);
        else File.Move(temporal, ruta);
    }
}

// Start with Windows through the user's Run key, like any other per-user app: no administrator rights, and
// Windows lists it in Task Manager > Startup. The installer's own Startup shortcut counts as enabled too.
static class InicioWindows {
    const string ClaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal static string Valor = "Linde";
    internal static string Acceso = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Linde.lnk");

    // Quoted: a path with spaces would otherwise be split into program and arguments.
    internal static string Comando() { return "\"" + System.Windows.Forms.Application.ExecutablePath + "\" --bandeja"; }

    static string Registrado() {
        try {
            using (var clave = Registry.CurrentUser.OpenSubKey(ClaveRun))
                return clave == null ? null : clave.GetValue(Valor) as string;
        } catch (Exception) { return null; }   // a restricted registry reads as "off"
    }

    public static bool Activo() { return Registrado() != null || File.Exists(Acceso); }

    // Returns the state it really ended in.
    public static bool Establecer(bool activar) {
        try {
            if (activar) {
                using (var clave = Registry.CurrentUser.CreateSubKey(ClaveRun))
                    if (clave != null) clave.SetValue(Valor, Comando());
            } else {
                using (var clave = Registry.CurrentUser.OpenSubKey(ClaveRun, true))
                    if (clave != null) clave.DeleteValue(Valor, false);
                if (File.Exists(Acceso)) File.Delete(Acceso);
            }
        } catch (Exception ex) { Principal.Log("No se pudo cambiar el inicio con Windows: " + ex.Message); }
        return Activo();
    }

    // The entry follows the executable: a portable folder that moved or a new install path would leave it dangling.
    public static void Actualizar() {
        string actual = Registrado();
        if (actual != null && actual != Comando()) Establecer(true);
    }
}
