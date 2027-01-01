using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class TemaLinde {
    public static Color Fondo { get { return SystemInformation.HighContrast ? SystemColors.Control : Color.FromArgb(26, 29, 28); } }
    public static Color Superficie { get { return SystemInformation.HighContrast ? SystemColors.Window : Color.FromArgb(35, 40, 38); } }
    public static Color Texto { get { return SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(239, 244, 241); } }
    public static Color Secundario { get { return SystemInformation.HighContrast ? SystemColors.ControlText : Color.FromArgb(171, 187, 179); } }
    public static Color Acento { get { return SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(164, 228, 195); } }
    public static Color SobreAcento { get { return SystemInformation.HighContrast ? SystemColors.HighlightText : Color.FromArgb(21, 43, 32); } }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr ventana, int atributo, ref int valor, int longitud);

    public static void Ventana(Form form) {
        int oscuro = SystemInformation.HighContrast ? 0 : 1;
        DwmSetWindowAttribute(form.Handle, 20, ref oscuro, sizeof(int));
        // Border and title bar follow Linde instead of the Windows accent colour (-1 restores the default).
        int borde = oscuro == 1 ? ColorTranslator.ToWin32(Color.FromArgb(58, 70, 63)) : -1;
        int barra = oscuro == 1 ? ColorTranslator.ToWin32(Fondo) : -1;
        int rotulo = oscuro == 1 ? ColorTranslator.ToWin32(Texto) : -1;
        DwmSetWindowAttribute(form.Handle, 34, ref borde, sizeof(int));
        DwmSetWindowAttribute(form.Handle, 35, ref barra, sizeof(int));
        DwmSetWindowAttribute(form.Handle, 36, ref rotulo, sizeof(int));
    }

    public static void Pintar(Control control) {
        var etiqueta = control.Tag as string;
        control.BackColor = etiqueta == "linea" ? (SystemInformation.HighContrast ? SystemColors.ControlText : Color.FromArgb(58, 70, 63)) :
            control is ListBox || control is ComboBox || etiqueta == "superficie" ? Superficie : Fondo;
        control.ForeColor = control is Label && etiqueta == "secundario" ? Secundario : Texto;
        foreach (Control hijo in control.Controls) Pintar(hijo);
        var casilla = control as CheckBox;
        if (casilla != null) casilla.UseVisualStyleBackColor = SystemInformation.HighContrast;
        var boton = control as Button;
        if (boton != null) Boton(boton);
    }

    public static void Boton(Button boton) {
        bool contraste = SystemInformation.HighContrast;
        bool primario = boton.Enabled && (boton.Tag as string) == "primario";
        boton.FlatStyle = contraste ? FlatStyle.System : FlatStyle.Flat;
        boton.UseVisualStyleBackColor = contraste;
        boton.BackColor = contraste ? SystemColors.Control : primario ? Acento : Superficie;
        boton.ForeColor = contraste ? SystemColors.ControlText : primario ? SobreAcento : Texto;
        if (contraste) return;
        boton.FlatAppearance.BorderColor = primario ? Acento : boton.Enabled ? Color.FromArgb(90, 106, 98) : Color.FromArgb(58, 70, 63);
        boton.FlatAppearance.MouseOverBackColor = primario ? Color.FromArgb(192, 242, 217) : Color.FromArgb(49, 59, 54);
        boton.FlatAppearance.MouseDownBackColor = primario ? Color.FromArgb(143, 206, 173) : Color.FromArgb(61, 73, 67);
    }

    sealed class ColoresMenu : ProfessionalColorTable {
        public override Color ToolStripDropDownBackground { get { return Superficie; } }
        public override Color MenuBorder { get { return Secundario; } }
        public override Color MenuItemSelected { get { return Color.FromArgb(49, 67, 57); } }
        public override Color MenuItemBorder { get { return Acento; } }
        // The margin that holds the check boxes of a submenu. The tick itself is dark, hence the accent behind it.
        public override Color ImageMarginGradientBegin { get { return Superficie; } }
        public override Color ImageMarginGradientMiddle { get { return Superficie; } }
        public override Color ImageMarginGradientEnd { get { return Superficie; } }
        public override Color CheckBackground { get { return Acento; } }
        public override Color CheckSelectedBackground { get { return Acento; } }
        public override Color CheckPressedBackground { get { return Acento; } }
    }

    public static void Menu(ToolStripDropDown menu) {
        bool contraste = SystemInformation.HighContrast;
        menu.Renderer = contraste ? (ToolStripRenderer)new ToolStripSystemRenderer() :
            new ToolStripProfessionalRenderer(new ColoresMenu());
        menu.BackColor = Superficie;
        foreach (ToolStripItem item in menu.Items) {
            item.ForeColor = Texto;
            var conSubmenu = item as ToolStripMenuItem;
            if (conSubmenu != null && conSubmenu.HasDropDownItems) Menu(conSubmenu.DropDown);
        }
    }
}

sealed class Bandeja : IDisposable {
    readonly NotifyIcon icono;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly GestorReglas gestor;
    readonly Escritorios escritorios;
    readonly Icon marca;
    readonly Ajustes ajustes;
    readonly Action<Ajustes> guardarAjustes;
    PanelAnclajes panel;

    public Bandeja(GestorReglas gestor, Escritorios escritorios, Ajustes ajustes = null, Action<Ajustes> guardarAjustes = null) {
        this.ajustes = ajustes ?? new Ajustes();
        this.guardarAjustes = guardarAjustes ?? delegate { };
        this.gestor = gestor;
        this.escritorios = escritorios;
        marca = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        menu.ShowImageMargin = false;
        ConstruirMenu();
        icono = new NotifyIcon {
            Icon = marca ?? SystemIcons.Application, Text = "Linde", ContextMenuStrip = menu, Visible = true
        };
        menu.Opening += delegate {
            if (itemPausa != null) itemPausa.Text = enPausa() ? Textos.MenuReanudar : Textos.MenuPausar;
            TemaLinde.Menu(menu);
        };
        icono.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) Abrir();
        };
    }

    Func<string> guardarDisposicion, restaurarDisposicion, deshacerDisposicion;
    Func<List<string>> listarNombradas;
    Func<string, string> guardarNombrada, restaurarNombrada, borrarNombrada;
    ToolStripMenuItem menuNombradas;
    Func<string, string> abrirFaltantes;
    Action buscarActualizaciones;

    Func<bool> enPausa;
    ToolStripMenuItem itemPausa;
    Action<bool> pausar;
    Func<List<string>> listarProgramas;
    Func<List<KeyValuePair<DateTime, string>>> listarHistorial;
    Func<string, string> restaurarCopia;

    public void Pausa(Func<bool> estado, Action<bool> cambiar) { enPausa = estado; pausar = cambiar; ConstruirMenu(); }
    public void NoTocar(Func<List<string>> listar) { listarProgramas = listar; ConstruirMenu(); }
    public void Historia(Func<List<KeyValuePair<DateTime, string>>> listar, Func<string, string> restaurar) {
        listarHistorial = listar; restaurarCopia = restaurar; ConstruirMenu();
    }

    // A submenu filled from disk or from the open windows each time it opens.
    ToolStripMenuItem Submenu(string texto, Action<ToolStripMenuItem> llenar) {
        var entrada = new ToolStripMenuItem(texto);
        Action rehacer = delegate { entrada.DropDownItems.Clear(); llenar(entrada); TemaLinde.Menu(menu); };
        // Without an item from the start the arrow is not drawn and the submenu never opens.
        entrada.DropDownItems.Add(new ToolStripSeparator());
        entrada.DropDownOpening += delegate { rehacer(); };
        return entrada;
    }

    void LlenarNoTocar(ToolStripMenuItem entrada) {
        var nombres = listarProgramas();
        foreach (string excluido in ajustes.Excluidos)
            if (!nombres.Contains(excluido, StringComparer.OrdinalIgnoreCase)) nombres.Add(excluido);
        nombres.Sort(StringComparer.OrdinalIgnoreCase);
        var lista = (ToolStripDropDownMenu)entrada.DropDown;
        lista.ShowImageMargin = false;
        lista.ShowCheckMargin = true;
        foreach (string nombre in nombres) {
            string este = nombre;
            var casilla = new ToolStripMenuItem(este.Replace("&", "&&")) {
                Checked = ajustes.Excluidos.Contains(este, StringComparer.OrdinalIgnoreCase)
            };
            casilla.Click += delegate { Avisar(delegate { return AlternarExcluido(este); }); };
            entrada.DropDownItems.Add(casilla);
        }
    }

    string AlternarExcluido(string nombre) {
        var nuevos = ajustes.Copia();
        bool estaba = nuevos.Excluidos.RemoveAll(e => string.Equals(e, nombre, StringComparison.OrdinalIgnoreCase)) > 0;
        if (!estaba) nuevos.Excluidos.Add(nombre);
        guardarAjustes(nuevos);
        return estaba ? Textos.AvisoSeToca(nombre) : Textos.AvisoNoSeToca(nombre);
    }

    void LlenarHistorial(ToolStripMenuItem entrada) {
        foreach (var copia in listarHistorial()) {
            string ruta = copia.Value;
            entrada.DropDownItems.Add(copia.Key.ToString("ddd d MMM, HH:mm"), null,
                delegate { Avisar(delegate { return restaurarCopia(ruta); }); });
        }
        if (entrada.DropDownItems.Count == 0)
            entrada.DropDownItems.Add(new ToolStripMenuItem(Textos.HistorialVacio) { Enabled = false });
    }

    // The menu is built from the texts of the language in use, so it is rebuilt when the language changes.
    void ConstruirMenu() {
        menu.Items.Clear();
        menu.Items.Add(Textos.MenuAbrir, null, delegate { Abrir(); });
        menu.Items.Add(Textos.MenuAjustes, null, delegate { Abrir(); panel.AbrirAjustes(); });
        if (guardarDisposicion != null) {
            menu.Items.Add(new ToolStripMenuItem(Textos.MenuGuardarDisposicion, null, delegate { Avisar(guardarDisposicion); }));
            menu.Items.Add(new ToolStripMenuItem(Textos.MenuRestaurarDisposicion, null, delegate { Avisar(restaurarDisposicion); }));
            if (abrirFaltantes != null)
            menu.Items.Add(new ToolStripMenuItem(Textos.MenuAbrirFaltantes, null, delegate { Avisar(delegate { return abrirFaltantes(null); }); }));
        if (deshacerDisposicion != null)
                menu.Items.Add(new ToolStripMenuItem(Textos.MenuDeshacerDisposicion, null, delegate { Avisar(deshacerDisposicion); }));
        }
        if (listarNombradas != null) {
            menuNombradas = new ToolStripMenuItem(Textos.MenuDisposiciones);
            menuNombradas.DropDownOpening += delegate { ReconstruirNombradas(); TemaLinde.Menu(menu); };
            ReconstruirNombradas();
            menu.Items.Add(menuNombradas);
        }
        if (listarHistorial != null) menu.Items.Add(Submenu(Textos.MenuHistorial, LlenarHistorial));
        if (listarProgramas != null) menu.Items.Add(Submenu(Textos.MenuNoTocar, LlenarNoTocar));
        if (enPausa != null) {
            // The same entry pauses and resumes; its text follows the state, however it was changed.
            itemPausa = new ToolStripMenuItem(enPausa() ? Textos.MenuReanudar : Textos.MenuPausar);
            itemPausa.Click += delegate { pausar(!enPausa()); Aviso(enPausa() ? Textos.AvisoPausado : Textos.AvisoReanudado); };
            menu.Items.Add(itemPausa);
        }
        if (buscarActualizaciones != null)
            menu.Items.Add(new ToolStripMenuItem(Textos.MenuBuscarActualizaciones, null, delegate { buscarActualizaciones(); }));
        menu.Items.Add(Textos.MenuSalir, null, delegate { Application.Exit(); });
        TemaLinde.Menu(menu);
    }

    public void Disposicion(Func<string> guardar, Func<string> restaurar, Func<string> deshacer = null) {
        guardarDisposicion = guardar;
        restaurarDisposicion = restaurar;
        deshacerDisposicion = deshacer;
        ConstruirMenu();
    }

    public void Nombradas(Func<List<string>> listar, Func<string, string> guardar, Func<string, string> restaurar, Func<string, string> borrar) {
        listarNombradas = listar; guardarNombrada = guardar; restaurarNombrada = restaurar; borrarNombrada = borrar;
        ConstruirMenu();
    }

    // The named layouts are read from disk each time the submenu opens, so it is never out of date.
    void ReconstruirNombradas() {
        menuNombradas.DropDownItems.Clear();
        foreach (string nombre in listarNombradas()) {
            string este = nombre;
            var entrada = new ToolStripMenuItem(este);
            entrada.DropDownItems.Add(Textos.NombradaRestaurar, null, delegate { Avisar(delegate { return restaurarNombrada(este); }); });
            if (abrirFaltantes != null)
                entrada.DropDownItems.Add(Textos.MenuAbrirFaltantes, null, delegate { Avisar(delegate { return abrirFaltantes(este); }); });
            entrada.DropDownItems.Add(Textos.NombradaReemplazar, null, delegate { Avisar(delegate { return guardarNombrada(este); }); });
            entrada.DropDownItems.Add(Textos.NombradaBorrar, null, delegate { Avisar(delegate { return borrarNombrada(este); }); });
            menuNombradas.DropDownItems.Add(entrada);
        }
        if (menuNombradas.DropDownItems.Count > 0) menuNombradas.DropDownItems.Add(new ToolStripSeparator());
        menuNombradas.DropDownItems.Add(Textos.NombradaGuardarActual, null, delegate {
            string nombre = PanelAnclajes.PedirNombre();
            if (nombre != null) Avisar(delegate { return guardarNombrada(nombre); });
        });
    }

    public void Faltantes(Func<string, string> abrir) {
        abrirFaltantes = abrir;
        ConstruirMenu();
    }

    public void Actualizaciones(Action buscar) {
        buscarActualizaciones = buscar;
        ConstruirMenu();
    }

    // The language changed in Settings: new menu now, and the panel reopens in the new language.
    void IdiomaCambiado() {
        ConstruirMenu();
        var vieja = panel;
        if (vieja == null || vieja.IsDisposed) return;
        panel = null;
        vieja.Close();
        vieja.Dispose();
        Abrir();
    }

    // The tooltip of the icon says when the layout was last saved (a NotifyIcon text holds 63 characters at most).
    public void Estado(string texto) {
        try { icono.Text = texto.Length > 63 ? texto.Substring(0, 63) : texto; } catch (Exception) { }
    }

    public void Aviso(string mensaje) { icono.ShowBalloonTip(3000, "Linde", mensaje, ToolTipIcon.None); }

    void Avisar(Func<string> accion) {
        string mensaje;
        try { mensaje = accion(); }
        catch (Exception ex) { mensaje = ex.Message; Principal.Log("Disposición: " + ex.Message); }
        icono.ShowBalloonTip(3000, "Linde", mensaje, ToolTipIcon.None);
    }

    public void Abrir() {
        if (panel == null || panel.IsDisposed) {
            panel = new PanelAnclajes(gestor, escritorios, ajustes, guardarAjustes);
            panel.Icon = marca ?? SystemIcons.Application;
            panel.IdiomaCambiado += IdiomaCambiado;
            panel.Show();
        } else {
            Guid actual = escritorios.Actual();
            if (actual != Guid.Empty) escritorios.Situar(panel.Handle, new List<Guid> { actual });
        }
        if (panel.WindowState == FormWindowState.Minimized) panel.WindowState = FormWindowState.Normal;
        // A hidden startup launch can suppress the first native ShowWindow request.
        // WinForms may already report Visible while the native window is still hidden.
        if (!panel.Visible) panel.Show();
        if (!Nat.IsWindowVisible(panel.Handle)) Nat.ShowWindow(panel.Handle, 5);
        panel.Activate();
    }

    public void Dispose() {
        if (panel != null) panel.Dispose();
        icono.Visible = false;
        icono.Dispose();
        menu.Dispose();
        if (marca != null) marca.Dispose();
    }
}

sealed class PanelAnclajes : VentanaLinde {
    readonly GestorReglas gestor;
    readonly Escritorios escritorios;
    readonly ListBox reglas = new ListaVentanas {
        DosLineas = true,
        Dock = DockStyle.Fill, BackColor = TemaLinde.Superficie, BorderStyle = BorderStyle.None,
        IntegralHeight = false, AccessibleName = Textos.PanelVentanasAncladas
    };
    // The windows that are open and not pinned, under the pinned ones.
    readonly ListBox abiertas = new ListaVentanas {
        DosLineas = true, Dock = DockStyle.Fill, BackColor = TemaLinde.Superficie, BorderStyle = BorderStyle.None,
        IntegralHeight = false, AccessibleName = Textos.PanelVentanasDeEsteEscritorio,
        Accion = Textos.PanelBotonAnclar.Replace("&", "")
    };
    readonly Label sinAbiertas = new Label {
        Dock = DockStyle.Fill, Tag = "superficie", TextAlign = ContentAlignment.MiddleCenter, Text = Textos.PanelSinAbiertas
    };
    readonly CheckBox verTodas = new CasillaLinde { Text = Textos.PanelVerTodas, AutoSize = true };
    readonly ToolTip rotulo = new ToolTip();
    int filaRotulo = -1;
    readonly Label estado = new Label {
        AutoSize = true, Dock = DockStyle.Fill, UseMnemonic = false, Tag = "secundario", Margin = new Padding(3, 0, 3, 10)
    };
    readonly Label vacio = new Label {
        Dock = DockStyle.Fill, Tag = "superficie", TextAlign = ContentAlignment.MiddleCenter,
        Text = Textos.PanelVacio
    };
    readonly CheckBox todos = new CasillaLinde { Text = Textos.PanelTodosEscritorios, AutoSize = true, Margin = new Padding(3, 2, 3, 10) };
    readonly CheckedListBox lista = new ListaEscritorios {
        Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, HorizontalScrollbar = true,
        AccessibleName = Textos.PanelEscritoriosSeleccionados, BorderStyle = BorderStyle.None
    };
    readonly Button anclar = Boton(Textos.PanelAnclarVentana, true);
    readonly Button aplicar = Boton(Textos.PanelGuardarCambios, true);
    readonly Button quitar = Boton(Textos.PanelQuitarAnclaje);
    readonly Button renombrar = Boton(Textos.PanelRenombrar);
    readonly Button vincular = Boton(Textos.PanelElegirVentana);
    readonly Timer refresco = new Timer { Interval = 2000 };
    readonly Button configurar = Boton(Textos.PanelAjustes);
    readonly Label ayuda = new Label { Tag = "secundario", AutoSize = true, Margin = new Padding(3, 13, 3, 3) };
    readonly Ajustes ajustes;
    readonly Action<Ajustes> guardarAjustes;
    bool ajustando;
    Regla seleccion;
    bool actualizando;
    bool listaDisponible;
    string avisoSelector;
    Dictionary<Guid, string> disponibles = new Dictionary<Guid, string>();
    readonly Font titulo = new Font("Segoe UI", 18, FontStyle.Bold);
    readonly Font cuerpoTexto = new Font("Segoe UI", 10);
    readonly Font subtitulo = new Font("Segoe UI", 11, FontStyle.Bold);

    sealed class Opcion<T> : IDetalle {
        public readonly T Valor;
        public string Titulo { get; private set; }
        public string Detalle { get; set; }
        public Opcion(T valor, string etiqueta, string detalle = null) { Valor = valor; Titulo = etiqueta; Detalle = detalle; }
        // Screen readers read this: the second line of a row is part of it.
        public override string ToString() { return string.IsNullOrEmpty(Detalle) ? Titulo : Titulo + ", " + Detalle; }
    }

    public PanelAnclajes(GestorReglas gestor, Escritorios escritorios, Ajustes ajustes, Action<Ajustes> guardarAjustes) {
        this.ajustes = ajustes;
        this.guardarAjustes = guardarAjustes;
        this.gestor = gestor;
        this.escritorios = escritorios;
        Text = "Linde";
        Font = cuerpoTexto;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 540);
        MinimumSize = new Size(920, 470);

        var cuerpo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 5, Padding = new Padding(22, 18, 22, 14) };
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.Controls.Add(new Label { Text = Textos.PanelVentanasAncladas, Font = titulo, AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        var cabeceraAcciones = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false };
        cabeceraAcciones.Controls.Add(configurar);
        cabeceraAcciones.Controls.Add(anclar);
        cuerpo.Controls.Add(cabeceraAcciones, 1, 0);
        cuerpo.SetColumnSpan(cabeceraAcciones, 2);
        var separador = new Label { Height = 1, Dock = DockStyle.Fill, Margin = new Padding(3, 10, 3, 12), Tag = "linea" };
        cuerpo.Controls.Add(separador, 0, 1);
        cuerpo.SetColumnSpan(separador, 3);
        cuerpo.Controls.Add(Cabecera(Textos.PanelCabeceraVentanas), 0, 2);
        var cabeceraDetalle = Cabecera(Textos.PanelCabeceraEscritorios);
        cabeceraDetalle.Margin = new Padding(15, 2, 3, 9);
        cuerpo.Controls.Add(cabeceraDetalle, 1, 2);
        var cabeceraAbiertas = Cabecera(Textos.PanelVentanasDeEsteEscritorio);
        cabeceraAbiertas.Margin = new Padding(15, 2, 3, 9);
        cuerpo.Controls.Add(cabeceraAbiertas, 2, 2);
        var lateral = new Panel { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0), Tag = "superficie" };
        lateral.Controls.Add(reglas);
        lateral.Controls.Add(vacio);
        cuerpo.Controls.Add(lateral, 0, 3);
        cuerpo.Controls.Add(Abiertas(), 2, 3);
        cuerpo.Controls.Add(DisposicionDetalle(), 1, 3);
        MostrarAyuda();
        cuerpo.Controls.Add(ayuda, 0, 4);
        cuerpo.SetColumnSpan(ayuda, 3);
        Controls.Add(cuerpo);
        estado.Parent.Resize += delegate {
            estado.MaximumSize = new Size(Math.Max(1, estado.Parent.ClientSize.Width - estado.Margin.Horizontal - 2), 0);
        };
        TemaLinde.Pintar(this);

        reglas.SelectedIndexChanged += delegate {
            if (actualizando) return;
            avisoSelector = null;
            var opcion = reglas.SelectedItem as Opcion<Regla>;
            seleccion = opcion == null ? null : opcion.Valor;
            CargarEscritorios();
        };
        todos.CheckedChanged += delegate {
            if (actualizando) return;
            avisoSelector = null;
            ActualizarControles();
        };
        lista.ItemCheck += delegate(object sender, ItemCheckEventArgs e) {
            if (actualizando) return;
            avisoSelector = null;
            BeginInvoke(new Action(ActualizarControles));
        };
        aplicar.Click += delegate { Aplicar(); };
        configurar.Click += delegate { AbrirAjustes(); };
        anclar.Click += delegate { ElegirVentana(true); };
        quitar.Click += delegate {
            if (seleccion != null) Ejecutar(delegate { gestor.Quitar(seleccion); });
        };
        vincular.Click += delegate { ElegirVentana(false); };
        renombrar.Click += delegate { Renombrar(); };
        reglas.DoubleClick += delegate { Renombrar(); };
        reglas.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.F2) Renombrar(); };
        reglas.MouseMove += delegate(object sender, MouseEventArgs e) {
            int fila = reglas.IndexFromPoint(e.Location);
            if (fila == filaRotulo) return;
            filaRotulo = fila;
            var opcion = fila < 0 || fila >= reglas.Items.Count ? null : (Opcion<Regla>)reglas.Items[fila];
            rotulo.SetToolTip(reglas, opcion == null ? "" : opcion.Valor.Nombre);
        };
        abiertas.Items.Clear();
        verTodas.Checked = ajustes.TodasAbiertas;
        ((ListaVentanas)abiertas).AccionPulsada += delegate(int fila) { abiertas.SelectedIndex = fila; AnclarAbierta(); };
        verTodas.CheckedChanged += delegate {
            var nuevos = ajustes.Copia();
            nuevos.TodasAbiertas = verTodas.Checked;
            guardarAjustes(nuevos);
            RefrescarAbiertas();
        };
        abiertas.DoubleClick += delegate { AnclarAbierta(); };
        abiertas.KeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) { e.Handled = true; AnclarAbierta(); }
        };
        refresco.Tick += delegate { Refrescar(); };
        Refrescar();
        refresco.Start();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys tecla) {
        if (tecla == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, tecla);
    }

    TableLayoutPanel Abiertas() {
        var columna = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(12, 0, 0, 0) };
        columna.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        columna.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        columna.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var caja = new Panel { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0), Tag = "superficie" };
        caja.Controls.Add(abiertas);
        caja.Controls.Add(sinAbiertas);
        columna.Controls.Add(caja, 0, 0);
        verTodas.Margin = new Padding(3, 10, 3, 0);
        columna.Controls.Add(verTodas, 0, 1);
        return columna;
    }

    // Rebuilt only when something changed, keeping the selected window and the scroll position.
    void RefrescarAbiertas() {
        var ahora = gestor.Abiertas(verTodas.Checked);
        sinAbiertas.Visible = ahora.Count == 0;
        abiertas.Visible = ahora.Count > 0;
        bool igual = ahora.Count == abiertas.Items.Count;
        for (int i = 0; igual && i < ahora.Count; i++) {
            var fila = (Opcion<IntPtr>)abiertas.Items[i];
            igual = fila.Valor == ahora[i].Ventana && fila.Titulo == ahora[i].Titulo && fila.Detalle == ahora[i].Detalle;
        }
        if (igual) return;
        var elegida = abiertas.SelectedItem as Opcion<IntPtr>;
        int arriba = abiertas.TopIndex;
        abiertas.BeginUpdate();
        try {
            abiertas.Items.Clear();
            foreach (var v in ahora) {
                int i = abiertas.Items.Add(new Opcion<IntPtr>(v.Ventana, v.Titulo, v.Detalle));
                if (elegida != null && elegida.Valor == v.Ventana) abiertas.SelectedIndex = i;
            }
            if (abiertas.Items.Count > 0) abiertas.TopIndex = Math.Min(arriba, abiertas.Items.Count - 1);
        } finally { abiertas.EndUpdate(); }
    }

    void AnclarAbierta() {
        var elegida = abiertas.SelectedItem as Opcion<IntPtr>;
        if (elegida == null) return;
        avisoSelector = null;
        try {
            Ejecutar(delegate {
                if (!gestor.DisponiblesParaAnclar().ContainsKey(elegida.Valor))
                    throw new InvalidOperationException(Textos.ReglaVentanaNoDisponible);
                var creada = gestor.AnclarSeleccionada(elegida.Valor);
                Refrescar();
                reglas.SelectedIndex = gestor.Reglas.IndexOf(creada);
            });
        } catch (Exception ex) { MostrarError(ex.Message); }
        finally { gestor.CerrarSelectorAnclaje(); }
    }

    void MostrarAyuda() {
        ayuda.Text = ajustes.Atajo ? Textos.PanelAtajoActivo :
            Textos.PanelAtajoDesactivado;
    }

    public void AbrirAjustes() {
        if (ajustando) return;
        ajustando = true;
        rotulo.Hide(reglas);
        string idioma = Textos.Actual;
        try {
            using (var dialogo = new FormAjustes(ajustes, guardarAjustes)) {
                dialogo.Icon = Icon;
                dialogo.ShowDialog(this);
            }
            MostrarAyuda();
        } finally { ajustando = false; }
        // The panel's texts were written in the previous language: the tray reopens it (and Settings) in the new one.
        if (idioma != Textos.Actual && IdiomaCambiado != null)
            BeginInvoke(new Action(delegate { IdiomaCambiado(); }));
    }

    public event Action IdiomaCambiado;

    Label Cabecera(string texto) {
        return new Label { Text = texto, AutoSize = true, Font = subtitulo, Margin = new Padding(3, 2, 3, 9) };
    }

    TableLayoutPanel DisposicionDetalle() {
        var detalle = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Margin = new Padding(12, 0, 0, 0) };
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detalle.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detalle.Controls.Add(estado, 0, 0);
        detalle.Controls.Add(vincular, 0, 1);
        detalle.Controls.Add(todos, 0, 2);
        detalle.Controls.Add(lista, 0, 3);
        var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
        acciones.Controls.Add(aplicar);
        acciones.Controls.Add(renombrar);
        acciones.Controls.Add(quitar);
        detalle.Controls.Add(acciones, 0, 4);
        return detalle;
    }

    static Button Boton(string texto, bool primario = false) {
        var boton = new BotonTema { AutoSize = true, Text = texto, Padding = new Padding(9, 3, 9, 3), Tag = primario ? "primario" : null };
        boton.EnabledChanged += delegate { TemaLinde.Boton(boton); };
        return boton;
    }

    void Refrescar() {
        RefrescarAbiertas();
        var anterior = seleccion;
        var filas = gestor.Reglas;
        bool cambiaron = filas.Count != reglas.Items.Count;
        for (int i = 0; !cambiaron && i < filas.Count; i++) {
            var actual = (Opcion<Regla>)reglas.Items[i];
            cambiaron = filas[i] != actual.Valor || Etiqueta(filas[i]) != actual.Titulo || Detalle(filas[i]) != actual.Detalle;
        }
        if (cambiaron) {
            actualizando = true;
            reglas.BeginUpdate();
            try {
                reglas.Items.Clear();
                foreach (var regla in filas) reglas.Items.Add(new Opcion<Regla>(regla, Etiqueta(regla), Detalle(regla)));
                filaRotulo = -1;
                if (!filas.Contains(seleccion)) seleccion = filas.Count == 0 ? null : filas[0];
                reglas.SelectedIndex = seleccion == null ? -1 : filas.IndexOf(seleccion);
            } finally {
                reglas.EndUpdate();
                actualizando = false;
            }
        }
        var nuevos = escritorios.Lista();
        if (anterior != seleccion) CargarEscritorios(nuevos);
        else if (nuevos.Count > 0 && !MismosEscritorios(nuevos)) {
            // GUID nuevos u otro orden tras un reinicio: los anclajes se resuelven por nombre y posición.
            gestor.RevisarEscritorios();
            MostrarEscritorios(nuevos, todos.Checked, Marcados());
        } else {
            listaDisponible = nuevos.Count > 0;
            ActualizarControles();
        }
    }

    // "Firefox · Personal, Proyectos": which program the window belongs to and where it shows up, so two windows
    // with the same title can still be told apart at a glance (and the user can rename them).
    string Detalle(Regla regla) {
        string programa = NombrePrograma(regla.Aplicacion);
        if (EsIdOpaco(programa)) programa = ProgramaDeVentana(regla);
        string donde;
        if (regla.Escritorios.Count == 0) donde = Textos.PanelDetalleTodos;
        else {
            var nombres = new List<string>();
            var conocidos = escritorios.Lista();
            foreach (var d in regla.Destinos) {
                string n;
                if (conocidos.TryGetValue(d.Id, out n)) nombres.Add(n);
                else if (!string.IsNullOrEmpty(d.Nombre)) nombres.Add(d.Nombre);
            }
            donde = string.Join(", ", nombres.ToArray());
        }
        return programa.Length == 0 ? donde : donde.Length == 0 ? programa : programa + " · " + donde;
    }

    // Some apps (Firefox) are known to Windows only by a hash: that says nothing to a person.
    internal static bool EsIdOpaco(string nombre) {
        if (string.IsNullOrEmpty(nombre) || nombre.Length < 10) return false;
        foreach (char c in nombre) if (!Uri.IsHexDigit(c)) return false;
        return true;
    }

    // The program of an open window by its process name, else the window class without its "WindowClass" ending.
    static string ProgramaDeVentana(Regla regla) {
        try {
            if (regla.Ventana != IntPtr.Zero) {
                uint pid;
                Nat.GetWindowThreadProcessId(regla.Ventana, out pid);
                using (var p = System.Diagnostics.Process.GetProcessById((int)pid)) {
                    string n = p.ProcessName;
                    if (n.Length > 0) return char.ToUpperInvariant(n[0]) + n.Substring(1);
                }
            }
        } catch (Exception) { }
        string clase = regla.Clase ?? "";
        if (clase.EndsWith("WindowClass", StringComparison.Ordinal)) clase = clase.Substring(0, clase.Length - "WindowClass".Length);
        return clase;
    }

    // A readable program name from the executable path or the packaged app id.
    internal static string NombrePrograma(string aplicacion) {
        if (string.IsNullOrEmpty(aplicacion)) return "";
        string n = aplicacion;
        foreach (string prefijo in new[] { "exe:", "aumid:" })
            if (n.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)) n = n.Substring(prefijo.Length);
        if (n.IndexOf('\\') >= 0 || n.IndexOf('/') >= 0) n = System.IO.Path.GetFileNameWithoutExtension(n);
        else {
            int i = n.IndexOf('!'); if (i > 0) n = n.Substring(0, i);
            i = n.IndexOf('_'); if (i > 0) n = n.Substring(0, i);
            i = n.LastIndexOf('.'); if (i >= 0 && i < n.Length - 1) n = n.Substring(i + 1);
        }
        n = n.Trim();
        if (n.Length > 7 && n.EndsWith("Desktop", StringComparison.Ordinal)) n = n.Substring(0, n.Length - 7);
        return n.Length == 0 ? "" : char.ToUpperInvariant(n[0]) + n.Substring(1);
    }

    static string Etiqueta(Regla regla) {
        string nombre = string.IsNullOrEmpty(regla.Alias) ? regla.Nombre : regla.Alias;
        return regla.Ventana == IntPtr.Zero ? Textos.PanelPendiente(nombre) : nombre;
    }

    bool MismosEscritorios(Dictionary<Guid, string> nuevos) {
        if (disponibles.Count != nuevos.Count) return false;
        foreach (var par in nuevos) {
            string nombre;
            if (!disponibles.TryGetValue(par.Key, out nombre) || nombre != par.Value) return false;
        }
        return true;
    }

    void CargarEscritorios(Dictionary<Guid, string> nuevos = null) {
        var ids = seleccion == null ? new List<Guid>() : seleccion.Escritorios;
        MostrarEscritorios(nuevos ?? escritorios.Lista(), seleccion != null && ids.Count == 0, ids);
    }

    void MostrarEscritorios(Dictionary<Guid, string> nuevos, bool todosMarcado, List<Guid> ids) {
        listaDisponible = nuevos.Count > 0;
        disponibles = nuevos;
        actualizando = true;
        lista.BeginUpdate();
        try {
            todos.Checked = todosMarcado;
            lista.Items.Clear();
            int ancho = 0;
            foreach (var par in nuevos) {
                lista.Items.Add(new Opcion<Guid>(par.Key, par.Value), ids.Contains(par.Key));
                ancho = Math.Max(ancho, TextRenderer.MeasureText(par.Value, lista.Font).Width);
            }
            lista.HorizontalExtent = ancho + lista.ItemHeight + 12;
        } finally {
            lista.EndUpdate();
            actualizando = false;
        }
        ActualizarControles();
    }

    List<Guid> Marcados() {
        var ids = new List<Guid>();
        foreach (Opcion<Guid> opcion in lista.CheckedItems) ids.Add(opcion.Valor);
        return ids;
    }

    void ActualizarControles() {
        bool hayRegla = seleccion != null;
        bool pendiente = hayRegla && seleccion.Ventana == IntPtr.Zero;
        todos.Enabled = hayRegla;
        lista.Enabled = hayRegla && !todos.Checked && listaDisponible;
        quitar.Enabled = hayRegla;
        renombrar.Enabled = hayRegla;
        vincular.Visible = pendiente;
        vacio.Visible = !hayRegla;
        reglas.Visible = hayRegla;
        if (!hayRegla) {
            estado.Text = avisoSelector ?? Textos.PanelPrimera;
            aplicar.Enabled = false;
            return;
        }

        var ids = todos.Checked ? new List<Guid>() : Marcados();
        bool cambios = !new HashSet<Guid>(seleccion.Escritorios).SetEquals(ids);
        aplicar.Enabled = cambios && (todos.Checked || listaDisponible && ids.Count > 0);
        int existentes = seleccion.Escritorios.FindAll(disponibles.ContainsKey).Count;
        if (avisoSelector != null) estado.Text = avisoSelector;
        else if (!listaDisponible) estado.Text = Textos.PanelSinLista;
        else if (seleccion.Escritorios.Count > 0 && existentes == 0) estado.Text = Textos.PanelSustituir;
        else if (existentes < seleccion.Escritorios.Count) estado.Text = Textos.PanelEscritoriosEliminados;
        else if (cambios && (todos.Checked || ids.Count > 0)) estado.Text = Textos.PanelCambiosSinGuardar;
        else if (!todos.Checked && ids.Count == 0) estado.Text = Textos.PanelSeleccionaUno;
        else estado.Text = seleccion.Estado;
    }

    void Aplicar() {
        if (seleccion == null) return;
        var ids = todos.Checked ? new List<Guid>() : Marcados();
        if (!todos.Checked) {
            var actuales = escritorios.Lista();
            if (ids.Count == 0 || ids.Exists(id => !actuales.ContainsKey(id))) {
                Refrescar();
                MostrarError(Textos.PanelEscritoriosCambiaron);
                return;
            }
        }
        Ejecutar(delegate { gestor.Configurar(seleccion, ids); });
    }

    void ElegirVentana(bool nueva) {
        var regla = seleccion;
        if (!nueva && regla == null) return;
        avisoSelector = null;
        try {
            var candidatas = nueva ? gestor.DisponiblesParaAnclar() : gestor.Candidatas(regla);
            if (candidatas.Count == 0) {
                avisoSelector = nueva ? Textos.PanelAbreVentana :
                    Textos.PanelAbreAplicacion;
                ActualizarControles();
                return;
            }
            using (var dialogo = new VentanaLinde { Text = nueva ? Textos.PanelDialogoAnclar : Textos.PanelDialogoElegir, StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(520, 420), MinimumSize = new Size(400, 240), ShowInTaskbar = false,
                AutoScaleMode = AutoScaleMode.Dpi, Font = cuerpoTexto, Icon = Icon }) {
                var opciones = new ListaVentanas {
                    DosLineas = nueva, Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true, BorderStyle = BorderStyle.None,
                    AccessibleName = nueva ? Textos.PanelVentanasDisponibles : Textos.PanelVentanasDe(regla.Nombre)
                };
                int ancho = 0;
                foreach (var par in candidatas) opciones.Items.Add(new Opcion<IntPtr>(par.Key, par.Value, nueva ? gestor.DetalleCandidata(par.Key) : null));
                foreach (string etiqueta in candidatas.Values)
                    ancho = Math.Max(ancho, TextRenderer.MeasureText(etiqueta, cuerpoTexto).Width);
                opciones.HorizontalExtent = ancho + 22;
                opciones.SelectedIndex = 0;
                var aceptar = Boton(nueva ? Textos.PanelBotonAnclar : Textos.PanelBotonVincular, true);
                aceptar.DialogResult = DialogResult.OK;
                var cancelar = Boton(Textos.PanelCancelar);
                cancelar.DialogResult = DialogResult.Cancel;
                var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
                    FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 10, 0, 0) };
                acciones.Controls.Add(cancelar);
                acciones.Controls.Add(aceptar);
                dialogo.AcceptButton = aceptar;
                dialogo.CancelButton = cancelar;
                var contenido = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16) };
                contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                contenido.Controls.Add(Cabecera(nueva ? Textos.PanelVentanasDeEsteEscritorio : Textos.PanelElegirRecuperar), 0, 0);
                contenido.Controls.Add(opciones, 0, 1);
                contenido.Controls.Add(acciones, 0, 2);
                dialogo.Controls.Add(contenido);
                TemaLinde.Pintar(dialogo);
                dialogo.ActiveControl = opciones;
                opciones.DoubleClick += delegate { if (opciones.SelectedIndex >= 0) dialogo.DialogResult = DialogResult.OK; };
                if (dialogo.ShowDialog(this) != DialogResult.OK) return;
                var elegida = (Opcion<IntPtr>)opciones.SelectedItem;
                Ejecutar(delegate {
                    if (nueva) {
                        var creada = gestor.AnclarSeleccionada(elegida.Valor);
                        Refrescar();
                        reglas.SelectedIndex = gestor.Reglas.IndexOf(creada);
                    } else gestor.Vincular(regla, elegida.Valor);
                });
            }
        } catch (Exception ex) { MostrarError(ex.Message); }
        finally { if (nueva) gestor.CerrarSelectorAnclaje(); }
    }

    // The programs a layout would open: path of each, ticked. null = cancelled.
    public static List<string> ElegirProgramas(List<string> rutas) {
        using (var fuente = new Font("Segoe UI", 10))
        using (var subtitulo = new Font("Segoe UI", 11, FontStyle.Bold))
        using (var dialogo = new VentanaLinde {
            Text = Textos.FaltanTitulo, StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(560, 420), MinimumSize = new Size(420, 300), ShowInTaskbar = true,
            MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi, Font = fuente
        }) {
            var lista = new ListaEscritorios {
                Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None,
                CheckOnClick = true, AccessibleName = Textos.FaltanPregunta
            };
            foreach (string ruta in rutas)
                lista.Items.Add(new Opcion<string>(ruta, System.IO.Path.GetFileNameWithoutExtension(ruta) + "  —  " + System.IO.Path.GetDirectoryName(ruta)), true);
            var aceptar = new BotonTema { AutoSize = true, Text = Textos.FaltanBoton, Padding = new Padding(9, 3, 9, 3), Tag = "primario" };
            aceptar.DialogResult = DialogResult.OK;
            var cancelar = new BotonTema { AutoSize = true, Text = Textos.AjustesCancelar, Padding = new Padding(9, 3, 9, 3) };
            cancelar.DialogResult = DialogResult.Cancel;
            dialogo.AcceptButton = aceptar;
            dialogo.CancelButton = cancelar;
            var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 10, 0, 0) };
            acciones.Controls.Add(cancelar);
            acciones.Controls.Add(aceptar);
            var contenido = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16) };
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var pregunta = new Label { Text = Textos.FaltanPregunta, AutoSize = true, Font = subtitulo, Margin = new Padding(3, 2, 3, 9) };
            contenido.Controls.Add(pregunta, 0, 0);
            contenido.Resize += delegate { pregunta.MaximumSize = new Size(Math.Max(1, contenido.ClientSize.Width - 40), 0); };
            contenido.Controls.Add(lista, 0, 1);
            contenido.Controls.Add(acciones, 0, 2);
            dialogo.Controls.Add(contenido);
            TemaLinde.Pintar(dialogo);
            dialogo.ActiveControl = lista;
            if (dialogo.ShowDialog() != DialogResult.OK) return null;
            var elegidos = new List<string>();
            foreach (object o in lista.CheckedItems) elegidos.Add(((Opcion<string>)o).Valor);
            return elegidos;
        }
    }

    // Asks for the name of a layout. null = cancelled.
    public static string PedirNombre() {
        using (var fuente = new Font("Segoe UI", 10))
        using (var subtitulo = new Font("Segoe UI", 11, FontStyle.Bold))
        using (var dialogo = new VentanaLinde {
            Text = Textos.NombreTitulo, StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(440, 130), MinimumSize = new Size(460, 0),
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MaximizeBox = false, MinimizeBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog, ShowInTaskbar = true, TopMost = true,
            AutoScaleMode = AutoScaleMode.Dpi, Font = fuente
        }) {
            var nombre = new TextBox { Dock = DockStyle.Fill, MaxLength = 60, BorderStyle = BorderStyle.FixedSingle,
                BackColor = TemaLinde.Superficie, ForeColor = TemaLinde.Texto, AccessibleName = Textos.NombrePregunta, Margin = new Padding(3, 0, 3, 12) };
            var aceptar = new BotonTema { AutoSize = true, Text = Textos.NombreGuardar, Padding = new Padding(9, 3, 9, 3), Tag = "primario" };
            aceptar.DialogResult = DialogResult.OK;
            var cancelar = new BotonTema { AutoSize = true, Text = Textos.AjustesCancelar, Padding = new Padding(9, 3, 9, 3) };
            cancelar.DialogResult = DialogResult.Cancel;
            dialogo.AcceptButton = aceptar;
            dialogo.CancelButton = cancelar;
            // Save stays disabled until there is a usable name.
            aceptar.Enabled = false;
            nombre.TextChanged += delegate { aceptar.Enabled = Rutas.NombreLimpio(nombre.Text).Length > 0; TemaLinde.Boton(aceptar); };
            var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            acciones.Controls.Add(cancelar);
            acciones.Controls.Add(aceptar);
            var contenido = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(18), MinimumSize = new Size(440, 0) };
            contenido.Controls.Add(new Label { Text = Textos.NombrePregunta, AutoSize = true, Font = subtitulo, Margin = new Padding(3, 2, 3, 9) }, 0, 0);
            contenido.Controls.Add(nombre, 0, 1);
            contenido.Controls.Add(acciones, 0, 2);
            dialogo.Controls.Add(contenido);
            TemaLinde.Pintar(dialogo);
            nombre.BackColor = TemaLinde.Superficie;
            dialogo.ActiveControl = nombre;
            return dialogo.ShowDialog() == DialogResult.OK ? nombre.Text.Trim() : null;
        }
    }

    // A message in Linde's own style, for the dialogs that used to be a plain MessageBox.
    public static void Mensaje(string texto, bool error, IWin32Window dueno = null) {
        using (var fuente = new Font("Segoe UI", 10))
        using (var dialogo = new VentanaLinde {
            Text = "Linde", StartPosition = dueno == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent,
            ClientSize = new Size(420, 120), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MaximizeBox = false, MinimizeBox = false, FormBorderStyle = FormBorderStyle.FixedDialog,
            ShowInTaskbar = dueno == null, TopMost = dueno == null, AutoScaleMode = AutoScaleMode.Dpi, Font = fuente
        }) {
            var aceptar = new BotonTema { AutoSize = true, Text = Textos.BotonAceptar, Padding = new Padding(9, 3, 9, 3), Tag = "primario" };
            aceptar.DialogResult = DialogResult.OK;
            dialogo.AcceptButton = aceptar;
            dialogo.CancelButton = aceptar;
            var etiqueta = new Label {
                Text = texto, AutoSize = true, MaximumSize = new Size(440, 0), Margin = new Padding(3, 2, 3, 14),
                AccessibleRole = error ? AccessibleRole.Alert : AccessibleRole.StaticText
            };
            var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            acciones.Controls.Add(aceptar);
            var contenido = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(18) };
            contenido.Controls.Add(etiqueta, 0, 0);
            contenido.Controls.Add(acciones, 0, 1);
            dialogo.Controls.Add(contenido);
            TemaLinde.Pintar(dialogo);
            dialogo.ActiveControl = aceptar;
            if (dueno == null) dialogo.ShowDialog(); else dialogo.ShowDialog(dueno);
        }
    }

    // The windows a restore would move: all ticked, untick the ones to leave. null = cancelled.
    public static List<Disposicion.Par> PreguntarRestaurar(List<Disposicion.Par> plan, Func<Guid, string> escritorio) {
        using (var fuente = new Font("Segoe UI", 10))
        using (var subtitulo = new Font("Segoe UI", 11, FontStyle.Bold))
        using (var dialogo = new VentanaLinde {
            Text = Textos.RestaurarTitulo, StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(640, 460), MinimumSize = new Size(460, 320), ShowInTaskbar = true,
            AutoScaleMode = AutoScaleMode.Dpi, Font = fuente
        }) {
            var lista = new ListaEscritorios {
                Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None,
                CheckOnClick = true, AccessibleName = Textos.RestaurarPregunta
            };
            foreach (var par in plan) {
                var s = par.Sitio;
                string donde = !string.IsNullOrEmpty(s.NombreEscritorio) ? s.NombreEscritorio :
                    (s.Escritorio == Guid.Empty ? "" : escritorio(s.Escritorio));
                lista.Items.Add(new Opcion<Disposicion.Par>(par, s.Titulo + (donde.Length > 0 ? " · " + donde : "")), true);
            }
            var aceptar = new BotonTema { AutoSize = true, Text = Textos.RestaurarBoton, Padding = new Padding(9, 3, 9, 3), Tag = "primario" };
            aceptar.DialogResult = DialogResult.OK;
            var cancelar = new BotonTema { AutoSize = true, Text = Textos.AjustesCancelar, Padding = new Padding(9, 3, 9, 3) };
            cancelar.DialogResult = DialogResult.Cancel;
            dialogo.AcceptButton = aceptar;
            dialogo.CancelButton = cancelar;
            var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 10, 0, 0) };
            acciones.Controls.Add(cancelar);
            acciones.Controls.Add(aceptar);
            var contenido = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16) };
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var pregunta = new Label { Text = Textos.RestaurarPregunta, AutoSize = true, Font = subtitulo, Margin = new Padding(3, 2, 3, 9) };
            contenido.Controls.Add(pregunta, 0, 0);
            contenido.Resize += delegate { pregunta.MaximumSize = new Size(Math.Max(1, contenido.ClientSize.Width - 40), 0); };
            contenido.Controls.Add(lista, 0, 1);
            contenido.Controls.Add(acciones, 0, 2);
            dialogo.Controls.Add(contenido);
            TemaLinde.Pintar(dialogo);
            dialogo.ActiveControl = lista;
            if (dialogo.ShowDialog() != DialogResult.OK) return null;
            var elegidos = new List<Disposicion.Par>();
            foreach (object o in lista.CheckedItems) elegidos.Add(((Opcion<Disposicion.Par>)o).Valor);
            return elegidos;
        }
    }

    // Which programs the layout leaves alone: every known program with a box, the excluded ones ticked. null = cancelled.
    public static List<string> ElegirExcluidos(List<string> conocidos, List<string> excluidos) {
        using (var fuente = new Font("Segoe UI", 10))
        using (var subtitulo = new Font("Segoe UI", 11, FontStyle.Bold))
        using (var dialogo = new VentanaLinde {
            Text = Textos.ExcluirTitulo, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(480, 480), MinimumSize = new Size(380, 320), ShowInTaskbar = false,
            MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi, Font = fuente
        }) {
            var lista = new ListaEscritorios {
                Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None,
                CheckOnClick = true, AccessibleName = Textos.ExcluirPregunta
            };
            foreach (string nombre in conocidos)
                lista.Items.Add(nombre, excluidos.Contains(nombre, StringComparer.OrdinalIgnoreCase));
            var aceptar = new BotonTema { AutoSize = true, Text = Textos.BotonAceptar, Padding = new Padding(9, 3, 9, 3), Tag = "primario" };
            aceptar.DialogResult = DialogResult.OK;
            var cancelar = new BotonTema { AutoSize = true, Text = Textos.AjustesCancelar, Padding = new Padding(9, 3, 9, 3) };
            cancelar.DialogResult = DialogResult.Cancel;
            dialogo.AcceptButton = aceptar;
            dialogo.CancelButton = cancelar;
            var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 10, 0, 0) };
            acciones.Controls.Add(cancelar);
            acciones.Controls.Add(aceptar);
            var contenido = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16) };
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.Controls.Add(new Label { Text = Textos.ExcluirPregunta, AutoSize = true, Font = subtitulo, Margin = new Padding(3, 2, 3, 9) }, 0, 0);
            contenido.Controls.Add(lista, 0, 1);
            contenido.Controls.Add(acciones, 0, 2);
            dialogo.Controls.Add(contenido);
            TemaLinde.Pintar(dialogo);
            dialogo.ActiveControl = lista;
            if (dialogo.ShowDialog() != DialogResult.OK) return null;
            var elegidos = new List<string>();
            foreach (object o in lista.CheckedItems) elegidos.Add(o.ToString());
            return elegidos;
        }
    }

    // A newer version was published: one small card at the bottom right, out of the way.
    public static bool PreguntarActualizacion(string version, string actual) {
        using (var fuente = new Font("Segoe UI", 10))
        using (var subtitulo = new Font("Segoe UI", 11, FontStyle.Bold))
        using (var marca = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
        using (var dialogo = new VentanaLinde {
            Text = Textos.ActualizarTitulo, StartPosition = FormStartPosition.Manual, Icon = marca ?? SystemIcons.Application,
            ClientSize = new Size(348, 120), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MaximizeBox = false, MinimizeBox = false, FormBorderStyle = FormBorderStyle.FixedDialog,
            ShowInTaskbar = false, TopMost = true, AutoScaleMode = AutoScaleMode.Dpi, Font = fuente
        }) {
            var aceptar = new BotonTema { AutoSize = true, Text = Textos.ActualizarBoton, Padding = new Padding(9, 3, 9, 3), Tag = "primario" };
            aceptar.DialogResult = DialogResult.OK;
            var luego = new BotonTema { AutoSize = true, Text = Textos.ActualizarLuego, Padding = new Padding(9, 3, 9, 3) };
            luego.DialogResult = DialogResult.Cancel;
            dialogo.AcceptButton = aceptar;
            dialogo.CancelButton = luego;
            var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 9, 0, 0) };
            acciones.Controls.Add(aceptar);
            acciones.Controls.Add(luego);
            var titulo = new Label {
                Text = Textos.ActualizarDisponible(version), AutoSize = true, Dock = DockStyle.Fill,
                Font = subtitulo, Margin = new Padding(0, 0, 0, 6), MaximumSize = new Size(300, 0)
            };
            var detalle = new Label {
                Text = Textos.ActualizarDetalle(actual),
                AutoSize = true, Dock = DockStyle.Fill, Tag = "secundario", Margin = new Padding(0),
                MaximumSize = new Size(300, 0)
            };
            var contenido = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                Padding = new Padding(14), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            contenido.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < 3; i++) contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            contenido.Controls.Add(titulo, 0, 0);
            contenido.Controls.Add(detalle, 0, 1);
            contenido.Controls.Add(acciones, 0, 2);
            dialogo.Controls.Add(contenido);
            // The text must wrap to the width the window ends up with at this DPI, never be cut.
            EventHandler ajustar = delegate {
                int ancho = dialogo.ClientSize.Width - contenido.Padding.Horizontal;
                if (ancho <= 0) return;
                titulo.MaximumSize = new Size(ancho, 0);
                detalle.MaximumSize = new Size(ancho, 0);
            };
            dialogo.Load += ajustar;
            dialogo.Shown += delegate {
                ajustar(dialogo, EventArgs.Empty);
                Rectangle pantalla = Screen.PrimaryScreen.WorkingArea;
                int margen = (int)Math.Round(16 * (double)dialogo.ClientSize.Width / 348);
                dialogo.Location = new Point(pantalla.Right - dialogo.Width - margen, pantalla.Bottom - dialogo.Height - margen);
            };
            TemaLinde.Pintar(dialogo);
            dialogo.ActiveControl = aceptar;
            return dialogo.ShowDialog() == DialogResult.OK;
        }
    }

    void Renombrar() {
        var regla = seleccion;
        if (regla == null) return;
        rotulo.Hide(reglas);
        using (var dialogo = new VentanaLinde { Text = Textos.PanelRenombrarTitulo, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(460, 170), ShowInTaskbar = false, MaximizeBox = false, MinimizeBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog, AutoScaleMode = AutoScaleMode.Dpi, Font = cuerpoTexto, Icon = Icon }) {
            var nombre = new TextBox { Dock = DockStyle.Fill, Text = regla.Alias ?? "", MaxLength = 80,
                BorderStyle = BorderStyle.FixedSingle, AccessibleName = Textos.PanelNombreEnLinde };
            var aceptar = Boton(Textos.PanelGuardar, true);
            aceptar.DialogResult = DialogResult.OK;
            var cancelar = Boton(Textos.PanelCancelar);
            cancelar.DialogResult = DialogResult.Cancel;
            var acciones = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 10, 0, 0) };
            acciones.Controls.Add(cancelar);
            acciones.Controls.Add(aceptar);
            var contenido = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(16, 12, 16, 12) };
            contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            contenido.Controls.Add(new Label { Text = Textos.PanelNombreAyuda, AutoSize = true, Tag = "secundario" }, 0, 0);
            contenido.Controls.Add(nombre, 0, 1);
            contenido.Controls.Add(acciones, 0, 2);
            dialogo.Controls.Add(contenido);
            dialogo.AcceptButton = aceptar;
            dialogo.CancelButton = cancelar;
            TemaLinde.Pintar(dialogo);
            nombre.BackColor = TemaLinde.Superficie;
            dialogo.ActiveControl = nombre;
            if (dialogo.ShowDialog(this) != DialogResult.OK) return;
            Ejecutar(delegate { gestor.Renombrar(regla, nombre.Text); });
        }
    }

    void Ejecutar(Action accion) {
        try {
            avisoSelector = null;
            accion();
            Refrescar();
            CargarEscritorios();
        } catch (Exception ex) { MostrarError(ex.Message); }
    }

    void MostrarError(string mensaje) {
        Mensaje(mensaje, true, this);
    }

    protected override void Dispose(bool disposing) {
        if (disposing) { refresco.Dispose(); rotulo.Dispose(); }
        base.Dispose(disposing);
        if (disposing) {
            titulo.Dispose();
            subtitulo.Dispose();
            cuerpoTexto.Dispose();
        }
    }
}
