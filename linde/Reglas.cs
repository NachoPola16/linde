using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;

sealed class Regla {
    public string Nombre { get; internal set; }
    public string Alias { get; internal set; }         // name chosen by the user, if any
    // Selección de escritorios, en el orden en que se eligieron. El GUID cambia al reiniciar Windows:
    // cada destino guarda además el nombre y la posición que tenía para poder reconocerlo después.
    public List<Guid> Escritorios {
        get {
            var ids = new List<Guid>(Destinos.Count);
            foreach (var destino in Destinos) ids.Add(destino.Id);
            return ids;
        }
        internal set {
            Destinos.Clear();
            if (value == null) return;
            foreach (Guid id in value) Destinos.Add(new DestinoEscritorio { Id = id });
        }
    }
    public IntPtr Ventana { get; internal set; }
    public string Estado { get; internal set; }
    internal sealed class DestinoEscritorio {
        public Guid Id;
        public string Nombre = "";      // desktop name when it was saved
        public int Indice;              // 1-based position when it was saved (0 unknown)
    }
    internal readonly List<DestinoEscritorio> Destinos = new List<DestinoEscritorio>();
    internal string Aplicacion, Clase;
    internal uint Proceso;
    internal DateTime PendienteDesde = DateTime.Now;     // since when the rule has no window
    internal Guid Ultimo;                              // last allowed desktop visited
    internal string Id = Guid.NewGuid().ToString("N");
    internal string Sitio = "";                        // last "x,y,width,height", to recognise a reopened window
    internal string Marca { get { return "Linde.Regla." + Id; } }

    internal bool Incluye(Guid id) {
        foreach (var destino in Destinos) if (destino.Id == id) return true;
        return false;
    }
}

sealed class GestorReglas {
    readonly Escritorios escritorios;
    readonly Func<IntPtr, bool?> anclada;
    readonly Func<IntPtr, bool, bool> anclar;
    readonly string ruta;
    readonly uint procesoPropio = (uint)Process.GetCurrentProcess().Id;
    readonly HashSet<IntPtr> activas = new HashSet<IntPtr>();
    readonly List<Regla> reglas = new List<Regla>();
    readonly Dictionary<IntPtr, VentanaRegla> candidatasAnclaje = new Dictionary<IntPtr, VentanaRegla>();
    string marcaSelector;
    // Set on a window that Linde pinned only while an allowed desktop is on screen.
    const string MarcaPin = "Linde.Pin";
    Guid previsto;                 // desktop about to be shown
    DateTime previstoHasta;
    readonly HashSet<IntPtr> sueltas = new HashSet<IntPtr>();   // pinned by Windows, without a bound rule
    bool nombresCambiados, falloGuardado;
    DateTime guardarNombres;
    DateTime examinarDeNuevo;
    DateTime proximaRevision;
    List<KeyValuePair<Guid, string>> listaVista;   // desktops as they were at the last revision
    Exception errorCarga;

    public List<Regla> Reglas { get { return reglas; } }
    // True while the programs that start with Windows are still opening; tests and the resident set it.
    public Func<bool> Arrancando = delegate { return false; };
    // When a process started; tests replace it.
    public Func<uint, DateTime?> InicioDe = Disposicion.InicioProceso;
    public HashSet<IntPtr> Activas { get { return activas; } }

    public GestorReglas(Escritorios escritorios, Func<IntPtr, bool?> anclada,
                       Func<IntPtr, bool, bool> anclar, string ruta = null) {
        this.escritorios = escritorios;
        this.anclada = anclada;
        this.anclar = anclar;
        this.ruta = Path.GetFullPath(ruta ?? Rutas.Reglas);
        try {
            Cargar();
            // Windows 11 26H2 cambia los GUID al arrancar: los nombres permiten recuperar la selección.
            RevisarCon(escritorios.Ordenados());
        } catch (Exception ex) {
            reglas.Clear();
            errorCarga = ex;
            Principal.Log("No se pudieron leer los anclajes guardados: " + ex.Message);
        }
    }

    void Cargar() {
        if (!File.Exists(ruta)) return;
        var doc = new XmlDocument { XmlResolver = null };
        using (var lector = XmlReader.Create(ruta)) doc.Load(lector);
        if (doc.DocumentElement == null || doc.DocumentElement.Name != "anclajes" ||
            doc.DocumentElement.GetAttribute("version") != "1")
            throw new InvalidDataException("Formato de anclajes desconocido.");
        foreach (XmlElement nodo in doc.DocumentElement.SelectNodes("regla")) {
            var regla = new Regla {
                Aplicacion = nodo.GetAttribute("aplicacion"),
                Clase = ClaseEstable(nodo.GetAttribute("clase")),
                Nombre = nodo.GetAttribute("nombre"),
                Alias = nodo.GetAttribute("alias"),
                Sitio = nodo.GetAttribute("sitio"),
                Estado = Textos.EstadoEsperandoAplicacion
            };
            foreach (XmlElement escritorio in nodo.SelectNodes("escritorio")) {
                Guid id;
                if (!Guid.TryParse(escritorio.InnerText, out id) || id == Guid.Empty)
                    throw new InvalidDataException("Identificador de escritorio incorrecto.");
                if (regla.Destinos.Exists(d => d.Id == id)) continue;
                int indice;
                regla.Destinos.Add(new Regla.DestinoEscritorio {
                    Id = id,
                    Nombre = escritorio.GetAttribute("nombre"),
                    Indice = int.TryParse(escritorio.GetAttribute("indice"), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out indice) ? indice : 0
                });
            }
            if (nodo.GetAttribute("id").Length > 0) regla.Id = nodo.GetAttribute("id");
            if (regla.Aplicacion.Length == 0 || regla.Clase.Length == 0)
                throw new InvalidDataException("Falta la identidad de una ventana anclada.");
            reglas.Add(regla);
        }
    }

    void Guardar() {
        if (errorCarga != null)
            throw new InvalidOperationException(Textos.ReglaRevisarArchivo, errorCarga);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        string temporal = ruta + ".tmp";
        try {
            using (var archivo = new FileStream(temporal, FileMode.Create, FileAccess.Write, FileShare.None)) {
                using (var xml = XmlWriter.Create(archivo, new XmlWriterSettings { Indent = true })) {
                    xml.WriteStartElement("anclajes");
                    xml.WriteAttributeString("version", "1");
                    foreach (Regla regla in reglas) {
                        xml.WriteStartElement("regla");
                        xml.WriteAttributeString("aplicacion", regla.Aplicacion);
                        xml.WriteAttributeString("clase", regla.Clase);
                        xml.WriteAttributeString("nombre", regla.Nombre);
                        if (!string.IsNullOrEmpty(regla.Alias)) xml.WriteAttributeString("alias", regla.Alias);
                        xml.WriteAttributeString("id", regla.Id);
                        if (regla.Sitio.Length > 0) xml.WriteAttributeString("sitio", regla.Sitio);
                        foreach (var destino in regla.Destinos) {
                            xml.WriteStartElement("escritorio");
                            if (!string.IsNullOrEmpty(destino.Nombre)) xml.WriteAttributeString("nombre", destino.Nombre);
                            if (destino.Indice > 0)
                                xml.WriteAttributeString("indice", destino.Indice.ToString(CultureInfo.InvariantCulture));
                            xml.WriteString(destino.Id.ToString());
                            xml.WriteEndElement();
                        }
                        xml.WriteEndElement();
                    }
                    xml.WriteEndElement();
                }
                archivo.Flush(true);
            }
            if (File.Exists(ruta)) File.Replace(temporal, ruta, null);
            else File.Move(temporal, ruta);
        } finally {
            if (File.Exists(temporal)) File.Delete(temporal);
        }
    }

    // Vuelve a reconocer los escritorios guardados cuando Windows reparte GUID nuevos o el usuario
    // añade, quita, renombra o mueve escritorios. No borra ninguna selección.
    public bool RevisarEscritorios() {
        var lista = escritorios.Ordenados();
        if (lista.Count == 0) return false;
        if (listaVista != null && MismasListas(listaVista, lista)) return false;
        return RevisarCon(lista);
    }

    static bool MismasListas(List<KeyValuePair<Guid, string>> a, List<KeyValuePair<Guid, string>> b) {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i].Key != b[i].Key || !string.Equals(a[i].Value, b[i].Value, StringComparison.Ordinal)) return false;
        return true;
    }

    static int IndiceEn(List<KeyValuePair<Guid, string>> lista, Guid id) {
        for (int i = 0; i < lista.Count; i++) if (lista[i].Key == id) return i + 1;
        return 0;
    }

    bool RevisarCon(List<KeyValuePair<Guid, string>> lista) {
        listaVista = lista;
        bool cambiado = false;
        foreach (var regla in reglas) {
            var despues = new List<Regla.DestinoEscritorio>();
            var vistos = new HashSet<Guid>();
            foreach (var destino in regla.Destinos) {
                int posicion = IndiceEn(lista, destino.Id);
                if (posicion > 0) {
                    string nombre = lista[posicion - 1].Value;
                    if (destino.Nombre != nombre || destino.Indice != posicion) cambiado = true;
                    destino.Nombre = nombre;
                    destino.Indice = posicion;
                } else {
                    Guid resuelto = Escritorios.ResolverEn(lista, destino.Nombre, destino.Indice);
                    if (resuelto != Guid.Empty) {
                        int indice = IndiceEn(lista, resuelto);
                        destino.Id = resuelto;
                        destino.Nombre = lista[indice - 1].Value;
                        destino.Indice = indice;
                        cambiado = true;
                    }
                }
                if (!vistos.Add(destino.Id)) { cambiado = true; continue; }
                despues.Add(destino);
            }
            if (despues.Count != regla.Destinos.Count) cambiado = true;
            if (despues.Count != regla.Destinos.Count || cambiado) {
                regla.Destinos.Clear();
                regla.Destinos.AddRange(despues);
            }
        }
        if (!cambiado) return false;
        try {
            Guardar();
            nombresCambiados = false;
        } catch (Exception ex) {
            Principal.Log("No se pudieron guardar los anclajes al cambiar los escritorios: " + ex.Message);
        }
        foreach (var regla in reglas) if (regla.Destinos.Count > 0) Aplicar(regla);
        return true;
    }

    Regla Vinculada(IntPtr h) {
        return reglas.Find(r => r.Ventana == h && Viva(r));
    }

    static bool Viva(Regla regla) {
        if (regla.Ventana == IntPtr.Zero) return false;
        uint pid;
        GetWindowThreadProcessId(regla.Ventana, out pid);
        return pid != 0 && pid == regla.Proceso;
    }

    void Asociar(Regla regla, IntPtr h) {
        GetWindowThreadProcessId(h, out regla.Proceso);
        regla.Ventana = h;
        SetProp(h, regla.Marca, new IntPtr(1));
        activas.Add(h);
    }

    void Aplicar(Regla regla) {
        IntPtr h = regla.Ventana;
        if (!Viva(regla)) return;
        bool? nativa = anclada(h);
        if (!nativa.HasValue) {
            regla.Estado = Textos.EstadoEsperandoExplorador;
            return;
        }
        if (regla.Destinos.Count == 0) {
            RemoveProp(h, MarcaPin);
            regla.Estado = nativa.Value || anclar(h, true) ? Textos.EstadoAnclada : Textos.EstadoPendienteAnclar;
            return;
        }
        Guid real = escritorios.Actual();
        if (real == Guid.Empty) {
            regla.Estado = Textos.EstadoEscritoriosNoDisponibles;
            return;
        }
        Guid destino = DateTime.UtcNow < previstoHasta ? previsto : real;
        bool aqui = regla.Incluye(real), alli = regla.Incluye(destino);
        if (aqui && alli) {
            // Pinned for as long as an allowed desktop is shown, so switching between them moves nothing.
            regla.Ultimo = real;
            SetProp(h, MarcaPin, new IntPtr(1));
            if (nativa.Value || anclar(h, true)) regla.Estado = Textos.EstadoAnclada;
            else {
                RemoveProp(h, MarcaPin);
                regla.Estado = escritorios.Situar(h, regla.Escritorios) ? Textos.EstadoAnclada : Textos.EstadoPendienteCambiarEscritorios;
            }
            return;
        }
        if (nativa.Value && !anclar(h, false)) {
            regla.Estado = Textos.EstadoPendienteCambiarEscritorios;
            return;
        }
        RemoveProp(h, MarcaPin);
        bool colocada = alli ? escritorios.Mover(h, destino)          // put it there before arriving
            : aqui || escritorios.Situar(h, regla.Escritorios, regla.Ultimo);
        if (colocada) {
            regla.Estado = Textos.EstadoAnclada;
            return;
        }
        var lista = escritorios.Lista();
        regla.Estado = lista.Count > 0 && !regla.Destinos.Exists(d => lista.ContainsKey(d.Id))
            ? Textos.EstadoEligeEscritorioDisponible : Textos.EstadoPendienteCambiarEscritorios;
    }

    // True when some open window is limited to certain desktops.
    public bool HayLimitadas { get { return reglas.Exists(r => r.Destinos.Count > 0 && r.Ventana != IntPtr.Zero); } }

    public void Anticipar(Guid destino) {
        if (destino == Guid.Empty) return;
        previsto = destino;
        previstoHasta = DateTime.UtcNow.AddMilliseconds(700);
        Reaplicar();
    }

    public void Reaplicar() {
        foreach (var regla in reglas)
            if (regla.Destinos.Count > 0) Aplicar(regla);
    }

    // Leaves no temporary pin behind and keeps the latest window names.
    public void Soltar() {
        foreach (var regla in reglas) {
            if (regla.Destinos.Count == 0 || !Viva(regla) || GetProp(regla.Ventana, MarcaPin) == IntPtr.Zero) continue;
            if (anclar(regla.Ventana, false)) RemoveProp(regla.Ventana, MarcaPin);
        }
        GuardarNombres(true);
    }

    // Empty for a minimized window: its rectangle says nothing about where it lives.
    static string Sitio(IntPtr h) {
        RECT r;
        if (Nat.IsIconic(h) || !Nat.GetWindowRect(h, out r)) return "";
        return r.Left + "," + r.Top + "," + (r.Right - r.Left) + "," + (r.Bottom - r.Top);
    }

    void ActualizarNombres() {
        var texto = new StringBuilder(512);
        foreach (var regla in reglas) {
            if (regla.Ventana == IntPtr.Zero) continue;
            texto.Length = 0;
            Nat.GetWindowText(regla.Ventana, texto, texto.Capacity);
            string titulo = texto.ToString();
            if (titulo.Length > 0 && titulo != regla.Nombre) {
                regla.Nombre = titulo;
                nombresCambiados = true;
            }
            string sitio = Sitio(regla.Ventana);
            if (sitio.Length > 0 && sitio != regla.Sitio) {
                regla.Sitio = sitio;
                nombresCambiados = true;
            }
        }
    }

    // Titles change all the time (a new song, another tab): written to disk at most once a minute.
    void GuardarNombres(bool ahora) {
        if (!nombresCambiados || errorCarga != null || !ahora && DateTime.UtcNow < guardarNombres) return;
        guardarNombres = DateTime.UtcNow.AddMinutes(1);
        try { Guardar(); nombresCambiados = false; }
        catch (Exception ex) { Principal.Log("No se pudieron guardar los nombres: " + ex.Message); }
    }

    public void Renombrar(Regla regla, string alias) {
        if (!reglas.Contains(regla)) throw new InvalidOperationException(Textos.ReglaYaQuitada);
        string anterior = regla.Alias;
        regla.Alias = (alias ?? "").Trim();
        try { Guardar(); }
        catch {
            regla.Alias = anterior;
            throw;
        }
    }

    public void Ciclo() {
        if (DateTime.UtcNow >= proximaRevision) {
            proximaRevision = DateTime.UtcNow.AddSeconds(5);
            RevisarEscritorios();
        }
        activas.Clear();
        bool cerrada = false;
        foreach (var regla in reglas) {
            if (regla.Ventana == IntPtr.Zero) continue;
            if (Viva(regla)) activas.Add(regla.Ventana);
            else { regla.Ventana = IntPtr.Zero; regla.PendienteDesde = DateTime.Now; cerrada = true; }
        }
        sueltas.RemoveWhere(h => !Nat.IsWindow(h));
        activas.UnionWith(sueltas);
        if (DateTime.UtcNow >= examinarDeNuevo) {
            examinarDeNuevo = DateTime.UtcNow.AddSeconds(1);
            BuscarVentanas();
            ActualizarNombres();
        }
        foreach (var regla in reglas) Aplicar(regla);
        GuardarNombres(cerrada);
    }

    void BuscarVentanas() {
        var ventanas = new List<VentanaRegla>();
        var pendientes = reglas.FindAll(r => r.Ventana == IntPtr.Zero);
        var clases = new HashSet<string>();
        foreach (var regla in pendientes) clases.Add(regla.Clase);
        sueltas.Clear();
        Nat.EnumWindows(delegate(IntPtr h, IntPtr l) {
            if (reglas.Exists(r => r.Ventana == h) || !Candidata(h)) return true;
            bool nativa = anclada(h) == true;
            if (nativa) { activas.Add(h); sueltas.Add(h); }
            // A temporary pin of ours is not a choice of the user: it must not become a rule.
            bool propia = nativa && GetProp(h, MarcaPin) != IntPtr.Zero;
            if (propia) nativa = false;
            if (propia && !clases.Contains(ClaseVentana(h))) {
                if (anclar(h, false)) { RemoveProp(h, MarcaPin); sueltas.Remove(h); }   // its rule is gone
                return true;
            }
            if (!nativa && pendientes.Count == 0) return true;
            string clase = ClaseVentana(h);
            if (!nativa && !clases.Contains(clase)) return true;
            var ventana = Identificar(h, clase);
            if (ventana != null) {
                ventana.Nativa = nativa;
                ventanas.Add(ventana);
            }
            return true;
        }, IntPtr.Zero);

        // 1) a window already marked as this rule's own (the resident restarted)
        foreach (var regla in pendientes) {
            var marcadas = ventanas.FindAll(v => v.Coincide(regla) && GetProp(v.Handle, regla.Marca) != IntPtr.Zero);
            if (marcadas.Count == 0) continue;
            Asociar(regla, marcadas[0].Handle);
            ventanas.Remove(marcadas[0]);
        }
        foreach (var regla in pendientes) {
            if (regla.Ventana != IntPtr.Zero) continue;
            var coincidencias = ventanas.FindAll(v => v.Coincide(regla));
            regla.Estado = coincidencias.Count == 0 ? Textos.EstadoEsperandoAplicacion : Textos.EstadoEligeVentana;
            var nativas = coincidencias.FindAll(v => v.Nativa);
            if (regla.Destinos.Count == 0 && nativas.Count == 1 &&
                pendientes.FindAll(r => nativas[0].Coincide(r)).Count == 1) {
                Asociar(regla, nativas[0].Handle);
                ventanas.Remove(nativas[0]);
                continue;
            }
            var mismoTitulo = coincidencias.FindAll(v => v.Nombre == regla.Nombre);
            if (mismoTitulo.Count == 1 &&
                pendientes.FindAll(r => mismoTitulo[0].Coincide(r) && r.Nombre == regla.Nombre).Count == 1) {
                Asociar(regla, mismoTitulo[0].Handle);
                ventanas.Remove(mismoTitulo[0]);
            }
        }
        // 3) same program and exactly the place it was in: browsers reopen their windows where they were
        foreach (var regla in pendientes) {
            if (regla.Ventana != IntPtr.Zero || regla.Sitio.Length == 0) continue;
            var enSitio = ventanas.FindAll(v => v.Coincide(regla) && Sitio(v.Handle) == regla.Sitio && Reabierta(regla, v));
            if (enSitio.Count != 1 || pendientes.Exists(r => r != regla && r.Ventana == IntPtr.Zero &&
                    enSitio[0].Coincide(r) && r.Sitio == regla.Sitio)) continue;
            Asociar(regla, enSitio[0].Handle);
            ventanas.Remove(enSitio[0]);
        }
        foreach (var regla in pendientes) {
            if (regla.Ventana != IntPtr.Zero) continue;
            var coincidencias = ventanas.FindAll(v => v.Coincide(regla));
            if (coincidencias.Count != 1 ||
                pendientes.FindAll(r => r.Ventana == IntPtr.Zero && coincidencias[0].Coincide(r)).Count != 1 ||
                !Reabierta(regla, coincidencias[0])) continue;
            Asociar(regla, coincidencias[0].Handle);
            ventanas.Remove(coincidencias[0]);
        }
        Dictionary<Guid, string> escritoriosDisponibles = null;
        foreach (var regla in pendientes) {
            if (regla.Ventana != IntPtr.Zero || regla.Destinos.Count == 0) continue;
            if (escritoriosDisponibles == null) escritoriosDisponibles = escritorios.Lista();
            if (escritoriosDisponibles.Count > 0 && !regla.Destinos.Exists(d => escritoriosDisponibles.ContainsKey(d.Id)))
                regla.Estado = Textos.EstadoEligeEscritorioDisponible;
        }
        if (errorCarga != null) return;
        int inicial = reglas.Count;
        foreach (var ventana in ventanas) {
            if (ventana.Nativa && !pendientes.Exists(r => r.Ventana == IntPtr.Zero && ventana.Coincide(r)))
                reglas.Add(Nueva(ventana));
        }
        if (reglas.Count == inicial) return;
        try { Guardar(); falloGuardado = false; }
        catch (Exception ex) {
            reglas.RemoveRange(inicial, reglas.Count - inicial);
            if (!falloGuardado) Principal.Log("No se pudieron guardar los anclajes: " + ex.Message);
            falloGuardado = true;
            examinarDeNuevo = DateTime.UtcNow.AddSeconds(15);
        }
    }

    // Without the title to go by, a window is only taken for the rule's own when its program started after the
    // rule lost its window (or Windows is still starting): a new window of a program that stayed open is not it.
    bool Reabierta(Regla regla, VentanaRegla ventana) {
        if (ventana.Clase == "ApplicationFrameWindow" || Arrancando()) return true;   // Store apps share an old host process
        uint pid;
        GetWindowThreadProcessId(ventana.Handle, out pid);
        DateTime? inicio = InicioDe(pid);
        return inicio != null && inicio.Value >= regla.PendienteDesde.AddSeconds(-10);
    }

    Regla Nueva(VentanaRegla ventana) {
        var regla = new Regla {
            Nombre = ventana.Nombre.Length == 0 ? ventana.Clase : ventana.Nombre,
            Aplicacion = ventana.Aplicacion,
            Clase = ventana.Clase
        };
        Asociar(regla, ventana.Handle);
        return regla;
    }

    public int Alternar(IntPtr hwnd, bool consulta) {
        if (!Candidata(hwnd)) return 2;
        if (reglas.Exists(r => !Viva(r))) {
            examinarDeNuevo = DateTime.MinValue;
            Ciclo();
        }
        var regla = Vinculada(hwnd);
        if (regla != null) {
            if (consulta) return 10;
            Quitar(regla);
            return 0;
        }
        bool? nativa = anclada(hwnd);
        if (!nativa.HasValue) return 5;
        if (consulta) return nativa.Value ? 10 : 11;
        var ventana = Identificar(hwnd);
        var pendientes = reglas.FindAll(r => r.Ventana == IntPtr.Zero && ventana != null && ventana.Coincide(r));
        if (pendientes.Count > 1) return 7;
        if (nativa.Value) {
            if (pendientes.Count == 1) {
                Asociar(pendientes[0], hwnd);
                Quitar(pendientes[0]);
                return 0;
            }
            if (!anclar(hwnd, false)) return 6;
            activas.Remove(hwnd);
            return 0;
        }
        if (ventana == null) return 4;
        if (pendientes.Count == 1) {
            Vincular(pendientes[0], hwnd);
            return 0;
        }
        if (!anclar(hwnd, true)) return 6;
        GuardarNueva(ventana, true);
        return 0;
    }

    Regla GuardarNueva(VentanaRegla ventana, bool seAnclo, string marca = null) {
        var regla = Nueva(ventana);
        reglas.Add(regla);
        try { Guardar(); }
        catch {
            reglas.Remove(regla);
            activas.Remove(ventana.Handle);
            if (seAnclo && (marca == null || GetProp(ventana.Handle, marca) != IntPtr.Zero))
                anclar(ventana.Handle, false);
            throw;
        }
        regla.Estado = Textos.EstadoAnclada;
        return regla;
    }

    public void Configurar(Regla regla, List<Guid> ids) {
        if (!reglas.Contains(regla)) throw new InvalidOperationException(Textos.ReglaYaQuitada);
        var anteriores = new List<Regla.DestinoEscritorio>(regla.Destinos);
        var seleccion = new List<Guid>();
        foreach (Guid id in ids) {
            if (id == Guid.Empty) throw new ArgumentException(Textos.ReglaEscritorioInvalido);
            if (!seleccion.Contains(id)) seleccion.Add(id);
        }
        regla.Destinos.Clear();
        foreach (Guid id in seleccion) {
            // Toma el nombre actual de la lista; si el GUID ya no existe (una prueba o un cambio a medias),
            // conserva el nombre con el que se eligió.
            var previo = anteriores.Find(d => d.Id == id);
            string nombre = escritorios.Nombre(id);
            if (nombre.Length == 0 && previo != null) nombre = previo.Nombre;
            int indice = escritorios.Indice(id);
            if (indice <= 0 && previo != null) indice = previo.Indice;
            regla.Destinos.Add(new Regla.DestinoEscritorio { Id = id, Nombre = nombre, Indice = indice });
        }
        regla.Ultimo = Guid.Empty;
        try { Guardar(); }
        catch {
            regla.Destinos.Clear();
            regla.Destinos.AddRange(anteriores);
            throw;
        }
        Aplicar(regla);
    }

    public void Quitar(Regla regla) {
        int indice = reglas.IndexOf(regla);
        if (indice < 0) return;
        IntPtr h = regla.Ventana;
        bool seQuitoAnclaje = false;
        if (h != IntPtr.Zero && Vinculada(h) == regla) {
            bool? nativa = anclada(h);
            if (!nativa.HasValue || (nativa.Value && !anclar(h, false)))
                throw new InvalidOperationException(Textos.ReglaNoSePudoQuitar);
            seQuitoAnclaje = nativa.Value;
        }
        reglas.RemoveAt(indice);
        try { Guardar(); }
        catch {
            reglas.Insert(indice, regla);
            if (seQuitoAnclaje) anclar(h, true);
            throw;
        }
        activas.Remove(h);
        sueltas.Remove(h);
        RemoveProp(h, MarcaPin);
        RemoveProp(h, regla.Marca);
    }

    public void Vincular(Regla regla, IntPtr h) {
        if (!reglas.Contains(regla)) throw new InvalidOperationException(Textos.ReglaYaQuitada);
        var ventana = Candidata(h) ? Identificar(h) : null;
        if (ventana == null || !ventana.Coincide(regla) || Vinculada(h) != null ||
            Viva(regla))
            throw new InvalidOperationException(Textos.ReglaVentanaNoDisponibleAnclaje);
        string anterior = regla.Nombre;
        if (ventana.Nombre.Length > 0) regla.Nombre = ventana.Nombre;
        try { Guardar(); }
        catch {
            regla.Nombre = anterior;
            throw;
        }
        Asociar(regla, h);
        Aplicar(regla);
    }

    public Dictionary<IntPtr, string> Candidatas(Regla regla) {
        var resultado = new Dictionary<IntPtr, string>();
        Nat.EnumWindows(delegate(IntPtr h, IntPtr l) {
            if (Vinculada(h) != null || !Candidata(h)) return true;
            string clase = ClaseVentana(h);
            if (clase != regla.Clase) return true;
            var ventana = Identificar(h, clase);
            if (ventana != null && ventana.Coincide(regla))
                resultado.Add(h, ventana.Nombre.Length > 0 ? ventana.Nombre : ventana.Clase);
            return true;
        }, IntPtr.Zero);
        DistinguirTitulos(resultado);
        return resultado;
    }

    static void DistinguirTitulos(Dictionary<IntPtr, string> resultado) {
        var repeticiones = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string titulo in resultado.Values) {
            int total;
            repeticiones.TryGetValue(titulo, out total);
            repeticiones[titulo] = total + 1;
        }
        var indices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (IntPtr h in new List<IntPtr>(resultado.Keys)) {
            string titulo = resultado[h];
            if (repeticiones[titulo] < 2) continue;
            int indice;
            indices.TryGetValue(titulo, out indice);
            indices[titulo] = ++indice;
            resultado[h] = titulo + " · " + indice + "/" + repeticiones[titulo];
            RECT r;
            if (Nat.IsIconic(h)) resultado[h] += " (" + Textos.ReglaMinimizada + ")";
            else if (Nat.GetWindowRect(h, out r)) resultado[h] += " (" + r.Left + ", " + r.Top + ")";
        }
    }

    public Dictionary<IntPtr, string> DisponiblesParaAnclar() {
        CerrarSelectorAnclaje();
        marcaSelector = "Linde.Selector." + Guid.NewGuid().ToString("N");
        var ventanas = new List<IntPtr>();
        var resultado = new Dictionary<IntPtr, string>();
        Nat.EnumWindows(delegate(IntPtr h, IntPtr l) {
            ventanas.Add(h);
            return true;
        }, IntPtr.Zero);
        try {
            foreach (var h in ventanas) {
                if (!Anclable(h) || Vinculada(h) != null || anclada(h) != false) continue;
                // A window that reuses the HWND will not inherit this property.
                if (!SetProp(h, marcaSelector, new IntPtr(1))) continue;
                candidatasAnclaje.Add(h, null);
                var ventana = Identificar(h);
                if (ventana == null || GetProp(h, marcaSelector) == IntPtr.Zero) {
                    RemoveProp(h, marcaSelector);
                    candidatasAnclaje.Remove(h);
                    continue;
                }
                candidatasAnclaje[h] = ventana;
                resultado.Add(h, ventana.Nombre.Length > 0 ? ventana.Nombre : ventana.Clase);
            }
            DistinguirTitulos(resultado);
            return resultado;
        } catch {
            CerrarSelectorAnclaje();
            throw;
        }
    }

    public Regla AnclarSeleccionada(IntPtr h) {
        string noDisponible = Textos.ReglaVentanaNoDisponible;
        VentanaRegla original;
        if (!candidatasAnclaje.TryGetValue(h, out original) || !Anclable(h) ||
            GetProp(h, marcaSelector) == IntPtr.Zero) throw new InvalidOperationException(noDisponible);
        var ventana = Identificar(h);
        if (ventana == null || original.Clase != ventana.Clase ||
            !string.Equals(original.Aplicacion, ventana.Aplicacion, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(noDisponible);

        var existente = Vinculada(h);
        if (existente != null) return existente;
        var pendientes = reglas.FindAll(r => !Viva(r) && ventana.Coincide(r));
        if (pendientes.Count > 1)
            throw new InvalidOperationException(Textos.ReglaVariosAnclajes);
        bool? nativa = anclada(h);
        if (!nativa.HasValue || GetProp(h, marcaSelector) == IntPtr.Zero)
            throw new InvalidOperationException(noDisponible);
        if (pendientes.Count == 1) {
            Vincular(pendientes[0], h);
            return pendientes[0];
        }
        if (!nativa.Value && !anclar(h, true))
            throw new InvalidOperationException(Textos.ReglaNoSePudoAnclar);
        return GuardarNueva(ventana, !nativa.Value, marcaSelector);
    }

    public void CerrarSelectorAnclaje() {
        foreach (IntPtr h in candidatasAnclaje.Keys) RemoveProp(h, marcaSelector);
        candidatasAnclaje.Clear();
        marcaSelector = null;
    }

    // A window the user can see on this desktop or another one; not those hidden by their app or suspended by Windows.
    bool Anclable(IntPtr h) {
        if (!Candidata(h)) return false;
        int oculta;
        if (Nat.DwmGetWindowAttribute(h, 14, out oculta, 4) != 0) oculta = 0;
        if (oculta == 0 && escritorios.EnActual(h)) return true;
        if (oculta != 0 && oculta != 2) return false;                 // 2: cloaked by the shell
        Guid suyo = escritorios.Real(h);
        return suyo != Guid.Empty && suyo != escritorios.Actual();
    }

    // "Code · Proyectos": what tells two windows of the picker apart.
    public string DetalleCandidata(IntPtr h) {
        VentanaRegla ventana;
        return candidatasAnclaje.TryGetValue(h, out ventana) && ventana != null ? DetalleDe(h, ventana, true) : "";
    }

    public sealed class Abierta {
        public IntPtr Ventana;
        public string Titulo, Detalle;
    }

    // Open windows that are not pinned, for the list of the panel. Read only: the picker's marks are left alone.
    // Only those of the current desktop unless every one is asked for.
    public List<Abierta> Abiertas(bool todas) {
        var ventanas = new List<IntPtr>();
        Nat.EnumWindows(delegate(IntPtr h, IntPtr l) { ventanas.Add(h); return true; }, IntPtr.Zero);
        var resultado = new List<Abierta>();
        Guid actual = escritorios.Actual();
        if (actual == Guid.Empty) todas = true;
        foreach (var h in ventanas) {
            if (!Anclable(h) || Vinculada(h) != null || anclada(h) != false) continue;
            if (!todas && escritorios.Real(h) != actual) continue;
            var ventana = Identificar(h);
            if (ventana == null) continue;
            resultado.Add(new Abierta { Ventana = h, Titulo = ventana.Nombre.Length > 0 ? ventana.Nombre : ventana.Clase,
                Detalle = DetalleDe(h, ventana, todas) });
        }
        // By program and desktop, not by z-order, so the list does not jump around as windows get the focus.
        resultado.Sort((a, b) => {
            int c = string.Compare(a.Detalle, b.Detalle, StringComparison.CurrentCultureIgnoreCase);
            if (c == 0) c = string.Compare(a.Titulo, b.Titulo, StringComparison.CurrentCultureIgnoreCase);
            return c != 0 ? c : a.Ventana.ToInt64().CompareTo(b.Ventana.ToInt64());
        });
        return resultado;
    }

    string DetalleDe(IntPtr h, VentanaRegla ventana, bool conEscritorio) {
        string programa = PanelAnclajes.NombrePrograma(ventana.Aplicacion);
        if (PanelAnclajes.EsIdOpaco(programa)) {
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            try { using (var p = System.Diagnostics.Process.GetProcessById((int)pid)) programa = p.ProcessName; }
            catch (Exception) { programa = ""; }
        }
        string donde = conEscritorio ? escritorios.Nombre(escritorios.Real(h)) : "";
        return programa.Length == 0 ? donde : donde.Length == 0 ? programa : programa + " · " + donde;
    }

    bool Candidata(IntPtr h) {
        uint pid;
        GetWindowThreadProcessId(h, out pid);
        return pid != procesoPropio && pid != 0 && Nat.IsWindowVisible(h) &&
               Nat.GetWindow(h, 4) == IntPtr.Zero && (Nat.GetWindowLong(h, -20) & 0x80) == 0 &&
               Nat.GetWindowText(h, new StringBuilder(2), 2) > 0;
    }

    sealed class VentanaRegla {
        public IntPtr Handle;
        public string Aplicacion, Clase, Nombre;
        public bool Nativa;

        public bool Coincide(Regla regla) {
            return string.Equals(Aplicacion, regla.Aplicacion, StringComparison.OrdinalIgnoreCase) && Clase == regla.Clase;
        }
    }

    static string ClaseVentana(IntPtr h) {
        var clase = new StringBuilder(256);
        Nat.GetClassName(h, clase, clase.Capacity);
        return ClaseEstable(clase.ToString());
    }

    static string ClaseEstable(string clase) {
        // WinForms incluye el dominio de ejecución y WPF un GUID nuevo por ventana.
        if (clase.StartsWith("WindowsForms10.", StringComparison.Ordinal)) {
            int sufijo = clase.IndexOf(".app.", StringComparison.Ordinal);
            if (sufijo > 0) return clase.Substring(0, sufijo);
        }
        if (clase.StartsWith("HwndWrapper[", StringComparison.Ordinal) && clase.EndsWith("]", StringComparison.Ordinal)) {
            int sufijo = clase.LastIndexOf(';');
            Guid id;
            if (sufijo > 0 && Guid.TryParse(clase.Substring(sufijo + 1, clase.Length - sufijo - 2), out id))
                return clase.Substring(0, sufijo) + "]";
        }
        return clase;
    }

    static VentanaRegla Identificar(IntPtr h, string cn = null) {
        if (cn == null) cn = ClaseVentana(h);
        if (cn.Length == 0 || cn == "Shell_TrayWnd" || cn == "Shell_SecondaryTrayWnd" ||
            cn == "Progman" || cn == "WorkerW") return null;
        uint pid;
        GetWindowThreadProcessId(h, out pid);
        string id = IdVentana(h);
        if (id == null && cn == "ApplicationFrameWindow") {
            EnumChildWindows(h, delegate(IntPtr hijo, IntPtr l) {
                uint pidHijo;
                GetWindowThreadProcessId(hijo, out pidHijo);
                if (pidHijo == pid) return true;
                id = IdProceso(pidHijo, false);
                return id == null;
            }, IntPtr.Zero);
        } else if (id == null) {
            id = IdProceso(pid, true);
        }
        if (id == null) return null;
        var titulo = new StringBuilder(512);
        Nat.GetWindowText(h, titulo, titulo.Capacity);
        return new VentanaRegla { Handle = h, Aplicacion = id, Clase = cn, Nombre = titulo.ToString() };
    }

    static string IdVentana(IntPtr h) {
        Guid iid = typeof(IPropiedadesVentana).GUID;
        IPropiedadesVentana propiedades;
        if (SHGetPropertyStoreForWindow(h, ref iid, out propiedades) != 0 || propiedades == null) return null;
        try {
            var clave = new PropertyKey { Formato = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 };
            PropVariant valor;
            int hr = propiedades.GetValue(ref clave, out valor);
            try {
                if (hr == 0 && valor.Tipo == 31 && valor.Texto != IntPtr.Zero) {
                    string id = Marshal.PtrToStringUni(valor.Texto);
                    return string.IsNullOrEmpty(id) ? null : "aumid:" + id;
                }
                return null;
            } finally { PropVariantClear(ref valor); }
        } finally { Marshal.ReleaseComObject(propiedades); }
    }

    static string IdProceso(uint pid, bool usarExe) {
        IntPtr proceso = OpenProcess(0x1000, false, pid);
        if (proceso == IntPtr.Zero) return null;
        try {
            int longitud = 0;
            if (GetApplicationUserModelId(proceso, ref longitud, null) == 122) {
                var id = new StringBuilder(longitud);
                if (GetApplicationUserModelId(proceso, ref longitud, id) == 0 && id.Length > 0)
                    return "aumid:" + id;
            }
            if (usarExe) {
                var exe = new StringBuilder(260);
                longitud = exe.Capacity;
                if (QueryFullProcessImageName(proceso, 0, exe, ref longitud)) return "exe:" + exe;
                if (Marshal.GetLastWin32Error() == 122) {
                    exe = new StringBuilder(32768);
                    longitud = exe.Capacity;
                    if (QueryFullProcessImageName(proceso, 0, exe, ref longitud)) return "exe:" + exe;
                }
            }
            return null;
        } finally { CloseHandle(proceso); }
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropiedadesVentana {
        [PreserveSig] int GetCount(out uint cantidad);
        [PreserveSig] int GetAt(uint indice, out PropertyKey clave);
        [PreserveSig] int GetValue(ref PropertyKey clave, out PropVariant valor);
    }
    [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid Formato; public uint Id; }
    [StructLayout(LayoutKind.Sequential)] struct PropVariant {
        public ushort Tipo, Reservado1, Reservado2, Reservado3;
        public IntPtr Texto, Datos;
    }
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, out IPropiedadesVentana propiedades);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant valor);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Nat.EnumWinProc f, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr h, string nombre, IntPtr valor);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h, string nombre);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr h, string nombre);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint acceso, bool heredar, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetApplicationUserModelId(IntPtr h, ref int tamano, StringBuilder id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool QueryFullProcessImageName(IntPtr h, int banderas, StringBuilder exe, ref int tamano);
}
