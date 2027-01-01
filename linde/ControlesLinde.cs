using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Controles dibujados con los colores de Linde. En contraste alto manda Windows.
static class DibujoLinde {
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr ventana, string aplicacion, string lista);

    public static void BarrasOscuras(Control control) {
        if (!SystemInformation.HighContrast) SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
    }

    public static void Casilla(Graphics g, Rectangle r, bool marcada, bool habilitada) {
        Color relleno = !marcada ? TemaLinde.Fondo : habilitada ? TemaLinde.Acento : TemaLinde.Secundario;
        using (var pincel = new SolidBrush(relleno)) g.FillRectangle(pincel, r);
        using (var borde = new Pen(marcada ? relleno : TemaLinde.Secundario))
            g.DrawRectangle(borde, r.X, r.Y, r.Width - 1, r.Height - 1);
        if (!marcada) return;
        using (var trazo = new Pen(TemaLinde.SobreAcento, Math.Max(2f, r.Width / 8f))) {
            g.DrawLines(trazo, new[] {
                new PointF(r.X + r.Width * 0.20f, r.Y + r.Height * 0.52f),
                new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.73f),
                new PointF(r.X + r.Width * 0.80f, r.Y + r.Height * 0.28f)
            });
        }
    }
}

sealed class CasillaLinde : CheckBox {
    int Lado { get { return Font.Height - 2; } }

    public override Size GetPreferredSize(Size propuesto) {
        Size texto = TextRenderer.MeasureText(Text, Font);
        return new Size(Lado + 8 + texto.Width + 4, Math.Max(Lado, texto.Height) + 4);
    }

    protected override void OnPaint(PaintEventArgs e) {
        if (SystemInformation.HighContrast) { base.OnPaint(e); return; }
        e.Graphics.Clear(BackColor);
        DibujoLinde.Casilla(e.Graphics, new Rectangle(0, (Height - Lado) / 2, Lado, Lado), Checked, Enabled);
        var texto = new Rectangle(Lado + 8, 0, Width - Lado - 8, Height);
        var formato = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        if (!ShowKeyboardCues) formato |= TextFormatFlags.HidePrefix;
        TextRenderer.DrawText(e.Graphics, Text, Font, texto, Enabled ? ForeColor : TemaLinde.Secundario, formato);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, texto, TemaLinde.Acento, BackColor);
    }
}

sealed class ListaEscritorios : CheckedListBox {
    public override int ItemHeight {
        get { return Font.Height + 10; }
        set { }
    }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        DibujoLinde.BarrasOscuras(this);
    }

    protected override void OnDrawItem(DrawItemEventArgs e) {
        if (SystemInformation.HighContrast) { base.OnDrawItem(e); return; }
        if (e.Index < 0 || e.Index >= Items.Count) return;
        bool elegida = (e.State & DrawItemState.Selected) != 0;
        Color fondo = elegida && Enabled ? Color.FromArgb(49, 59, 54) : BackColor;
        using (var relleno = new SolidBrush(fondo)) e.Graphics.FillRectangle(relleno, e.Bounds);
        int lado = Font.Height - 2;
        var casilla = new Rectangle(e.Bounds.X + 8, e.Bounds.Y + (e.Bounds.Height - lado) / 2, lado, lado);
        DibujoLinde.Casilla(e.Graphics, casilla, GetItemChecked(e.Index), Enabled);
        var texto = new Rectangle(casilla.Right + 8, e.Bounds.Y, e.Bounds.Right - casilla.Right - 8, e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, texto,
            Enabled ? ForeColor : TemaLinde.Secundario,
            TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        if ((e.State & DrawItemState.Focus) != 0 && Focused)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(e.Bounds, -2, -2), TemaLinde.Acento, fondo);
    }
}

// An item that carries a second, quieter line (which program it is, where it appears).
interface IDetalle { string Titulo { get; } string Detalle { get; } }

sealed class ListaVentanas : ListBox {
    bool dosLineas;
    public ListaVentanas() {
        DrawMode = DrawMode.OwnerDrawFixed;
    }

    // A button drawn at the right of every row, such as "Pin"; Enter or a double click do the same.
    public string Accion;
    public event Action<int> AccionPulsada;

    Rectangle Boton(Rectangle fila) {
        int ancho = TextRenderer.MeasureText(Accion, Font).Width + 14, alto = Font.Height + 8;
        return new Rectangle(fila.Right - ancho - 8, fila.Y + (fila.Height - alto) / 2, ancho, alto);
    }

    int BotonEn(Point punto) {
        if (Accion == null) return -1;
        int fila = IndexFromPoint(punto);
        return fila >= 0 && fila < Items.Count && Boton(GetItemRectangle(fila)).Contains(punto) ? fila : -1;
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        if (Accion != null) Cursor = BotonEn(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        int fila = e.Button == MouseButtons.Left ? BotonEn(e.Location) : -1;
        if (fila >= 0 && AccionPulsada != null) AccionPulsada(fila);
    }

    // Rows with a second line under the name, when the items have one.
    public bool DosLineas {
        get { return dosLineas; }
        set { dosLineas = value; ItemHeight = AlturaFila(); }
    }

    int AlturaFila() { return dosLineas ? Font.Height * 2 + 12 : Font.Height + 15; }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        DibujoLinde.BarrasOscuras(this);
    }

    protected override void OnFontChanged(EventArgs e) {
        base.OnFontChanged(e);
        ItemHeight = AlturaFila();
    }

    protected override void OnDrawItem(DrawItemEventArgs e) {
        if (e.Index < 0 || e.Index >= Items.Count) return;
        bool seleccionada = (e.State & DrawItemState.Selected) != 0;
        using (var relleno = new SolidBrush(seleccionada ? TemaLinde.Acento : BackColor)) {
            e.Graphics.FillRectangle(relleno, e.Bounds);
        }
        Rectangle texto = Rectangle.Inflate(e.Bounds, -10, 0);
        if (Accion != null) {
            Rectangle boton = Boton(e.Bounds);
            texto.Width = Math.Max(1, boton.Left - texto.X - 6);
            using (var borde = new Pen(seleccionada ? TemaLinde.SobreAcento : TemaLinde.Secundario))
                e.Graphics.DrawRectangle(borde, boton);
            TextRenderer.DrawText(e.Graphics, Accion, Font, boton, seleccionada ? TemaLinde.SobreAcento : ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        var detalle = dosLineas ? Items[e.Index] as IDetalle : null;
        if (detalle != null && !string.IsNullOrEmpty(detalle.Detalle)) {
            int mitad = e.Bounds.Height / 2;
            var arriba = new Rectangle(texto.X, texto.Y + 3, texto.Width, mitad - 2);
            var abajo = new Rectangle(texto.X, texto.Y + mitad, texto.Width, mitad - 3);
            const TextFormatFlags linea = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(e.Graphics, detalle.Titulo, Font, arriba,
                seleccionada ? TemaLinde.SobreAcento : ForeColor, linea);
            using (var pequena = new Font(Font.FontFamily, Math.Max(7f, Font.Size - 1.5f)))
                TextRenderer.DrawText(e.Graphics, detalle.Detalle, pequena, abajo,
                    seleccionada ? Color.FromArgb(52, 86, 68) : TemaLinde.Secundario, linea);
        } else {
            TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, texto,
                seleccionada ? TemaLinde.SobreAcento : ForeColor,
                TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        if ((e.State & DrawItemState.Focus) != 0)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(e.Bounds, -2, -2),
                seleccionada ? TemaLinde.SobreAcento : TemaLinde.Acento,
                seleccionada ? TemaLinde.Acento : BackColor);
    }
}

// Desplegable de lista cerrada con los colores de Linde: superficie oscura, borde que se ilumina con el
// ratón o el foco, chevron propio y la lista con la misma selección que las demás. En contraste alto manda Windows.
sealed class ComboLinde : ComboBox {
    bool encima;

    public ComboLinde() {
        DropDownStyle = ComboBoxStyle.DropDownList;
        if (SystemInformation.HighContrast) return;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
    }

    protected override void OnFontChanged(EventArgs e) {
        base.OnFontChanged(e);
        if (!SystemInformation.HighContrast) ItemHeight = Font.Height + 12;
    }

    // La rueda del raton no cambia el valor al pasar por encima del desplegable cerrado; con la lista
    // abierta sigue sirviendo para recorrerla.
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x020A && !DroppedDown) return;   // WM_MOUSEWHEEL
        base.WndProc(ref m);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); encima = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); encima = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e) {
        if (SystemInformation.HighContrast) { base.OnPaint(e); return; }
        var g = e.Graphics;
        g.Clear(TemaLinde.Superficie);
        bool activo = Enabled && (Focused || DroppedDown || encima);
        using (var borde = new Pen(activo ? TemaLinde.Acento : Color.FromArgb(90, 106, 98)))
            g.DrawRectangle(borde, 0, 0, Width - 1, Height - 1);
        int zonaFlecha = Height;
        var texto = new Rectangle(10, 0, Width - zonaFlecha - 10, Height);
        TextRenderer.DrawText(g, SelectedItem == null ? "" : SelectedItem.ToString(), Font, texto,
            Enabled ? ForeColor : TemaLinde.Secundario,
            TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        float cx = Width - zonaFlecha / 2f, cy = Height / 2f, a = Math.Max(3.5f, Height / 9f);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var trazo = new Pen(activo ? TemaLinde.Acento : TemaLinde.Secundario, 1.6f)) {
            trazo.StartCap = trazo.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            g.DrawLines(trazo, new[] { new PointF(cx - a, cy - a / 2), new PointF(cx, cy + a / 2), new PointF(cx + a, cy - a / 2) });
        }
    }

    protected override void OnDrawItem(DrawItemEventArgs e) {
        if (SystemInformation.HighContrast) { base.OnDrawItem(e); return; }
        if (e.Index < 0 || e.Index >= Items.Count) return;
        bool elegida = (e.State & DrawItemState.Selected) != 0;
        using (var relleno = new SolidBrush(elegida ? TemaLinde.Acento : TemaLinde.Superficie))
            e.Graphics.FillRectangle(relleno, e.Bounds);
        TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, Rectangle.Inflate(e.Bounds, -10, 0),
            elegida ? TemaLinde.SobreAcento : TemaLinde.Texto,
            TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

sealed class BotonTema : Button {
    protected override void OnPaint(PaintEventArgs e) {
        if (Enabled || SystemInformation.HighContrast) {
            base.OnPaint(e);
            // The flat style barely marks the focused button: a second line does, once the keyboard is used.
            if (Focused && ShowFocusCues && !SystemInformation.HighContrast)
                using (var trazo = new Pen((Tag as string) == "primario" ? TemaLinde.SobreAcento : TemaLinde.Acento, 2))
                    e.Graphics.DrawRectangle(trazo, 3, 3, Width - 7, Height - 7);
            return;
        }
        e.Graphics.Clear(BackColor);
        ControlPaint.DrawBorder(e.Graphics, ClientRectangle, FlatAppearance.BorderColor, ButtonBorderStyle.Solid);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, TemaLinde.Secundario,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.HidePrefix);
    }
}
