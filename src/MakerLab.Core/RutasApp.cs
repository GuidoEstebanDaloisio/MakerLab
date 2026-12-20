namespace MakerLab.Core;

/// <summary>
/// Ubicaciones de las carpetas que usa MakerLab.
/// Las lecciones incluidas viajan con el programa; las importadas por los
/// docentes se guardan en Documentos\MakerLab\Lecciones para que sobrevivan
/// a una reinstalación y se puedan copiar fácilmente a un pendrive.
///
/// Modo portátil: si junto al programa hay una carpeta llamada "Datos",
/// todo lo que MakerLab escribe (borradores, datos del navegador, lecciones
/// importadas y archivos temporales de compilación) va dentro de esa carpeta.
/// Sirve para usar MakerLab desde un pendrive o desde otro disco cuando el
/// disco C: no tiene lugar.
/// </summary>
public sealed class RutasApp
{
    public required string CarpetaPrograma { get; init; }
    public required string CarpetaWeb { get; init; }
    public required string CarpetaLeccionesIncluidas { get; init; }
    public required string CarpetaLeccionesUsuario { get; init; }
    public required string CarpetaArduinoCli { get; init; }
    public required string CarpetaTemporal { get; init; }
    /// <summary>Borradores automáticos de cada lección (en la carpeta local del usuario).</summary>
    public required string CarpetaBorradores { get; init; }
    /// <summary>Datos internos de WebView2 (caché, almacenamiento de la página).</summary>
    public required string CarpetaNavegador { get; init; }
    /// <summary>Verdadero si se usa la carpeta "Datos" junto al programa.</summary>
    public bool Portatil { get; init; }

    public string EjecutableArduinoCli =>
        Path.Combine(CarpetaArduinoCli, OperatingSystem.IsWindows() ? "arduino-cli.exe" : "arduino-cli");

    public static RutasApp PorDefecto(string? carpetaPrograma = null)
    {
        var programa = carpetaPrograma ?? AppContext.BaseDirectory;
        var web = Path.Combine(programa, "wwwroot");
        var portatil = Path.Combine(programa, "Datos");
        if (Directory.Exists(portatil))
        {
            return new RutasApp
            {
                CarpetaPrograma = programa,
                CarpetaWeb = web,
                CarpetaLeccionesIncluidas = Path.Combine(web, "lecciones"),
                CarpetaLeccionesUsuario = Path.Combine(portatil, "Lecciones"),
                CarpetaArduinoCli = Path.Combine(programa, "tools", "arduino-cli"),
                CarpetaTemporal = Path.Combine(portatil, "Temp"),
                CarpetaBorradores = Path.Combine(portatil, "Borradores"),
                CarpetaNavegador = Path.Combine(portatil, "WebView2"),
                Portatil = true,
            };
        }

        var documentos = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var datosLocales = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new RutasApp
        {
            CarpetaPrograma = programa,
            CarpetaWeb = web,
            CarpetaLeccionesIncluidas = Path.Combine(web, "lecciones"),
            CarpetaLeccionesUsuario = Path.Combine(documentos, "MakerLab", "Lecciones"),
            CarpetaArduinoCli = Path.Combine(programa, "tools", "arduino-cli"),
            CarpetaTemporal = Path.Combine(Path.GetTempPath(), "MakerLab"),
            CarpetaBorradores = Path.Combine(datosLocales, "MakerLab", "Borradores"),
            CarpetaNavegador = Path.Combine(datosLocales, "MakerLab", "WebView2"),
        };
    }
}
