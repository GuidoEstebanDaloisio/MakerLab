using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MakerLab.Core.Clases;

/// <summary>
/// Lee las clases disponibles y permite agregar clases nuevas.
///
/// Una clase es una carpeta con un archivo <c>clase.json</c> y una subcarpeta
/// <c>practicas</c>, que tiene una carpeta por práctica con su <c>practica.json</c>
/// (y, opcionalmente, imágenes). Toda práctica pertenece a una clase, y una
/// clase tiene al menos una práctica. Las clases se comparten como .zip.
///
/// Además, cada robot tiene un proyecto libre (todos los bloques, sin meta),
/// que viene con MakerLab y no pertenece a ninguna clase:
/// <c>robots/&lt;robot&gt;/proyecto-libre.json</c>.
/// </summary>
public sealed partial class RepositorioClases
{
    public const string FormatoClase = "makerlab-clase";
    public const string FormatoPractica = "makerlab-practica";
    /// <summary>Formato de las versiones anteriores, en las que cada práctica se llamaba "lección".</summary>
    public const string FormatoLeccionAnterior = "makerlab-leccion";
    public const string ArchivoClase = "clase.json";
    public const string ArchivoPractica = "practica.json";
    public const string ArchivoLeccionAnterior = "leccion.json";
    public const string CarpetaPracticas = "practicas";
    public const string ArchivoProyectoLibre = "proyecto-libre.json";
    public const string RobotPorDefecto = "dave";

    private readonly string _carpetaIncluidas;
    private readonly string _carpetaUsuario;
    private readonly string _urlIncluidas;
    private readonly string _urlUsuario;
    private readonly string? _carpetaRobots;
    private readonly string _urlRobots;

    /// <param name="carpetaIncluidas">Clases que vienen con MakerLab.</param>
    /// <param name="carpetaUsuario">Clases agregadas por docentes.</param>
    /// <param name="urlIncluidas">Dirección desde la que la interfaz accede a las clases incluidas.</param>
    /// <param name="urlUsuario">Dirección desde la que la interfaz accede a las clases agregadas.</param>
    /// <param name="carpetaRobots">Carpeta con una subcarpeta por robot (proyecto libre de cada uno).</param>
    /// <param name="urlRobots">Dirección desde la que la interfaz accede a la carpeta de robots.</param>
    public RepositorioClases(string carpetaIncluidas, string carpetaUsuario, string urlIncluidas, string urlUsuario,
        string? carpetaRobots = null, string urlRobots = "")
    {
        _carpetaIncluidas = carpetaIncluidas;
        _carpetaUsuario = carpetaUsuario;
        _urlIncluidas = urlIncluidas.TrimEnd('/') + "/";
        _urlUsuario = urlUsuario.TrimEnd('/') + "/";
        _carpetaRobots = carpetaRobots;
        _urlRobots = urlRobots.TrimEnd('/') + "/";
    }

    public string CarpetaUsuario => _carpetaUsuario;

    /// <summary>Problemas encontrados en la última lectura (clases o prácticas que no se pudieron cargar).</summary>
    public List<string> Advertencias { get; } = new();

    /// <summary>
    /// Devuelve las clases válidas: primero las incluidas y luego las agregadas, ordenadas por
    /// el campo "orden" y por título. Cada clase trae sus prácticas en el campo "practicas",
    /// en el orden que indica su clase.json. Las clases sin ninguna práctica válida se omiten.
    /// </summary>
    public List<JsonObject> Listar()
    {
        Advertencias.Clear();
        var clases = new List<JsonObject>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        LeerCarpeta(_carpetaIncluidas, _urlIncluidas, "incluida", clases, ids);
        LeerCarpeta(_carpetaUsuario, _urlUsuario, "agregada", clases, ids);
        return clases
            .OrderBy(c => (string?)c["origen"] == "incluida" ? 0 : 1)
            .ThenBy(c => c["orden"]?.GetValue<double>() ?? 999)
            .ThenBy(c => (string?)c["titulo"])
            .ToList();
    }

    /// <summary>Devuelve el proyecto libre de cada robot (una práctica con todos los bloques).</summary>
    public List<JsonObject> ListarProyectosLibres()
    {
        var libres = new List<JsonObject>();
        if (_carpetaRobots is null || !Directory.Exists(_carpetaRobots)) return libres;
        foreach (var dir in Directory.GetDirectories(_carpetaRobots).OrderBy(d => d, StringComparer.Ordinal))
        {
            var robot = Path.GetFileName(dir);
            var archivo = Path.Combine(dir, ArchivoProyectoLibre);
            if (!IdValido().IsMatch(robot) || !File.Exists(archivo)) continue;
            try
            {
                var libre = ValidarPractica(File.ReadAllText(archivo));
                libre["robot"] = robot;
                libre["urlBase"] = _urlRobots + robot + "/";
                libres.Add(libre);
            }
            catch (Exception ex) when (ex is ClaseInvalidaException or IOException)
            {
                Advertencias.Add($"No se pudo cargar {archivo}: {ex.Message}");
            }
        }
        return libres;
    }

    private void LeerCarpeta(string carpeta, string urlBase, string origen, List<JsonObject> destino, HashSet<string> ids)
    {
        if (!Directory.Exists(carpeta)) return;
        foreach (var dir in Directory.GetDirectories(carpeta).OrderBy(d => d, StringComparer.Ordinal))
        {
            if (!File.Exists(Path.Combine(dir, ArchivoClase))) continue;
            try
            {
                var clase = CargarClase(dir, urlBase + Uri.EscapeDataString(Path.GetFileName(dir)) + "/");
                var id = (string)clase["id"]!;
                if (!ids.Add(id))
                {
                    Advertencias.Add($"La clase \"{id}\" está repetida y se omitió ({dir}).");
                    continue;
                }
                clase["origen"] = origen;
                destino.Add(clase);
            }
            catch (Exception ex) when (ex is ClaseInvalidaException or IOException)
            {
                Advertencias.Add($"No se pudo cargar la clase de {dir}: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Lee una carpeta de clase con sus prácticas. Las prácticas que faltan o están mal
    /// escritas se omiten y se informan; si no queda ninguna, la clase no es válida.
    /// </summary>
    private JsonObject CargarClase(string dir, string urlBase)
    {
        var clase = ValidarClase(File.ReadAllText(Path.Combine(dir, ArchivoClase)));
        var practicas = new JsonArray();
        foreach (var nodo in (JsonArray)clase["practicas"]!)
        {
            var idPractica = (string)nodo!;
            var carpetaPractica = Path.Combine(dir, CarpetaPracticas, idPractica);
            var archivo = Path.Combine(carpetaPractica, ArchivoPractica);
            if (!File.Exists(archivo)) archivo = Path.Combine(carpetaPractica, ArchivoLeccionAnterior);
            try
            {
                if (!File.Exists(archivo)) throw new ClaseInvalidaException("no se encontró el archivo " + ArchivoPractica + ".");
                var practica = ValidarPractica(File.ReadAllText(archivo));
                if (!string.Equals((string?)practica["id"], idPractica, StringComparison.OrdinalIgnoreCase))
                    throw new ClaseInvalidaException($"su id es \"{practica["id"]}\" pero la clase la nombra \"{idPractica}\".");
                practica["urlBase"] = urlBase + CarpetaPracticas + "/" + Uri.EscapeDataString(idPractica) + "/";
                practicas.Add(practica);
            }
            catch (Exception ex) when (ex is ClaseInvalidaException or IOException)
            {
                Advertencias.Add($"Se omitió la práctica \"{idPractica}\" de la clase \"{clase["id"]}\": {ex.Message}");
            }
        }
        if (practicas.Count == 0)
            throw new ClaseInvalidaException("la clase no tiene ninguna práctica válida.");
        clase["practicas"] = practicas;
        clase["urlBase"] = urlBase;
        return clase;
    }

    /// <summary>Comprueba que el texto sea un clase.json bien formado.</summary>
    public static JsonObject ValidarClase(string json)
    {
        var obj = LeerObjeto(json);
        if ((string?)obj["formato"] != FormatoClase) throw new ClaseInvalidaException($"El campo \"formato\" debe ser \"{FormatoClase}\".");
        ValidarId(obj, "id");
        ValidarTitulo(obj);
        if (obj["practicas"] is not JsonArray practicas || practicas.Count == 0)
            throw new ClaseInvalidaException("El campo \"practicas\" debe ser una lista con al menos una práctica.");
        if (practicas.Any(p => p?.GetValueKind() != JsonValueKind.String || !IdValido().IsMatch((string)p!)))
            throw new ClaseInvalidaException("Cada elemento de \"practicas\" debe ser el id de una práctica (minúsculas, números, guiones y guiones bajos).");
        if (practicas.Select(p => (string)p!).Distinct(StringComparer.OrdinalIgnoreCase).Count() != practicas.Count)
            throw new ClaseInvalidaException("La lista \"practicas\" tiene una práctica repetida.");
        if (obj["robot"] is null) obj["robot"] = RobotPorDefecto;
        else ValidarId(obj, "robot");
        if (obj["orden"] is not null && obj["orden"]!.GetValueKind() != JsonValueKind.Number)
            throw new ClaseInvalidaException("El campo \"orden\" debe ser un número.");
        return obj;
    }

    /// <summary>Comprueba que el texto sea una práctica bien formada (acepta el formato anterior "makerlab-leccion").</summary>
    public static JsonObject ValidarPractica(string json)
    {
        var obj = LeerObjeto(json);
        var formato = (string?)obj["formato"];
        if (formato != FormatoPractica && formato != FormatoLeccionAnterior)
            throw new ClaseInvalidaException($"El campo \"formato\" debe ser \"{FormatoPractica}\".");
        ValidarId(obj, "id");
        ValidarTitulo(obj);
        if (obj["bloques"] is not JsonArray bloques || bloques.Count == 0 || bloques.Any(b => b?.GetValueKind() != JsonValueKind.String))
            throw new ClaseInvalidaException("El campo \"bloques\" debe ser una lista con al menos un tipo de bloque.");
        if (obj["escenario"] is not null and not JsonObject)
            throw new ClaseInvalidaException("El campo \"escenario\" debe ser un objeto.");
        return obj;
    }

    private static JsonObject LeerObjeto(string json)
    {
        JsonNode? nodo;
        try { nodo = JsonNode.Parse(json); }
        catch (JsonException ex) { throw new ClaseInvalidaException("El archivo no es un JSON válido: " + ex.Message); }
        return nodo as JsonObject ?? throw new ClaseInvalidaException("El archivo no contiene un objeto JSON.");
    }

    private static void ValidarId(JsonObject obj, string campo)
    {
        var valor = obj[campo]?.GetValueKind() == JsonValueKind.String ? (string?)obj[campo] : null;
        if (string.IsNullOrWhiteSpace(valor) || !IdValido().IsMatch(valor))
            throw new ClaseInvalidaException($"El campo \"{campo}\" es obligatorio y solo puede tener letras minúsculas, números, guiones y guiones bajos.");
    }

    private static void ValidarTitulo(JsonObject obj)
    {
        if (obj["titulo"]?.GetValueKind() != JsonValueKind.String || string.IsNullOrWhiteSpace((string?)obj["titulo"]))
            throw new ClaseInvalidaException("El campo \"titulo\" es obligatorio.");
    }

    /// <summary>
    /// Agrega una clase desde un archivo .zip y devuelve su id. El .zip debe contener
    /// un <c>clase.json</c> (en la raíz o dentro de una única carpeta) con su carpeta
    /// <c>practicas</c>. Por compatibilidad, un .zip con una sola práctica de las versiones
    /// anteriores (leccion.json o practica.json, sin clase.json) se agrega como una clase
    /// nueva que contiene solo esa práctica.
    /// </summary>
    public string ImportarZip(string rutaZip, bool reemplazar = false)
    {
        using var zip = ZipFile.OpenRead(rutaZip);
        var entradaClase = MasCercanaALaRaiz(zip, ArchivoClase);
        return entradaClase is not null
            ? ImportarClase(zip, entradaClase, reemplazar)
            : ImportarPracticaSuelta(zip, reemplazar);
    }

    private string ImportarClase(ZipArchive zip, ZipArchiveEntry entradaClase, bool reemplazar)
    {
        string json;
        using (var lector = new StreamReader(entradaClase.Open())) json = lector.ReadToEnd();
        var id = (string)ValidarClase(json)["id"]!;
        var destino = PrepararDestino(id, reemplazar);
        try
        {
            Extraer(zip, Prefijo(entradaClase), destino, renombrar: null);
            CargarClase(destino, "");   // comprueba que tenga al menos una práctica válida
        }
        catch
        {
            if (Directory.Exists(destino)) Directory.Delete(destino, recursive: true);
            throw;
        }
        return id;
    }

    private string ImportarPracticaSuelta(ZipArchive zip, bool reemplazar)
    {
        var entrada = MasCercanaALaRaiz(zip, ArchivoPractica) ?? MasCercanaALaRaiz(zip, ArchivoLeccionAnterior)
            ?? throw new ClaseInvalidaException($"El .zip no contiene una clase de MakerLab (falta el archivo {ArchivoClase}).");
        string json;
        using (var lector = new StreamReader(entrada.Open())) json = lector.ReadToEnd();
        var practica = ValidarPractica(json);
        var id = (string)practica["id"]!;
        var destino = PrepararDestino(id, reemplazar);
        try
        {
            Extraer(zip, Prefijo(entrada), Path.Combine(destino, CarpetaPracticas, id), renombrar: (entrada.Name, ArchivoPractica));
            EscribirClaseDeUnaPractica(destino, practica);
        }
        catch
        {
            if (Directory.Exists(destino)) Directory.Delete(destino, recursive: true);
            throw;
        }
        return id;
    }

    /// <summary>
    /// Convierte las lecciones sueltas de versiones anteriores (una carpeta con leccion.json
    /// por lección) en clases de una práctica. No borra la carpeta anterior.
    /// Devuelve cuántas clases se crearon.
    /// </summary>
    public int MigrarLeccionesSueltas(string carpetaAnterior)
    {
        if (!Directory.Exists(carpetaAnterior)) return 0;
        var creadas = 0;
        foreach (var dir in Directory.GetDirectories(carpetaAnterior))
        {
            var archivo = Path.Combine(dir, ArchivoLeccionAnterior);
            if (!File.Exists(archivo)) continue;
            try
            {
                var practica = ValidarPractica(File.ReadAllText(archivo));
                var id = (string)practica["id"]!;
                var destino = Path.GetFullPath(Path.Combine(_carpetaUsuario, id));
                if (Directory.Exists(destino) || EsIdIncluido(id)) continue;   // ya migrada o choca con una incluida
                CopiarCarpeta(dir, Path.Combine(destino, CarpetaPracticas, id));
                File.Move(Path.Combine(destino, CarpetaPracticas, id, ArchivoLeccionAnterior),
                          Path.Combine(destino, CarpetaPracticas, id, ArchivoPractica));
                EscribirClaseDeUnaPractica(destino, practica);
                creadas++;
            }
            catch (Exception ex) when (ex is ClaseInvalidaException or IOException or UnauthorizedAccessException)
            {
                Advertencias.Add($"No se pudo convertir la lección de {dir}: {ex.Message}");
            }
        }
        return creadas;
    }

    private static void EscribirClaseDeUnaPractica(string destino, JsonObject practica)
    {
        var clase = new JsonObject
        {
            ["formato"] = FormatoClase,
            ["version"] = 1,
            ["id"] = (string)practica["id"]!,
            ["titulo"] = (string)practica["titulo"]!,
            ["autor"] = practica["autor"]?.DeepClone(),
            ["robot"] = RobotPorDefecto,
            ["practicas"] = new JsonArray((string)practica["id"]!),
        };
        if (clase["autor"] is null) clase.Remove("autor");
        File.WriteAllText(Path.Combine(destino, ArchivoClase), clase.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private bool EsIdIncluido(string id) =>
        Directory.Exists(_carpetaIncluidas) && Directory.GetDirectories(_carpetaIncluidas).Any(dir =>
        {
            var archivo = Path.Combine(dir, ArchivoClase);
            if (!File.Exists(archivo)) return false;
            try { return string.Equals((string?)ValidarClase(File.ReadAllText(archivo))["id"], id, StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        });

    private string PrepararDestino(string id, bool reemplazar)
    {
        if (EsIdIncluido(id))
            throw new ClaseInvalidaException($"Ya existe una clase incluida con el id \"{id}\". Cambiá el id de la clase que querés agregar.");
        var destino = Path.GetFullPath(Path.Combine(_carpetaUsuario, id));
        if (Directory.Exists(destino))
        {
            if (!reemplazar) throw new ClaseInvalidaException($"Ya hay una clase agregada con el id \"{id}\".");
            Directory.Delete(destino, recursive: true);
        }
        Directory.CreateDirectory(destino);
        return destino;
    }

    private static ZipArchiveEntry? MasCercanaALaRaiz(ZipArchive zip, string nombre) =>
        zip.Entries
            .Where(e => e.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.FullName.Count(c => c == '/'))
            .FirstOrDefault();

    private static string Prefijo(ZipArchiveEntry entrada) => entrada.FullName[..^entrada.Name.Length];

    /// <summary>
    /// Extrae la carpeta del .zip que empieza con <paramref name="prefijo"/> y controla que
    /// ningún archivo quede fuera del destino (protección contra "zip slip").
    /// </summary>
    private static void Extraer(ZipArchive zip, string prefijo, string destino, (string desde, string hacia)? renombrar)
    {
        destino = Path.GetFullPath(destino);
        Directory.CreateDirectory(destino);
        foreach (var entrada in zip.Entries)
        {
            if (!entrada.FullName.StartsWith(prefijo, StringComparison.Ordinal) || string.IsNullOrEmpty(entrada.Name)) continue;
            var relativa = entrada.FullName[prefijo.Length..];
            if (renombrar is { } r && relativa.Equals(r.desde, StringComparison.OrdinalIgnoreCase)) relativa = r.hacia;
            var ruta = Path.GetFullPath(Path.Combine(destino, relativa));
            if (!ruta.StartsWith(destino + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new ClaseInvalidaException("El .zip contiene rutas no permitidas.");
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            entrada.ExtractToFile(ruta, overwrite: true);
        }
    }

    private static void CopiarCarpeta(string origen, string destino)
    {
        Directory.CreateDirectory(destino);
        foreach (var archivo in Directory.GetFiles(origen))
            File.Copy(archivo, Path.Combine(destino, Path.GetFileName(archivo)), overwrite: true);
        foreach (var sub in Directory.GetDirectories(origen))
            CopiarCarpeta(sub, Path.Combine(destino, Path.GetFileName(sub)));
    }

    [GeneratedRegex("^[a-z0-9_-]{1,64}$")]
    private static partial Regex IdValido();
}

public sealed class ClaseInvalidaException(string mensaje) : Exception(mensaje);
