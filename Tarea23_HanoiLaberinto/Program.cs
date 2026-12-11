using System.Globalization;
using System.Text;

namespace Tarea23_HanoiLaberinto;

internal static class Program
{
    /// <summary>
    /// Argumentos opcionales (para generar el reporte):
    ///   --medir archivo.txt    ejecuta las mediciones de la sección 4 y las escribe en el archivo.
    ///   --captura carpeta      guarda capturas PNG de las tres pestañas.
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Length >= 2 && args[0] == "--medir") { EscribirMediciones(args[1]); return; }
        if (args.Length >= 2 && args[0] == "--captura") { FormPrincipal.GenerarCapturas(args[1]); return; }
        Application.Run(new FormPrincipal());
    }

    private static void EscribirMediciones(string archivo)
    {
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        Medidor.MedirHanoi(10); // calentamiento del JIT
        sb.AppendLine("HANOI;n;movimientos;llamadas;profMax;segundos");
        foreach (int n in FormPrincipal.DiscosMedicion)
        {
            var f = Medidor.MedirHanoi(n);
            sb.AppendLine(string.Format(ci, "HANOI;{0};{1};{2};{3};{4:F6}", f.N, f.Movs, f.Llamadas, f.ProfMax, f.Segundos));
        }
        var lab = new LaberintoSolver(LaberintoSolver.MapaInicial);
        lab.Resolver();
        sb.AppendLine($"LABERINTO;camino={lab.Camino.Count};llamadas={lab.Llamadas};prof={lab.ProfMax};retrocesos={lab.Retrocesos}");
        sb.AppendLine("PROF;profundidad;segundos;resultado");
        foreach (int p in FormPrincipal.ProfundidadesMedicion)
        {
            var f = Medidor.MedirProfundidad(p);
            sb.AppendLine(string.Format(ci, "PROF;{0};{1:F6};{2}", f.Profundidad, f.Segundos, f.Resultado));
        }
#if DEBUG
        sb.AppendLine("CONFIG;Debug");
#else
        sb.AppendLine("CONFIG;Release");
#endif
        File.WriteAllText(archivo, sb.ToString());
    }
}
