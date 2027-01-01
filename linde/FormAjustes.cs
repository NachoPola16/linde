using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

sealed class FormAjustes : VentanaLinde {
    readonly Action<Ajustes> guardar;
    readonly CheckBox atajo = new CasillaLinde { Text = Textos.AjustesAtajo, AutoSize = true };
    readonly CheckBox orden = new CasillaLinde { Text = Textos.AjustesOrden, AutoSize = true };
    readonly CheckBox monitores = new CasillaLinde { Text = Textos.AjustesMonitores, AutoSize = true };
    readonly CheckBox colocar = new CasillaLinde { Text = Textos.AjustesColocar, AutoSize = true };
    readonly CheckBox todas = new CasillaLinde { Text = Textos.AjustesTodas, AutoSize = true };
    readonly CheckBox soloAlReabrir = new CasillaLinde { Text = Textos.AjustesSoloAlReabrir, AutoSize = true };
    readonly CheckBox devolver = new CasillaLinde { Text = Textos.AjustesDevolverSiempre, AutoSize = true };
    readonly CheckBox atajosDisp = new CasillaLinde { Text = Textos.AjustesAtajosDisp, AutoSize = true };
    readonly CheckBox inicio = new CasillaLinde { Text = Textos.AjustesInicio, AutoSize = true };
    readonly ComboBox idioma = new ComboLinde { Width = 260 };
    readonly Button aplicar = Boton(Textos.AjustesGuardar, true);
    readonly Button buscar = Boton(Textos.AjustesBuscar);
    readonly Label aviso = new Label { Tag = "secundario", AutoSize = true, Visible = false, Margin = new Padding(3, 0, 3, 9) };
    readonly Label versionRotulo = new Label { Text = Textos.AjustesVersion, Tag = "secundario", AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
    readonly Label versionNumero = new Label { AutoSize = true, Margin = new Padding(0) };
    readonly Label estado = new Label {
        Tag = "secundario", AutoSize = true, Visible = false, UseMnemonic = false, Margin = new Padding(3, 0, 3, 8)
    };
    readonly Font texto = new Font("Segoe UI", 10);
    readonly Font titulo = new Font("Segoe UI", 18, FontStyle.Bold);
    readonly Font versionFuente = new Font("Segoe UI", 10, FontStyle.Bold);
    readonly Button excluir = Boton(Textos.AjustesExcluir);
    readonly Label excluirResumen = new Label { Tag = "secundario", AutoSize = true, Margin = new Padding(10, 9, 3, 0) };
    List<string> excluidos = new List<string>();
    TableLayoutPanel panelOpciones;
    bool comprobando, cerrado;
    readonly Ajustes vigentes;   // what this window does not show must survive saving

    public FormAjustes(Ajustes ajustes, Action<Ajustes> guardar) {
        this.guardar = guardar;
        vigentes = ajustes;
        Text = Textos.AjustesTitulo;
        Font = texto;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(600, 930);
        MinimumSize = new Size(560, 965);
        MaximizeBox = false;
        MinimizeBox = false;

        var cuerpo = new TableLayoutPanel {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Padding = new Padding(22, 18, 22, 14)
        };
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.Controls.Add(new Label {
            Text = Textos.AjustesComportamiento, AutoSize = true, Font = titulo, Margin = new Padding(3, 0, 3, 12)
        }, 0, 0);
        cuerpo.Controls.Add(new Panel { Height = 1, Dock = DockStyle.Fill, Tag = "linea",
            Margin = new Padding(3, 0, 3, 14) }, 0, 1);
        cuerpo.Controls.Add(Opciones(), 0, 2);
        cuerpo.Controls.Add(aviso, 0, 3);
        cuerpo.Controls.Add(new Panel { Height = 1, Dock = DockStyle.Fill, Tag = "linea",
            Margin = new Padding(3, 8, 3, 10) }, 0, 4);
        cuerpo.Controls.Add(FilaActualizaciones(), 0, 5);
        cuerpo.Controls.Add(estado, 0, 6);
        cuerpo.Controls.Add(Acciones(), 0, 7);
        Controls.Add(cuerpo);
        cuerpo.Resize += delegate {
            int ancho = Math.Max(1, cuerpo.ClientSize.Width - cuerpo.Padding.Horizontal);
            if (panelOpciones.AutoScroll) ancho = Math.Max(1, ancho - 2 * SystemInformation.VerticalScrollBarWidth);
            aviso.MaximumSize = new Size(Math.Max(1, ancho - aviso.Margin.Horizontal), 0);
            estado.MaximumSize = new Size(Math.Max(1, ancho - estado.Margin.Horizontal), 0);
            // Every help line wraps inside the dialog, whatever the language and however it can be broken.
            foreach (Control c in panelOpciones.Controls)
                if (c is Label && (c.Tag as string) == "secundario") c.MaximumSize = new Size(Math.Max(1, ancho - 36), 0);
        };

        versionNumero.Font = versionFuente;
        versionNumero.Text = Actualizaciones.VersionActual();
        buscar.AccessibleDescription = Textos.AjustesBuscarAyuda;
        buscar.Click += delegate { BuscarActualizacion(); };

        Mostrar(ajustes);
        EventHandler cambio = delegate {
            aviso.Visible = false;
            aplicar.Enabled = atajo.Checked != ajustes.Atajo || orden.Checked != ajustes.Orden ||
                monitores.Checked != ajustes.Monitores || colocar.Checked != ajustes.Colocar ||
                todas.Checked != ajustes.Todas || soloAlReabrir.Checked != ajustes.SoloAlReabrir || atajosDisp.Checked != ajustes.AtajosDisposicion || inicio.Checked != ajustes.Inicio || devolver.Checked != ajustes.DevolverSiempre ||
                IdiomaElegido() != (ajustes.Idioma ?? "") || !MismosProgramas(excluidos, ajustes.Excluidos);
            todas.Enabled = monitores.Checked;
            soloAlReabrir.Enabled = colocar.Checked;
            devolver.Enabled = colocar.Checked;
        };
        atajo.CheckedChanged += cambio;
        orden.CheckedChanged += cambio;
        monitores.CheckedChanged += cambio;
        colocar.CheckedChanged += cambio;
        soloAlReabrir.CheckedChanged += cambio;
        devolver.CheckedChanged += cambio;
        todas.CheckedChanged += cambio;
        inicio.CheckedChanged += cambio;
        atajosDisp.CheckedChanged += cambio;
        idioma.SelectedIndexChanged += cambio;
        cambioExcluidos = delegate { cambio(this, EventArgs.Empty); };
        cambio(this, EventArgs.Empty);
        aplicar.Click += delegate { Guardar(); };
        AcceptButton = aplicar;
        TemaLinde.Pintar(this);
    }

    // On a screen too short for every option the list scrolls instead of the buttons falling off it.
    protected override void OnLoad(EventArgs e) {
        base.OnLoad(e);
        int alto = Screen.FromControl(this).WorkingArea.Height;
        if (Height <= alto) return;
        panelOpciones.Padding = new Padding(0, 0, SystemInformation.VerticalScrollBarWidth, 0);   // or a horizontal bar appears too
        panelOpciones.AutoScroll = true;
        DibujoLinde.BarrasOscuras(panelOpciones);
        MinimumSize = new Size(MinimumSize.Width, Math.Min(MinimumSize.Height, alto));
        Height = alto;
        Top = Screen.FromControl(this).WorkingArea.Top;
    }

    TableLayoutPanel Opciones() {
        var opciones = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 20 };
        panelOpciones = opciones;
        opciones.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        // "" follows Windows; the rest are the languages Linde is written in, each under its own name.
        idioma.Items.Add(new OpcionIdioma("", Textos.IdiomaAutomatico));
        foreach (var i in Textos.Idiomas) idioma.Items.Add(new OpcionIdioma(i.Codigo, i.Nombre));
        idioma.AccessibleName = Textos.AjustesIdioma;
        // Fixed height: the combo grows with its item height after this row was measured, and an AutoSize row clipped it.
        var filaIdioma = new FlowLayoutPanel { Dock = DockStyle.Fill, Height = texto.Height + 26, WrapContents = false, Margin = new Padding(3, 4, 3, 0) };
        filaIdioma.Controls.Add(new Label { Text = Textos.AjustesIdioma, AutoSize = true, Margin = new Padding(0, 9, 8, 0) });
        idioma.Margin = new Padding(0, 2, 0, 0);
        filaIdioma.Controls.Add(idioma);
        opciones.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        opciones.Controls.Add(filaIdioma, 0, 15);
        AgregarOpcion(opciones, atajo, Textos.AjustesAtajoAyuda, 0);
        AgregarOpcion(opciones, orden, Textos.AjustesOrdenAyuda, 2);
        AgregarOpcion(opciones, monitores, Textos.AjustesMonitoresAyuda, 4);
        AgregarOpcion(opciones, colocar, Textos.AjustesColocarAyuda, 6);
        AgregarOpcion(opciones, devolver, Textos.AjustesDevolverSiempreAyuda, 9);
        devolver.Margin = new Padding(26, 0, 3, 4);
        AgregarOpcion(opciones, todas, Textos.AjustesTodasAyuda, 11);
        AgregarOpcion(opciones, inicio, Textos.AjustesInicioAyuda, 13);
        // A narrower form of "place windows when they open", indented under it.
        soloAlReabrir.Margin = new Padding(26, 0, 3, 8);
        opciones.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        opciones.Controls.Add(soloAlReabrir, 0, 8);
        // Programs the saved layout leaves alone: a button, how many, and what it is for.
        var filaExcluir = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = new Padding(3, 0, 3, 0) };
        excluir.Margin = new Padding(0, 4, 0, 0);
        excluir.AccessibleDescription = Textos.AjustesExcluirAyuda;
        excluir.Click += delegate { ElegirExcluidos(); };
        filaExcluir.Controls.Add(excluir);
        filaExcluir.Controls.Add(excluirResumen);
        var ayudaExcluir = new Label { AutoSize = true, Text = Textos.AjustesExcluirAyuda, Tag = "secundario", Margin = new Padding(26, 4, 3, 12) };
        opciones.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        opciones.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        opciones.Controls.Add(filaExcluir, 0, 16);
        opciones.Controls.Add(ayudaExcluir, 0, 17);
        AgregarOpcion(opciones, atajosDisp, Textos.AjustesAtajosDispAyuda, 18);
        return opciones;
    }

    static void AgregarOpcion(TableLayoutPanel opciones, CheckBox casilla, string descripcion, int fila) {
        var ayuda = new Label {
            AutoSize = true, Text = descripcion, Tag = "secundario", Margin = new Padding(26, 0, 3, 12)
        };
        casilla.AccessibleDescription = descripcion;
        casilla.Margin = new Padding(3, 0, 3, 4);
        opciones.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        opciones.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        opciones.Controls.Add(casilla, 0, fila);
        opciones.Controls.Add(ayuda, 0, fila + 1);
    }

    TableLayoutPanel Acciones() {
        var volver = Boton(Textos.AjustesRestaurar);
        // Starting with Windows and the language are not behaviour defaults.
        volver.Click += delegate { Mostrar(new Ajustes { Inicio = inicio.Checked, Idioma = IdiomaElegido() }); };
        var cancelar = Boton(Textos.AjustesCancelar);
        cancelar.DialogResult = DialogResult.Cancel;
        CancelButton = cancelar;
        var acciones = new TableLayoutPanel {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 4, RowCount = 1
        };
        acciones.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        acciones.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        acciones.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        acciones.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        acciones.Controls.Add(volver, 0, 0);
        acciones.Controls.Add(cancelar, 2, 0);
        acciones.Controls.Add(aplicar, 3, 0);
        return acciones;
    }

    static Button Boton(string texto, bool primario = false) {
        return new BotonTema { AutoSize = true, Text = texto, Padding = new Padding(9, 3, 9, 3),
            Tag = primario ? "primario" : null };
    }

    // A quiet footer line: the installed version on the left, the check on the right.
    TableLayoutPanel FilaActualizaciones() {
        var fila = new TableLayoutPanel {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(3, 0, 3, 4)
        };
        fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fila.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var version = new FlowLayoutPanel {
            AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Left, Margin = new Padding(0)
        };
        version.Controls.Add(versionRotulo);
        version.Controls.Add(versionNumero);
        buscar.Margin = new Padding(12, 0, 0, 0);
        fila.Controls.Add(version, 0, 0);
        fila.Controls.Add(buscar, 1, 0);
        return fila;
    }

    sealed class OpcionIdioma {
        public readonly string Codigo, Nombre;
        public OpcionIdioma(string codigo, string nombre) { Codigo = codigo; Nombre = nombre; }
        public override string ToString() { return Nombre; }
    }

    void ElegirExcluidos() {
        var conocidos = new Disposicion().Programas(Rutas.Disposicion);
        foreach (string e in excluidos) if (!conocidos.Contains(e, StringComparer.OrdinalIgnoreCase)) conocidos.Add(e);
        conocidos.Sort(StringComparer.OrdinalIgnoreCase);
        var nuevos = PanelAnclajes.ElegirExcluidos(conocidos, excluidos);
        if (nuevos == null) return;
        excluidos = nuevos;
        ResumenExcluidos();
        cambioExcluidos();
    }

    void ResumenExcluidos() { excluirResumen.Text = excluidos.Count == 0 ? "" : Textos.AjustesExcluirResumen(excluidos.Count); }
    Action cambioExcluidos = delegate { };

    static bool MismosProgramas(List<string> a, List<string> b) {
        return new HashSet<string>(a, StringComparer.OrdinalIgnoreCase).SetEquals(b);
    }

    string IdiomaElegido() {
        var opcion = idioma.SelectedItem as OpcionIdioma;
        return opcion == null ? "" : opcion.Codigo;
    }

    void Mostrar(Ajustes ajustes) {
        idioma.SelectedIndex = 0;
        foreach (OpcionIdioma o in idioma.Items) if (o.Codigo == (ajustes.Idioma ?? "")) idioma.SelectedItem = o;
        atajo.Checked = ajustes.Atajo;
        orden.Checked = ajustes.Orden;
        monitores.Checked = ajustes.Monitores;
        colocar.Checked = ajustes.Colocar;
        todas.Checked = ajustes.Todas;
        soloAlReabrir.Checked = ajustes.SoloAlReabrir;
        atajosDisp.Checked = ajustes.AtajosDisposicion;
        inicio.Checked = ajustes.Inicio;
        devolver.Checked = ajustes.DevolverSiempre;
        excluidos = new List<string>(ajustes.Excluidos);
        ResumenExcluidos();
    }

    void Guardar() {
        try {
            guardar(new Ajustes { Atajo = atajo.Checked, Orden = orden.Checked, Monitores = monitores.Checked,
                Colocar = colocar.Checked, SoloAlReabrir = soloAlReabrir.Checked, Todas = todas.Checked, AtajosDisposicion = atajosDisp.Checked, Inicio = inicio.Checked, DevolverSiempre = devolver.Checked, TodasAbiertas = vigentes.TodasAbiertas, Idioma = IdiomaElegido(),
                Excluidos = new List<string>(excluidos) });
            DialogResult = DialogResult.OK;
            Close();
        } catch (Exception ex) {
            aviso.Text = ex.Message;
            aviso.Visible = true;
        }
    }

    // Looks for a newer version off the UI thread and answers in the footer, without closing
    // the dialog or touching what has not been saved.
    void BuscarActualizacion() {
        if (comprobando) return;
        comprobando = true;
        buscar.Enabled = false;
        TemaLinde.Boton(buscar);
        Estado(Textos.AjustesComprobando);
        string actual = Actualizaciones.VersionActual();
        var hilo = new Thread(delegate() {
            var resultado = Actualizaciones.Comprobar(actual);
            EnUi(delegate { ComprobacionTerminada(resultado); });
        });
        hilo.IsBackground = true;
        hilo.Start();
    }

    void ComprobacionTerminada(Actualizaciones.Resultado resultado) {
        if (resultado.Fallo != null) {
            Principal.Log("Actualizaciones: " + resultado.Fallo);
            Estado(Textos.AjustesNoComprobar(resultado.Fallo));
            Terminar();
            return;
        }
        if (resultado.Nueva == null) {
            Estado(Textos.AjustesUltima(resultado.VersionActual));
            Terminar();
            return;
        }
        Principal.Log("Actualizaciones: se ofrece la " + resultado.Nueva.Version + " (instalada " + resultado.VersionActual + ").");
        if (!PanelAnclajes.PreguntarActualizacion(resultado.Nueva.Version, resultado.VersionActual)) {
            Principal.Log("Actualizaciones: se pospone la " + resultado.Nueva.Version + ".");
            Estado(Textos.AjustesPospuesta);
            Terminar();
            return;
        }
        if (!Actualizaciones.Instalada(Path.GetDirectoryName(Application.ExecutablePath))) {
            // A portable copy has nothing to update in place: the release page explains it.
            Estado(Textos.AjustesPortable(resultado.Nueva.Version));
            try {
                Actualizaciones.Navegador("https://github.com/" + Actualizaciones.Repo + "/releases/tag/" +
                    Uri.EscapeDataString(resultado.Nueva.Etiqueta));
            } catch (Exception ex) {
                Principal.Log("Actualizaciones: no se pudo abrir la página: " + ex.Message);
                Estado(Textos.AjustesNoAbrir(ex.Message));
            }
            Terminar();
            return;
        }
        Estado(Textos.AjustesDescargando(resultado.Nueva.Version));
        DescargarActualizacion(resultado.Nueva);
    }

    void DescargarActualizacion(Actualizaciones.Manifiesto manifiesto) {
        var hilo = new Thread(delegate() {
            string ruta = null, fallo = null;
            try { ruta = Actualizaciones.Descargar(manifiesto); }
            catch (Exception ex) { fallo = ex.Message; }
            string descargada = ruta;
            EnUi(delegate { DescargaTerminada(manifiesto, descargada, fallo); });
        });
        hilo.IsBackground = true;
        hilo.Start();
    }

    void DescargaTerminada(Actualizaciones.Manifiesto manifiesto, string ruta, string fallo) {
        if (fallo != null) {
            Principal.Log("Actualizaciones: " + fallo);
            Estado(Textos.AjustesNoDescargar(fallo));
            Terminar();
            return;
        }
        Estado(Textos.AjustesInstalando(manifiesto.Version));
        try {
            Actualizaciones.Instalar(manifiesto, ruta);
            Principal.Log("Actualizaciones: se lanza el instalador de la " + manifiesto.Version + " desde Ajustes.");
            Application.Exit();
        } catch (Exception ex) {
            Principal.Log("Actualizaciones: " + ex.Message);
            Estado(Textos.AjustesNoInstalar(ex.Message));
            Terminar();
        }
    }

    // Only the UI thread touches the controls, and never once the dialog is gone.
    void EnUi(Action accion) {
        try {
            BeginInvoke(new Action(delegate {
                if (cerrado || IsDisposed || Disposing) return;
                accion();
            }));
        } catch (Exception) { }   // the dialog closed while the thread was still working
    }

    void Estado(string texto) {
        estado.Text = texto;
        estado.Visible = !string.IsNullOrEmpty(texto);
    }

    void Terminar() {
        comprobando = false;
        buscar.Enabled = true;
        TemaLinde.Boton(buscar);
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        cerrado = true;
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing) {
        base.Dispose(disposing);
        if (disposing) {
            texto.Dispose();
            titulo.Dispose();
            versionFuente.Dispose();
        }
    }
}
