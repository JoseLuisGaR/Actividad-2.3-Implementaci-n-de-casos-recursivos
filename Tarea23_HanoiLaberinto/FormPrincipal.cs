using System.Drawing.Drawing2D;

namespace Tarea23_HanoiLaberinto;

/// <summary>Interfaz con tres pestañas: Torres de Hanoi animado, Laberinto con backtracking y Mediciones.</summary>
public class FormPrincipal : Form
{
    public static readonly int[] DiscosMedicion = { 5, 10, 15, 20, 22 };
    public static readonly int[] ProfundidadesMedicion = { 100, 1_000, 5_000, 10_000, 20_000, 50_000, 100_000 };

    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };

    // ---------- Hanoi ----------
    private readonly NumericUpDown numDiscos = new() { Minimum = 1, Maximum = 10, Value = 4, Width = 60 };
    private readonly TrackBar trkVelocidad = new() { Minimum = 1, Maximum = 10, Value = 6, Width = 150, TickStyle = TickStyle.None };
    private readonly Button btnResolverHanoi = new() { Text = "Resolver", Width = 100, Height = 30 };
    private readonly Button btnReiniciarHanoi = new() { Text = "Reiniciar", Width = 100, Height = 30 };
    private readonly Label lblHanoi = new() { AutoSize = true, Margin = new Padding(12, 8, 3, 3) };
    private readonly PanelDobleBufer pnlHanoi = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly System.Windows.Forms.Timer timer = new();
    private List<int>[] torres = { new(), new(), new() };
    private List<(int origen, int destino)> movimientos = new();
    private int movActual;
    private HanoiSolver? ultimoHanoi;

    // ---------- Laberinto ----------
    private readonly LaberintoSolver laberinto = new(LaberintoSolver.MapaInicial);
    private readonly PanelDobleBufer pnlLab = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly Button btnResolverLab = new() { Text = "Resolver", Width = 100, Height = 30 };
    private readonly Button btnLimpiarLab = new() { Text = "Limpiar", Width = 100, Height = 30 };
    private readonly Label lblLab = new() { AutoSize = true, Margin = new Padding(12, 8, 3, 3), Text = "Clic en una celda para poner o quitar una pared." };
    private bool? ultimoResultadoLab;

    // ---------- Mediciones ----------
    private readonly DataGridView gridHanoi = NuevaTabla();
    private readonly DataGridView gridProf = NuevaTabla();
    private readonly Button btnMedir = new() { Text = "Ejecutar mediciones", Width = 180, Height = 30 };
    private readonly Label lblMed = new() { AutoSize = true, Margin = new Padding(12, 8, 3, 3) };

    public FormPrincipal()
    {
        Text = "Tarea 2.3 - Casos recursivos complejos: Torres de Hanoi y Laberinto";
        ClientSize = new Size(960, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10f);
        Controls.Add(tabs);
        tabs.TabPages.Add(CrearPestanaHanoi());
        tabs.TabPages.Add(CrearPestanaLaberinto());
        tabs.TabPages.Add(CrearPestanaMediciones());
        ReiniciarHanoi();
    }

    private static Label Etq(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(3, 8, 3, 3) };

    private static DataGridView NuevaTabla() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White
    };

    // =====================================================================
    // Pestaña 1: Torres de Hanoi
    // =====================================================================
    private TabPage CrearPestanaHanoi()
    {
        var p = new TabPage("Torres de Hanoi");
        var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(6) };
        barra.Controls.AddRange(new Control[] { Etq("Discos:"), numDiscos, Etq("Velocidad:"), trkVelocidad, btnResolverHanoi, btnReiniciarHanoi, lblHanoi });
        p.Controls.Add(pnlHanoi);
        p.Controls.Add(barra);

        btnResolverHanoi.Click += (_, _) => ResolverHanoi();
        btnReiniciarHanoi.Click += (_, _) => ReiniciarHanoi();
        numDiscos.ValueChanged += (_, _) => ReiniciarHanoi();
        trkVelocidad.ValueChanged += (_, _) => timer.Interval = IntervaloTimer();
        timer.Tick += (_, _) => PasoAnimacion();
        pnlHanoi.Paint += DibujarHanoi;
        return p;
    }

    private int IntervaloTimer() => 1100 - trkVelocidad.Value * 100;

    private void ReiniciarHanoi()
    {
        timer.Stop();
        int n = (int)numDiscos.Value;
        torres = new[] { Enumerable.Range(1, n).Reverse().ToList(), new List<int>(), new List<int>() };
        movimientos = new();
        movActual = 0;
        ultimoHanoi = null;
        lblHanoi.Text = $"Movimientos esperados: 2^{n} - 1 = {(1 << n) - 1}";
        pnlHanoi.Invalidate();
    }

    private void ResolverHanoi()
    {
        ReiniciarHanoi();
        ultimoHanoi = new HanoiSolver(true);
        ultimoHanoi.Resolver((int)numDiscos.Value);
        movimientos = ultimoHanoi.Movs;
        timer.Interval = IntervaloTimer();
        timer.Start();
    }

    /// <summary>Aplica todos los movimientos sin animar (para capturas).</summary>
    public void ResolverHanoiInstantaneo(int n)
    {
        numDiscos.Value = n;
        ResolverHanoi();
        timer.Stop();
        while (movActual < movimientos.Count) AplicarMovimiento();
        ActualizarEtiquetaHanoi();
    }

    private void PasoAnimacion()
    {
        if (movActual >= movimientos.Count) { timer.Stop(); return; }
        AplicarMovimiento();
        ActualizarEtiquetaHanoi();
        pnlHanoi.Invalidate();
    }

    private void AplicarMovimiento()
    {
        var (o, d) = movimientos[movActual++];
        int disco = torres[o][^1];
        torres[o].RemoveAt(torres[o].Count - 1);
        torres[d].Add(disco);
    }

    private void ActualizarEtiquetaHanoi()
    {
        if (ultimoHanoi is null) return;
        lblHanoi.Text = $"Movimiento {movActual}/{movimientos.Count}   Llamadas: {ultimoHanoi.Llamadas}   Profundidad máx.: {ultimoHanoi.ProfMax}";
    }

    private void DibujarHanoi(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = pnlHanoi.ClientSize.Width, h = pnlHanoi.ClientSize.Height;
        int n = (int)numDiscos.Value;
        int baseY = h - 50, ancho = w / 3, altoDisco = Math.Min(28, (h - 140) / Math.Max(n, 1));
        using var pinoBrush = new SolidBrush(Color.FromArgb(120, 85, 60));
        g.FillRectangle(pinoBrush, 30, baseY, w - 60, 12);
        string[] nombres = { "A (origen)", "B (auxiliar)", "C (destino)" };
        for (int t = 0; t < 3; t++)
        {
            int cx = ancho * t + ancho / 2;
            g.FillRectangle(pinoBrush, cx - 5, baseY - altoDisco * n - 40, 10, altoDisco * n + 40);
            TextRenderer.DrawText(g, nombres[t], Font, new Point(cx - 45, baseY + 16), Color.Black);
            for (int i = 0; i < torres[t].Count; i++)
            {
                int disco = torres[t][i];
                int dw = 30 + (ancho - 60) * disco / Math.Max(n, 1);
                var rect = new Rectangle(cx - dw / 2, baseY - (i + 1) * altoDisco, dw, altoDisco - 2);
                using var b = new SolidBrush(ColorDisco(disco, n));
                using var path = Redondeado(rect, 8);
                g.FillPath(b, path);
                TextRenderer.DrawText(g, disco.ToString(), Font, rect, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    private static Color ColorDisco(int disco, int n)
    {
        double f = n <= 1 ? 0 : (disco - 1.0) / (n - 1);
        return Color.FromArgb((int)(40 + 180 * f), (int)(110 + 40 * (1 - f)), (int)(200 - 120 * f));
    }

    private static GraphicsPath Redondeado(Rectangle r, int radio)
    {
        var p = new GraphicsPath();
        int d = radio * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // =====================================================================
    // Pestaña 2: Laberinto
    // =====================================================================
    private TabPage CrearPestanaLaberinto()
    {
        var p = new TabPage("Laberinto (backtracking)");
        var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(6) };
        barra.Controls.AddRange(new Control[] { btnResolverLab, btnLimpiarLab, lblLab });
        p.Controls.Add(pnlLab);
        p.Controls.Add(barra);
        btnResolverLab.Click += (_, _) => ResolverLaberinto();
        btnLimpiarLab.Click += (_, _) => { laberinto.LimpiarResultado(); ultimoResultadoLab = null; lblLab.Text = "Clic en una celda para poner o quitar una pared."; pnlLab.Invalidate(); };
        pnlLab.Paint += DibujarLaberinto;
        pnlLab.MouseClick += ClicLaberinto;
        return p;
    }

    public void ResolverLaberinto()
    {
        bool ok = laberinto.Resolver();
        ultimoResultadoLab = ok;
        lblLab.Text = ok
            ? $"Camino encontrado: {laberinto.Camino.Count} celdas   Llamadas: {laberinto.Llamadas}   Profundidad máx.: {laberinto.ProfMax}   Retrocesos: {laberinto.Retrocesos}"
            : $"No existe camino.   Llamadas: {laberinto.Llamadas}   Profundidad máx.: {laberinto.ProfMax}   Retrocesos: {laberinto.Retrocesos}";
        pnlLab.Invalidate();
    }

    private Rectangle AreaCuadricula(out int celda)
    {
        int w = pnlLab.ClientSize.Width - 40, h = pnlLab.ClientSize.Height - 40;
        celda = Math.Max(8, Math.Min(w / laberinto.Cols, h / laberinto.Filas));
        int ancho = celda * laberinto.Cols, alto = celda * laberinto.Filas;
        return new Rectangle((pnlLab.ClientSize.Width - ancho) / 2, (pnlLab.ClientSize.Height - alto) / 2, ancho, alto);
    }

    private void DibujarLaberinto(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var area = AreaCuadricula(out int c);
        var camino = new HashSet<(int, int)>(laberinto.Camino);
        for (int i = 0; i < laberinto.Filas; i++)
            for (int j = 0; j < laberinto.Cols; j++)
            {
                var r = new Rectangle(area.X + j * c, area.Y + i * c, c, c);
                char ch = laberinto.Mapa[i, j];
                Color color = ch == '#' ? Color.FromArgb(45, 45, 60)
                    : camino.Contains((i, j)) && ultimoResultadoLab == true ? Color.FromArgb(76, 175, 80)
                    : laberinto.Explorados.Contains((i, j)) ? Color.FromArgb(255, 213, 79)
                    : Color.White;
                using (var b = new SolidBrush(color)) g.FillRectangle(b, r);
                g.DrawRectangle(Pens.LightGray, r);
                if (ch is 'S' or 'E')
                    TextRenderer.DrawText(g, ch.ToString(), new Font(Font, FontStyle.Bold), r, Color.Crimson,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        TextRenderer.DrawText(g, "Verde: camino final   Amarillo: explorado y descartado   Gris: pared", Font, new Point(area.X, area.Bottom + 8), Color.DimGray);
    }

    private void ClicLaberinto(object? sender, MouseEventArgs e)
    {
        var area = AreaCuadricula(out int c);
        if (!area.Contains(e.Location)) return;
        int j = (e.X - area.X) / c, i = (e.Y - area.Y) / c;
        char ch = laberinto.Mapa[i, j];
        if (ch is 'S' or 'E') return;
        laberinto.Mapa[i, j] = ch == '#' ? '.' : '#';
        laberinto.LimpiarResultado();
        ultimoResultadoLab = null;
        pnlLab.Invalidate();
    }

    // =====================================================================
    // Pestaña 3: Mediciones
    // =====================================================================
    private TabPage CrearPestanaMediciones()
    {
        var p = new TabPage("Mediciones");
        var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(6) };
        barra.Controls.AddRange(new Control[] { btnMedir, lblMed });
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        Load += (_, _) => split.SplitterDistance = 215;
        split.Panel1.Controls.Add(gridHanoi);
        split.Panel1.Controls.Add(new Label { Text = "Torres de Hanoi (tiempo exponencial, pila lineal)", Dock = DockStyle.Top, Height = 24, Font = new Font(Font, FontStyle.Bold) });
        split.Panel2.Controls.Add(gridProf);
        split.Panel2.Controls.Add(new Label { Text = "Profundidad de llamada (hilo con pila de 1 MB)", Dock = DockStyle.Top, Height = 24, Font = new Font(Font, FontStyle.Bold) });
        p.Controls.Add(split);
        p.Controls.Add(barra);
        btnMedir.Click += async (_, _) => await MedirAsync();
        return p;
    }

    public async Task MedirAsync()
    {
        btnMedir.Enabled = false;
        lblMed.Text = "Midiendo...";
        var (hanoi, prof) = await Task.Run(() =>
        {
            Medidor.MedirHanoi(10);
            var h = DiscosMedicion.Select(Medidor.MedirHanoi).ToList();
            var p = ProfundidadesMedicion.Select(x => Medidor.MedirProfundidad(x)).ToList();
            return (h, p);
        });
        MostrarMediciones(hanoi, prof);
        lblMed.Text = "Listo. Los tiempos dependen del equipo; movimientos, llamadas y profundidad son exactos.";
        btnMedir.Enabled = true;
    }

    private void MostrarMediciones(List<Medidor.FilaHanoi> hanoi, List<Medidor.FilaProf> prof)
    {
        gridHanoi.DataSource = hanoi.Select(f => new
        {
            Discos = f.N, Movimientos = f.Movs.ToString("N0"), Llamadas = f.Llamadas.ToString("N0"),
            ProfundidadMax = f.ProfMax, Segundos = f.Segundos.ToString("F6")
        }).ToList();
        gridProf.DataSource = prof.Select(f => new
        {
            Profundidad = f.Profundidad.ToString("N0"), Segundos = f.Segundos.ToString("F6"), f.Resultado
        }).ToList();
    }

    // =====================================================================
    // Capturas para el reporte
    // =====================================================================
    public static void GenerarCapturas(string carpeta)
    {
        Directory.CreateDirectory(carpeta);
        using var f = new FormPrincipal();
        f.Show();
        f.ResolverHanoiInstantaneo(5);
        // estado intermedio más ilustrativo: reiniciar y avanzar a la mitad
        f.numDiscos.Value = 5; f.ResolverHanoi(); f.timer.Stop();
        while (f.movActual < 15) f.AplicarMovimiento();
        f.ActualizarEtiquetaHanoi();
        Guardar(f, 0, Path.Combine(carpeta, "01_hanoi.png"));
        f.ResolverLaberinto();
        Guardar(f, 1, Path.Combine(carpeta, "02_laberinto.png"));
        f.MedirAsync().GetAwaiter().GetResult();
        Guardar(f, 2, Path.Combine(carpeta, "03_mediciones.png"));
        f.Close();
    }

    private static void Guardar(FormPrincipal f, int pestaña, string archivo)
    {
        f.tabs.SelectedIndex = pestaña;
        f.Refresh();
        Application.DoEvents();
        using var bmp = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
        bmp.Save(archivo);
    }
}

/// <summary>Panel con doble búfer para animaciones sin parpadeo.</summary>
public class PanelDobleBufer : Panel
{
    public PanelDobleBufer()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }
}
