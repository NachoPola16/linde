# Compile the production rule manager and exercise it with disposable windows and settings.
# Stop other layout managers (PersistentWindows, FancyZones, DisplayFusion) first: they move the
# test windows back to their own remembered places and the position checks fail at random.
# Linde's own resident does the same, so it is stopped for the run and started again afterwards.
param([switch]$Escritorios)
$ErrorActionPreference = 'Stop'
$pruebasDir = Join-Path ([IO.Path]::GetTempPath()) ('linde-pruebas-' + [Guid]::NewGuid().ToString('N'))
$residente = Get-Process linde -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path -notlike '*linde-pruebas-*' } | Select-Object -First 1
$rutaResidente = if ($residente) { $residente.Path } else { $null }
if ($rutaResidente) {
    Write-Host "Parando el residente de Linde durante las pruebas."
    $residente | Stop-Process -Force
    Start-Sleep -Milliseconds 700
}
New-Item -ItemType Directory -Path $pruebasDir | Out-Null
try {
    $codigo = Join-Path $pruebasDir 'Pruebas.cs'
    $exe = Join-Path $pruebasDir 'Pruebas.exe'
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $fuentes = 'Linde.cs','Escritorios.cs','Reglas.cs','Rutas.cs','Disposicion.cs','Historial.cs','AtajoEscritorios.cs','VentanaLinde.cs','Ajustes.cs','ControlesLinde.cs','FormAjustes.cs','PanelAnclajes.cs','Actualizaciones.cs','Textos.cs','Textos.Ajustes.cs','Textos.Panel.cs','Textos.Residente.cs','Textos.Reglas.cs' | ForEach-Object { Join-Path $PSScriptRoot $_ }
    $fuentes += $codigo
    $fuentePruebas = @"
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml;

static class Pruebas {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    sealed class VentanaPrueba : Form {
        protected override bool ShowWithoutActivation { get { return true; } }
    }

    sealed class ProcesoVentana : IDisposable {
        readonly Process proceso;
        public readonly IntPtr Handle;

        public ProcesoVentana(string titulo) {
            var info = new ProcessStartInfo(typeof(Pruebas).Assembly.Location, "--ventana \"" + titulo + "\"") {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            proceso = Process.Start(info);
            try {
                var saludo = proceso.StandardOutput.ReadLineAsync();
                Verificar(saludo.Wait(30000), "tiempo de espera al crear la ventana " + titulo);
                long handle;
                Verificar(long.TryParse(saludo.Result, out handle), "ventana iniciada " + titulo);
                Handle = new IntPtr(handle);
                Verificar(Nat.IsWindowVisible(Handle), "ventana visible " + titulo);
            } catch {
                Dispose();
                throw;
            }
        }

        public void Dispose() {
            if (!proceso.HasExited) {
                if (Handle != IntPtr.Zero) Nat.PostMessage(Handle, 0x0010, IntPtr.Zero, IntPtr.Zero);
                if (!proceso.WaitForExit(2000)) {
                    proceso.Kill();
                    proceso.WaitForExit();
                }
            }
            proceso.Dispose();
        }
    }

    sealed class AnclajesPrueba {
        public readonly Dictionary<IntPtr, bool> Estado = new Dictionary<IntPtr, bool>();

        public bool? Consultar(IntPtr hwnd) {
            bool valor;
            if (Estado.TryGetValue(hwnd, out valor)) return valor;
            return null;
        }

        public bool Cambiar(IntPtr hwnd, bool anclada) {
            if (!Estado.ContainsKey(hwnd)) return false;
            Estado[hwnd] = anclada;
            return true;
        }

    }

    static void Verificar(bool esperado, string detalle) {
        if (!esperado) throw new InvalidOperationException(detalle);
    }

    static void Hasta(Func<bool> condicion, string detalle) {
        var espera = Stopwatch.StartNew();
        do {
            if (condicion()) return;
            Thread.Sleep(100);
        } while (espera.ElapsedMilliseconds < 5000);
        Verificar(false, detalle);
    }

    static void CicloHasta(GestorReglas gestor, Func<bool> condicion, string detalle) {
        Hasta(delegate { gestor.Ciclo(); return condicion(); }, detalle);
    }

    static string Esc(string texto) { return System.Security.SecurityElement.Escape(texto ?? ""); }

    static void EscribirAnclaje(string ruta, string aplicacion, string clase, string nombre, string id, string escritorios) {
        string xml = "<anclajes version=\"1\"><regla aplicacion=\"" + Esc(aplicacion) + "\" clase=\"" + Esc(clase) +
            "\" nombre=\"" + Esc(nombre) + "\" id=\"" + Esc(id) + "\">" + escritorios + "</regla></anclajes>";
        File.WriteAllText(ruta, xml, new UTF8Encoding(false));
    }

    static string Escritorio(string guid, string nombre, int indice) {
        string atributos = (nombre == null ? "" : " nombre=\"" + Esc(nombre) + "\"") +
            (indice <= 0 ? "" : " indice=\"" + indice + "\"");
        return "<escritorio" + atributos + ">" + guid + "</escritorio>";
    }

    // La disposición se guarda para todas las ventanas: aquí solo interesa la ventana de la prueba.
    static void SoloDisposicion(string archivo, string titulo) {
        var doc = new XmlDocument();
        doc.Load(archivo);
        foreach (XmlElement grupo in doc.DocumentElement.SelectNodes("monitores")) {
            var borrar = new List<XmlNode>();
            foreach (XmlElement nodo in grupo.SelectNodes("ventana"))
                if (nodo.GetAttribute("titulo") != titulo) borrar.Add(nodo);
            foreach (var nodo in borrar) grupo.RemoveChild(nodo);
        }
        doc.Save(archivo);
    }

    // Windows 11 26H2 conserva el nombre y cambia el GUID de cada escritorio al reiniciar.
    static void EscritoriosPorNombre() {
        var nuevo = Guid.NewGuid();
        var proyectos = Guid.NewGuid();
        var tercero = Guid.NewGuid();
        var lista = new List<KeyValuePair<Guid, string>> {
            new KeyValuePair<Guid, string>(nuevo, "Personal"),
            new KeyValuePair<Guid, string>(proyectos, "Proyectos"),
            new KeyValuePair<Guid, string>(tercero, "Personal")
        };
        Verificar(Escritorios.ResolverEn(lista, "personal", 1) == nuevo, "mismo nombre con GUID nuevo");
        Verificar(Escritorios.ResolverEn(lista, "Personal", 3) == tercero, "varios con el mismo nombre: manda la posición");
        Verificar(Escritorios.ResolverEn(lista, "NoExiste", 2) == proyectos, "nombre nuevo: se resuelve por posición");
        Verificar(Escritorios.ResolverEn(lista, "", 3) == tercero, "sin nombre: se resuelve por posición");
        Verificar(Escritorios.ResolverEn(lista, "NoExiste", 9) == Guid.Empty, "ni nombre ni posición válida");
        Verificar(Escritorios.ResolverEn(new List<KeyValuePair<Guid, string>>(), "Personal", 1) == Guid.Empty, "lista vacía");
        Console.WriteLine("OK escritorios por nombre e índice");
    }

    static void NormalizacionFantasma() {
        var actual = Guid.NewGuid();
        var muerto = Guid.NewGuid();
        var lista = new List<KeyValuePair<Guid, string>> { new KeyValuePair<Guid, string>(actual, "Personal") };
        Verificar(Escritorios.NormalizarEn(lista, muerto, actual) == actual, "un GUID fantasma se sustituye por el actual");
        Verificar(Escritorios.NormalizarEn(lista, actual, muerto) == actual, "un GUID válido se conserva");
        Verificar(Escritorios.NormalizarEn(new List<KeyValuePair<Guid, string>>(), muerto, actual) == muerto,
            "sin lista COM se conserva lo que devuelve la API");
        Console.WriteLine("OK normalización de GUID fantasma");
    }

    static void GuardaAutoguardado() {
        var arranque = new DateTime(2026, 1, 1, 10, 0, 0);
        Verificar(!Principal.PuedeAutoguardar(true, arranque, arranque.AddMinutes(9), 0), "antes de 10 minutos no guarda");
        Verificar(!Principal.PuedeAutoguardar(true, arranque, arranque.AddMinutes(10), 1), "con colocaciones en curso no guarda");
        Verificar(!Principal.PuedeAutoguardar(false, arranque, arranque.AddMinutes(30), 0), "con colocar desactivado no guarda");
        Verificar(Principal.PuedeAutoguardar(true, arranque, arranque.AddMinutes(10), 0), "a los 10 minutos y sin colocaciones guarda");
        // A restart in the middle of a session must neither replace the windows nor lose the layout.
        Verificar(Principal.EsArranqueDeSesion(5UL * 60 * 1000), "con Windows recien arrancado es el arranque de la sesion");
        Verificar(!Principal.EsArranqueDeSesion(3UL * 60 * 60 * 1000), "con Windows encendido horas es un reinicio a mitad de sesion");
        Verificar(Principal.PuedeGuardarAlSalir(true, false, TimeSpan.FromMinutes(2), 0), "a mitad de sesion se guarda aunque lleve poco");
        Verificar(!Principal.PuedeGuardarAlSalir(true, true, TimeSpan.FromMinutes(2), 0), "recien iniciada la sesion no se guarda al salir");
        Verificar(Principal.PuedeGuardarAlSalir(true, true, TimeSpan.FromMinutes(12), 0), "pasados diez minutos se guarda al salir");
        Verificar(!Principal.PuedeGuardarAlSalir(true, false, TimeSpan.FromMinutes(30), 1), "con colocaciones en curso no se guarda al salir");
        Console.WriteLine("OK guardas del autoguardado");
    }

    static void AnclajesMigram(Escritorios escritorios, string ruta) {
        var actual = escritorios.Actual();
        string nombreActual = escritorios.Nombre(actual);
        int indiceActual = escritorios.Indice(actual);
        Verificar(actual != Guid.Empty && nombreActual.Length > 0 && indiceActual > 0,
            "hay un escritorio actual con nombre y posición");
        var nativas = new AnclajesPrueba();
        using (var ventana = new ProcesoVentana("AnclajeMigram")) {
            nativas.Estado.Add(ventana.Handle, false);
            var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            Verificar(gestor.Alternar(ventana.Handle, false) == 0, "anclaje de prueba");
            var regla = gestor.Reglas[0];
            var muerto = Guid.NewGuid();

            // 1) Anclaje antiguo solo-GUID que ya no existe: se conserva para que la UI avise.
            EscribirAnclaje(ruta, regla.Aplicacion, regla.Clase, regla.Nombre, regla.Id,
                Escritorio(muerto.ToString("D"), null, 0));
            gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            Verificar(gestor.Reglas.Count == 1 && gestor.Reglas[0].Escritorios.Count == 1 &&
                gestor.Reglas[0].Escritorios[0] == muerto, "el GUID muerto se conserva");
            CicloHasta(gestor, delegate { return gestor.Activas.Contains(ventana.Handle); }, "se vuelve a asociar la ventana");
            Verificar(gestor.Reglas[0].Estado == "Elige un escritorio disponible",
                "la UI avisa de que no hay un escritorio disponible");

            // 2) Mismo GUID muerto con el nombre actual: se resuelve al GUID nuevo y se guarda migrado.
            EscribirAnclaje(ruta, regla.Aplicacion, regla.Clase, regla.Nombre, regla.Id,
                Escritorio(muerto.ToString("D"), nombreActual, indiceActual));
            gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            Verificar(gestor.Reglas[0].Escritorios.Count == 1 && gestor.Reglas[0].Escritorios[0] == actual,
                "el anclaje se resuelve por nombre al GUID actual");
            gestor.Renombrar(gestor.Reglas[0], "Migrado");
            string guardado = File.ReadAllText(ruta);
            Verificar(guardado.Contains("nombre=\"" + Esc(nombreActual) + "\"") &&
                guardado.Contains("indice=\"" + indiceActual + "\""), "el guardado escribe nombre e índice");
            Verificar(!guardado.Contains(muerto.ToString("D")), "el GUID muerto no se vuelve a guardar");
            CicloHasta(gestor, delegate { return gestor.Reglas[0].Estado == "Anclada"; },
                "la ventana vuelve a quedar anclada en su escritorio actual");
            nativas.Estado.Remove(ventana.Handle);
        }
        Console.WriteLine("OK migración de anclajes por nombre");
    }

    static void DisposicionMigrada(Escritorios escritorios, string ruta) {
        var actual = escritorios.Actual();
        string nombreActual = escritorios.Nombre(actual);
        int indiceActual = escritorios.Indice(actual);
        var muerto = Guid.NewGuid();
        Verificar(actual != Guid.Empty && nombreActual.Length > 0, "hay un escritorio actual con nombre");
        using (var ventana = new ProcesoVentana("DisposicionMigrada")) {
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 180, 190, 400, 250, 0x14);
            Thread.Sleep(120);
            var reales = Pantallas.Leer();
            string firma = Pantallas.Firma(reales);

            // a) Disposición antigua: solo el GUID, que ya no existe.
            var vieja = new Disposicion();
            vieja.FuentePantallas = delegate { return reales; };
            vieja.HayLista = delegate { return true; };
            vieja.EscritorioDe = delegate { return muerto; };
            string archivoViejo = Path.ChangeExtension(ruta, ".vieja.xml");
            if (File.Exists(archivoViejo)) File.Delete(archivoViejo);
            vieja.Guardar(archivoViejo, firma);
            SoloDisposicion(archivoViejo, "DisposicionMigrada");
            string textoViejo = File.ReadAllText(archivoViejo);
            Verificar(textoViejo.Contains("escritorio=\"" + muerto.ToString("D") + "\"") &&
                !textoViejo.Contains("nombre=\"") && !textoViejo.Contains("indice=\""),
                "la disposición antigua solo lleva el GUID");
            var devueltas = new List<Guid>();
            vieja.MoverAEscritorio = delegate(IntPtr h, Guid id) { devueltas.Add(id); return true; };
            Verificar(vieja.RestaurarGuardada(archivoViejo, firma) >= 0 && devueltas.Count == 0,
                "un GUID muerto sin nombre ni posición no mueve y no falla");
            File.Delete(archivoViejo);

            // b) Disposición nueva: GUID viejo, pero con nombre y posición que sí existen.
            var nueva = new Disposicion();
            nueva.FuentePantallas = delegate { return reales; };
            nueva.EscritorioDe = delegate { return muerto; };
            nueva.NombreDe = delegate(Guid id) { return nombreActual; };
            nueva.IndiceDe = delegate(Guid id) { return indiceActual; };
            string archivoNuevo = Path.ChangeExtension(ruta, ".nueva.xml");
            if (File.Exists(archivoNuevo)) File.Delete(archivoNuevo);
            nueva.Guardar(archivoNuevo, firma);
            SoloDisposicion(archivoNuevo, "DisposicionMigrada");
            string textoNuevo = File.ReadAllText(archivoNuevo);
            Verificar(textoNuevo.Contains("nombre=\"" + Esc(nombreActual) + "\"") &&
                textoNuevo.Contains("indice=\"" + indiceActual + "\""), "la disposición nueva recuerda nombre e índice");

            var leida = new Disposicion();
            leida.FuentePantallas = delegate { return reales; };
            leida.HayLista = delegate { return true; };
            leida.EscritorioDe = delegate { return Guid.Empty; };
            leida.NombreDe = delegate(Guid id) { return id == actual ? nombreActual : ""; };
            leida.IndiceDe = delegate(Guid id) { return id == actual ? indiceActual : 0; };
            leida.ResolverEscritorio = delegate(string nombre, int indice) {
                return string.Equals(nombre, nombreActual, StringComparison.OrdinalIgnoreCase) ? actual : Guid.Empty;
            };
            var recibidas = new List<Guid>();
            leida.MoverAEscritorio = delegate(IntPtr h, Guid id) { recibidas.Add(id); return true; };
            Verificar(leida.RestaurarGuardada(archivoNuevo, firma) >= 0, "la disposición nueva se lee sin fallar");
            Verificar(recibidas.Count > 0 && recibidas.TrueForAll(id => id == actual),
                "MoverAEscritorio recibe el GUID actual, no el viejo");
            File.Delete(archivoNuevo);

            // c) Un programa cerrado conserva sus sitios al guardar; las CoreWindow no se guardan ni se leen.
            var conserva = new Disposicion();
            conserva.FuentePantallas = delegate { return reales; };
            string archivoConserva = Path.ChangeExtension(ruta, ".conserva.xml");
            if (File.Exists(archivoConserva)) File.Delete(archivoConserva);
            File.WriteAllText(archivoConserva, "<disposiciones><monitores firma=\"" + Esc(firma) + "\">" +
                "<ventana exe=\"C:\\no-existe\\cerrado.exe\" clase=\"Cerrada\" titulo=\"Cerrada\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
                "<ventana exe=\"C:\\no-existe\\nucleo.exe\" clase=\"Windows.UI.Core.CoreWindow\" titulo=\"Nucleo\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
                "</monitores></disposiciones>");
            conserva.Guardar(archivoConserva, firma);
            string textoConserva = File.ReadAllText(archivoConserva);
            Verificar(textoConserva.Contains("titulo=\"Cerrada\"") && conserva.Conservadas == 1,
                "un programa sin ventanas abiertas conserva su sitio");
            Verificar(!textoConserva.Contains("titulo=\"Nucleo\""), "una CoreWindow guardada antes se descarta");
            conserva.Guardar(archivoConserva, firma);
            string segundo = File.ReadAllText(archivoConserva);
            Verificar(segundo.IndexOf("titulo=\"Cerrada\"") == segundo.LastIndexOf("titulo=\"Cerrada\""),
                "guardar otra vez no duplica el sitio conservado");
            File.Delete(archivoConserva);

            // d) Un programa excluido no se guarda, no se lee y no conserva su sitio.
            var excluye = new Disposicion();
            excluye.FuentePantallas = delegate { return reales; };
            string archivoExcluye = Path.ChangeExtension(ruta, ".excluye.xml");
            if (File.Exists(archivoExcluye)) File.Delete(archivoExcluye);
            File.WriteAllText(archivoExcluye, "<disposiciones><monitores firma=\"" + Esc(firma) + "\">" +
                "<ventana exe=\"C:\\no-existe\\Cerrado.exe\" clase=\"Cerrada\" titulo=\"Cerrada\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
                "</monitores></disposiciones>");
            excluye.Excluidos.Add("cerrado.EXE");
            excluye.Guardar(archivoExcluye, firma);
            Verificar(!File.ReadAllText(archivoExcluye).Contains("titulo=\"Cerrada\"") && excluye.Conservadas == 0,
                "un programa excluido no conserva su sitio");
            string exeProceso = Path.GetFileName(System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName);
            excluye.Excluidos.Clear();
            excluye.Excluidos.Add(exeProceso);
            excluye.Guardar(archivoExcluye, firma);
            Verificar(!File.ReadAllText(archivoExcluye).Contains(exeProceso), "las ventanas de un programa excluido no se guardan");
            Verificar(excluye.Programas(archivoExcluye).Count >= 0, "la lista de programas conocidos se puede pedir");
            File.Delete(archivoExcluye);
            Verificar(Rutas.NombreLimpio("  Trabajo: 2/3 ?. ") == "Trabajo_ 2_3 _", "un nombre de disposición se limpia para ser nombre de fichero: [" + Rutas.NombreLimpio("  Trabajo: 2/3 ?. ") + "]");
            Verificar(Rutas.NombreLimpio("   ").Length == 0 && Rutas.NombreLimpio(null).Length == 0, "un nombre vacío no vale");
            Verificar(Rutas.NombreLimpio(new string('a', 200)).Length == 60, "un nombre largo se recorta");
            Verificar(Path.GetDirectoryName(Rutas.DisposicionNombrada("a")) == Path.GetDirectoryName(Rutas.DisposicionNombrada("..\\..\\b")), "un nombre no puede salir de la carpeta de disposiciones");
            // e) Un fichero dañado se aparta y no bloquea el guardado; la copia anterior sana se recupera.
            var danada = new Disposicion();
            danada.FuentePantallas = delegate { return reales; };
            string archivoDanado = Path.ChangeExtension(ruta, ".danado.xml");
            foreach (string x in new[] { archivoDanado, Path.ChangeExtension(archivoDanado, ".corrupta.xml"), Path.ChangeExtension(archivoDanado, ".anterior.xml") })
                if (File.Exists(x)) File.Delete(x);
            File.WriteAllText(archivoDanado, "<disposiciones><monitores firma=");
            Verificar(Disposicion.Cargar(archivoDanado) == null && File.Exists(Path.ChangeExtension(archivoDanado, ".corrupta.xml")) && !File.Exists(archivoDanado),
                "un fichero dañado se aparta y no se lee");
            danada.Guardar(archivoDanado, firma);
            var recien = new XmlDocument(); recien.Load(archivoDanado);
            Verificar(recien.DocumentElement != null, "tras un fichero dañado se guarda uno nuevo y válido");
            File.Copy(archivoDanado, Path.ChangeExtension(archivoDanado, ".anterior.xml"), true);
            File.WriteAllText(archivoDanado, "basura");
            Verificar(Disposicion.Cargar(archivoDanado) != null && File.ReadAllText(archivoDanado).Contains("<disposiciones"),
                "con la copia anterior sana se recupera la disposición");
            foreach (string x in new[] { archivoDanado, Path.ChangeExtension(archivoDanado, ".corrupta.xml"), Path.ChangeExtension(archivoDanado, ".anterior.xml") })
                if (File.Exists(x)) File.Delete(x);

            // f) Programas que faltan: solo los que se pueden abrir, no están abiertos y no son del sistema.
            string donde = Environment.SystemDirectory;
            string abrible = Path.Combine(donde, "where.exe");
            string archivoFaltan = Path.ChangeExtension(ruta, ".faltan.xml");
            File.WriteAllText(archivoFaltan, "<disposiciones><monitores firma=\"" + Esc(firma) + "\">" +
                "<ventana exe=\"" + Esc(abrible) + "\" clase=\"A\" titulo=\"A\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
                "<ventana exe=\"" + Esc(abrible) + "\" clase=\"A\" titulo=\"A2\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
                "<ventana exe=\"C:\\no-existe\\fantasma.exe\" clase=\"B\" titulo=\"B\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
                "<ventana exe=\"" + Esc(Path.Combine(donde, "ApplicationFrameHost.exe")) + "\" clase=\"C\" titulo=\"C\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
                "</monitores></disposiciones>");
            var faltan = new Disposicion { FuentePantallas = delegate { return reales; } }.ProgramasQueFaltan(archivoFaltan, firma);
            Verificar(faltan.Count == 1 && faltan[0] == abrible, "solo se propone abrir el programa cerrado que existe, una vez: " + string.Join(",", faltan.ToArray()));
            File.Delete(archivoFaltan);
            string ajustesAtajos = Path.ChangeExtension(ruta, ".atajos.xml");
            new Ajustes { AtajosDisposicion = true }.Guardar(ajustesAtajos);
            Verificar(Ajustes.Cargar(ajustesAtajos).AtajosDisposicion && !new Ajustes().AtajosDisposicion, "los atajos de disposición se guardan y por defecto están apagados");
            File.Delete(ajustesAtajos);
            Verificar(PanelAnclajes.NombrePrograma("exe:C:\\Program Files\\Mozilla Firefox\\firefox.exe") == "Firefox" &&
                PanelAnclajes.NombrePrograma("aumid:5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App") == "WhatsApp" &&
                PanelAnclajes.EsIdOpaco(PanelAnclajes.NombrePrograma("aumid:308046B0AF4A39CB")) && !PanelAnclajes.EsIdOpaco("Firefox") &&
                PanelAnclajes.NombrePrograma("") == "", "el nombre del programa se saca de la ruta o del id de la app");
            string ajustesExcluye = Path.ChangeExtension(ruta, ".ajustesexcluye.xml");
            new Ajustes { Excluidos = new List<string> { "a.exe", "b.exe" } }.Guardar(ajustesExcluye);
            var releidos = Ajustes.Cargar(ajustesExcluye);
            Verificar(releidos.Excluidos.Count == 2 && releidos.Excluidos[1] == "b.exe", "los programas excluidos se guardan en los ajustes");
            File.Delete(ajustesExcluye);
        }
        Console.WriteLine("OK disposición antigua y nueva con escritorios renombrados");
    }

    static void PersistenciaYAmbiguedad(Escritorios escritorios, string ruta) {
        var nativas = new AnclajesPrueba();
        var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        using (var original = new ProcesoVentana("Original")) {
            nativas.Estado.Add(original.Handle, false);
            Verificar(gestor.Alternar(original.Handle, false) == 0, "Win+Alt+A ancla la ventana");
            Verificar(gestor.Alternar(original.Handle, true) == 10, "estado de ventana anclada");
            Verificar(gestor.Reglas.Count == 1 && File.Exists(ruta), "la regla se guarda de inmediato");
            var reiniciado = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            CicloHasta(reiniciado, delegate {
                return reiniciado.Activas.Contains(original.Handle);
            }, "un residente nuevo recupera la ventana aun abierta");
            nativas.Estado.Remove(original.Handle);
        }

        gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        Verificar(gestor.Reglas.Count == 1, "la regla permanece aunque la aplicacion este cerrada");
        using (var reabierta = new ProcesoVentana("TituloDistinto")) {
            nativas.Estado.Add(reabierta.Handle, false);
            CicloHasta(gestor, delegate { return nativas.Estado[reabierta.Handle]; },
                "la aplicacion reabierta se recupera con un titulo distinto");
            nativas.Estado.Remove(reabierta.Handle);
        }

        using (var primera = new ProcesoVentana("Primera"))
        using (var segunda = new ProcesoVentana("Segunda")) {
            nativas.Estado.Add(primera.Handle, false);
            nativas.Estado.Add(segunda.Handle, false);
            gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            var regla = gestor.Reglas[0];
            CicloHasta(gestor, delegate { return gestor.Candidatas(regla).Count == 2; },
                "se ofrecen las dos ventanas coincidentes");
            Verificar(regla.Ventana == IntPtr.Zero && !nativas.Estado[primera.Handle] && !nativas.Estado[segunda.Handle],
                "la coincidencia ambigua queda pendiente hasta elegir una ventana");
            gestor.Vincular(regla, segunda.Handle);
            CicloHasta(gestor, delegate { return nativas.Estado[segunda.Handle]; }, "se ancla la ventana elegida");
            Verificar(!nativas.Estado[primera.Handle], "la otra ventana sigue libre");

            Verificar(gestor.Alternar(segunda.Handle, false) == 0, "Win+Alt+A quita la regla activa");
            Verificar(!nativas.Estado[segunda.Handle] && gestor.Alternar(segunda.Handle, true) == 11,
                "se retira tambien el anclaje nativo");
            gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            Verificar(gestor.Reglas.Count == 0, "la baja se conserva tras reiniciar");
        }
        Console.WriteLine("OK persistencia, reapertura, coincidencia ambigua, eleccion manual y baja");
    }

    static void MismaVentanaTrasReiniciar(Escritorios escritorios, string ruta) {
        var nativas = new AnclajesPrueba();
        var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        using (var primera = new ProcesoVentana("Video"))
        using (var segunda = new ProcesoVentana("Video")) {
            nativas.Estado.Add(primera.Handle, false);
            nativas.Estado.Add(segunda.Handle, false);
            Verificar(gestor.Alternar(segunda.Handle, false) == 0, "anclaje de una de dos ventanas iguales");
            nativas.Estado[segunda.Handle] = false;
            gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            CicloHasta(gestor, delegate { return nativas.Estado[segunda.Handle]; }, "se reconoce la ventana, no el titulo");
            Verificar(!nativas.Estado[primera.Handle] && gestor.Reglas[0].Ventana == segunda.Handle, "la otra no se toca");
        }
        Console.WriteLine("OK same window recognised after restarting the resident");
    }

    static void ImportarAnclajeExistente(Escritorios escritorios, string ruta) {
        var nativas = new AnclajesPrueba();
        var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        using (var ventana = new ProcesoVentana("AncladaAntes")) {
            nativas.Estado.Add(ventana.Handle, true);
            CicloHasta(gestor, delegate { return gestor.Reglas.Count == 1; }, "se importa el anclaje nativo existente");
            Verificar(gestor.Activas.Contains(ventana.Handle), "el anclaje importado queda activo");
        }
        gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        Verificar(gestor.Reglas.Count == 1, "la regla importada se conserva en disco");
        gestor.Quitar(gestor.Reglas[0]);
        gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        Verificar(gestor.Reglas.Count == 0, "se quita una regla aunque su ventana este cerrada");
        Console.WriteLine("OK importacion de anclaje nativo y baja con la ventana cerrada");
    }

    static void AlcanceYGuardadoFallido(Escritorios escritorios, string ruta) {
        var nativas = new AnclajesPrueba();
        var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        var actual = escritorios.Actual();
        Verificar(actual != Guid.Empty && escritorios.Lista().ContainsKey(actual), "se reconoce el escritorio actual");
        using (var ventana = new ProcesoVentana("Alcance")) {
            nativas.Estado.Add(ventana.Handle, false);
            Verificar(gestor.Alternar(ventana.Handle, false) == 0, "anclaje inicial");
            var regla = gestor.Reglas[0];
            gestor.Configurar(regla, new List<Guid> { actual, actual });
            Verificar(nativas.Estado[ventana.Handle], "en un escritorio permitido la ventana sigue anclada");
            Verificar(regla.Escritorios.Count == 1 && regla.Escritorios[0] == actual, "se conserva el GUID elegido");
            var reiniciado = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            Verificar(reiniciado.Reglas[0].Escritorios.Count == 1 &&
                reiniciado.Reglas[0].Escritorios[0] == actual, "el escritorio elegido se recupera del disco");

            bool invalido = false;
            try { gestor.Configurar(regla, new List<Guid> { Guid.Empty }); }
            catch (ArgumentException) { invalido = true; }
            Verificar(invalido && regla.Escritorios.Count == 1 && regla.Escritorios[0] == actual,
                "una seleccion invalida conserva el alcance anterior");

            using (File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                bool bloqueado = false;
                try { gestor.Configurar(regla, new List<Guid>()); }
                catch (IOException) { bloqueado = true; }
                Verificar(bloqueado && nativas.Estado[ventana.Handle] &&
                    regla.Escritorios.Count == 1 && regla.Escritorios[0] == actual,
                    "un fallo al guardar conserva el alcance y el anclaje anterior");
            }

            gestor.Soltar();
            Verificar(!nativas.Estado[ventana.Handle], "al salir no queda el anclaje temporal");
            gestor.Ciclo();
            Verificar(nativas.Estado[ventana.Handle] && gestor.Reglas.Count == 1, "el anclaje temporal vuelve y no crea otra regla");

            gestor.Configurar(regla, new List<Guid> { Guid.NewGuid() });
            Verificar(!nativas.Estado[ventana.Handle], "fuera de sus escritorios la ventana no queda anclada");

            gestor.Configurar(regla, new List<Guid>());
            Verificar(nativas.Estado[ventana.Handle], "volver a todos recupera el anclaje nativo");

            gestor.Renombrar(regla, "  Mi nombre  ");
            var conAlias = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            Verificar(conAlias.Reglas[0].Alias == "Mi nombre", "el nombre elegido se guarda");
        }
        Console.WriteLine("OK alcance, persistencia por GUID y recuperacion ante error de escritura");
    }

    static void QuitarAntesDelPrimerCiclo(Escritorios escritorios, string ruta) {
        var nativas = new AnclajesPrueba();
        var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        using (var ventana = new ProcesoVentana("AtajoTrasArranque")) {
            nativas.Estado.Add(ventana.Handle, false);
            Verificar(gestor.Alternar(ventana.Handle, false) == 0, "anclaje antes de reiniciar el residente");
            gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
            Verificar(gestor.Alternar(ventana.Handle, false) == 0, "desanclaje antes de la primera pasada periodica");
            gestor.Ciclo();
            Verificar(!nativas.Estado[ventana.Handle] && gestor.Reglas.Count == 0,
                "el primer ciclo no vuelve a anclar la ventana");
        }
        Console.WriteLine("OK desanclaje desde el atajo inmediatamente despues de reiniciar");
    }

    static void AnclarDesdeSelector(Escritorios escritorios, string ruta) {
        var nativas = new AnclajesPrueba();
        var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        using (var primera = new ProcesoVentana("SelectorDuplicado"))
        using (var segunda = new ProcesoVentana("SelectorDuplicado")) {
            nativas.Estado.Add(primera.Handle, false);
            nativas.Estado.Add(segunda.Handle, false);
            try {
                var disponibles = gestor.DisponiblesParaAnclar();
                Verificar(disponibles.ContainsKey(primera.Handle) && disponibles.ContainsKey(segunda.Handle) &&
                    disponibles[primera.Handle] != disponibles[segunda.Handle], "el selector distingue titulos iguales");
                var regla = gestor.AnclarSeleccionada(primera.Handle);
                Verificar(nativas.Estado[primera.Handle] && !nativas.Estado[segunda.Handle] &&
                    regla.Ventana == primera.Handle && File.Exists(ruta), "se ancla y guarda solo la ventana elegida");
                Verificar(ReferenceEquals(regla, gestor.AnclarSeleccionada(primera.Handle)) && nativas.Estado[primera.Handle],
                    "reintentar el alta no alterna el anclaje");

                disponibles = gestor.DisponiblesParaAnclar();
                Verificar(!disponibles.ContainsKey(primera.Handle) && disponibles.ContainsKey(segunda.Handle),
                    "las ventanas gestionadas desaparecen del selector");
                gestor.CerrarSelectorAnclaje();
                bool cancelada = false;
                try { gestor.AnclarSeleccionada(segunda.Handle); }
                catch (InvalidOperationException) { cancelada = true; }
                Verificar(cancelada && !nativas.Estado[segunda.Handle], "cancelar invalida la seleccion anterior");
                Verificar(gestor.DisponiblesParaAnclar().ContainsKey(segunda.Handle), "se puede reabrir el selector tras cancelar");
                nativas.Estado[segunda.Handle] = true;
                gestor.AnclarSeleccionada(segunda.Handle);
                Verificar(nativas.Estado[segunda.Handle] && gestor.Reglas.Count == 2,
                    "si Windows ancla entre la lista y la seleccion, se guarda sin desanclar");
            } finally { gestor.CerrarSelectorAnclaje(); }
        }

        var temporal = new ProcesoVentana("SelectorCaducado");
        var handle = temporal.Handle;
        using (temporal) {
            nativas.Estado.Add(handle, false);
            Hasta(() => gestor.DisponiblesParaAnclar().ContainsKey(handle), "se ofrece la ventana antes de cerrarse");   // a new window is briefly not offered
        }
        try {
            bool caducada = false;
            try { gestor.AnclarSeleccionada(handle); }
            catch (InvalidOperationException) { caducada = true; }
            Verificar(caducada && !nativas.Estado[handle] && gestor.Reglas.Count == 2,
                "rechazar la seleccion cerrada no altera las reglas");
        } finally { gestor.CerrarSelectorAnclaje(); }
        Console.WriteLine("OK window picker, duplicate titles, idempotency and stale selection");
    }

    static bool Delante(IntPtr primero, IntPtr segundo) {
        var ventanas = new List<IntPtr>();
        Nat.EnumWindows(delegate(IntPtr h, IntPtr datos) { ventanas.Add(h); return true; }, IntPtr.Zero);
        return ventanas.Contains(primero) && ventanas.Contains(segundo) &&
            ventanas.IndexOf(primero) < ventanas.IndexOf(segundo);
    }

    static void CapturarORestaurar(Escritorios escritorios, HashSet<IntPtr> ancladas) {
        escritorios.Ciclo(ancladas, false);
        Thread.Sleep(260);
        escritorios.Ciclo(ancladas, false);
        Thread.Sleep(360);
        escritorios.Ciclo(ancladas, false);
    }

    static void OrdenPorEscritorio() {
        var shell = (IServiceProv)Activator.CreateInstance(Type.GetTypeFromCLSID(
            new Guid("C2F03A33-21F5-47FA-B4BB-156362A2F239")));
        var servicio = new Guid("C5E0CDCA-7B6E-41B2-9FC4-D93975CC467B");
        var iid = typeof(IDesktopManagerInternal).GUID;
        object resultado;
        Marshal.ThrowExceptionForHR(shell.QueryService(ref servicio, ref iid, out resultado));
        var api = (IDesktopManagerInternal)resultado;
        var inicial = api.GetCurrentDesktop();
        var temporales = new List<IDesktop>();
        try {
            for (int i = 0; i < 3; i++) temporales.Add(api.CreateDesktop());
            api.SwitchDesktop(temporales[0]);
            Thread.Sleep(650);
            using (var escritorios = new Escritorios())
            using (var anclada = new ProcesoVentana("Anclada")) {
                var ids = new List<Guid> { temporales[0].GetId(), temporales[1].GetId() };
                var ancladas = new HashSet<IntPtr> { anclada.Handle };
                api.SwitchDesktop(temporales[1]);
                Thread.Sleep(650);
                Verificar(escritorios.Situar(anclada.Handle, ids), "pin moves to the second desktop");
                using (var anterior = new ProcesoVentana("Anterior"))
                using (var siguiente = new ProcesoVentana("Siguiente")) {
                    const uint soloOrden = 0x13;
                    Nat.SetWindowPos(anclada.Handle, anterior.Handle, 0, 0, 0, 0, soloOrden);
                    Nat.SetWindowPos(siguiente.Handle, anclada.Handle, 0, 0, 0, 0, soloOrden);
                    Verificar(Delante(anterior.Handle, anclada.Handle) && Delante(anclada.Handle, siguiente.Handle),
                        "initial order has an ordinary window on each side of the pin");
                    CapturarORestaurar(escritorios, ancladas);
                    api.SwitchDesktop(temporales[2]);
                    Thread.Sleep(650);
                    Verificar(escritorios.Situar(anclada.Handle, ids) && !escritorios.EnActual(anclada.Handle),
                        "pin stays out of the excluded desktop");
                    CapturarORestaurar(escritorios, ancladas);
                    api.SwitchDesktop(temporales[1]);
                    Thread.Sleep(650);
                    Nat.SetWindowPos(anclada.Handle, siguiente.Handle, 0, 0, 0, 0, soloOrden);
                    Nat.SetWindowPos(anterior.Handle, anclada.Handle, 0, 0, 0, 0, soloOrden);
                    Verificar(Delante(siguiente.Handle, anclada.Handle) && Delante(anclada.Handle, anterior.Handle),
                        "ordinary neighbours reverse on return");
                    var foco = Nat.GetForegroundWindow();
                    CapturarORestaurar(escritorios, ancladas);
                    Verificar(Delante(anclada.Handle, siguiente.Handle) && Delante(siguiente.Handle, anterior.Handle),
                        "pin stays above its original successor without reversing the ordinary windows");
                    Verificar(foco == Nat.GetForegroundWindow(), "restoring order preserves the foreground window");
                }
            }
        } finally {
            api.SwitchDesktop(inicial);
            foreach (var desktop in temporales) api.RemoveDesktop(desktop, inicial);
        }
        Console.WriteLine("OK desktop exclusion, reversed window order and foreground preservation");
    }

    // 1.8.0: history of the automatic layout, programs left alone, reopenings only, order of every window.
    static void FuncionesNuevas(Escritorios escritorios, string carpeta) {
        var fechas = new List<DateTime>();
        var fin = new DateTime(2026, 3, 20, 18, 0, 0);
        for (int dia = 0; dia < 10; dia++)
            for (int hora = 0; hora < 5; hora++) fechas.Add(fin.AddDays(-dia).AddHours(-hora));
        var quedan = Historial.Conservar(fechas);
        Verificar(quedan.Count == 26, "quedan las 24 ultimas y la ultima de dos dias mas: " + quedan.Count);
        Verificar(quedan.Contains(fin.AddDays(-6)) && !quedan.Contains(fin.AddDays(-7)), "se llega a siete dias, no mas");
        Verificar(quedan.Contains(fin.AddDays(-4).AddHours(-3)) && !quedan.Contains(fin.AddDays(-5).AddHours(-1)),
            "del sexto dia solo queda la ultima");

        string origen = Path.Combine(carpeta, "historia.xml"), copias = Path.Combine(carpeta, "historial");
        File.WriteAllText(origen, "<disposiciones />");
        Historial.Archivar(origen, copias, fin);
        Historial.Archivar(origen, copias, fin.AddMinutes(59));
        Verificar(Historial.Listar(copias).Count == 1, "como mucho una copia por hora");
        File.WriteAllText(Path.Combine(copias, "20260320-1800.corrupta.xml"), "x");
        Historial.Archivar(origen, copias, fin.AddMinutes(61));
        var lista = Historial.Listar(copias);
        Verificar(lista.Count == 2 && lista[0].Key == fin.AddMinutes(61), "la mas reciente primero y sin ficheros ajenos");
        for (int i = 2; i < 40; i++) Historial.Archivar(origen, copias, fin.AddHours(i));
        Verificar(Historial.Listar(copias).Count <= Historial.Horarias + Historial.Diarias, "las viejas se borran");
        Verificar(File.Exists(Path.Combine(copias, "20260320-1800.corrupta.xml")), "lo que no es una copia no se toca");

        var ajustes = new Ajustes { SoloAlReabrir = true };
        ajustes.Excluidos.Add("uno.exe");
        string archivo = Path.Combine(carpeta, "ajustes180.xml");
        ajustes.Guardar(archivo);
        Verificar(Ajustes.Cargar(archivo).SoloAlReabrir, "la casilla de solo al reabrir se guarda");
        var copia = ajustes.Copia();
        copia.Excluidos.Add("dos.exe");
        Verificar(ajustes.Excluidos.Count == 1 && copia.SoloAlReabrir, "la copia de los ajustes no comparte la lista");

        var disposicion = new Disposicion();
        using (var ventana = new ProcesoVentana("Excluida")) {
            Verificar(disposicion.RecienArrancado(ventana.Handle), "un programa recien arrancado");
            disposicion.InicioDe = delegate { return DateTime.Now.AddMinutes(-5); };
            Verificar(!disposicion.RecienArrancado(ventana.Handle), "uno que lleva rato abierto no");
            disposicion.InicioDe = delegate { return null; };
            Verificar(!disposicion.RecienArrancado(ventana.Handle), "sin saber cuando arranco no se mueve");

            string firma = Pantallas.Firma(Pantallas.Leer());
            var solo = ventana.Handle;
            Func<IntPtr, bool> incluir = h => h == solo;
            Nat.SetWindowPos(solo, IntPtr.Zero, 150, 160, 400, 250, 0x14);
            Thread.Sleep(150);
            disposicion.Apuntar(firma, incluir);
            Nat.SetWindowPos(solo, IntPtr.Zero, 40, 50, 400, 250, 0x14);
            Thread.Sleep(150);
            disposicion.Excluidos.Add(Path.GetFileName(typeof(Pruebas).Assembly.Location));
            Verificar(disposicion.Restaurar(firma, incluir, "prueba pasada 1") == 0 && EstaEn(solo, 40, 50),
                "un programa excluido no se recoloca al volver las pantallas");
            disposicion.Excluidos.Clear();
            Verificar(disposicion.Restaurar(firma, incluir, "prueba pasada 1") == 1, "sin excluirlo si");
            Hasta(delegate { return EstaEn(solo, 150, 160); }, "la ventana vuelve a su sitio");
        }

        using (var a = new ProcesoVentana("Orden A"))
        using (var b = new ProcesoVentana("Orden B"))
        using (var c = new ProcesoVentana("Orden C")) {
            const uint soloOrden = 0x13;
            Action<IntPtr, IntPtr, IntPtr> ordenar = (primera, segunda, tercera) => {
                Nat.SetWindowPos(primera, IntPtr.Zero, 0, 0, 0, 0, soloOrden);
                Nat.SetWindowPos(segunda, primera, 0, 0, 0, 0, soloOrden);
                Nat.SetWindowPos(tercera, segunda, 0, 0, 0, 0, soloOrden);
                Thread.Sleep(200);
            };
            var nadie = new HashSet<IntPtr>();
            escritorios.RecordarOrden = true;
            escritorios.Todas = true;
            try {
                ordenar(a.Handle, b.Handle, c.Handle);
                Verificar(Delante(a.Handle, b.Handle) && Delante(b.Handle, c.Handle), "orden inicial");
                CapturarORestaurar(escritorios, nadie);
                escritorios.Ciclo(nadie, true);
                ordenar(c.Handle, b.Handle, a.Handle);
                Verificar(Delante(c.Handle, b.Handle) && Delante(b.Handle, a.Handle), "orden revuelto");
                escritorios.RecuperarOrden(nadie);
                Hasta(delegate { return Delante(a.Handle, b.Handle) && Delante(b.Handle, c.Handle); },
                    "con todas, tras un cambio de pantallas vuelve el orden sin nada anclado");
            } finally { escritorios.Todas = false; }
        }
        Console.WriteLine("OK historial, excluidos al recuperar, solo al reabrir y orden de todas");
    }

    static void AjustesPersistentes(string ruta) {
        var inicial = Ajustes.Cargar(ruta);
        Verificar(inicial.Atajo && inicial.Orden && inicial.Monitores && inicial.Colocar, "sin archivo todo queda activado");
        new Ajustes { Atajo = false, Monitores = false, Colocar = false }.Guardar(ruta);
        Verificar(!Ajustes.Cargar(ruta).Colocar, "el ajuste de colocar al abrirse se guarda");
        new Ajustes { Atajo = false, Orden = false }.Guardar(ruta);
        var leidos = Ajustes.Cargar(ruta);
        Verificar(!leidos.Atajo && !leidos.Orden && leidos.Monitores, "los ajustes se guardan y se reemplazan");
        File.WriteAllText(ruta, "no es xml");
        Verificar(Ajustes.Cargar(ruta).Atajo, "un archivo roto no impide arrancar");
        Console.WriteLine("OK settings persistence");
    }

    static void InicioConWindows(string carpeta) {
        string valor = InicioWindows.Valor, acceso = InicioWindows.Acceso;
        InicioWindows.Valor = "Linde.Prueba";
        InicioWindows.Acceso = Path.Combine(carpeta, "inicio.lnk");   // never the real Startup shortcut
        try {
            Verificar(!InicioWindows.Activo(), "empieza desactivado");
            Verificar(InicioWindows.Establecer(true), "se activa");
            Verificar(Ajustes.Cargar(Path.Combine(carpeta, "no-existe.xml")).Inicio, "los ajustes reflejan el inicio activado");
            using (var clave = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                Verificar((string)clave.GetValue("Linde.Prueba") == InicioWindows.Comando() && InicioWindows.Comando().EndsWith("\" --bandeja"),
                    "el comando va entrecomillado y arranca en la bandeja");
            File.WriteAllText(InicioWindows.Acceso, "");
            Verificar(!InicioWindows.Establecer(false) && !File.Exists(InicioWindows.Acceso), "al desactivar se quitan el valor y el acceso directo");
            File.WriteAllText(InicioWindows.Acceso, "");
            Verificar(InicioWindows.Activo(), "el acceso directo del instalador cuenta como activado");
            InicioWindows.Establecer(false);
        } finally {
            InicioWindows.Establecer(false);
            InicioWindows.Valor = valor;
            InicioWindows.Acceso = acceso;
        }
        Console.WriteLine("OK start with Windows");
    }

    static void PosicionesDeVentanas(string ruta) {
        var disposicion = new Disposicion();
        using (var ventana = new ProcesoVentana("Posicion")) {
            Func<IntPtr, bool> solo = h => h == ventana.Handle;
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 120, 130, 420, 260, 0x14);
            Thread.Sleep(100);
            disposicion.Apuntar("prueba", solo);
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 40, 50, 300, 200, 0x14);
            Thread.Sleep(100);
            Verificar(disposicion.Restaurar("prueba", solo, "prueba") == 1, "se recoloca la ventana movida");
            Hasta(delegate {
                RECT r;
                Nat.GetWindowRect(ventana.Handle, out r);
                return r.Left == 120 && r.Top == 130 && r.Right - r.Left == 420;
            }, "la ventana recupera posicion y tamano");
            Verificar(disposicion.Restaurar("otros monitores", solo, "prueba") == -1, "sin datos para otra disposicion");

            // A transient monitor arrangement must not overwrite the positions of the real one.
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 120, 130, 420, 260, 0x14);
            Thread.Sleep(100);
            disposicion.Apuntar("dos pantallas", solo);
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 10, 20, 300, 200, 0x14);   // Windows crams it onto one screen
            Thread.Sleep(100);
            disposicion.Apuntar("una pantalla", solo);
            Verificar(disposicion.Restaurar("dos pantallas", solo, "prueba") == 1, "las posiciones de dos pantallas siguen intactas");
            Hasta(delegate {
                RECT r;
                Nat.GetWindowRect(ventana.Handle, out r);
                return r.Left == 120 && r.Top == 130 && r.Right - r.Left == 420;
            }, "se recupera la posicion de dos pantallas, no la de una");
            Verificar(disposicion.Restaurar("una pantalla", solo, "prueba") == 1, "la disposicion de una pantalla se guarda aparte");

            // The same monitors in another arrangement: the window follows its monitor.
            var reales = Pantallas.Leer();
            Verificar(reales.Count > 0 && reales[0].Id.Length > 0, "se reconocen los monitores por identidad");
            Verificar(!Pantallas.Firma(reales).Contains(","), "la firma no depende de las coordenadas");
            Func<int, int, List<Pantalla>> movidos = delegate (int dx, int dy) {
                var copia = new List<Pantalla>();
                foreach (var p in reales) {
                    var r = p.R; r.Left += dx; r.Right += dx; r.Top += dy; r.Bottom += dy;
                    copia.Add(new Pantalla { Id = p.Id, H = p.H, R = r });
                }
                return copia;
            };
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 150, 160, 400, 250, 0x14);
            Thread.Sleep(100);
            disposicion.Apuntar("mismos monitores", solo);
            disposicion.FuentePantallas = delegate { return movidos(40, 30); };   // Windows now reports every monitor 40, 30 further on
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 10, 10, 400, 250, 0x14);
            Thread.Sleep(100);
            Verificar(disposicion.Restaurar("mismos monitores", solo, "prueba") == 1, "se recoloca aunque los monitores esten en otras coordenadas");
            Hasta(delegate {
                RECT r;
                Nat.GetWindowRect(ventana.Handle, out r);
                return r.Left == 190 && r.Top == 190;
            }, "la ventana sigue a su monitor (190,190)");
            disposicion.FuentePantallas = Pantallas.Leer;

            // Saved layouts: identity, and the older coordinate-based ones.
            var escritorio = new Guid("11111111-2222-3333-4444-555555555555");
            var devueltas = new List<Guid>();
            disposicion.EscritorioDe = delegate { return escritorio; };
            disposicion.MoverAEscritorio = delegate (IntPtr h, Guid id) { devueltas.Add(id); return true; };
            string archivo = Path.ChangeExtension(ruta, ".guardada.xml");
            if (File.Exists(archivo)) File.Delete(archivo);
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 220, 230, 400, 250, 0x14);
            Thread.Sleep(100);
            Verificar(disposicion.Guardar(archivo, Pantallas.Firma(reales)) >= 1, "se guarda la disposicion");
            Verificar(File.ReadAllText(archivo).Contains("monitor=\"" + reales[0].Id + "\""), "la disposicion guardada recuerda el monitor");
            Verificar(File.ReadAllText(archivo).Contains("escritorio=\"" + escritorio.ToString("D") + "\""),
                "la disposicion guardada recuerda el escritorio virtual");
            disposicion.FuentePantallas = delegate { return movidos(25, 15); };
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 10, 10, 400, 250, 0x14);
            Thread.Sleep(100);
            disposicion.RestaurarGuardada(archivo, Pantallas.Firma(reales));
            Hasta(delegate {
                RECT r;
                Nat.GetWindowRect(ventana.Handle, out r);
                return r.Left == 245 && r.Top == 245;
            }, "la disposicion guardada se traslada a donde esta ahora el monitor");
            Verificar(devueltas.Contains(escritorio), "la disposicion guardada devuelve la ventana a su escritorio");
            Verificar(disposicion.HayQueDeshacer, "tras restaurar se puede deshacer");
            Verificar(disposicion.Deshacer() >= 1, "deshacer mueve la ventana");
            Hasta(delegate {
                RECT r;
                Nat.GetWindowRect(ventana.Handle, out r);
                return r.Left == 10 && r.Top == 10;
            }, "deshacer devuelve la ventana a donde estaba antes de restaurar (10,10)");
            Verificar(!disposicion.HayQueDeshacer && disposicion.Deshacer() == -1, "no se puede deshacer dos veces");
            disposicion.FuentePantallas = Pantallas.Leer;
            var antigua = File.ReadAllText(archivo).Replace(" monitor=\"" + reales[0].Id + "\"", "")
                .Replace(" escritorio=\"" + escritorio.ToString("D") + "\"", "");
            foreach (var p in reales) antigua = antigua.Replace(Pantallas.Firma(reales), Pantallas.FirmaGeometrica(reales));
            File.WriteAllText(archivo, antigua);
            int devueltasAntes = devueltas.Count;
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 10, 10, 400, 250, 0x14);
            Thread.Sleep(100);
            Verificar(disposicion.RestaurarGuardada(archivo, Pantallas.Firma(reales)) >= 1, "una disposicion de antes (por coordenadas) sigue sirviendo");
            Hasta(delegate {
                RECT r;
                Nat.GetWindowRect(ventana.Handle, out r);
                return r.Left == 220 && r.Top == 230;
            }, "la disposicion antigua devuelve la ventana a sus coordenadas");
            Verificar(devueltas.Count == devueltasAntes, "una disposicion sin escritorio no mueve la ventana de escritorio");
            File.Delete(archivo);

            // The shell can stop answering while Windows closes the session: the open window keeps the
            // desktop of its previous place, and the layout holds one entry, not a blank duplicate.
            string apagado = Path.ChangeExtension(ruta, ".apagado.xml");
            if (File.Exists(apagado)) File.Delete(apagado);
            disposicion.EscritorioDe = delegate { return escritorio; };
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 220, 230, 400, 250, 0x14);
            Thread.Sleep(100);
            disposicion.Guardar(apagado, Pantallas.Firma(reales));
            disposicion.EscritorioDe = delegate { return Guid.Empty; };
            disposicion.Guardar(apagado, Pantallas.Firma(reales));
            var docApagado = new XmlDocument();
            docApagado.Load(apagado);
            int nuestras = 0;
            bool conservaEscritorio = false;
            foreach (XmlElement e in docApagado.SelectNodes("disposiciones/monitores/ventana"))
                if (e.GetAttribute("titulo") == "Posicion") {
                    nuestras++;
                    conservaEscritorio = e.GetAttribute("escritorio") == escritorio.ToString("D");
                }
            Verificar(nuestras == 1 && conservaEscritorio,
                "si el escritorio no responde al guardar se conserva el anterior y no queda una entrada repetida");
            File.Delete(apagado);
            disposicion.EscritorioDe = delegate { return escritorio; };

            // Minimized by something else while the screens were off: it comes back, once per sequence.
            Nat.ShowWindow(ventana.Handle, 6);
            Thread.Sleep(150);
            Verificar(Nat.IsIconic(ventana.Handle), "la ventana queda minimizada");
            disposicion.Restaurar("prueba", solo, "x pasada 1");
            Hasta(delegate { return !Nat.IsIconic(ventana.Handle); }, "una ventana minimizada sin querer vuelve");
            Nat.ShowWindow(ventana.Handle, 6);
            Thread.Sleep(150);
            disposicion.Restaurar("prueba", solo, "x pasada 2");
            Thread.Sleep(300);
            Verificar(Nat.IsIconic(ventana.Handle), "no se desminimiza dos veces en la misma secuencia");

            // Minimized by the user before the pause: it stays that way.
            Nat.ShowWindow(ventana.Handle, 4);
            Thread.Sleep(150);
            disposicion.Apuntar("prueba", solo);
            Nat.ShowWindow(ventana.Handle, 6);
            Thread.Sleep(150);
            disposicion.Apuntar("prueba", solo);
            disposicion.Restaurar("prueba", solo, "y pasada 1");
            Thread.Sleep(300);
            Verificar(Nat.IsIconic(ventana.Handle), "una ventana minimizada a proposito se queda minimizada");

            // An app reopening two windows: every saved place goes to one window only.
            string reparto = Path.ChangeExtension(ruta, ".reparto.xml");
            if (File.Exists(reparto)) File.Delete(reparto);
            using (var otra = new ProcesoVentana("Posicion")) {
                Nat.ShowWindow(ventana.Handle, 4);   // the test above left it minimized
                Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 120, 130, 420, 260, 0x14);
                Nat.SetWindowPos(otra.Handle, IntPtr.Zero, 640, 130, 420, 260, 0x14);
                Thread.Sleep(150);
                disposicion.Guardar(reparto, Pantallas.Firma(reales));
                var primera = disposicion.Candidatas(reparto, Pantallas.Firma(reales), ventana.Handle);
                var segunda = disposicion.Candidatas(reparto, Pantallas.Firma(reales), otra.Handle);
                Verificar(primera.Count >= 2, "se encuentran las dos posiciones guardadas de la misma app");
                Verificar(segunda.Count == primera.Count, "mientras no se toman, las dos ventanas ven las mismas posiciones");
                Verificar(disposicion.ColocarAlAbrir(ventana.Handle, primera[0], true), "se coloca la primera ventana al abrirse");
                segunda = disposicion.Candidatas(reparto, Pantallas.Firma(reales), otra.Handle);
                Verificar(segunda.Count == primera.Count - 1, "la posicion que ya tomo una ventana no se le da a la otra");
                Verificar(disposicion.ColocarAlAbrir(otra.Handle, segunda[0], true), "la segunda ventana toma la otra posicion");
                Verificar(disposicion.Candidatas(reparto, Pantallas.Firma(reales), otra.Handle).Count == 1,
                    "cada ventana sigue viendo la posicion que ya es suya");
                using (var tercera = new ProcesoVentana("Posicion")) {
                    Thread.Sleep(200);
                    Verificar(disposicion.Candidatas(reparto, Pantallas.Firma(reales), tercera.Handle).Count == 0,
                        "una tercera ventana de la misma app ya no tiene posiciones libres");
                }
                File.Delete(reparto);
            }

            // A window that opens with a title nobody saved must not raise a question nor take a place that is not its own.
            string nueva = Path.ChangeExtension(ruta, ".nueva.xml");
            if (File.Exists(nueva)) File.Delete(nueva);
            string firmaNueva = Pantallas.Firma(reales);
            using (var viva = new ProcesoVentana("Alfa")) {
                using (var delta = new ProcesoVentana("Delta")) {
                    Nat.SetWindowPos(delta.Handle, IntPtr.Zero, 200, 220, 400, 250, 0x14);
                    Nat.SetWindowPos(viva.Handle, IntPtr.Zero, 700, 220, 400, 250, 0x14);
                    Thread.Sleep(150);
                    disposicion.Guardar(nueva, firmaNueva);
                    using (var otraNueva = new ProcesoVentana("Gamma")) {
                        // Delta and Alfa are open and keep their own places: nothing is left for Gamma.
                        Verificar(disposicion.Candidatas(nueva, firmaNueva, otraNueva.Handle).Count == 0,
                            "una ventana con un titulo nuevo no recibe los sitios de ventanas que siguen abiertas");
                    }
                }
                Thread.Sleep(200);
                using (var recien = new ProcesoVentana("Gamma")) {
                    disposicion.InicioDe = delegate(uint pid) { return DateTime.Now; };
                    var libres = disposicion.Candidatas(nueva, firmaNueva, recien.Handle);
                    Verificar(libres.Count == 1 && libres[0].Titulo == "Delta",
                        "una app que acaba de arrancar recibe el unico sitio libre aunque cambie el titulo");
                    disposicion.InicioDe = delegate(uint pid) { return DateTime.Now.AddMinutes(-10); };
                    Verificar(disposicion.Candidatas(nueva, firmaNueva, recien.Handle).Count == 0,
                        "una ventana nueva de una app que lleva tiempo abierta no recibe un sitio por descarte");
                    disposicion.InicioDe = delegate(uint pid) { return null; };
                    Verificar(disposicion.Candidatas(nueva, firmaNueva, recien.Handle).Count == 0,
                        "sin saber cuando arranco la app no se adivina");
                }
            }
            File.Delete(nueva);

            // The first segment of an editor title is the open file: the folder and the app name still tell it.
            using (var editor = new ProcesoVentana("a.cs - proj - Editor")) {
                Nat.SetWindowPos(editor.Handle, IntPtr.Zero, 300, 300, 400, 250, 0x14);
                Thread.Sleep(150);
                disposicion.Guardar(nueva, firmaNueva);
            }
            Thread.Sleep(200);
            disposicion.InicioDe = delegate(uint pid) { return DateTime.Now.AddMinutes(-10); };
            using (var otroArchivo = new ProcesoVentana("b.cs - proj - Editor")) {
                var eq = disposicion.Candidatas(nueva, firmaNueva, otroArchivo.Handle);
                Verificar(eq.Count == 1 && eq[0].Titulo == "a.cs - proj - Editor",
                    "el mismo titulo salvo el primer segmento encuentra su sitio");
                using (var hermana = new ProcesoVentana("c.cs - proj - Editor")) {
                    Verificar(disposicion.Candidatas(nueva, firmaNueva, otroArchivo.Handle).Count == 0,
                        "otra ventana abierta de la misma carpeta ya cubre ese sitio");
                }
            }
            File.Delete(nueva);
        }
        Console.WriteLine("OK window positions");
    }

    // La rueda del raton sobre un desplegable cerrado no cambia su valor.
    static void RuedaDelRaton() {
        using (var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Left = 0, Top = 0, Width = 320, Height = 180 }) {
            var combo = new ComboLinde { Left = 20, Top = 20, Width = 220 };
            var otro = new Button { Left = 20, Top = 80, Width = 100, Text = "otro" };
            combo.Items.Add("uno"); combo.Items.Add("dos"); combo.Items.Add("tres");
            combo.SelectedIndex = 0;
            form.Controls.Add(combo);
            form.Controls.Add(otro);
            form.Show();
            combo.Focus();
            Application.DoEvents();
            IntPtr rueda = new IntPtr(unchecked((int)(-120 << 16)));
            IntPtr punto = new IntPtr((20 << 16) | 40);
            SendMessage(combo.Handle, 0x020A, rueda, punto);
            Application.DoEvents();
            Verificar(combo.SelectedIndex == 0, "la rueda no cambia el desplegable cerrado con el foco");
            otro.Focus();
            Application.DoEvents();
            SendMessage(combo.Handle, 0x020A, rueda, punto);
            Application.DoEvents();
            Verificar(combo.SelectedIndex == 0, "la rueda no cambia el desplegable cerrado al pasar por encima");
        }
        Console.WriteLine("OK mouse wheel");
    }

    static void Rechaza(Action accion, string detalle) {
        try { accion(); }
        catch (Exception) { return; }
        throw new Exception("Se aceptó lo que debía rechazarse: " + detalle);
    }

    // Versions in order, manifest checks, download and install with an in-memory answer,
    // and the uninstall key that tells an installed copy from a portable folder.
    static void ComprobarActualizaciones() {
        Verificar(Actualizaciones.MasNueva("1.4.0", "1.3.0"), "una versión mayor es más nueva");
        Verificar(Actualizaciones.MasNueva("v1.4.0", "1.3.9"), "la etiqueta con v se compara igual");
        Verificar(Actualizaciones.MasNueva("1.10.0", "1.9.9"), "las partes se comparan como números, no como texto");
        Verificar(!Actualizaciones.MasNueva("1.3.0", "1.3.0"), "la misma versión no es más nueva");
        Verificar(!Actualizaciones.MasNueva("1.2.9", "1.3.0"), "una versión menor no es más nueva");
        Verificar(!Actualizaciones.MasNueva("1.4", "1.4.0"), "1.4 no es más nueva que 1.4.0");
        Verificar(!Actualizaciones.MasNueva("next", "1.4.0"), "una etiqueta que no es un número no es una versión");

        var contenido = new byte[(1 << 20) + 7];   // above the smallest size a real setup can have
        for (int i = 0; i < contenido.Length; i++) contenido[i] = (byte)(i * 7);
        string referencia = Path.Combine(Path.GetTempPath(), "linde-prueba-" + Guid.NewGuid().ToString("N"));
        File.WriteAllBytes(referencia, contenido);
        string huella = Actualizaciones.Huella(referencia);
        File.Delete(referencia);

        string bueno = "{\"version\":\"1.4.0\",\"tag\":\"v1.4.0\",\"file\":\"Linde-Setup-x64.exe\",\"sha256\":\"" +
            huella + "\",\"size\":" + contenido.Length + "}";
        var manifiesto = Actualizaciones.Validar(bueno, "v1.4.0", "1.3.0");
        Verificar(manifiesto.Version == "1.4.0" && manifiesto.Tamano == contenido.Length &&
            manifiesto.Archivo == Actualizaciones.Instalador, "un manifiesto correcto se acepta");
        Rechaza(delegate { Actualizaciones.Validar(bueno, "v1.5.0", "1.3.0"); }, "un manifiesto de otra versión que la publicada");
        Rechaza(delegate { Actualizaciones.Validar(bueno, "v1.4.0", "1.4.0"); }, "una actualización que no es más nueva");
        Rechaza(delegate { Actualizaciones.Validar(bueno, "v1.4.0", "2.0.0"); }, "una actualización más vieja que la instalada");
        Rechaza(delegate { Actualizaciones.Validar(bueno.Replace("\"Linde-Setup-x64.exe\"", "\"Otra.exe\""), "v1.4.0", "1.3.0"); },
            "un archivo que no es el instalador");
        Rechaza(delegate { Actualizaciones.Validar(bueno.Replace(huella, huella.Substring(1)), "v1.4.0", "1.3.0"); },
            "una huella demasiado corta");
        Rechaza(delegate { Actualizaciones.Validar(bueno.Replace(huella, new string('z', 64)), "v1.4.0", "1.3.0"); },
            "una huella que no es hexadecimal");
        Rechaza(delegate { Actualizaciones.Validar(bueno.Replace("\"size\":" + contenido.Length, "\"size\":512"), "v1.4.0", "1.3.0"); },
            "un tamaño que no puede ser el instalador");
        Rechaza(delegate { Actualizaciones.Validar(null, "v1.4.0", "1.3.0"); }, "un manifiesto que no existe");

        var lista = new Actualizaciones.Manifiesto {
            Etiqueta = "v1.4.0", Version = "1.4.0", Archivo = Actualizaciones.Instalador,
            Tamano = contenido.Length, Sha256 = huella
        };
        int antes = Directory.GetFiles(Path.GetTempPath(), "linde-*.exe").Length;
        Actualizaciones.Abrir = delegate(string url) { return new MemoryStream(contenido, false); };
        string descargado = Actualizaciones.Descargar(lista);
        Verificar(File.Exists(descargado) && new FileInfo(descargado).Length == contenido.Length,
            "la descarga verificada se guarda entera");
        Verificar(Actualizaciones.Huella(descargado) == huella, "el archivo descargado conserva su contenido");
        File.Delete(descargado);

        lista.Sha256 = new string('b', 64);
        Rechaza(delegate { Actualizaciones.Descargar(lista); }, "una descarga que no coincide con su huella");
        lista.Sha256 = huella;
        lista.Tamano = contenido.Length + 1;
        Rechaza(delegate { Actualizaciones.Descargar(lista); }, "una descarga con otro tamaño que el anunciado");
        lista.Tamano = contenido.Length;
        Verificar(Directory.GetFiles(Path.GetTempPath(), "linde-*.exe").Length == antes,
            "una descarga rechazada no se queda en la carpeta temporal");

        string lanzado = null;
        Actualizaciones.Lanzar = delegate(string ruta) { lanzado = ruta; };
        string instalador = Path.Combine(Path.GetTempPath(), "linde-prueba-" + Guid.NewGuid().ToString("N") + ".exe");
        File.WriteAllBytes(instalador, contenido);
        Actualizaciones.Instalar(lista, instalador);
        Verificar(lanzado == instalador, "el instalador verificado es el que se ejecuta");
        lanzado = null;
        File.WriteAllBytes(instalador, new byte[contenido.Length]);   // same size, other content
        Rechaza(delegate { Actualizaciones.Instalar(lista, instalador); }, "un instalador cambiado después de la descarga");
        Verificar(lanzado == null, "un instalador cambiado no se ejecuta");
        File.Delete(instalador);

        Actualizaciones.LeerRegistro = delegate(string clave) { return @"C:\Users\nacho\AppData\Local\Programs\Linde\"; };
        Verificar(Actualizaciones.Instalada(@"C:\Users\nacho\AppData\Local\Programs\Linde\linde"), "una copia instalada se reconoce por la carpeta de su ejecutable");
        Verificar(Actualizaciones.Instalada(@"C:\Users\nacho\AppData\Local\Programs\Linde"), "la carpeta de instalación también cuenta");
        Verificar(!Actualizaciones.Instalada(@"C:\Users\nacho\AppData\Local\Programs\Linde2"), "otra carpeta no se confunde con la instalada");
        Verificar(!Actualizaciones.Instalada(@"C:\otros\Linde"), "una carpeta suelta no es la copia instalada");
        Actualizaciones.LeerRegistro = delegate(string clave) { return null; };
        Verificar(!Actualizaciones.Instalada(@"C:\Users\nacho\AppData\Local\Programs\Linde"), "sin clave de desinstalación no hay copia instalada");

        Actualizaciones.Abrir = delegate(string url) {
            if (url == Actualizaciones.UrlApi())
                return new MemoryStream(Encoding.UTF8.GetBytes("{\"tag_name\":\"v1.4.0\",\"name\":\"Linde 1.4.0\"}"));
            if (url == Actualizaciones.UrlManifiesto("v1.4.0")) return new MemoryStream(Encoding.UTF8.GetBytes(bueno));
            throw new InvalidOperationException("URL inesperada: " + url);
        };
        var encontrada = Actualizaciones.Comprobar("1.3.0");
        Verificar(encontrada.Fallo == null && encontrada.Nueva != null && encontrada.Nueva.Version == "1.4.0",
            "la comprobación encuentra la versión publicada");
        Verificar(Actualizaciones.Comprobar("1.4.0").Nueva == null, "con la última versión no se ofrece nada");
        Actualizaciones.Abrir = delegate(string url) { throw new InvalidOperationException("sin red en las pruebas"); };
        var sinRed = Actualizaciones.Comprobar("1.3.0");
        Verificar(sinRed.Nueva == null && sinRed.Fallo != null, "sin conexión la comprobación solo deja el motivo");
        // AssemblyVersion is never set, so the file version is the only true source.
        string instalada = Actualizaciones.VersionActual();
        Verificar(instalada != "0.0.0" && Actualizaciones.MasNueva("9.0.0", instalada),
            "la versión instalada se lee del ensamblado (" + instalada + ")");
        Console.WriteLine("OK updates");
    }

    static void Idiomas() {
        var vacios = Textos.Vacios();
        Verificar(vacios.Count == 0, "todos los textos existen en los ocho idiomas: " + string.Join(", ", vacios.ToArray()));
        var incoherencias = Textos.Incoherencias();
        Verificar(incoherencias.Count == 0, "las traducciones son coherentes: " + string.Join("; ", incoherencias.ToArray()));
        Verificar(Textos.Resolver("de", "es") == "de", "la eleccion guardada manda");
        Verificar(Textos.Resolver("", "fr") == "fr", "sin eleccion se usa el idioma de Windows");
        Verificar(Textos.Resolver("xx", "yy") == "en", "un idioma desconocido cae al ingles");
        Textos.Fijar("en");
        string ingles = Textos.MenuSalir;
        Textos.Fijar("es");
        Verificar(Textos.MenuSalir == "Salir" && ingles != "Salir", "el idioma cambia los textos");
        string ruta = Path.Combine(Path.GetTempPath(), "linde-idioma-" + Guid.NewGuid().ToString("N") + ".xml");
        try {
            new Ajustes { Idioma = "ja" }.Guardar(ruta);
            Verificar(Ajustes.Cargar(ruta).Idioma == "ja", "el idioma se guarda en los ajustes");
        } finally { if (File.Exists(ruta)) File.Delete(ruta); }
        Console.WriteLine("OK languages");
    }

    static string[] SitioGuardado(string archivo, string titulo) {
        var doc = new XmlDocument();
        doc.Load(archivo);
        foreach (XmlElement nodo in doc.DocumentElement.SelectNodes("monitores/ventana"))
            if (nodo.GetAttribute("titulo") == titulo) return nodo.GetAttribute("sitio").Split(',');
        return null;
    }

    static bool EstaEn(IntPtr h, int x, int y) {
        RECT r;
        Nat.GetWindowRect(h, out r);
        return !Nat.IsIconic(h) && r.Left == x && r.Top == y;
    }

    // What made saved places get lost: minimized windows, a bad entry, a busy file.
    static void SitiosQueNoSePierden(string ruta) {
        var reales = Pantallas.Leer();
        string firma = Pantallas.Firma(reales);
        var disposicion = new Disposicion();
        string archivo = Path.ChangeExtension(ruta, ".minimizada.xml");
        using (var ventana = new ProcesoVentana("Minimizada")) {
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 150, 160, 400, 250, 0x14);
            Thread.Sleep(150);
            Nat.ShowWindow(ventana.Handle, 6);
            Thread.Sleep(200);
            disposicion.Guardar(archivo, firma);
            var sitio = SitioGuardado(archivo, "Minimizada");
            Verificar(sitio != null, "una ventana minimizada se guarda");
            Verificar(sitio[0] == "150" && sitio[1] == "160" && sitio[2] == "400" && sitio[3] == "250" && sitio[4] == "0",
                "con el sitio al que volveria: " + string.Join(",", sitio));
            SoloDisposicion(archivo, "Minimizada");
            Nat.ShowWindow(ventana.Handle, 9);
            Thread.Sleep(200);
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 40, 50, 400, 250, 0x14);
            Thread.Sleep(150);
            disposicion.RestaurarGuardada(archivo, firma);
            Hasta(delegate { return EstaEn(ventana.Handle, 150, 160); }, "lo guardado minimizado devuelve la ventana a su sitio");

            // Undo of a restore that only changed where a minimized window will come back to.
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 40, 50, 400, 250, 0x14);
            Thread.Sleep(150);
            Nat.ShowWindow(ventana.Handle, 6);
            Thread.Sleep(200);
            disposicion.RestaurarGuardada(archivo, firma);
            Verificar(disposicion.Deshacer() == 1, "deshacer alcanza tambien a una ventana minimizada");
            Nat.ShowWindow(ventana.Handle, 9);
            Hasta(delegate { return EstaEn(ventana.Handle, 40, 50); }, "y vuelve a donde estaba antes de restaurar");

            // Maximized and then minimized: still maximized, and restoring it again moves nothing.
            Nat.ShowWindow(ventana.Handle, 3);
            Thread.Sleep(250);
            Nat.ShowWindow(ventana.Handle, 6);
            Thread.Sleep(200);
            disposicion.Guardar(archivo, firma);
            sitio = SitioGuardado(archivo, "Minimizada");
            Verificar(sitio != null && sitio[4] == "1", "una ventana maximizada y minimizada se guarda como maximizada");
            SoloDisposicion(archivo, "Minimizada");
            Nat.ShowWindow(ventana.Handle, 9);
            Thread.Sleep(250);
            Verificar(Nat.IsZoomed(ventana.Handle), "vuelve maximizada");
            Verificar(disposicion.RestaurarGuardada(archivo, firma) == 0, "una ventana ya maximizada en su monitor no se toca");
        }
        File.Delete(archivo);

        // One entry with nonsense in it does not take the rest of the layout with it.
        string abrible = Path.Combine(Environment.SystemDirectory, "where.exe");
        string rota = Path.ChangeExtension(ruta, ".rota.xml");
        File.WriteAllText(rota, "<disposiciones><monitores firma=\"" + Esc(firma) + "\">" +
            "<ventana exe=\"C:\\x\\roto.exe\" clase=\"R\" titulo=\"R\" sitio=\"a,b\" />" +
            "<ventana exe=\"C:\\x\\origen.exe\" clase=\"R\" titulo=\"O\" monitor=\"m\" origen=\"0\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
            "<ventana exe=\"" + Esc(abrible) + "\" clase=\"A\" titulo=\"A\" sitio=\"10,10,300,200,0,10,10,310,210\" />" +
            "</monitores></disposiciones>");
        var faltan = new Disposicion().ProgramasQueFaltan(rota, firma);
        Verificar(faltan.Count == 1 && faltan[0] == abrible, "una entrada mal escrita no arrastra a las demas");

        // A file another program is reading for a moment is not a damaged file.
        var ocupado = new FileStream(rota, FileMode.Open, FileAccess.Read, FileShare.None);
        var suelta = new Thread(delegate() { Thread.Sleep(150); ocupado.Dispose(); });
        suelta.Start();
        Verificar(Disposicion.Cargar(rota) != null, "se espera a que el fichero quede libre");
        suelta.Join();
        using (new FileStream(rota, FileMode.Open, FileAccess.Read, FileShare.None)) {
            bool fallo = false;
            try { Disposicion.Cargar(rota); } catch (IOException) { fallo = true; }
            Verificar(fallo, "un fichero que sigue ocupado avisa en vez de darse por perdido");
        }
        Verificar(File.Exists(rota) && !File.Exists(Path.ChangeExtension(rota, ".corrupta.xml")), "y no se aparta como corrupto");
        File.Delete(rota);

        // A Store app moves to a new folder with every update: it is still the same program.
        string tienda = "C:\\Program Files\\WindowsApps\\5319275A.WhatsAppDesktop_2.2647.101.0_x64__cv1g1gvanyjgm\\WhatsApp.Root.exe";
        Verificar(Disposicion.MismoPrograma(tienda, tienda.Replace("2647", "2648")), "la version del paquete no cuenta");
        Verificar(!Disposicion.MismoPrograma(tienda, tienda.Replace("cv1g1gvanyjgm", "otro")), "otro editor es otro programa");
        Verificar(!Disposicion.MismoPrograma("C:\\a\\app_1_x\\a.exe", "C:\\a\\app_2_x\\a.exe"), "fuera de WindowsApps la carpeta cuenta");

        // Closed programs are forgotten after three months, only by the automatic layout.
        string vieja = Path.ChangeExtension(ruta, ".caduca.xml");
        Func<string, string> entrada = visto => "<ventana exe=\"C:\\x\\" + visto + ".exe\" clase=\"C\" titulo=\"" + visto + "\"" +
            (visto == "sinfecha" ? "" : " visto=\"" + visto + "\"") + " sitio=\"10,10,300,200,0,10,10,310,210\" />";
        File.WriteAllText(vieja, "<disposiciones><monitores firma=\"" + Esc(firma) + "\">" +
            entrada("2026-01-01") + entrada("2026-05-20") + entrada("sinfecha") + "</monitores></disposiciones>");
        var reloj = new Disposicion { Hoy = () => new DateTime(2026, 6, 1) };
        reloj.Guardar(vieja, firma);
        Verificar(SitioGuardado(vieja, "2026-01-01") != null, "un guardado manual no caduca nada");
        reloj.Guardar(vieja, firma, true);
        Verificar(SitioGuardado(vieja, "2026-01-01") == null, "un programa sin ver en cinco meses se olvida");
        Verificar(SitioGuardado(vieja, "2026-05-20") != null && SitioGuardado(vieja, "sinfecha") != null, "los recientes y los sin fecha se quedan");
        Verificar(File.ReadAllText(vieja).Contains("visto=\"2026-06-01\""), "lo que no tenia fecha empieza a contar hoy");

        // The copy kept before an automatic save is never replaced by a damaged file.
        string copia = Path.ChangeExtension(vieja, ".anterior.xml");
        Disposicion.ConservarAnterior(vieja);
        string sana = File.ReadAllText(copia);
        File.WriteAllText(vieja, "basura");
        Disposicion.ConservarAnterior(vieja);
        Verificar(File.ReadAllText(copia) == sana && File.ReadAllText(vieja) == sana, "la copia sana sobrevive y repone el fichero");
        foreach (string x in new[] { vieja, copia, Path.ChangeExtension(vieja, ".corrupta.xml") })
            if (File.Exists(x)) File.Delete(x);

        // A window is only moved on opening when there is no doubt about where.
        var uno = new Disposicion.Sitio { L = 1, T = 2, W = 3, H = 4 };
        var igual = new Disposicion.Sitio { L = 1, T = 2, W = 3, H = 4, Titulo = "otro" };
        var distinto = new Disposicion.Sitio { L = 9, T = 2, W = 3, H = 4 };
        Verificar(Disposicion.Unica(new List<Disposicion.Sitio> { uno, igual }) == uno, "dos entradas del mismo sitio no son una duda");
        Verificar(Disposicion.Unica(new List<Disposicion.Sitio> { uno, distinto }) == null, "dos sitios distintos: no se toca");
        Verificar(Disposicion.Unica(new List<Disposicion.Sitio>()) == null, "sin candidatos no hay sitio");
        var conEscritorio = new Disposicion.Sitio { L = 1, T = 2, W = 3, H = 4, Escritorio = new Guid("11111111-2222-3333-4444-555555555555") };
        var otroEscritorio = new Disposicion.Sitio { L = 1, T = 2, W = 3, H = 4, Escritorio = new Guid("66666666-7777-8888-9999-aaaaaaaaaaaa") };
        Verificar(Disposicion.Unica(new List<Disposicion.Sitio> { uno, conEscritorio }) == conEscritorio,
            "una entrada sin escritorio no impide usar la que si lo conoce");
        Verificar(Disposicion.Unica(new List<Disposicion.Sitio> { conEscritorio, uno }) == conEscritorio,
            "el orden de las entradas no cambia la eleccion");
        Verificar(Disposicion.Unica(new List<Disposicion.Sitio> { conEscritorio, otroEscritorio }) == null,
            "dos escritorios distintos siguen siendo una duda");

        // The log keeps one earlier file instead of starting from nothing.
        string registro = Path.ChangeExtension(ruta, ".registro.log");
        File.WriteAllText(registro, new string('x', 20));
        Principal.GirarLog(registro, 100);
        Verificar(File.Exists(registro) && !File.Exists(registro + ".1"), "un log pequeño se queda");
        Principal.GirarLog(registro, 10);
        Verificar(!File.Exists(registro) && File.ReadAllText(registro + ".1").Length == 20, "uno grande pasa a .1");
        File.Delete(registro + ".1");
        Console.WriteLine("OK sitios que no se pierden");
    }

    static void VentanasDondeSeAbren(Escritorios escritorios, string ruta) {
        Verificar(!Principal.DevolverAlEscritorio(false, false, false), "una ventana abierta mas tarde se queda donde se abre");
        Verificar(Principal.DevolverAlEscritorio(true, false, false), "con el ajuste activado vuelve a su escritorio");
        Verificar(Principal.DevolverAlEscritorio(false, true, false) && Principal.DevolverAlEscritorio(false, false, true),
            "al iniciar sesion y al abrir los programas que faltan tambien vuelve");
        Verificar(Principal.ArranqueReciente(true, TimeSpan.FromMinutes(1)) && !Principal.ArranqueReciente(true, TimeSpan.FromMinutes(6)) &&
            !Principal.ArranqueReciente(false, TimeSpan.Zero), "solo cuentan los primeros minutos de la sesion");
        new Ajustes { DevolverSiempre = true }.Guardar(ruta + ".ajustes");
        Verificar(Ajustes.Cargar(ruta + ".ajustes").DevolverSiempre && !new Ajustes().DevolverSiempre, "el ajuste se guarda y nace desactivado");

        var nativas = new AnclajesPrueba();
        var gestor = new GestorReglas(escritorios, nativas.Consultar, nativas.Cambiar, ruta);
        using (var cerrada = new ProcesoVentana("Pendiente")) {
            nativas.Estado.Add(cerrada.Handle, false);
            Verificar(gestor.Alternar(cerrada.Handle, false) == 0, "anclaje que quedara pendiente");
            nativas.Estado.Remove(cerrada.Handle);
        }
        gestor.Ciclo();
        using (var otra = new ProcesoVentana("OtraCosa")) {
            nativas.Estado.Add(otra.Handle, false);
            gestor.InicioDe = delegate { return DateTime.Now.AddHours(-1); };
            for (int i = 0; i < 8; i++) { gestor.Ciclo(); Thread.Sleep(100); }
            Verificar(gestor.Reglas[0].Ventana == IntPtr.Zero && !nativas.Estado[otra.Handle],
                "una ventana nueva de un programa que seguia abierto no se queda el anclaje");
            gestor.InicioDe = delegate { return DateTime.Now; };
            CicloHasta(gestor, delegate { return nativas.Estado[otra.Handle]; }, "un programa recien abierto si recupera su anclaje");
            try {
                gestor.Quitar(gestor.Reglas[0]);
                Verificar(gestor.DisponiblesParaAnclar().ContainsKey(otra.Handle) && gestor.DetalleCandidata(otra.Handle).Contains(" · "),
                    "el selector dice programa y escritorio: " + gestor.DetalleCandidata(otra.Handle));
                gestor.CerrarSelectorAnclaje();
                Verificar(gestor.Abiertas(false).Exists(v => v.Ventana == otra.Handle && v.Titulo == "OtraCosa" && v.Detalle.Length > 0),
                    "la lista de abiertas del panel incluye la ventana sin anclar");
            } finally { gestor.CerrarSelectorAnclaje(); }
        }

        string archivo = Path.ChangeExtension(ruta, ".fuera.xml");
        string firma = Pantallas.Firma(Pantallas.Leer());
        var disposicion = new Disposicion();
        using (var ventana = new ProcesoVentana("FueraDePantalla")) {
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 150, 160, 400, 250, 0x14);
            Thread.Sleep(150);
            disposicion.Guardar(archivo, firma);
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, -32000, -32000, 400, 250, 0x14);
            Thread.Sleep(150);
            disposicion.Guardar(archivo, firma);
            var sitio = SitioGuardado(archivo, "FueraDePantalla");
            Verificar(sitio == null || sitio[0] == "150", "fuera de pantalla no sustituye al sitio bueno: " + (sitio == null ? "" : string.Join(",", sitio)));
            var doc = new XmlDocument();
            doc.Load(archivo);
            foreach (XmlElement nodo in doc.DocumentElement.SelectNodes("monitores/ventana"))
                if (nodo.GetAttribute("titulo") == "FueraDePantalla") nodo.SetAttribute("sitio", "-32000,-32000," + string.Join(",", nodo.GetAttribute("sitio").Split(','), 2, nodo.GetAttribute("sitio").Split(',').Length - 2));
            doc.Save(archivo);
            SoloDisposicion(archivo, "FueraDePantalla");
            Nat.SetWindowPos(ventana.Handle, IntPtr.Zero, 40, 50, 400, 250, 0x14);
            Thread.Sleep(150);
            disposicion.RestaurarGuardada(archivo, firma);
            Thread.Sleep(300);
            Verificar(EstaEn(ventana.Handle, 40, 50), "una entrada fuera de pantalla no se restaura");
        }
        Console.WriteLine("OK windows stay where opened, pending pins and off-screen windows");
    }

    [STAThread]
    static int Main(string[] args) {
        if (args.Length != 0 && args[0] == "--ventana") {
            using (var ventana = new VentanaPrueba { Text = args[1], Width = 220, Height = 100 }) {
                ventana.Shown += delegate { Console.WriteLine(ventana.Handle.ToInt64()); };
                Application.Run(ventana);
            }
            return 0;
        }
        try {
            Textos.Fijar("es");   // the checks below read the Spanish texts
            Idiomas();
            if (args.Length > 1 && args[1] == "--escritorios") OrdenPorEscritorio();
            using (var escritorios = new Escritorios()) {
                PersistenciaYAmbiguedad(escritorios, Path.Combine(args[0], "persistencia.xml"));
                MismaVentanaTrasReiniciar(escritorios, Path.Combine(args[0], "marca.xml"));
                ImportarAnclajeExistente(escritorios, Path.Combine(args[0], "importacion.xml"));
                AlcanceYGuardadoFallido(escritorios, Path.Combine(args[0], "alcance.xml"));
                QuitarAntesDelPrimerCiclo(escritorios, Path.Combine(args[0], "atajo.xml"));
                AnclarDesdeSelector(escritorios, Path.Combine(args[0], "selector.xml"));
                VentanasDondeSeAbren(escritorios, Path.Combine(args[0], "donde.xml"));
                AjustesPersistentes(Path.Combine(args[0], "ajustes.xml"));
                InicioConWindows(args[0]);
                EscritoriosPorNombre();
                NormalizacionFantasma();
                GuardaAutoguardado();
                AnclajesMigram(escritorios, Path.Combine(args[0], "migracion.xml"));
                DisposicionMigrada(escritorios, Path.Combine(args[0], "disposicion-migrada.xml"));
                PosicionesDeVentanas(Path.Combine(args[0], "disposicion.xml"));
                SitiosQueNoSePierden(Path.Combine(args[0], "sitios.xml"));
                FuncionesNuevas(escritorios, args[0]);
                ComprobarActualizaciones();
                RuedaDelRaton();
                var gestor = new GestorReglas(escritorios, h => false, (h, valor) => true, Path.Combine(args[0], "panel.xml"));
                using (var bandeja = new Bandeja(gestor, escritorios)) {
                    bandeja.Abrir();
                    var panel = Application.OpenForms[0];
                    Nat.ShowWindow(panel.Handle, 0);
                    bandeja.Abrir();
                    if (!Nat.IsWindowVisible(panel.Handle)) throw new Exception("Panel remained hidden after reopening.");
                    Console.WriteLine("OK reopening a hidden panel");
                }
            }
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}
"@
    [IO.File]::WriteAllText($codigo, $fuentePruebas, [Text.Encoding]::UTF8)
    & $csc /nologo /target:exe /platform:x64 /main:Pruebas "/out:$exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll $fuentes
    if ($LASTEXITCODE -ne 0) { throw "No se pudieron compilar las pruebas ($LASTEXITCODE)" }
    $argsPrueba = @($pruebasDir)
    if ($Escritorios) { $argsPrueba += '--escritorios' }
    # El log de las pruebas va a la carpeta de pruebas, no al del residente instalado.
    $temporales = $env:TMP, $env:TEMP
    $env:TMP = $env:TEMP = $pruebasDir
    try { & $exe @argsPrueba } finally { $env:TMP, $env:TEMP = $temporales }
    if ($LASTEXITCODE -ne 0) { throw "Fallo en las pruebas ($LASTEXITCODE)" }
} finally {
    Remove-Item -LiteralPath $pruebasDir -Recurse -Force
    if ($rutaResidente) { Start-Process -FilePath $rutaResidente -ArgumentList '--bandeja' }
}
