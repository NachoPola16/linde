// Residente de bandeja: gestiona anclajes, escritorios y posiciones por monitor.
// Compilación, atajos y comandos de diagnóstico en README.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyProduct("Linde")]
[assembly: System.Reflection.AssemblyTitle("Linde")]
[assembly: System.Reflection.AssemblyFileVersion("1.9.0.0")]

[ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IServiceProv { [PreserveSig] int QueryService(ref Guid s, ref Guid r, [MarshalAs(UnmanagedType.Interface)] out object o); }
[ComImport, Guid("1841C6D7-4F9D-42C0-AF41-8747538F10E5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAppViewColl { [PreserveSig] int GetViews(out IntPtr a); [PreserveSig] int GetViewsByZOrder(out IntPtr a); [PreserveSig] int GetViewsByAppUserModelId([MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr a); [PreserveSig] int GetViewForHwnd(IntPtr hwnd, out IntPtr view); }
[ComImport, Guid("4CE81583-1E4C-4632-A621-07A53543148F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPinnedApps { [PreserveSig] int IsAppIdPinned([MarshalAs(UnmanagedType.LPWStr)] string id, out bool p); [PreserveSig] int PinAppID([MarshalAs(UnmanagedType.LPWStr)] string id); [PreserveSig] int UnpinAppID([MarshalAs(UnmanagedType.LPWStr)] string id); [PreserveSig] int IsViewPinned(IntPtr view, out bool p); [PreserveSig] int PinView(IntPtr view); [PreserveSig] int UnpinView(IntPtr view); }

[StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
[StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
[StructLayout(LayoutKind.Sequential)] struct WINDOWPLACEMENT { public int length, flags, showCmd; public POINT ptMinPosition, ptMaxPosition; public RECT rcNormalPosition; }

static class Nat {
    internal delegate bool EnumWinProc(IntPtr h, IntPtr l);
    internal delegate bool EnumMonProc(IntPtr hm, IntPtr hdc, ref RECT r, IntPtr d);
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumWinProc f, IntPtr l);
    [DllImport("user32.dll")] internal static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, EnumMonProc f, IntPtr d);
    [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll")] internal static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] internal static extern bool GetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);
    [DllImport("user32.dll")] internal static extern bool SetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] internal static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] internal static extern bool PostThreadMessage(uint hilo, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern uint RegisterWindowMessage(string s);
    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")] internal static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid g, int flags);
    [DllImport("wtsapi32.dll")] internal static extern bool WTSRegisterSessionNotification(IntPtr h, int flags);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int val, int size);
    internal delegate void WinEventProc(IntPtr hook, uint type, IntPtr hwnd, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] internal static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr hook);
}

class Principal : Form {
    const string TituloOculta = "LindeOculta";
    const uint WM_HOTKEY = 0x312, WM_DISPLAYCHANGE = 0x7E, WM_POWERBROADCAST = 0x218, WM_WTSSESSION_CHANGE = 0x2B1, WM_APP = 0x8000;
    const uint WM_QUERYENDSESSION = 0x0011, WM_ENDSESSION = 0x0016;
    const int IdAtajo = 1, IdGuardar = 2, IdRestaurar = 3;
    const uint ModAlt = 1, ModWin = 8, ModSinRepetir = 0x4000;
    static readonly uint MsgAbrirPanel = Nat.RegisterWindowMessage("Linde.AbrirPanel.v1");
    static readonly Guid GUID_DISPLAY_STATE = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
    static readonly int[] Pasadas = { 2000, 5000, 10000, 20000 };   // ms tras el evento en los que se recoloca

    IAppViewColl views; IPinnedApps pins;
    readonly uint msgTaskbarCreated = Nat.RegisterWindowMessage("TaskbarCreated");
    readonly Disposicion disposicion = new Disposicion();
    readonly System.Windows.Forms.Timer vigia = new System.Windows.Forms.Timer();
    readonly System.Windows.Forms.Timer autoguardado = new System.Windows.Forms.Timer();
    AtajoEscritorios atajoEscritorios;
    Guid escritorioVisto;
    volatile bool hayLimitadas;     // read from the keyboard hook thread
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    string firmaVista = ""; DateTime firmaDesde = DateTime.Now;
    bool congelado = false;
    bool apagadas = false;                       // las pantallas estan apagadas (hasta el aviso de encendido o el desbloqueo)
    Escritorios escritorios;
    GestorReglas gestor;
    Bandeja bandeja;
    bool atajoRegistrado, atajosDisposicionRegistrados;
    Ajustes ajustes;
    IntPtr ventanaUltimoAtajo;
    int instanteUltimoAtajo;
    bool ultimoAtajoWin32;
    readonly uint msgAtajo = Nat.RegisterWindowMessage("Linde.Atajo.v1");
    readonly uint msgAnterior = Nat.RegisterWindowMessage("Linde.Alternar.v1");
    readonly uint msgAnclar = Nat.RegisterWindowMessage("Linde.Alternar.v2");
    readonly uint msgConsultar = Nat.RegisterWindowMessage("Linde.Consultar.v1");
    readonly uint msgRespuesta = Nat.RegisterWindowMessage("Linde.Respuesta.v1");
    readonly Nat.WinEventProc eventoMinimizar;
    IntPtr hookMinimizar;
    // Windows that just appeared, waiting for their title and their final place.
    sealed class Colocacion {
        public IntPtr H;
        public DateTime Cuando;
        public int Intento;                       // 0 first look, 1 confirmation once the app has finished, 2 second look for a title that was not there yet
        public Disposicion.Sitio Elegida;
    }
    readonly List<Colocacion> cola = new List<Colocacion>();
    readonly HashSet<string> atendidas = new HashSet<string>();   // placed, asked or left alone this session
    bool colocando;                                          // a question dialog is open
    bool comprobando;                                        // a release check or download is running
    readonly Nat.WinEventProc eventoMostrar;
    IntPtr hookMostrar;
    readonly DateTime inicio = DateTime.Now;
    // Dos pasadas sin preguntar nada: las apps que ya estaban abiertas al arrancar y las que abren tarde.
    readonly DateTime[] colocacionesArranque = new DateTime[2];
    int arranqueSiguiente;
    int colocacionesEnVuelo;
    bool guardadoAlSalir;
    bool pausado;   // nothing is moved or saved on its own; not kept across restarts
    int pasadaSiguiente = -1; DateTime eventoEn = DateTime.MinValue; string motivo = "";
    static readonly string LogPath = Rutas.Log;

    public static void Log(string m) {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            GirarLog(LogPath, 300000);
            File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + m + "\r\n", Encoding.UTF8);
        } catch (Exception) { }
    }

    // One earlier log is kept: what happened just before a restart is still there after it.
    internal static void GirarLog(string ruta, long limite) {
        var actual = new FileInfo(ruta);
        if (!actual.Exists || actual.Length <= limite) return;
        string anterior = ruta + ".1";
        File.Delete(anterior);
        File.Move(ruta, anterior);
    }

    public Principal() {
        Text = TituloOculta; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None; Opacity = 0;
        var h = Handle;   // fuerza la creacion de la ventana oculta que recibe los avisos
        Guid g = GUID_DISPLAY_STATE;
        Nat.RegisterPowerSettingNotification(h, ref g, 0);
        Nat.WTSRegisterSessionNotification(h, 0);
        InitCom();
        escritorios = new Escritorios();
        gestor = new GestorReglas(escritorios, ConsultarAnclaje, CambiarAnclaje);
        gestor.Arrancando = delegate { return ArranqueReciente(arranqueDeSesion, DateTime.Now - inicio); };
        disposicion.EscritorioDe = escritorios.De;
        disposicion.NombreDe = escritorios.Nombre;
        disposicion.IndiceDe = escritorios.Indice;
        disposicion.HayLista = delegate { return escritorios.Ordenados().Count > 0; };
        disposicion.ResolverEscritorio = escritorios.Resolver;
        disposicion.MoverAEscritorio = escritorios.Mover;
        disposicion.MoverEscritorio = delegate(IntPtr ventana) { return gestor == null || !gestor.Activas.Contains(ventana); };
        ajustes = Ajustes.Cargar(Rutas.Ajustes);
        Textos.Fijar(ajustes.Idioma);
        InicioWindows.Actualizar();
        bandeja = new Bandeja(gestor, escritorios, ajustes, GuardarAjustes);
        bandeja.Disposicion(GuardarDisposicion, RestaurarDisposicion, DeshacerDisposicion);
        bandeja.Nombradas(Nombradas, GuardarNombrada, RestaurarNombrada, BorrarNombrada);
        bandeja.Faltantes(AbrirFaltantes);
        bandeja.Pausa(delegate { return pausado; }, Pausar);
        bandeja.NoTocar(delegate { return disposicion.Programas(Rutas.Disposicion); });
        bandeja.Historia(delegate { return Historial.Listar(Rutas.Historial); }, RestaurarDesde);
        bandeja.Actualizaciones(BuscarActualizaciones);
        AplicarAjustes();
        tick.Interval = 250; tick.Tick += delegate { Ciclo(); }; tick.Start();
        autoguardado.Interval = 5 * 60 * 1000; autoguardado.Tick += delegate { AutoguardarPeriodico(); }; autoguardado.Start();
        colocacionesArranque[0] = inicio.AddSeconds(15);
        colocacionesArranque[1] = inicio.AddSeconds(60);
        // El apagado tambien puede llegar como aviso de sesion, no solo como WM_QUERYENDSESSION.
        try { Microsoft.Win32.SystemEvents.SessionEnding += AlCerrarSesion; } catch (Exception) { }
        // Reacts to a desktop change made with the mouse, Task View or a gesture without waiting for the next pass.
        vigia.Interval = 30; vigia.Tick += delegate { Vigilar(); }; vigia.Start();
        atajoEscritorios = new AtajoEscritorios(InterceptarCambio);
        eventoMinimizar = AlMinimizar;
        hookMinimizar = Nat.SetWinEventHook(0x16, 0x16, IntPtr.Zero, eventoMinimizar, 0, 0, 2);   // EVENT_SYSTEM_MINIMIZESTART
        eventoMostrar = AlMostrar;
        hookMostrar = Nat.SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, eventoMostrar, 0, 0, 2);    // EVENT_OBJECT_SHOW
        Log("Arrancado. Monitores: " + Firma() + ". COM " + (pins != null ? "ok" : "NO disponible"));
        RegistrarEscritorios();
        ComprobarActualizacionesAlArrancar();
    }
    void GuardarAjustes(Ajustes nuevos) {
        bool inicioAnterior = ajustes.Inicio;
        if (nuevos.Inicio != inicioAnterior && InicioWindows.Establecer(nuevos.Inicio) != nuevos.Inicio)
            throw new InvalidOperationException(Textos.ResidenteInicioNoPermitido);
        try { nuevos.Guardar(Rutas.Ajustes); }   // if this throws, nothing changes
        catch { if (nuevos.Inicio != inicioAnterior) InicioWindows.Establecer(inicioAnterior); throw; }
        ajustes.Inicio = nuevos.Inicio;
        ajustes.Atajo = nuevos.Atajo;
        ajustes.Orden = nuevos.Orden;
        ajustes.Monitores = nuevos.Monitores;
        ajustes.Colocar = nuevos.Colocar;
        ajustes.Todas = nuevos.Todas;
        ajustes.SoloAlReabrir = nuevos.SoloAlReabrir;
        ajustes.DevolverSiempre = nuevos.DevolverSiempre;
        ajustes.TodasAbiertas = nuevos.TodasAbiertas;
        ajustes.Idioma = nuevos.Idioma;
        ajustes.AtajosDisposicion = nuevos.AtajosDisposicion;
        ajustes.Excluidos = new List<string>(nuevos.Excluidos);
        Textos.Fijar(ajustes.Idioma);
        AplicarAjustes();
    }

    void AplicarAjustes() {
        disposicion.Excluidos = new HashSet<string>(ajustes.Excluidos, StringComparer.OrdinalIgnoreCase);
        escritorios.RecordarOrden = ajustes.Orden;
        escritorios.Todas = ajustes.Todas && ajustes.Monitores;
        if (!ajustes.Monitores) { pasadaSiguiente = -1; congelado = apagadas; }
        if (ajustes.Atajo && !atajoRegistrado) {
            atajoRegistrado = Nat.RegisterHotKey(Handle, IdAtajo, ModWin | ModAlt | ModSinRepetir, (uint)Keys.A);
            if (!atajoRegistrado)
                Log("Win+Alt+A no disponible para el registro global (Win32 " + Marshal.GetLastWin32Error() +
                    "). El cliente linde-pin sigue disponible para asignarlo externamente.");
        } else if (!ajustes.Atajo && atajoRegistrado) {
            Nat.UnregisterHotKey(Handle, IdAtajo);
            atajoRegistrado = false;
        }
        if (ajustes.AtajosDisposicion && !atajosDisposicionRegistrados) {
            bool s = Nat.RegisterHotKey(Handle, IdGuardar, ModWin | ModAlt | ModSinRepetir, (uint)Keys.S);
            bool r = Nat.RegisterHotKey(Handle, IdRestaurar, ModWin | ModAlt | ModSinRepetir, (uint)Keys.R);
            atajosDisposicionRegistrados = s || r;
            if (!s) Log("Win+Alt+S no disponible para el registro global (Win32 " + Marshal.GetLastWin32Error() + ").");
            if (!r) Log("Win+Alt+R no disponible para el registro global (Win32 " + Marshal.GetLastWin32Error() + ").");
        } else if (!ajustes.AtajosDisposicion && atajosDisposicionRegistrados) {
            Nat.UnregisterHotKey(Handle, IdGuardar);
            Nat.UnregisterHotKey(Handle, IdRestaurar);
            atajosDisposicionRegistrados = false;
        }
    }

    // Qué escritorios hay ahora y con qué GUID: la línea permite comprobar en el siguiente arranque
    // que Windows los ha renombrado o les ha dado identificadores nuevos.
    void RegistrarEscritorios() {
        try {
            var lista = escritorios.Ordenados();
            if (lista.Count == 0) { Log("Escritorios virtuales: la lista no está disponible."); return; }
            var partes = new List<string>();
            for (int i = 0; i < lista.Count; i++)
                partes.Add((i + 1) + " " + lista[i].Value + " " + lista[i].Key.ToString("D"));
            Log("Escritorios virtuales: " + string.Join("; ", partes.ToArray()));
        } catch (Exception ex) { Log("No se pudieron leer los escritorios virtuales: " + ex.Message); }
    }

    int ColocacionesPendientes { get { return cola.Count + colocacionesEnVuelo; } }

    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();

    // Linde starts with the session (sign-in or restart of Windows) or in the middle of one (it was restarted or updated).
    // Only in the first case the windows still have to be put back; in the second they are where the user left them,
    // and the saved layout may be minutes behind.
    internal static bool EsArranqueDeSesion(ulong msDesdeArranqueDeWindows) {
        return msDesdeArranqueDeWindows < 20UL * 60 * 1000;
    }
    readonly bool arranqueDeSesion = EsArranqueDeSesion(GetTickCount64());

    // The minutes after signing in, while the programs that start with Windows are still opening their windows.
    internal static bool ArranqueReciente(bool arranqueDeSesion, TimeSpan vivo) { return arranqueDeSesion && vivo.TotalMinutes < 5; }

    // Whether a window that just opened goes back to its saved virtual desktop. Otherwise it stays where the user opened it.
    internal static bool DevolverAlEscritorio(bool siempre, bool arranqueReciente, bool abiertaPorLinde) {
        return siempre || arranqueReciente || abiertaPorLinde;
    }

    // Programs started by "Open missing programs": their windows go back to their desktops as they appear.
    readonly Dictionary<string, DateTime> lanzados = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

    // Places a window that just opened and says so when it ends up on a desktop that is not on screen.
    void Colocar(IntPtr h, Disposicion.Sitio sitio, bool anclada) {
        DateTime hasta;
        bool lanzada = lanzados.TryGetValue(Disposicion.Programa(sitio.Exe), out hasta) && DateTime.Now < hasta;
        bool reciente = ArranqueReciente(arranqueDeSesion, DateTime.Now - inicio);
        bool mover = !anclada && DevolverAlEscritorio(ajustes.DevolverSiempre, reciente, lanzada);
        Guid antes = mover ? escritorios.De(h) : Guid.Empty;
        disposicion.ColocarAlAbrir(h, sitio, mover);
        if (!mover || reciente || lanzada || sitio.Escritorio == Guid.Empty || antes == sitio.Escritorio) return;
        if (escritorios.De(h) == sitio.Escritorio && sitio.Escritorio != escritorios.Actual() && bandeja != null)
            bandeja.Aviso(Textos.AvisoEnviada(TituloCorto(h), NombreEscritorio(sitio.Escritorio)));
    }

    static string TituloCorto(IntPtr h) {
        var texto = new StringBuilder(512);
        Nat.GetWindowText(h, texto, texto.Capacity);
        string titulo = texto.ToString();
        return titulo.Length > 60 ? titulo.Substring(0, 59) + "…" : titulo;
    }

    // Saving when the resident quits keeps the layout current for the next start. Not when it quits soon after a
    // session started: some windows may not have been reopened yet and would be forgotten.
    internal static bool PuedeGuardarAlSalir(bool colocar, bool arranqueDeSesion, TimeSpan vivo, int colocacionesPendientes) {
        return colocar && colocacionesPendientes == 0 && !(arranqueDeSesion && vivo.TotalMinutes < 10);
    }

    // Decisión pura para poder probarla sin UI: solo con «colocar al abrir» activo, pasados diez
    // minutos desde el arranque y sin colocaciones pendientes ni en curso.
    internal static bool PuedeAutoguardar(bool colocar, DateTime inicio, DateTime ahora, int colocacionesPendientes) {
        return colocar && colocacionesPendientes == 0 && (ahora - inicio).TotalMinutes >= 10;
    }

    void AutoguardarPeriodico() {
        try {
            // Con las pantallas cambiando o recolocando no se apunta: se guardarían posiciones a medias.
            if (pausado || congelado || pasadaSiguiente >= 0) return;
            if (!PuedeAutoguardar(ajustes != null && ajustes.Colocar, inicio, DateTime.Now, ColocacionesPendientes)) return;
            Autoguardar();
        } catch (Exception ex) { Log("No se pudo guardar la disposición automáticamente: " + ex.Message); }
    }

    void Autoguardar() {
        // El autoguardado no debe ser la única versión de la disposición: si un arranque no pudo
        // colocar alguna ventana, la copia anterior permite recuperar los escritorios buenos.
        try { Disposicion.ConservarAnterior(Rutas.Disposicion); }
        catch (Exception ex) { Log("No se pudo conservar la disposición anterior: " + ex.Message); }
        int total = disposicion.Guardar(Rutas.Disposicion, Firma(), true);
        try { Historial.Archivar(Rutas.Disposicion, Rutas.Historial, DateTime.Now); }
        catch (Exception ex) { Log("No se pudo archivar la disposición: " + ex.Message); }
        if (bandeja != null) bandeja.Estado(Textos.EstadoGuardada(DateTime.Now.ToString("t"), total));
        Log("Disposición guardada automáticamente (" + total + " ventanas" + (disposicion.Conservadas > 0 ? " + " + disposicion.Conservadas + " de programas cerrados" : "") + ")");
    }

    void AutoguardarAlSalir() {
        if (ajustes == null || !ajustes.Colocar) return;
        // With the screens off or half restored the windows are not where the user left them.
        if (pausado || guardadoAlSalir || congelado || pasadaSiguiente >= 0) return;
        guardadoAlSalir = true;
        try { Autoguardar(); }
        catch (Exception ex) { Log("No se pudo guardar la disposición al cerrar la sesión: " + ex.Message); }
    }

    void AlCerrarSesion(object remitente, Microsoft.Win32.SessionEndingEventArgs e) { AutoguardarAlSalir(); }
    protected override void SetVisibleCore(bool v) { base.SetVisibleCore(false); }

    // Leaves a trace of who minimizes a followed window, to tell Windows from another layout manager.
    void AlMinimizar(IntPtr hook, uint tipo, IntPtr ventana, int objeto, int hijo, uint hilo, uint momento) {
        try {
            if (objeto != 0 || gestor == null || !gestor.Activas.Contains(ventana)) return;
            var texto = new StringBuilder(256);
            Nat.GetWindowText(ventana, texto, texto.Capacity);
            string primerPlano = "?";
            uint pid;
            Nat.GetWindowThreadProcessId(Nat.GetForegroundWindow(), out pid);
            try { primerPlano = Process.GetProcessById((int)pid).ProcessName; } catch (Exception) { }
            Log("Se minimiza '" + texto + "' (pantallas apagadas: " + (apagadas ? "si" : "no") +
                ", recolocando: " + (pasadaSiguiente >= 0 ? "si" : "no") + ", primer plano: " + primerPlano + ")");
        } catch (Exception) { }
    }

    // A window appeared: it may be an app reopening, and the saved layout says where it was.
    void AlMostrar(IntPtr hook, uint tipo, IntPtr ventana, int objeto, int hijo, uint hilo, uint momento) {
        try {
            if (objeto != 0 || hijo != 0 || ajustes == null || !ajustes.Colocar || pausado) return;
            if (ventana == IntPtr.Zero || ventana == Handle || atendidas.Contains(Clave(ventana))) return;
            if (cola.Exists(delegate(Colocacion c) { return c.H == ventana; })) return;
            cola.Add(new Colocacion { H = ventana, Cuando = DateTime.Now.AddMilliseconds(700) });
        } catch (Exception ex) { Log("Error al anotar una ventana mostrada: " + ex.Message); }
    }

    void ColocarPendientes() {
        if (congelado) { cola.Clear(); return; }
        if (colocando || cola.Count == 0) return;
        colocando = true;
        try {
            var ahora = DateTime.Now;
            for (int i = 0; i < cola.Count; ) {
                var c = cola[i];
                if (c.Cuando > ahora) { i++; continue; }
                cola.RemoveAt(i);
                IntentarColocar(c);
            }
        } catch (Exception ex) { Log("Error al colocar una ventana al abrirse: " + ex.Message); }
        finally { colocando = false; }
    }

    void IntentarColocar(Colocacion c) {
        colocacionesEnVuelo++;
        try {
            IntentarColocarAhora(c);
        } finally { colocacionesEnVuelo--; }
    }

    void IntentarColocarAhora(Colocacion c) {
        IntPtr h = c.H;
        if (!Nat.IsWindow(h)) return;
        string atender = Clave(h);
        if (!Disposicion.Elegible(h)) {
            // Still being built (no title yet), or hidden by its own app: one more look shortly.
            if (c.Intento == 0 && !Nat.IsIconic(h)) {
                cola.Add(new Colocacion { H = h, Cuando = DateTime.Now.AddMilliseconds(2500), Intento = 2 });
                return;
            }
            atendidas.Add(atender);
            return;
        }
        bool anclada = gestor.Activas.Contains(h);
        // A new window of a program that was already running stays where it opened, if the user asked so.
        if (ajustes.SoloAlReabrir && c.Intento == 0 && !disposicion.RecienArrancado(h)) {
            atendidas.Add(atender);
            return;
        }
        if (c.Intento == 1) {
            // Only insist if the user is not working in that window.
            if (!PrimerPlano(h) && c.Elegida != null) Colocar(h, c.Elegida, anclada);
            atendidas.Add(atender);
            return;
        }
        var candidatas = disposicion.Candidatas(Rutas.Disposicion, Firma(), h);
        if (candidatas.Count == 0) {
            // Many apps show a placeholder title first and set the real one a moment later: look once more.
            if (c.Intento == 0)
                cola.Add(new Colocacion { H = h, Cuando = DateTime.Now.AddMilliseconds(2500), Intento = 2 });
            else atendidas.Add(atender);
            return;
        }
        var elegida = Disposicion.Unica(candidatas);
        if (elegida == null) {
            // Several different places: opening a window never raises a question, it stays where it opened.
            if (c.Intento == 0)
                cola.Add(new Colocacion { H = h, Cuando = DateTime.Now.AddMilliseconds(2500), Intento = 2 });
            else {
                atendidas.Add(atender);
                Log("Ventana ambigua: se deja donde se abrió ('" + candidatas[0].Titulo + "')");
            }
            return;
        }
        Colocar(h, elegida, anclada);
        // Apps such as VS Code set their own geometry a moment after showing: check once more when nobody is using it.
        if (!PrimerPlano(h))
            cola.Add(new Colocacion { H = h, Cuando = DateTime.Now.AddMilliseconds(2500), Intento = 1, Elegida = elegida });
        else
            atendidas.Add(atender);
    }

    // Dos pasadas sin interacción para las apps que ya estaban abiertas cuando Linde arrancó (el hook
    // AlMostrar solo ve las que aparecen después). Se salta cualquier ventana ya atendida por el hook.
    void ColocacionesDeArranque() {
        if (arranqueSiguiente >= colocacionesArranque.Length || ajustes == null || !ajustes.Colocar) return;
        if (congelado || pasadaSiguiente >= 0 || colocando) return;
        if (DateTime.Now < colocacionesArranque[arranqueSiguiente]) return;
        if (!arranqueDeSesion) {
            // Restarted in the middle of a session: the windows are where the user left them.
            arranqueSiguiente = colocacionesArranque.Length;
            Log("Linde se reinició a mitad de sesión: no se recolocan las ventanas ya abiertas.");
            return;
        }
        arranqueSiguiente++;
        if (!File.Exists(Rutas.Disposicion)) return;
        try { ColocarVentanasDeArranque(); }
        catch (Exception ex) { Log("Error al colocar ventanas al arrancar: " + ex.Message); }
    }

    void ColocarVentanasDeArranque() {
        string firma = Firma();
        var ventanas = new List<IntPtr>();
        uint propio = (uint)Process.GetCurrentProcess().Id;
        Nat.EnumWindows(delegate(IntPtr h, IntPtr datos) {
            uint pid;
            Nat.GetWindowThreadProcessId(h, out pid);
            if (pid != propio && Disposicion.Elegible(h)) ventanas.Add(h);
            return true;
        }, IntPtr.Zero);
        int colocadas = 0, sinSitio = 0, ambiguas = 0;
        foreach (IntPtr h in ventanas) {
            string clave = Clave(h);
            if (atendidas.Contains(clave)) continue;
            if (cola.Exists(delegate(Colocacion c) { return c.H == h; })) continue;
            if (!Nat.IsWindow(h)) continue;
            var candidatas = disposicion.Candidatas(Rutas.Disposicion, firma, h);
            if (candidatas.Count == 0) { sinSitio++; continue; }
            var unica = Disposicion.Unica(candidatas);
            if (unica == null) {
                atendidas.Add(clave);
                ambiguas++;
                Log("Ventana ambigua al arrancar: se deja donde se abrió ('" + candidatas[0].Titulo + "')");
                continue;
            }
            bool anclada = gestor.Activas.Contains(h);
            disposicion.ColocarAlAbrir(h, unica, !anclada);
            atendidas.Add(clave);
            colocadas++;
        }
        Log("Arranque, pasada " + arranqueSiguiente + ": " + colocadas + " colocadas, " + sinSitio + " sin sitio guardado, " + ambiguas + " ambiguas");
    }

    static string Clave(IntPtr h) {
        uint pid;
        Nat.GetWindowThreadProcessId(h, out pid);
        return pid + ":" + h.ToInt64();
    }

    static bool PrimerPlano(IntPtr h) {
        IntPtr foco = Nat.GetForegroundWindow();
        return foco == h || (foco != IntPtr.Zero && Nat.GetAncestor(foco, 2) == h);
    }

    string NombreEscritorio(Guid id) {
        try {
            string nombre;
            return escritorios.Lista().TryGetValue(id, out nombre) ? nombre : Textos.ResidenteEscritorioDesaparecido;
        } catch (Exception) { return Textos.ResidenteSuEscritorio; }
    }

    void InitCom() {
        try {
            var sp = (IServiceProv)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2F03A33-21F5-47FA-B4BB-156362A2F239")));
            object o1, o2; Guid sv = new Guid("1841C6D7-4F9D-42C0-AF41-8747538F10E5"), iv = sv, sp2 = new Guid("B5A399E7-1C87-46B8-88E9-FC5747B171BD"), ip = new Guid("4CE81583-1E4C-4632-A621-07A53543148F");
            if (sp.QueryService(ref sv, ref iv, out o1) != 0 || sp.QueryService(ref sp2, ref ip, out o2) != 0) { views = null; pins = null; return; }
            views = (IAppViewColl)o1; pins = (IPinnedApps)o2;
        } catch (Exception) { views = null; pins = null; }
    }
    // HRESULT de "el servidor COM ya no esta" (Explorador reiniciado): hay que volver a pedir los objetos
    static bool ComMuerto(int hr) { uint u = (uint)hr; return u == 0x80010108 || u == 0x800706BA || u == 0x800706BE || u == 0x80010012 || u == 0x800706B5 || u == 0x80040201; }
    bool? AnclajeNativo(IntPtr h, bool? nuevo) {
        IntPtr view = IntPtr.Zero;
        try {
            if (pins == null) InitCom();
            // COM calls pump messages: TaskbarCreated can clear the fields halfway through this method.
            IPinnedApps anclajes = pins;
            IAppViewColl vistas = views;
            if (anclajes == null || vistas == null) return null;
            int hr = vistas.GetViewForHwnd(h, out view);
            if (hr >= 0 && view != IntPtr.Zero) {
                bool actual;
                hr = anclajes.IsViewPinned(view, out actual);
                if (hr >= 0) {
                    if (!nuevo.HasValue || actual == nuevo.Value) return actual;
                    hr = nuevo.Value ? anclajes.PinView(view) : anclajes.UnpinView(view);
                    if (hr >= 0) return nuevo;
                }
            }
            if (ComMuerto(hr)) { pins = null; }
        } catch (COMException) { pins = null; }
        finally { if (view != IntPtr.Zero) Marshal.Release(view); }
        return null;
    }
    bool? ConsultarAnclaje(IntPtr h) { return AnclajeNativo(h, null); }
    bool CambiarAnclaje(IntPtr h, bool valor) { return AnclajeNativo(h, valor) == valor; }

    // Quitting (tray menu, update, --salir): the layout is current as of now, unless the screens are changing.
    void GuardarAlSalirDelResidente() {
        try {
            if (pausado || congelado || pasadaSiguiente >= 0 || guardadoAlSalir) return;
            if (!PuedeGuardarAlSalir(ajustes != null && ajustes.Colocar, arranqueDeSesion, DateTime.Now - inicio, ColocacionesPendientes)) return;
            guardadoAlSalir = true;
            Autoguardar();
        } catch (Exception ex) { Log("No se pudo guardar la disposición al salir: " + ex.Message); }
    }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            GuardarAlSalirDelResidente();
            if (atajoRegistrado && IsHandleCreated) Nat.UnregisterHotKey(Handle, IdAtajo);
            if (atajosDisposicionRegistrados && IsHandleCreated) {
                Nat.UnregisterHotKey(Handle, IdGuardar);
                Nat.UnregisterHotKey(Handle, IdRestaurar);
            }
            tick.Dispose();
            vigia.Dispose();
            autoguardado.Dispose();
            try { Microsoft.Win32.SystemEvents.SessionEnding -= AlCerrarSesion; } catch (Exception) { }
            if (hookMinimizar != IntPtr.Zero) Nat.UnhookWinEvent(hookMinimizar);
            if (hookMostrar != IntPtr.Zero) Nat.UnhookWinEvent(hookMostrar);
            if (atajoEscritorios != null) atajoEscritorios.Dispose();
            if (gestor != null) gestor.Soltar();
            if (bandeja != null) bandeja.Dispose();
            if (escritorios != null) escritorios.Dispose();
        }
        base.Dispose(disposing);
    }

    // Firma de los monitores conectados (por identidad, no por coordenadas): se apunta y se restaura por configuracion
    static string Firma() { return Pantallas.Firma(Pantallas.Leer()); }

    bool InterceptarCambio(int direccion) {
        if (!hayLimitadas) return false;
        BeginInvoke(new Action(delegate {
            try { gestor.Anticipar(escritorios.Vecino(direccion)); }
            catch (Exception ex) { Log("Error al anticipar el cambio de escritorio: " + ex.Message); }
            finally { AtajoEscritorios.Reenviar(direccion); }
        }));
        return true;
    }

    void Vigilar() {
        try {
            if (gestor.HayLimitadas) {
                Guid actual = escritorios.Actual();
                if (actual != Guid.Empty && actual != escritorioVisto) {
                    escritorioVisto = actual;
                    gestor.Reaplicar();
                }
            }
            // Puts the remembered window order back as soon as the new desktop is on screen.
            escritorios.Seguir(gestor.Activas);
        } catch (Exception ex) { Log("Error al seguir el escritorio: " + ex.Message); }
    }

    // Which windows have their position recorded and recovered.
    Func<IntPtr, bool> Seguidas() {
        if (ajustes.Todas) return delegate { return true; };
        var activas = gestor.Activas;
        return activas.Contains;
    }

    void Ciclo() {
        try {
            gestor.Ciclo();
            hayLimitadas = gestor.HayLimitadas;
            ColocacionesDeArranque();
            escritorios.Ciclo(gestor.Activas, congelado);
            // 1) secuencia de recolocacion tras un evento
            if (pasadaSiguiente >= 0) {
                if ((DateTime.Now - eventoEn).TotalMilliseconds >= Pasadas[pasadaSiguiente]) {
                    Restaurar(motivo + " pasada " + (pasadaSiguiente + 1));
                    pasadaSiguiente++;
                    // si las pantallas siguen apagadas (los cambios de monitor al apagar tambien arrancan la secuencia) NO se descongela:
                    // apuntar ahora guardaria las posiciones ya desordenadas por Windows como "buenas"
                    if (pasadaSiguiente >= Pasadas.Length) { pasadaSiguiente = -1; congelado = apagadas; firmaDesde = DateTime.Now; Log(apagadas ? "Fin de la recolocacion; pantallas apagadas: sigue congelado." : "Fin de la recolocacion; se vuelve a apuntar."); }
                }
                return;
            }
            // 2) colocar las ventanas que acaban de abrirse, donde la disposicion guardada las recuerda
            ColocarPendientes();
            // 3) apuntar posiciones (cada 2 s aprox: este timer va a 0,25 s)
            if (++cuenta % 8 != 0) return;
            if (congelado) return;
            var pantallas = Pantallas.Leer();
            string firma = Pantallas.Firma(pantallas), geometria = Pantallas.FirmaGeometrica(pantallas);
            if (firma + "|" + geometria != firmaVista) {
                firmaVista = firma + "|" + geometria; firmaDesde = DateTime.Now;
                Log("Monitores: " + firma + " [" + geometria + "]");
            }
            if ((DateTime.Now - firmaDesde).TotalSeconds < 5) return;   // la configuracion acaba de cambiar: esperar
            disposicion.Apuntar(firma, Seguidas());
        } catch (Exception ex) { Log("Error en el ciclo: " + ex); }
    }
    int cuenta = 0;

    void Restaurar(string porque) {
        string firma = Firma();
        int movidas = disposicion.Restaurar(firma, Seguidas(), porque);
        if (movidas < 0) { Log("[" + porque + "] sin posiciones guardadas para estos monitores: " + firma); return; }
        if (movidas == 0) Log("[" + porque + "] todo en su sitio");
        escritorios.RecuperarOrden(gestor.Activas);
    }

    public void Pausar(bool pausar) {
        if (pausar == pausado) return;
        pausado = pausar;
        if (pausado) {
            cola.Clear();
            arranqueSiguiente = colocacionesArranque.Length;   // the start is long gone by the time it resumes
            pasadaSiguiente = -1;
            congelado = apagadas;
        }
        if (bandeja != null) bandeja.Estado(pausado ? Textos.EstadoPausado : "Linde");
        Log(pausado ? "En pausa: no se mueven ventanas ni se guarda la disposición solo." : "Se reanuda.");
    }

    public string GuardarDisposicion() {
        int total = disposicion.Guardar(Rutas.Disposicion, Firma());
        Log("Disposicion guardada: " + total + " ventanas.");
        return Textos.DisposicionGuardada(total);
    }

    public string RestaurarDisposicion() { return RestaurarDesde(Rutas.Disposicion); }

    string RestaurarDesde(string ruta) {
        var plan = disposicion.PlanRestaurar(ruta, Firma());
        if (plan == null) return Textos.DisposicionNoHay;
        // The user sees what would move and can leave windows out (one the layout should not touch right now).
        if (plan.Count > 0) {
            plan = PanelAnclajes.PreguntarRestaurar(plan, NombreEscritorio);
            if (plan == null) return Textos.DisposicionCancelada;
        }
        int movidas = disposicion.Aplicar(plan);
        Log("Disposicion restaurada: " + movidas + " ventanas movidas.");
        return Textos.DisposicionRecolocadas(movidas);
    }

    // Starts the programs of a layout that are not open (name null: the automatic layout), the ones the user keeps ticked.
    public string AbrirFaltantes(string nombre) {
        string ruta = nombre == null ? Rutas.Disposicion : Rutas.DisposicionNombrada(nombre);
        var faltan = disposicion.ProgramasQueFaltan(ruta, Firma());
        if (faltan.Count == 0) return Textos.FaltanNinguno;
        var elegidos = PanelAnclajes.ElegirProgramas(faltan);
        if (elegidos == null || elegidos.Count == 0) return Textos.DisposicionCancelada;
        int abiertos = 0;
        foreach (string exe in elegidos) {
            try {
                Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) });
                abiertos++;
                lanzados[Disposicion.Programa(exe)] = DateTime.Now.AddMinutes(2);
                Log("Se abre '" + exe + "' desde la disposición.");
            } catch (Exception ex) { Log("No se pudo abrir '" + exe + "': " + ex.Message); }
        }
        return Textos.FaltanAbiertos(abiertos);
    }

    // Layouts kept under a name, next to the automatic one.
    public List<string> Nombradas() { return Rutas.NombresDisposiciones(); }

    public string GuardarNombrada(string nombre) {
        if (Rutas.NombreLimpio(nombre).Length == 0) return Textos.NombreVacio;
        Directory.CreateDirectory(Path.GetDirectoryName(Rutas.DisposicionNombrada(nombre)));
        int total = disposicion.Guardar(Rutas.DisposicionNombrada(nombre), Firma());
        Log("Disposicion '" + nombre + "' guardada: " + total + " ventanas.");
        return Textos.DisposicionNombradaGuardada(Rutas.NombreLimpio(nombre), total);
    }

    public string RestaurarNombrada(string nombre) {
        string ruta = Rutas.DisposicionNombrada(nombre);
        return File.Exists(ruta) ? RestaurarDesde(ruta) : Textos.DisposicionNoHay;
    }

    public string BorrarNombrada(string nombre) {
        try { File.Delete(Rutas.DisposicionNombrada(nombre)); }
        catch (Exception ex) { Log("No se pudo borrar la disposicion '" + nombre + "': " + ex.Message); return ex.Message; }
        Log("Disposicion '" + nombre + "' borrada.");
        return Textos.DisposicionNombradaBorrada(Rutas.NombreLimpio(nombre));
    }

    public string DeshacerDisposicion() {
        int movidas = disposicion.Deshacer();
        Log("Disposicion: deshacer, " + movidas + " ventanas.");
        return movidas < 0 ? Textos.DeshacerNada : Textos.DisposicionRecolocadas(movidas);
    }

    // One check a day, off the UI thread and after the start has settled.
    void ComprobarActualizacionesAlArrancar() {
        try {
            string hoy = DateTime.Now.ToString("yyyy-MM-dd");
            if (File.Exists(Rutas.Comprobacion) && File.ReadAllText(Rutas.Comprobacion).Trim() == hoy) return;
            File.WriteAllText(Rutas.Comprobacion, hoy);
        } catch (Exception) { }
        var espera = new Thread(delegate() {
            Thread.Sleep(5000);   // the saved layout and the anchored windows come first
            try { BeginInvoke(new Action(delegate { BuscarActualizaciones(false); })); } catch (Exception) { }
        });
        espera.IsBackground = true;
        espera.Start();
    }

    public void BuscarActualizaciones() { BuscarActualizaciones(true); }

    // manual: the person asked from the tray, so an answer is due even when there is nothing to say.
    void BuscarActualizaciones(bool manual) {
        if (comprobando) return;
        comprobando = true;
        var hilo = new Thread(delegate() {
            var resultado = Actualizaciones.Comprobar(Actualizaciones.VersionActual());
            try { BeginInvoke(new Action(delegate { TerminadaLaBusqueda(resultado, manual); })); } catch (Exception) { }
        });
        hilo.IsBackground = true;
        hilo.Start();
    }

    void TerminadaLaBusqueda(Actualizaciones.Resultado resultado, bool manual) {
        comprobando = false;
        if (resultado.Fallo != null) {
            Log("Actualizaciones: " + resultado.Fallo);
            if (manual) bandeja.Aviso(Textos.ActualizacionesNoComprobada(resultado.Fallo));
            return;
        }
        if (resultado.Nueva == null) {
            Log("Actualizaciones: ya está la última versión (" + resultado.VersionActual + ").");
            if (manual) bandeja.Aviso(Textos.ActualizacionesAlDia(resultado.VersionActual));
            return;
        }
        Log("Actualizaciones: se ofrece la " + resultado.Nueva.Version + " (instalada " + resultado.VersionActual + ").");
        if (!PanelAnclajes.PreguntarActualizacion(resultado.Nueva.Version, resultado.VersionActual)) {
            Log("Actualizaciones: se pospone la " + resultado.Nueva.Version + ".");
            return;
        }
        DescargarActualizacion(resultado.Nueva);
    }

    void DescargarActualizacion(Actualizaciones.Manifiesto manifiesto) {
        if (!Actualizaciones.Instalada(Path.GetDirectoryName(Application.ExecutablePath))) {
            // A portable folder has nothing to update in place: the release page explains it.
            bandeja.Aviso(Textos.ActualizacionesPortable(manifiesto.Version));
            try { Actualizaciones.Navegador("https://github.com/" + Actualizaciones.Repo + "/releases/tag/" + Uri.EscapeDataString(manifiesto.Etiqueta)); }
            catch (Exception ex) { Log("Actualizaciones: no se pudo abrir la página: " + ex.Message); }
            return;
        }
        bandeja.Aviso(Textos.ActualizacionesDescargando(manifiesto.Version));
        comprobando = true;
        var hilo = new Thread(delegate() {
            string ruta = null, fallo = null;
            try { ruta = Actualizaciones.Descargar(manifiesto); }
            catch (Exception ex) { fallo = ex.Message; }
            string descargado = ruta;
            try { BeginInvoke(new Action(delegate { InstalarDescargada(manifiesto, descargado, fallo); })); } catch (Exception) { }
        });
        hilo.IsBackground = true;
        hilo.Start();
    }

    void InstalarDescargada(Actualizaciones.Manifiesto manifiesto, string ruta, string fallo) {
        comprobando = false;
        if (fallo != null) {
            Log("Actualizaciones: " + fallo);
            bandeja.Aviso(Textos.ActualizacionesNoDescargada(fallo));
            return;
        }
        try {
            Actualizaciones.Instalar(manifiesto, ruta);
            Log("Actualizaciones: se lanza el instalador de la " + manifiesto.Version + " y se cierra Linde.");
            Application.Exit();
        } catch (Exception ex) {
            Log("Actualizaciones: " + ex.Message);
            bandeja.Aviso(Textos.ActualizacionesNoInstalada(ex.Message));
        }
    }

    void Evento(string porque, bool encender) {
        cola.Clear();   // windows shown during a display change are restored by the sequence, not by the saved layout
        if (!encender) { apagadas = true; congelado = true; pasadaSiguiente = -1; Log("Evento: " + porque + " -> se congela el apuntado"); return; }
        // los cambios de monitor con las pantallas apagadas no recolocan nada: se espera al aviso de encendido
        if (apagadas && porque == "cambio de monitores") { congelado = true; return; }
        apagadas = false;
        if (!ajustes.Monitores || pausado) { congelado = false; pasadaSiguiente = -1; firmaDesde = DateTime.Now; return; }
        congelado = true; motivo = porque; eventoEn = DateTime.Now; pasadaSiguiente = 0;
        Log("Evento: " + porque + " -> recolocacion en " + string.Join("/", Array.ConvertAll(Pasadas, delegate (int x) { return (x / 1000).ToString(); })) + " s");
    }

    int AlternarConAtajo(IntPtr h, bool win32) {
        // Also covers the linde-pin client when Win+Alt+A is mapped externally.
        if (!ajustes.Atajo) return 0;
        int ahora = Environment.TickCount;
        int transcurrido = unchecked(ahora - instanteUltimoAtajo);
        // PowerToys and RegisterHotKey can react to the same press.
        if (h != IntPtr.Zero && h == ventanaUltimoAtajo && win32 != ultimoAtajoWin32 &&
            transcurrido >= 0 && transcurrido < 350) return 0;
        int resultado = gestor.Alternar(h, false);
        if (resultado == 0) {
            if (bandeja != null) bandeja.Aviso(gestor.Alternar(h, true) == 10 ?
                Textos.AvisoAnclada(TituloCorto(h)) : Textos.AvisoDesanclada(TituloCorto(h)));
            ventanaUltimoAtajo = h;
            instanteUltimoAtajo = ahora;
            ultimoAtajoWin32 = win32;
        }
        return resultado;
    }

    // Orders from another linde.exe: --guardar, --restaurar, --pausar, --reanudar. The answer is the exit code of
    // that process. The work is left for later: COM refuses calls out while a sent message is being handled.
    const int WM_COPYDATA = 0x004A;
    static readonly IntPtr MarcaOrden = new IntPtr(0x4C4E4445);
    [StructLayout(LayoutKind.Sequential)] struct Paquete { public IntPtr Marca; public int Bytes; public IntPtr Datos; }
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, ref Paquete l, uint opciones, uint espera, out IntPtr resultado);

    int RecibirOrden(string orden, string nombre) {
        Func<string> accion;
        if (orden == "--pausar") accion = delegate { Pausar(true); return Textos.AvisoPausado; };
        else if (orden == "--reanudar") accion = delegate { Pausar(false); return Textos.AvisoReanudado; };
        else if (orden == "--guardar") {
            if (nombre.Length > 0 && Rutas.NombreLimpio(nombre).Length == 0) return 1;
            accion = delegate { return nombre.Length == 0 ? GuardarDisposicion() : GuardarNombrada(nombre); };
        } else if (orden == "--restaurar") {
            string ruta = nombre.Length == 0 ? Rutas.Disposicion : Rutas.DisposicionNombrada(nombre);
            if (!File.Exists(ruta)) return 1;
            // No preview: whoever scripts this wants the windows moved.
            accion = delegate {
                var plan = disposicion.PlanRestaurar(ruta, Firma());
                if (plan == null) return Textos.DisposicionNoHay;
                int movidas = disposicion.Aplicar(plan);
                Log("Disposicion restaurada por orden: " + movidas + " ventanas movidas.");
                return Textos.DisposicionRecolocadas(movidas);
            };
        } else return 3;
        BeginInvoke(new Action(delegate {
            try { bandeja.Aviso(accion()); }
            catch (Exception ex) { Log(orden + ": " + ex.Message); }
        }));
        return 0;
    }

    static int EnviarOrden(string orden, string nombre) {
        IntPtr ventana = Oculta();
        if (ventana == IntPtr.Zero) return 2;
        string texto = orden + "\n" + nombre;
        var datos = Marshal.StringToHGlobalUni(texto);
        try {
            var paquete = new Paquete { Marca = MarcaOrden, Bytes = texto.Length * 2, Datos = datos };
            IntPtr resultado;
            if (SendMessageTimeout(ventana, WM_COPYDATA, IntPtr.Zero, ref paquete, 0x0002, 10000, out resultado) == IntPtr.Zero) return 2;
            return resultado == IntPtr.Zero ? 2 : resultado.ToInt32() - 1;   // 0: an older Linde that ignores orders
        } finally { Marshal.FreeHGlobal(datos); }
    }

    protected override void WndProc(ref Message m) {
        try {
            if (m.Msg == WM_COPYDATA && bandeja != null) {
                var paquete = (Paquete)Marshal.PtrToStructure(m.LParam, typeof(Paquete));
                if (paquete.Marca == MarcaOrden && paquete.Bytes > 0 && paquete.Bytes < 2000) {
                    string[] partes = Marshal.PtrToStringUni(paquete.Datos, paquete.Bytes / 2).Split(new[] { '\n' }, 2);
                    m.Result = new IntPtr(1 + RecibirOrden(partes[0], partes.Length > 1 ? partes[1] : ""));
                    return;
                }
            }
            if (m.Msg != 0 && m.Msg == MsgAbrirPanel && bandeja != null) {
                bandeja.Abrir();
                return;
            }
            if (m.Msg == WM_HOTKEY && m.WParam == new IntPtr(IdAtajo) && gestor != null) {
                var ventana = Nat.GetAncestor(Nat.GetForegroundWindow(), 2);
                int resultado = AlternarConAtajo(ventana, true);
                if (resultado != 0) Log("Win+Alt+A: no se pudo alternar la ventana (código " + resultado + ").");
                return;
            }
            if (m.Msg == WM_HOTKEY && (m.WParam == new IntPtr(IdGuardar) || m.WParam == new IntPtr(IdRestaurar)) && bandeja != null) {
                bool guardar = m.WParam == new IntPtr(IdGuardar);
                // The restore asks questions: leave the hotkey message first.
                BeginInvoke(new Action(delegate {
                    try { bandeja.Aviso(guardar ? GuardarDisposicion() : RestaurarDisposicion()); }
                    catch (Exception ex) { Log("Atajo de disposición: " + ex.Message); }
                }));
                return;
            }
            if (m.Msg != 0 && (m.Msg == msgAnclar || m.Msg == msgConsultar || m.Msg == msgAtajo || m.Msg == msgAnterior) && gestor != null) {
                int resultado = 9;
                try {
                    resultado = m.Msg == msgAtajo || m.Msg == msgAnterior ? AlternarConAtajo(m.WParam, false)
                                                 : gestor.Alternar(m.WParam, m.Msg == msgConsultar);
                }
                catch (Exception ex) { Log("Error al cambiar el anclaje: " + ex.Message); }
                Nat.PostThreadMessage(unchecked((uint)m.LParam.ToInt64()), msgRespuesta, new IntPtr(resultado), IntPtr.Zero);
                return;
            }
            if (m.Msg == msgTaskbarCreated && msgTaskbarCreated != 0) { pins = null; views = null; if (escritorios != null) escritorios.Reiniciar(); Log("El Explorador se ha reiniciado (TaskbarCreated): se vuelve a pedir el COM"); }
            else if (m.Msg == WM_QUERYENDSESSION) AutoguardarAlSalir();   // el resultado del mensaje no se toca
            else if (m.Msg == WM_ENDSESSION && m.WParam == IntPtr.Zero) guardadoAlSalir = false;   // apagado cancelado
            else if (m.Msg == WM_DISPLAYCHANGE) Evento("cambio de monitores", true);
            else if (m.Msg == WM_WTSSESSION_CHANGE && m.WParam.ToInt32() == 8) Evento("sesion desbloqueada", true);
            else if (m.Msg == WM_POWERBROADCAST && m.WParam.ToInt64() == 0x8013) {
                var g = (Guid)Marshal.PtrToStructure(m.LParam, typeof(Guid));
                if (g == GUID_DISPLAY_STATE) {
                    int estado = Marshal.ReadByte(m.LParam, 20);   // 0 apagada, 1 encendida, 2 atenuada
                    if (estado == 0) Evento("pantallas apagadas", false);
                    // Windows manda un aviso inicial al registrarse: no cuenta como despertar
                    // 2 (atenuada) tambien significa que hay imagen: sin esto la marca de apagadas podia quedarse puesta
                    else if ((estado == 1 || estado == 2 && apagadas) && (DateTime.Now - inicio).TotalSeconds > 5) Evento("pantallas encendidas", true);
                }
            }
            else if (m.Msg == WM_APP + 1) Evento("simulacion: apagar", false);
            else if (m.Msg == WM_APP + 2) Evento("simulacion: encender", true);
            else if (m.Msg == WM_APP + 3) Application.Exit();
        } catch (Exception ex) { Log("Error en WndProc: " + ex.Message); }
        base.WndProc(ref m);
    }

    public static IntPtr Oculta() { return Nat.FindWindow(null, TituloOculta); }

    static bool AbrirEnInstanciaExistente() {
        var espera = Stopwatch.StartNew();
        var ventana = Oculta();
        while (ventana == IntPtr.Zero && espera.ElapsedMilliseconds < 3000) {
            Thread.Sleep(50);
            ventana = Oculta();
        }
        if (ventana == IntPtr.Zero) {
            PanelAnclajes.Mensaje(Textos.ResidenteIniciandose, false);
            return false;
        }
        uint pid;
        Nat.GetWindowThreadProcessId(ventana, out pid);
        string ruta;
        try {
            using (var proceso = Process.GetProcessById((int)pid))
                ruta = proceso.MainModule.FileName;
        } catch (Exception ex) {
            Log("No se pudo identificar la instancia activa: " + ex.Message);
            PanelAnclajes.Mensaje(Textos.ResidenteEnMarcha, false);
            return false;
        }

        if (!string.Equals(ruta, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) {
            PanelAnclajes.Mensaje(Textos.ResidenteOtraCopia, false);
            return false;
        }

        Nat.AllowSetForegroundWindow(pid);
        if (Nat.PostMessage(ventana, MsgAbrirPanel, IntPtr.Zero, IntPtr.Zero)) return true;
        PanelAnclajes.Mensaje(Textos.ResidentePanelNoAbre, false);
        return false;
    }

    // The resident of the previous name must leave before this one registers the shortcut and the pins.
    static void CerrarVersionAnterior() {
        IntPtr anterior = Nat.FindWindow(null, "FijarVentanasOculta");
        if (anterior == IntPtr.Zero) return;
        Nat.PostMessage(anterior, WM_APP + 3, IntPtr.Zero, IntPtr.Zero);
        for (int i = 0; i < 60 && Nat.IsWindow(anterior); i++) Thread.Sleep(50);
    }

    [STAThread]
    static int Main(string[] a) {
        try { Nat.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch (Exception) { }
        string opcion = a.Length == 0 ? "--panel" : a[0];
        if (opcion == "--simular" || opcion == "--salir") {
            IntPtr h = Oculta();
            if (h == IntPtr.Zero) return 2;
            if (opcion == "--salir") return Nat.PostMessage(h, WM_APP + 3, IntPtr.Zero, IntPtr.Zero) ? 0 : 2;
            string evento = a.Length > 1 ? a[1] : "";
            if (evento == "apagar") return Nat.PostMessage(h, WM_APP + 1, IntPtr.Zero, IntPtr.Zero) ? 0 : 2;
            if (evento == "encender") return Nat.PostMessage(h, WM_APP + 2, IntPtr.Zero, IntPtr.Zero) ? 0 : 2;
            return 3;
        }
        if (opcion == "--guardar" || opcion == "--restaurar" || opcion == "--pausar" || opcion == "--reanudar")
            return EnviarOrden(opcion, a.Length > 1 ? a[1] : "");
        if (opcion != "--panel" && opcion != "--bandeja") return 3;

        Application.EnableVisualStyles();
        CerrarVersionAnterior();
        bool nuevo;
        using (var mutex = new Mutex(true, "Local\\Linde", out nuevo)) {
            if (!nuevo) return opcion == "--bandeja" || AbrirEnInstanciaExistente() ? 0 : 1;
            Application.EnableVisualStyles();
            try {
                Rutas.Preparar();
                using (var principal = new Principal()) {
                    if (opcion == "--panel") principal.BeginInvoke(new Action(principal.bandeja.Abrir));
                    Application.Run(principal);
                }
            } catch (Exception ex) {
                Log("No se pudo abrir Linde: " + ex);
                if (opcion == "--panel") {
                    PanelAnclajes.Mensaje(Textos.ResidenteNoAbrir(LogPath), true);
                }
                return 9;
            }
        }
        return 0;
    }
}
