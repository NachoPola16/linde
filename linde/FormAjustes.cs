using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

sealed class FormAjustes : VentanaLinde {
    readonly Action<Ajustes> guardar;
    readonly CheckBox atajo = new CasillaLinde { Text = "Activar &Win + Alt + A", AutoSize = true };
    readonly CheckBox orden = new CasillaLinde { Text = "Recordar el &orden de las ventanas por escritorio", AutoSize = true };
    readonly CheckBox monitores = new CasillaLinde { Text = "Recuperar la &posición al reconectar pantallas", AutoSize = true };
    readonly CheckBox colocar = new CasillaLinde { Text = "Colocar las ventanas al &abrirse donde estaban", AutoSize = true };
    readonly CheckBox todas = new CasillaLinde { Text = "Recuperar también las ventanas &sin anclar", AutoSize = true };
    readonly CheckBox inicio = new CasillaLinde { Text = "Iniciar Linde al &entrar en Windows", AutoSize = true };
    readonly Button aplicar = Boton("&Guardar cambios", true);
    readonly Button buscar = Boton("&Buscar actualización");
    readonly Label aviso = new Label { Tag = "secundario", AutoSize = true, Visible = false, Margin = new Padding(3, 0, 3, 9) };
    readonly Label versionRotulo = new Label { Text = "Versión instalada", Tag = "secundario", AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
    readonly Label versionNumero = new Label { AutoSize = true, Margin = new Padding(0) };
    readonly Label estado = new Label {
        Tag = "secundario", AutoSize = true, Visible = false, UseMnemonic = false, Margin = new Padding(3, 0, 3, 8)
    };
    readonly Font texto = new Font("Segoe UI", 10);
    readonly Font titulo = new Font("Segoe UI", 18, FontStyle.Bold);
    readonly Font versionFuente = new Font("Segoe UI", 10, FontStyle.Bold);
    bool comprobando, cerrado;

    public FormAjustes(Ajustes ajustes, Action<Ajustes> guardar) {
        this.guardar = guardar;
        Text = "Ajustes de Linde";
        Font = texto;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(600, 645);
        MinimumSize = new Size(560, 680);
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
            Text = "Comportamiento", AutoSize = true, Font = titulo, Margin = new Padding(3, 0, 3, 12)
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
            aviso.MaximumSize = new Size(Math.Max(1, ancho - aviso.Margin.Horizontal), 0);
            estado.MaximumSize = new Size(Math.Max(1, ancho - estado.Margin.Horizontal), 0);
        };

        versionNumero.Font = versionFuente;
        versionNumero.Text = Actualizaciones.VersionActual();
        buscar.AccessibleDescription = "Comprueba si hay una versión nueva de Linde y la instala.";
        buscar.Click += delegate { BuscarActualizacion(); };

        Mostrar(ajustes);
        EventHandler cambio = delegate {
            aviso.Visible = false;
            aplicar.Enabled = atajo.Checked != ajustes.Atajo || orden.Checked != ajustes.Orden ||
                monitores.Checked != ajustes.Monitores || colocar.Checked != ajustes.Colocar ||
                todas.Checked != ajustes.Todas || inicio.Checked != ajustes.Inicio;
            todas.Enabled = monitores.Checked;
        };
        atajo.CheckedChanged += cambio;
        orden.CheckedChanged += cambio;
        monitores.CheckedChanged += cambio;
        colocar.CheckedChanged += cambio;
        todas.CheckedChanged += cambio;
        inicio.CheckedChanged += cambio;
        cambio(this, EventArgs.Empty);
        aplicar.Click += delegate { Guardar(); };
        AcceptButton = aplicar;
        TemaLinde.Pintar(this);
    }

    TableLayoutPanel Opciones() {
        var opciones = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 12 };
        opciones.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AgregarOpcion(opciones, atajo, "Ancla o suelta la ventana activa con el atajo de Linde.", 0);
        AgregarOpcion(opciones, orden, "Recupera qué ventana quedaba delante al volver a un escritorio.", 2);
        AgregarOpcion(opciones, monitores, "Recoloca las ventanas ancladas cuando vuelven sus pantallas.", 4);
        AgregarOpcion(opciones, colocar, "Al reabrir un programa, devuelve sus ventanas a su sitio y a su escritorio virtual.", 6);
        AgregarOpcion(opciones, todas, "Incluye el resto de ventanas. Cierra antes PersistentWindows para que no actúen los dos.", 8);
        AgregarOpcion(opciones, inicio, "Abre Linde en segundo plano cada vez que inicias sesión.", 10);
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
        var volver = Boton("Restaurar &valores");
        volver.Click += delegate { Mostrar(new Ajustes { Inicio = inicio.Checked }); };   // starting with Windows is not a behaviour default
        var cancelar = Boton("Cancelar");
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

    void Mostrar(Ajustes ajustes) {
        atajo.Checked = ajustes.Atajo;
        orden.Checked = ajustes.Orden;
        monitores.Checked = ajustes.Monitores;
        colocar.Checked = ajustes.Colocar;
        todas.Checked = ajustes.Todas;
        inicio.Checked = ajustes.Inicio;
    }

    void Guardar() {
        try {
            guardar(new Ajustes { Atajo = atajo.Checked, Orden = orden.Checked, Monitores = monitores.Checked,
                Colocar = colocar.Checked, Todas = todas.Checked, Inicio = inicio.Checked });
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
        Estado("Comprobando si hay una versión nueva…");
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
            Estado("No se pudo comprobar: " + resultado.Fallo);
            Terminar();
            return;
        }
        if (resultado.Nueva == null) {
            Estado("Ya tienes la última versión (" + resultado.VersionActual + ").");
            Terminar();
            return;
        }
        Principal.Log("Actualizaciones: se ofrece la " + resultado.Nueva.Version + " (instalada " + resultado.VersionActual + ").");
        if (!PanelAnclajes.PreguntarActualizacion(resultado.Nueva.Version, resultado.VersionActual)) {
            Principal.Log("Actualizaciones: se pospone la " + resultado.Nueva.Version + ".");
            Estado("Actualización pospuesta.");
            Terminar();
            return;
        }
        if (!Actualizaciones.Instalada(Path.GetDirectoryName(Application.ExecutablePath))) {
            // A portable copy has nothing to update in place: the release page explains it.
            Estado("Esta copia no se instaló con el instalador: abriendo la página de Linde " + resultado.Nueva.Version + "…");
            try {
                Actualizaciones.Navegador("https://github.com/" + Actualizaciones.Repo + "/releases/tag/" +
                    Uri.EscapeDataString(resultado.Nueva.Etiqueta));
            } catch (Exception ex) {
                Principal.Log("Actualizaciones: no se pudo abrir la página: " + ex.Message);
                Estado("No se pudo abrir la página: " + ex.Message);
            }
            Terminar();
            return;
        }
        Estado("Descargando Linde " + resultado.Nueva.Version + "…");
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
            Estado("No se pudo descargar: " + fallo);
            Terminar();
            return;
        }
        Estado("Instalando Linde " + manifiesto.Version + "… Linde se cerrará.");
        try {
            Actualizaciones.Instalar(manifiesto, ruta);
            Principal.Log("Actualizaciones: se lanza el instalador de la " + manifiesto.Version + " desde Ajustes.");
            Application.Exit();
        } catch (Exception ex) {
            Principal.Log("Actualizaciones: " + ex.Message);
            Estado("No se pudo instalar: " + ex.Message);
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
