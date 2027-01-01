using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

// Positions of application windows, remembered per monitor arrangement, and saved layouts.
sealed class Disposicion {
    internal sealed class Sitio {
        public int L, T, W, H;
        public bool Maximizada;
        public bool Minimizada;          // it was minimized the last time it was seen (the user's choice, not ours to undo)
        public WINDOWPLACEMENT Wp;
        public string Exe, Clase, Titulo;
        public uint Pid;
        public string Mon;               // identity of the monitor the window was on (null in layouts saved by earlier versions)
        public int Ox, Oy;               // where that monitor's top-left corner was then
        public Guid Escritorio;          // virtual desktop it was on (empty in layouts saved by earlier versions)
        public string NombreEscritorio;  // desktop name, which survives a restart ("" in layouts saved by earlier versions)
        public int IndiceEscritorio;     // 1-based desktop position as a fallback (0 unknown)

        // The same place after its monitor moved by (dx, dy) in the virtual screen.
        public Sitio Desplazado(int dx, int dy) {
            var c = (Sitio)MemberwiseClone();
            c.L += dx; c.T += dy;
            c.Wp.rcNormalPosition.Left += dx; c.Wp.rcNormalPosition.Right += dx;
            c.Wp.rcNormalPosition.Top += dy; c.Wp.rcNormalPosition.Bottom += dy;
            return c;
        }
    }

    // Programs (file names) the saved layout leaves alone: not saved, not read back, never moved by it.
    public HashSet<string> Excluidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    internal bool EsExcluido(string exe) {
        return Excluidos.Count > 0 && !string.IsNullOrEmpty(exe) && Excluidos.Contains(Path.GetFileName(exe));
    }

    readonly Dictionary<string, Dictionary<long, Sitio>> memoria = new Dictionary<string, Dictionary<long, Sitio>>();
    // Where the connected monitors are; tests replace it.
    public Func<List<Pantalla>> FuentePantallas = Pantallas.Leer;
    // The virtual desktop of a window, and the way back to it; tests replace them.
    public Func<IntPtr, Guid> EscritorioDe = delegate { return Guid.Empty; };
    public Func<Guid, string> NombreDe = delegate { return ""; };          // current name of a desktop ("" unknown)
    public Func<Guid, int> IndiceDe = delegate { return 0; };              // current 1-based position (0 unknown)
    // Whether the current desktop list is known; without it a saved GUID is kept as it was.
    public Func<bool> HayLista = delegate { return false; };
    // Current GUID for a desktop saved by name and position; Guid.Empty when it cannot be recognised.
    public Func<string, int, Guid> ResolverEscritorio = delegate { return Guid.Empty; };
    public Func<IntPtr, Guid, bool> MoverAEscritorio = delegate { return false; };
    public Func<IntPtr, bool> MoverEscritorio = delegate { return true; };   // false for pinned windows, whose pins decide
    readonly Dictionary<string, long> duenios = new Dictionary<string, long>();   // saved place -> the window that took it
    readonly HashSet<long> desminimizadas = new HashSet<long>();   // already brought back during this recovery sequence
    readonly HashSet<string> avisados = new HashSet<string>();    // layouts whose desktop could not be resolved, logged once
    readonly uint procesoPropio =(uint)System.Diagnostics.Process.GetCurrentProcess().Id;

    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint acceso, bool heredar, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(IntPtr h, int banderas, StringBuilder exe, ref int tamano);

    // Includes windows on other virtual desktops (cloaked by the shell), not those hidden by their own app.
    public static bool Elegible(IntPtr h) {
        if (!Nat.IsWindowVisible(h) || Nat.GetWindow(h, 4) != IntPtr.Zero) return false;
        if ((Nat.GetWindowLong(h, -20) & 0x80) != 0) return false;
        int oculta;
        if (Nat.DwmGetWindowAttribute(h, 14, out oculta, 4) == 0 && (oculta & 1) != 0) return false;
        string clase = Clase(h);
        if (clase == ClaseNucleo) return false;
        if (clase == "Shell_TrayWnd" || clase == "Shell_SecondaryTrayWnd" || clase == "Progman" || clase == "WorkerW") return false;
        return Nat.GetWindowText(h, new StringBuilder(2), 2) > 0;
    }

    static string Clase(IntPtr h) {
        var texto = new StringBuilder(256);
        Nat.GetClassName(h, texto, texto.Capacity);
        return texto.ToString();
    }

    static string Titulo(IntPtr h) {
        var texto = new StringBuilder(512);
        Nat.GetWindowText(h, texto, texto.Capacity);
        return texto.ToString();
    }

    static string Exe(uint pid) {
        IntPtr proceso = OpenProcess(0x1000, false, pid);
        if (proceso == IntPtr.Zero) return "";
        try {
            var ruta = new StringBuilder(1024);
            int longitud = ruta.Capacity;
            return QueryFullProcessImageName(proceso, 0, ruta, ref longitud) ? ruta.ToString() : "";
        } finally { CloseHandle(proceso); }
    }

    List<IntPtr> Ventanas(Func<IntPtr, bool> incluir) {
        var lista = new List<IntPtr>();
        Nat.EnumWindows(delegate(IntPtr h, IntPtr l) {
            uint pid;
            Nat.GetWindowThreadProcessId(h, out pid);
            if (pid != procesoPropio && incluir(h) && Elegible(h)) lista.Add(h);
            return true;
        }, IntPtr.Zero);
        return lista;
    }

    // False for a rectangle outside every monitor: apps park helper windows at (-32000,-32000), and putting a
    // real window there would lose it.
    static bool EnPantalla(Sitio s, List<Pantalla> pantallas) {
        return pantallas.Count == 0 || pantallas.Exists(p =>
            s.L < p.R.Right && s.L + s.W > p.R.Left && s.T < p.R.Bottom && s.T + s.H > p.R.Top);
    }

    static void Situar(Sitio s, IntPtr h, List<Pantalla> pantallas) {
        var p = Pantallas.De(h, pantallas);
        if (p == null) return;
        s.Mon = p.Id; s.Ox = p.R.Left; s.Oy = p.R.Top;
    }

    // The saved place translated to where its monitor is now: the same screens can come back in another arrangement.
    static Sitio Desplazar(Sitio s, List<Pantalla> pantallas) {
        if (s.Mon == null) return s;
        var p = pantallas.Find(x => x.Id == s.Mon);
        if (p == null || (p.R.Left == s.Ox && p.R.Top == s.Oy)) return s;
        return s.Desplazado(p.R.Left - s.Ox, p.R.Top - s.Oy);
    }

    // Saved entries for this arrangement. Layouts saved by earlier versions are keyed by coordinates:
    // they are used when nothing matches the monitors' identities.
    List<Sitio> LeerGuardadas(string ruta, string firma, List<Pantalla> pantallas) {
        var guardadas = new List<Sitio>();
        if (!File.Exists(ruta)) return guardadas;
        var doc = Cargar(ruta);
        if (doc == null) return guardadas;
        string antigua = Pantallas.FirmaGeometrica(pantallas);
        bool conIdentidad = false;
        foreach (XmlElement grupo in doc.DocumentElement.SelectNodes("monitores"))
            if (grupo.GetAttribute("firma") == firma) conIdentidad = true;
        foreach (XmlElement grupo in doc.DocumentElement.SelectNodes("monitores")) {
            if (grupo.GetAttribute("firma") != (conIdentidad ? firma : antigua)) continue;
            foreach (XmlElement nodo in grupo.SelectNodes("ventana")) {
                if (nodo.GetAttribute("clase") == ClaseNucleo || EsExcluido(nodo.GetAttribute("exe"))) continue;
                int[] n = Enteros(nodo.GetAttribute("sitio"), 9);
                if (n == null) {
                    Principal.Log("Disposicion: se salta una entrada mal escrita ('" + nodo.GetAttribute("titulo") + "').");
                    continue;
                }
                var s = new Sitio {
                    Exe = nodo.GetAttribute("exe"), Clase = nodo.GetAttribute("clase"), Titulo = nodo.GetAttribute("titulo")
                };
                if (nodo.HasAttribute("escritorio")) {
                    Guid id;
                    if (Guid.TryParse(nodo.GetAttribute("escritorio"), out id)) s.Escritorio = id;
                }
                if (nodo.HasAttribute("nombre")) s.NombreEscritorio = nodo.GetAttribute("nombre");
                int indice;
                if (nodo.HasAttribute("indice") &&
                    int.TryParse(nodo.GetAttribute("indice"), NumberStyles.Integer, CultureInfo.InvariantCulture, out indice))
                    s.IndiceEscritorio = indice;
                s.L = n[0]; s.T = n[1]; s.W = n[2]; s.H = n[3]; s.Maximizada = n[4] == 1;
                s.Wp.length = Marshal.SizeOf(typeof(WINDOWPLACEMENT));
                s.Wp.showCmd = 1;
                s.Wp.rcNormalPosition = new RECT { Left = n[5], Top = n[6], Right = n[7], Bottom = n[8] };
                int[] o = Enteros(nodo.GetAttribute("origen"), 2);
                if (nodo.HasAttribute("monitor") && o != null) {
                    s.Mon = nodo.GetAttribute("monitor"); s.Ox = o[0]; s.Oy = o[1];
                }
                if (EnPantalla(Desplazar(s, pantallas), pantallas)) guardadas.Add(s);
            }
        }
        foreach (var s in guardadas) ResolverGuardada(s);
        return guardadas;
    }

    // A saved desktop GUID is only a cache: after a restart it may be gone, so the name and the
    // position in the list decide. An entry that cannot be recognised stays on the current desktop.
    void ResolverGuardada(Sitio s) {
        if (!HayLista()) return;   // sin la lista actual no se puede saber si el GUID sigue existiendo
        if (s.Escritorio != Guid.Empty) {
            string nombre = NombreDe(s.Escritorio);
            if (!string.IsNullOrEmpty(nombre)) {
                s.NombreEscritorio = nombre;
                int indice = IndiceDe(s.Escritorio);
                if (indice > 0) s.IndiceEscritorio = indice;
                return;
            }
        }
        if (s.Escritorio == Guid.Empty && string.IsNullOrEmpty(s.NombreEscritorio) && s.IndiceEscritorio <= 0) return;
        Guid actual = ResolverEscritorio(s.NombreEscritorio ?? "", s.IndiceEscritorio);
        if (actual != Guid.Empty) {
            s.Escritorio = actual;
            string nombre = NombreDe(actual);
            if (!string.IsNullOrEmpty(nombre)) s.NombreEscritorio = nombre;
            int indice = IndiceDe(actual);
            if (indice > 0) s.IndiceEscritorio = indice;
            return;
        }
        if (s.Escritorio == Guid.Empty) return;
        string clave = Clave(s) + "|" + s.Escritorio.ToString("D");
        if (avisados.Add(clave))
            Principal.Log("Disposicion: el escritorio guardado de '" + s.Titulo +
                "' ya no existe y no se reconoce por nombre ni posicion; se deja donde se abra.");
        s.Escritorio = Guid.Empty;
    }

    // One saved place, told apart from the others by everything the layout stores about it.
    static string Clave(Sitio s) {
        return s.Exe + "|" + s.Clase + "|" + s.Titulo + "|" + s.L + "," + s.T + "," + s.W + "x" + s.H;
    }

    // Exactly `cuantos` integers separated by commas, or null.
    static int[] Enteros(string texto, int cuantos) {
        string[] partes = texto.Split(',');
        if (partes.Length != cuantos) return null;
        var valores = new int[cuantos];
        for (int i = 0; i < cuantos; i++)
            if (!int.TryParse(partes[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out valores[i])) return null;
        return valores;
    }

    // Where a minimized window will come back to. rcNormalPosition is relative to the work area of its
    // monitor, the rest of the layout to the screen.
    static Sitio LeerMinimizada(IntPtr h) {
        var wp = new WINDOWPLACEMENT { length = Marshal.SizeOf(typeof(WINDOWPLACEMENT)) };
        if (!Nat.GetWindowPlacement(h, ref wp)) return null;
        RECT r = wp.rcNormalPosition;
        if (r.Right <= r.Left || r.Bottom <= r.Top) return null;
        int dx, dy;
        Pantallas.MargenDeTrabajo(h, out dx, out dy);
        return new Sitio { L = r.Left + dx, T = r.Top + dy, W = r.Right - r.Left, H = r.Bottom - r.Top,
            Maximizada = (wp.flags & 2) != 0, Minimizada = true, Wp = wp };   // WPF_RESTORETOMAXIMIZED
    }

    static Sitio Leer(IntPtr h) {
        if (Nat.IsIconic(h)) return null;
        RECT r;
        if (!Nat.GetWindowRect(h, out r) || r.Right <= r.Left || r.Bottom <= r.Top) return null;
        var sitio = new Sitio { L = r.Left, T = r.Top, W = r.Right - r.Left, H = r.Bottom - r.Top, Maximizada = Nat.IsZoomed(h) };
        sitio.Wp.length = Marshal.SizeOf(typeof(WINDOWPLACEMENT));
        Nat.GetWindowPlacement(h, ref sitio.Wp);
        return sitio;
    }

    public void Apuntar(string firma, Func<IntPtr, bool> incluir) {
        Dictionary<long, Sitio> sitios;
        if (!memoria.TryGetValue(firma, out sitios)) memoria[firma] = sitios = new Dictionary<long, Sitio>();
        var pantallas = FuentePantallas();
        foreach (IntPtr h in Ventanas(incluir)) {
            var nuevo = Leer(h);
            if (nuevo == null) {              // minimized: keep the last good place, but remember it was minimized
                Sitio previo;
                if (Nat.IsIconic(h) && sitios.TryGetValue(h.ToInt64(), out previo)) previo.Minimizada = true;
                continue;
            }
            if (!EnPantalla(nuevo, pantallas)) continue;
            Nat.GetWindowThreadProcessId(h, out nuevo.Pid);
            Situar(nuevo, h, pantallas);
            Sitio anterior;
            bool conocida = sitios.TryGetValue(h.ToInt64(), out anterior) && anterior.Pid == nuevo.Pid;
            nuevo.Exe = conocida ? anterior.Exe : Exe(nuevo.Pid);
            nuevo.Clase = conocida ? anterior.Clase : Clase(h);
            nuevo.Titulo = Titulo(h);
            if (!conocida) Principal.Log("Se apunta: '" + nuevo.Titulo + "' en " + nuevo.L + "," + nuevo.T + " " + nuevo.W + "x" + nuevo.H);
            sitios[h.ToInt64()] = nuevo;
        }
        foreach (var guardados in memoria.Values) {
            foreach (long clave in new List<long>(guardados.Keys))
                if (!Nat.IsWindow(new IntPtr(clave))) guardados.Remove(clave);
        }
    }

    // desminimizar: bring back a window that something minimized behind the user's back (once per recovery sequence).
    static bool Colocar(IntPtr h, Sitio s, bool desminimizar = false) {
        if (Nat.IsIconic(h) && desminimizar && !s.Minimizada) {
            IntPtr foco = Nat.GetForegroundWindow();
            var wp = s.Wp;
            wp.showCmd = s.Maximizada ? 3 : 4;               // SW_MAXIMIZE or SW_SHOWNOACTIVATE
            bool hecho = Nat.SetWindowPlacement(h, ref wp);
            if (foco != IntPtr.Zero && foco != h) Nat.SetForegroundWindow(foco);
            return hecho;
        }
        if (Nat.IsIconic(h)) {
            // Stays minimized; only the place it will come back to changes.
            var wp = s.Wp;
            wp.showCmd = 7;                                  // SW_SHOWMINNOACTIVE
            if (s.Maximizada) wp.flags |= 2;                 // WPF_RESTORETOMAXIMIZED
            WINDOWPLACEMENT actual = new WINDOWPLACEMENT { length = Marshal.SizeOf(typeof(WINDOWPLACEMENT)) };
            Nat.GetWindowPlacement(h, ref actual);
            if (actual.rcNormalPosition.Equals(wp.rcNormalPosition)) return false;
            return Nat.SetWindowPlacement(h, ref wp);
        }
        var ahora = Leer(h);
        if (ahora == null) return false;
        int desvio = Math.Abs(ahora.L - s.L) + Math.Abs(ahora.T - s.T) + Math.Abs(ahora.W - s.W) + Math.Abs(ahora.H - s.H);
        // A maximized window fills its monitor: what matters is which one, not the saved rectangle.
        if (ahora.Maximizada == s.Maximizada && (desvio <= 4 || s.Maximizada && Pantallas.Mismo(h, s))) return false;
        if (s.Maximizada) {
            IntPtr foco = Nat.GetForegroundWindow();
            if (ahora.Maximizada) Nat.ShowWindow(h, 4);      // SW_SHOWNOACTIVATE
            var wp = s.Wp;
            wp.showCmd = 3;
            Nat.SetWindowPlacement(h, ref wp);
            if (foco != IntPtr.Zero && foco != h) Nat.SetForegroundWindow(foco);
        } else {
            if (ahora.Maximizada) Nat.ShowWindow(h, 4);
            // no z-order change, no activation, never waiting for a hung application
            Nat.SetWindowPos(h, IntPtr.Zero, s.L, s.T, s.W, s.H, 0x0004 | 0x0010 | 0x4000);
        }
        return true;
    }

    // Returns the number of windows moved, or -1 when nothing is known for these monitors.
    public int Restaurar(string firma, Func<IntPtr, bool> incluir, string porque) {
        Dictionary<long, Sitio> sitios;
        if (!memoria.TryGetValue(firma, out sitios) || sitios.Count == 0) return -1;
        int movidas = 0;
        if (porque.EndsWith("pasada 1", StringComparison.Ordinal)) desminimizadas.Clear();
        var pantallas = FuentePantallas();
        foreach (IntPtr h in Ventanas(incluir)) {
            Sitio sitio;
            uint pid;
            Nat.GetWindowThreadProcessId(h, out pid);
            if (!sitios.TryGetValue(h.ToInt64(), out sitio) || sitio.Pid != pid || EsExcluido(sitio.Exe)) continue;
            sitio = Desplazar(sitio, pantallas);
            bool minimizada = Nat.IsIconic(h);
            bool volver = minimizada && !sitio.Minimizada && !desminimizadas.Contains(h.ToInt64());
            if (!Colocar(h, sitio, volver)) continue;
            if (volver) {
                desminimizadas.Add(h.ToInt64());
                Principal.Log("[" + porque + "] desminimiza '" + sitio.Titulo + "'");
            }
            movidas++;
            Principal.Log("[" + porque + "] recoloca '" + sitio.Titulo + "' -> " + sitio.L + "," + sitio.T + " " + sitio.W + "x" + sitio.H);
        }
        return movidas;
    }

    // Program file names known to the layout: saved in the layout file or with a window open now.
    public List<string> Programas(string ruta) {
        var nombres = new SortedDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        try {
            if (File.Exists(ruta)) {
                var doc = Cargar(ruta);
                if (doc != null)
                foreach (XmlElement nodo in doc.DocumentElement.SelectNodes("monitores/ventana")) {
                    string exe = nodo.GetAttribute("exe");
                    if (exe.Length > 0 && nodo.GetAttribute("clase") != ClaseNucleo) nombres[Path.GetFileName(exe)] = true;
                }
            }
        } catch (Exception) { }
        foreach (IntPtr h in Ventanas(delegate { return true; })) {
            uint pid;
            Nat.GetWindowThreadProcessId(h, out pid);
            string exe = Exe(pid);
            if (exe.Length > 0 && Clase(h) != ClaseNucleo) nombres[Path.GetFileName(exe)] = true;
        }
        return new List<string>(nombres.Keys);
    }

    // A Store app lives in a folder named after its version, which changes with every update.
    static readonly Regex VersionDePaquete = new Regex(@"(\\WindowsApps\\[^\\_]+)_[^\\]*_([^\\_]+\\)", RegexOptions.IgnoreCase);
    internal static string Programa(string exe) { return VersionDePaquete.Replace(exe ?? "", "$1_$2"); }
    internal static bool MismoPrograma(string a, string b) {
        return string.Equals(Programa(a), Programa(b), StringComparison.OrdinalIgnoreCase);
    }

    static readonly HashSet<string> ProgramasDeSistema = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "ApplicationFrameHost.exe", "explorer.exe", "TextInputHost.exe", "SystemSettings.exe", "ShellExperienceHost.exe",
        "StartMenuExperienceHost.exe", "SearchHost.exe", "LockApp.exe", "dwm.exe", "taskmgr.exe", "linde.exe"
    };

    // Programs of a saved layout that have no window open now and can be started (their file exists):
    // the full path of each, once. Excluded programs and the shell's own are left out.
    public List<string> ProgramasQueFaltan(string ruta, string firma) {
        var faltan = new List<string>();
        var abiertos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (IntPtr h in Ventanas(delegate { return true; })) {
            uint pid;
            Nat.GetWindowThreadProcessId(h, out pid);
            abiertos.Add(Programa(Exe(pid)));
        }
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in LeerGuardadas(ruta, firma, FuentePantallas())) {
            if (string.IsNullOrEmpty(s.Exe) || abiertos.Contains(Programa(s.Exe)) || !vistos.Add(Programa(s.Exe))) continue;
            if (ProgramasDeSistema.Contains(Path.GetFileName(s.Exe)) || !File.Exists(s.Exe)) continue;
            faltan.Add(s.Exe);
        }
        faltan.Sort(StringComparer.OrdinalIgnoreCase);
        return faltan;
    }

    // Internal shell windows (input panel, the inner half of Settings): never a place worth saving.
    const string ClaseNucleo = "Windows.UI.Core.CoreWindow";
    // Places kept by the last Guardar from programs that were not open.
    public int Conservadas;
    public const int CaducidadDias = 90;
    public Func<DateTime> Hoy = () => DateTime.Now;   // tests replace it

    // Keeps the current file as *.anterior.xml, after making sure it can be read: a damaged one must not
    // overwrite the copy that would replace it.
    internal static void ConservarAnterior(string ruta) {
        if (Cargar(ruta) != null) File.Copy(ruta, Path.ChangeExtension(ruta, ".anterior.xml"), true);
    }

    // Reads a layout file. null when it does not exist or cannot be read. A damaged file is set aside as
    // *.corrupta.xml (never lost) and the previous automatic copy (*.anterior.xml) takes its place when it is sound,
    // so one bad write does not leave the layout unusable for good.
    // A file that is only busy is not damaged: it is waited for and, if it stays busy, the error goes up.
    internal static XmlDocument Cargar(string ruta) {
        if (!File.Exists(ruta)) return null;
        try {
            for (int intento = 0; ; intento++) {
                try {
                    var doc = new XmlDocument { XmlResolver = null };
                    doc.Load(ruta);
                    return doc;
                } catch (IOException) {
                    if (intento >= 5) throw;
                    Thread.Sleep(100);
                }
            }
        } catch (XmlException ex) {
            Principal.Log("La disposición guardada está dañada (" + ex.Message + "); se aparta como .corrupta.xml.");
            try { File.Copy(ruta, Path.ChangeExtension(ruta, ".corrupta.xml"), true); File.Delete(ruta); } catch (Exception) { }
            string anterior = Path.ChangeExtension(ruta, ".anterior.xml");
            try {
                if (File.Exists(anterior)) {
                    var respaldo = new XmlDocument { XmlResolver = null };
                    respaldo.Load(anterior);
                    if (respaldo.DocumentElement != null) {
                        File.Copy(anterior, ruta, true);
                        Principal.Log("Se recupera la copia anterior de la disposición.");
                        return respaldo;
                    }
                }
            } catch (Exception) { }
            return null;
        }
    }

    // Writes where every window is right now, replacing the saved layout of these monitors only.
    // caducar: forget closed programs not seen for CaducidadDias (only the automatic layout does).
    public int Guardar(string ruta, string firma, bool caducar = false) {
        string hoy = Hoy().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var doc = Cargar(ruta) ?? new XmlDocument { XmlResolver = null };
        if (doc.DocumentElement == null) doc.AppendChild(doc.CreateElement("disposiciones"));
        var previas = new List<XmlNode>();
        foreach (XmlNode vieja in doc.DocumentElement.SelectNodes("monitores")) {
            if (((XmlElement)vieja).GetAttribute("firma") != firma) continue;
            foreach (XmlNode v in vieja.SelectNodes("ventana")) previas.Add(v);
            doc.DocumentElement.RemoveChild(vieja);
        }
        var grupo = doc.CreateElement("monitores");
        grupo.SetAttribute("firma", firma);
        var pantallas = FuentePantallas();
        var ventanas = Ventanas(delegate { return true; });
        // Programs with a window open now refresh their places; the others keep their saved ones: at
        // shutdown Windows has already closed them, and forgetting them would leave nothing to put
        // back at the next start. A single enumeration keeps both lists in step while windows close.
        var abiertos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int total = 0;
        foreach (IntPtr h in ventanas) {
            var s = Nat.IsIconic(h) ? LeerMinimizada(h) : Leer(h);
            if (s == null || !EnPantalla(s, pantallas)) continue;
            uint pid;
            Nat.GetWindowThreadProcessId(h, out pid);
            string exeActual = Exe(pid);
            if (exeActual.Length == 0 || EsExcluido(exeActual)) continue;
            string clase = Clase(h), titulo = Titulo(h);
            var nodo = doc.CreateElement("ventana");
            nodo.SetAttribute("exe", exeActual);
            nodo.SetAttribute("clase", clase);
            nodo.SetAttribute("titulo", titulo);
            Situar(s, h, pantallas);
            if (s.Mon != null) {
                nodo.SetAttribute("monitor", s.Mon);
                nodo.SetAttribute("origen", Numeros(s.Ox, s.Oy));
            }
            var escritorio = EscritorioDe(h);
            XmlElement previa = null;
            if (escritorio == Guid.Empty && (previa = PreviaConEscritorio(previas, exeActual, clase, titulo)) != null) {
                // The shell did not answer while the session was closing: keep the desktop the last save knew.
                Guid id;
                if (Guid.TryParse(previa.GetAttribute("escritorio"), out id)) escritorio = id;
            }
            if (escritorio != Guid.Empty) {
                nodo.SetAttribute("escritorio", escritorio.ToString("D"));
                // El GUID cambia en cada arranque; el nombre y la posicion permiten reconocerlo despues.
                if (previa != null && previa.HasAttribute("nombre")) nodo.SetAttribute("nombre", previa.GetAttribute("nombre"));
                else {
                    string nombre = NombreDe(escritorio);
                    if (!string.IsNullOrEmpty(nombre)) nodo.SetAttribute("nombre", nombre);
                }
                if (previa != null && previa.HasAttribute("indice")) nodo.SetAttribute("indice", previa.GetAttribute("indice"));
                else {
                    int indice = IndiceDe(escritorio);
                    if (indice > 0) nodo.SetAttribute("indice", indice.ToString(CultureInfo.InvariantCulture));
                }
            }
            var r = s.Wp.rcNormalPosition;
            nodo.SetAttribute("sitio", Numeros(s.L, s.T, s.W, s.H, s.Maximizada ? 1 : 0, r.Left, r.Top, r.Right, r.Bottom));
            nodo.SetAttribute("visto", hoy);
            grupo.AppendChild(nodo);
            abiertos.Add(Programa(exeActual));
            total++;
        }
        Conservadas = 0;
        foreach (XmlNode v in previas) {
            var e = (XmlElement)v;
            if (e.GetAttribute("clase") == ClaseNucleo || EsExcluido(e.GetAttribute("exe")) || abiertos.Contains(Programa(e.GetAttribute("exe")))) continue;
            DateTime visto;
            if (!DateTime.TryParseExact(e.GetAttribute("visto"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out visto))
                e.SetAttribute("visto", hoy);   // saved by an earlier version: it starts counting now
            else if (caducar && (Hoy().Date - visto).TotalDays > CaducidadDias) continue;
            grupo.AppendChild(doc.ImportNode(e, true));
            Conservadas++;
        }
        doc.DocumentElement.AppendChild(grupo);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        string temporal = ruta + ".tmp";
        doc.Save(temporal);
        if (File.Exists(ruta)) File.Replace(temporal, ruta, null);
        else File.Move(temporal, ruta);
        return total;
    }

    // The saved entry of this same window that still knows its desktop (exactly one distinct desktop).
    static XmlElement PreviaConEscritorio(List<XmlNode> previas, string exe, string clase, string titulo) {
        XmlElement encontrada = null;
        Guid id = Guid.Empty;
        foreach (XmlNode v in previas) {
            var e = v as XmlElement;
            if (e == null || e.GetAttribute("clase") != clase || e.GetAttribute("titulo") != titulo ||
                !MismoPrograma(e.GetAttribute("exe"), exe)) continue;
            Guid guardado;
            if (!Guid.TryParse(e.GetAttribute("escritorio"), out guardado) || guardado == Guid.Empty) continue;
            if (id == Guid.Empty) { id = guardado; encontrada = e; }
            else if (id != guardado) return null;
        }
        return encontrada;
    }

    static string Numeros(params int[] valores) {
        return string.Join(",", Array.ConvertAll(valores, v => v.ToString(CultureInfo.InvariantCulture)));
    }

    // Matches saved entries to open windows by program, window class and title. Ambiguous ones stay put.
    public int RestaurarGuardada(string ruta, string firma) {
        var plan = PlanRestaurar(ruta, firma);
        return plan == null ? -1 : Aplicar(plan);
    }

    // One open window and the saved place it would go back to.
    public sealed class Par {
        public IntPtr H;
        public Sitio Sitio;
    }

    // What RestaurarGuardada would move, without moving anything; null when nothing is saved for these monitors.
    public List<Par> PlanRestaurar(string ruta, string firma) {
        var pantallas = FuentePantallas();
        var guardadas = LeerGuardadas(ruta, firma, pantallas);
        if (guardadas.Count == 0) return null;
        var plan = new List<Par>();
        var abiertas = new Dictionary<IntPtr, Sitio>();
        foreach (IntPtr h in Ventanas(delegate { return true; })) {
            uint pid;
            Nat.GetWindowThreadProcessId(h, out pid);
            abiertas.Add(h, new Sitio { Exe = Exe(pid), Clase = Clase(h), Titulo = Titulo(h) });
        }
        foreach (bool conTitulo in new[] { true, false }) {
            foreach (IntPtr h in new List<IntPtr>(abiertas.Keys)) {
                var viva = abiertas[h];
                Predicate<Sitio> igual = s => MismoPrograma(s.Exe, viva.Exe) &&
                    s.Clase == viva.Clase && (!conTitulo || s.Titulo == viva.Titulo);
                var posibles = guardadas.FindAll(igual);
                if (posibles.Count != 1) continue;
                int rivales = 0;
                foreach (var otra in abiertas.Values)
                    if (MismoPrograma(otra.Exe, viva.Exe) && otra.Clase == viva.Clase &&
                        (!conTitulo || otra.Titulo == viva.Titulo)) rivales++;
                if (rivales != 1) continue;
                plan.Add(new Par { H = h, Sitio = posibles[0] });
                guardadas.Remove(posibles[0]);
                abiertas.Remove(h);
            }
        }
        return plan;
    }

    // Moves the windows of a plan (or of the part of it the user kept). Returns how many were moved.
    public int Aplicar(List<Par> plan) {
        var pantallas = FuentePantallas();
        int movidas = 0;
        var previo = new List<Previo>();
        foreach (var par in plan) {
            if (!Nat.IsWindow(par.H)) continue;
            var antes = Nat.IsIconic(par.H) ? LeerMinimizada(par.H) : Leer(par.H);
            if (antes != null) previo.Add(new Previo { H = par.H, Sitio = antes, Escritorio = EscritorioDe(par.H) });
            if (Colocar(par.H, Desplazar(par.Sitio, pantallas))) movidas++;
            if (MoverEscritorio(par.H) && par.Sitio.Escritorio != Guid.Empty)
                MoverAEscritorio(par.H, par.Sitio.Escritorio);
            duenios[Clave(par.Sitio)] = par.H.ToInt64();
        }
        if (previo.Count > 0) ultimoPrevio = previo;
        return movidas;
    }

    sealed class Previo { public IntPtr H; public Sitio Sitio; public Guid Escritorio; }
    List<Previo> ultimoPrevio;

    public bool HayQueDeshacer { get { return ultimoPrevio != null && ultimoPrevio.Count > 0; } }

    // Puts the windows the last restore moved back where they were just before it. Returns how many moved, -1 if nothing to undo.
    public int Deshacer() {
        if (!HayQueDeshacer) return -1;
        int movidas = 0;
        foreach (var p in ultimoPrevio) {
            if (!Nat.IsWindow(p.H)) continue;
            if (Colocar(p.H, p.Sitio)) movidas++;
            if (p.Escritorio != Guid.Empty && MoverEscritorio(p.H) && EscritorioDe(p.H) != p.Escritorio)
                MoverAEscritorio(p.H, p.Escritorio);
        }
        ultimoPrevio = null;
        return movidas;
    }

    // A program that reopens windows is recognised, at the latest, this long after it started.
    public static readonly TimeSpan VentanaDeReapertura = TimeSpan.FromSeconds(60);
    // Whether the program of a window has just started: only then is a new window one it is reopening.
    public bool RecienArrancado(IntPtr h) {
        uint pid;
        Nat.GetWindowThreadProcessId(h, out pid);
        DateTime? inicio = InicioDe(pid);
        return inicio != null && DateTime.Now - inicio.Value <= VentanaDeReapertura;
    }
    // When a process started; tests replace it. null when unknown.
    public Func<uint, DateTime?> InicioDe = InicioProceso;

    [DllImport("kernel32.dll")]
    static extern bool GetProcessTimes(IntPtr h, out long creacion, out long salida, out long nucleo, out long usuario);

    internal static DateTime? InicioProceso(uint pid) {
        IntPtr proceso = OpenProcess(0x1000, false, pid);
        if (proceso == IntPtr.Zero) return null;
        try {
            long creacion, salida, nucleo, usuario;
            if (!GetProcessTimes(proceso, out creacion, out salida, out nucleo, out usuario)) return null;
            return DateTime.FromFileTime(creacion);
        } catch (Exception) { return null; }
        finally { CloseHandle(proceso); }
    }

    // The title without its first segment ("file - folder - App" -> "folder - App"): in editors and office programs
    // the first segment is whatever file is open, which changes while the folder or document set stays.
    static string TituloBase(string titulo) {
        string[] partes = titulo.Split(new[] { " - ", " — " }, StringSplitOptions.None);
        return partes.Length >= 3 ? string.Join(" - ", partes, 1, partes.Length - 1) : titulo;
    }

    // Saved places a window opening now could take. Only a real match is offered:
    //  1. the same title (several of them is a real ambiguity, and the caller asks);
    //  2. the same title apart from its first segment, unless other open windows already account for those places;
    //  3. no title matches: the program's only free place, and only when the program has just started
    //     (it is reopening its windows, not opening a new one). Never more than one.
    // Places another window already took are left out.
    public List<Sitio> Candidatas(string ruta, string firma, IntPtr h) {
        var candidatas = new List<Sitio>();
        if (!Nat.IsWindow(h) || !Elegible(h)) return candidatas;
        var guardadas = LeerGuardadas(ruta, firma, FuentePantallas());
        if (guardadas.Count == 0) return candidatas;
        uint pid;
        Nat.GetWindowThreadProcessId(h, out pid);
        string exe = Exe(pid), clase = Clase(h), titulo = Titulo(h);
        var iguales = guardadas.FindAll(s => MismoPrograma(s.Exe, exe) && s.Clase == clase);
        foreach (string clave in new List<string>(duenios.Keys))
            if (!Nat.IsWindow(new IntPtr(duenios[clave]))) duenios.Remove(clave);
        var libres = iguales.FindAll(delegate(Sitio s) {
            long dueno;
            return !(duenios.TryGetValue(Clave(s), out dueno) && dueno != h.ToInt64());
        });
        if (libres.Count == 0) return candidatas;

        var exacta = libres.FindAll(s => s.Titulo == titulo);
        if (exacta.Count > 0) return exacta;

        // The other open windows of the same program, by title.
        var otros = new List<string>();
        foreach (IntPtr w in Ventanas(delegate(IntPtr x) { return x != h; })) {
            uint p;
            Nat.GetWindowThreadProcessId(w, out p);
            if (Clase(w) == clase && MismoPrograma(Exe(p), exe)) otros.Add(Titulo(w));
        }
        // A place whose title is exactly that of another open window belongs to that window.
        libres = libres.FindAll(s => !otros.Contains(s.Titulo));
        if (libres.Count == 0) return candidatas;

        string baseTitulo = TituloBase(titulo);
        var equivalentes = libres.FindAll(s => TituloBase(s.Titulo) == baseTitulo);
        if (equivalentes.Count > 0) {
            int ocupadas = otros.FindAll(t => TituloBase(t) == baseTitulo).Count;
            if (ocupadas >= equivalentes.Count) return candidatas;
            return equivalentes;
        }

        if (libres.Count != 1) return candidatas;
        DateTime? inicio = InicioDe(pid);
        if (inicio == null || DateTime.Now - inicio.Value > VentanaDeReapertura) return candidatas;
        candidatas.Add(libres[0]);
        return candidatas;
    }

    // The place to use when the candidates agree on it (the same rectangle and desktop), null when they differ.
    // A candidate whose desktop is unknown does not veto one that still knows it: the same place saved
    // twice, once without a desktop by a failed shell query, is still one place.
    internal static Sitio Unica(List<Sitio> candidatas) {
        if (candidatas.Count == 0) return null;
        var a = candidatas[0];
        foreach (var s in candidatas)
            if (s.L != a.L || s.T != a.T || s.W != a.W || s.H != a.H || s.Maximizada != a.Maximizada) return null;
        Sitio elegida = a;
        foreach (var s in candidatas) {
            if (s.Escritorio == Guid.Empty) continue;
            if (elegida.Escritorio == Guid.Empty) elegida = s;
            else if (elegida.Escritorio != s.Escritorio) return null;
        }
        return elegida;
    }

    // Puts a window that just opened where it was, and back on its virtual desktop when its pins allow it.
    public bool ColocarAlAbrir(IntPtr h, Sitio guardada, bool moverEscritorio) {
        var sitio = Desplazar(guardada, FuentePantallas());
        bool movida = Colocar(h, sitio);
        bool volvio = true;
        if (moverEscritorio && guardada.Escritorio != Guid.Empty)
            volvio = MoverAEscritorio(h, guardada.Escritorio);
        duenios[Clave(guardada)] = h.ToInt64();
        Principal.Log("Se coloca al abrir: '" + guardada.Titulo + "' -> " + sitio.L + "," + sitio.T + " " + sitio.W + "x" + sitio.H +
            (moverEscritorio && guardada.Escritorio != Guid.Empty && !volvio ? " (no se pudo devolver a su escritorio)" : ""));
        return movida || (moverEscritorio && guardada.Escritorio != Guid.Empty && volvio);
    }
}

// A connected monitor: its hardware identity (the EDID manufacturer and product, such as DELA0B2) and where it is now.
sealed class Pantalla {
    public string Id;      // a second monitor of the same model is told apart by its order from the left, e.g. "MTT1337#2"
    public IntPtr H;
    public RECT R;
}

static class Pantallas {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DISPLAY_DEVICE {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MONITORINFOEX {
        public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr hm, ref MONITORINFOEX mi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string dispositivo, uint indice, ref DISPLAY_DEVICE dd, uint banderas);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint banderas);

    public static List<Pantalla> Leer() {
        var lista = new List<Pantalla>();
        Nat.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate (IntPtr hm, IntPtr hdc, ref RECT r, IntPtr d) {
            lista.Add(new Pantalla { H = hm, R = r, Id = Identidad(hm) });
            return true;
        }, IntPtr.Zero);
        lista.Sort(delegate (Pantalla a, Pantalla b) {
            int c = string.CompareOrdinal(a.Id, b.Id);
            if (c == 0) c = a.R.Left.CompareTo(b.R.Left);
            return c != 0 ? c : a.R.Top.CompareTo(b.R.Top);
        });
        for (int i = 0; i < lista.Count; ) {
            int fin = i;
            while (fin < lista.Count && lista[fin].Id == lista[i].Id) fin++;
            if (fin - i > 1)
                for (int k = i; k < fin; k++) lista[k].Id += "#" + (k - i + 1);
            i = fin;
        }
        return lista;
    }

    static string Identidad(IntPtr hm) {
        var info = new MONITORINFOEX { cbSize = Marshal.SizeOf(typeof(MONITORINFOEX)) };
        if (!GetMonitorInfo(hm, ref info)) return "?";
        var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE)) };
        // The device ID reads MONITOR\DELA0B2\{class guid}\0007: the model is the part that survives other cables and ports.
        if (!EnumDisplayDevices(info.szDevice, 0, ref dd, 0) || string.IsNullOrEmpty(dd.DeviceID)) return "?";
        string[] partes = dd.DeviceID.Split('\\');
        return partes.Length > 1 && partes[1].Length > 0 ? partes[1] : "?";
    }

    public static Pantalla De(IntPtr ventana, List<Pantalla> pantallas) {
        IntPtr hm = MonitorFromWindow(ventana, 2);   // MONITOR_DEFAULTTONEAREST
        return pantallas.Find(p => p.H == hm);
    }

    // How far the work area of the window's monitor starts from the monitor itself (a taskbar on the top or left).
    public static void MargenDeTrabajo(IntPtr ventana, out int dx, out int dy) {
        dx = dy = 0;
        var info = new MONITORINFOEX { cbSize = Marshal.SizeOf(typeof(MONITORINFOEX)) };
        if (!GetMonitorInfo(MonitorFromWindow(ventana, 2), ref info)) return;
        dx = info.rcWork.Left - info.rcMonitor.Left;
        dy = info.rcWork.Top - info.rcMonitor.Top;
    }

    // True when the centre of the saved place is on the monitor the window is on.
    public static bool Mismo(IntPtr ventana, Disposicion.Sitio s) {
        var info = new MONITORINFOEX { cbSize = Marshal.SizeOf(typeof(MONITORINFOEX)) };
        if (!GetMonitorInfo(MonitorFromWindow(ventana, 2), ref info)) return false;
        int x = s.L + s.W / 2, y = s.T + s.H / 2;
        RECT r = info.rcMonitor;
        return x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom;
    }

    // Which monitors are connected and at what resolution, wherever Windows puts them.
    public static string Firma(List<Pantalla> pantallas) {
        var l = pantallas.ConvertAll(p => p.Id + "@" + (p.R.Right - p.R.Left) + "x" + (p.R.Bottom - p.R.Top));
        l.Sort(StringComparer.Ordinal);
        return string.Join(";", l.ToArray());
    }

    // The signature earlier versions used: coordinates and sizes only.
    public static string FirmaGeometrica(List<Pantalla> pantallas) {
        var l = pantallas.ConvertAll(p => p.R.Left + "," + p.R.Top + "," + (p.R.Right - p.R.Left) + "x" + (p.R.Bottom - p.R.Top));
        l.Sort(StringComparer.Ordinal);
        return string.Join(";", l.ToArray());
    }
}
