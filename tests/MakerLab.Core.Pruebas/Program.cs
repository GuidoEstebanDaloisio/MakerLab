using MakerLab.Core;
using System.IO.Compression;
using System.Text.Json.Nodes;
using MakerLab.Core.Arduino;
using MakerLab.Core.Clases;
using MakerLab.Core.Proyectos;
using MakerLab.Core.Puente;

// Pruebas del núcleo de MakerLab. Cada prueba corresponde a un caso de prueba
// documentado en el informe (capítulo 5). Se ejecutan con:
//   dotnet run --project tests/MakerLab.Core.Pruebas

var pruebas = new List<(string id, string nombre, Action prueba)>();
void Prueba(string id, string nombre, Action a) => pruebas.Add((id, nombre, a));
void Afirmar(bool condicion, string mensaje) { if (!condicion) throw new Exception(mensaje); }
void Falla<T>(Action a, string contiene) where T : Exception
{
    try { a(); }
    catch (T ex) { Afirmar(ex.Message.Contains(contiene, StringComparison.OrdinalIgnoreCase), $"Mensaje inesperado: {ex.Message}"); return; }
    throw new Exception($"Se esperaba {typeof(T).Name}");
}
string Temporal() { var d = Path.Combine(Path.GetTempPath(), "makerlab-pruebas", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
string PracticaJson(string id, string formato = "makerlab-practica") =>
    new JsonObject { ["formato"] = formato, ["version"] = 1, ["id"] = id, ["titulo"] = "Prueba " + id,
                     ["bloques"] = new JsonArray("dave_paso"), ["escenario"] = new JsonObject() }.ToJsonString();
string ClaseJson(string id, params string[] practicas) =>
    new JsonObject { ["formato"] = "makerlab-clase", ["version"] = 1, ["id"] = id, ["titulo"] = "Clase " + id,
                     ["practicas"] = new JsonArray(practicas.Select(p => (JsonNode)JsonValue.Create(p)!).ToArray()) }.ToJsonString();
// Crea una carpeta de clase con sus prácticas (para simular la carpeta del docente).
void CrearClase(string carpeta, string id, params string[] practicas)
{
    var dir = Path.Combine(carpeta, id);
    Directory.CreateDirectory(dir);
    File.WriteAllText(Path.Combine(dir, "clase.json"), ClaseJson(id, practicas));
    foreach (var p in practicas)
    {
        Directory.CreateDirectory(Path.Combine(dir, "practicas", p));
        File.WriteAllText(Path.Combine(dir, "practicas", p, "practica.json"), PracticaJson(p));
    }
}

var incluidas = Path.Combine(AppContext.BaseDirectory, "clases");
var robots = Path.Combine(AppContext.BaseDirectory, "robots");
RepositorioClases Repo(string usuario) => new(incluidas, usuario, "https://app.makerlab/clases", "https://clases.makerlab", robots, "https://app.makerlab/robots");

Prueba("CP-01", "La clase incluida y sus 10 prácticas son válidas, en orden, y DAVE tiene su proyecto libre", () =>
{
    var repo = Repo(Temporal());
    var clases = repo.Listar();
    var libres = repo.ListarProyectosLibres();
    Afirmar(repo.Advertencias.Count == 0, string.Join("; ", repo.Advertencias));
    Afirmar(clases.Count == 1 && (string?)clases[0]["id"] == "introduccion-dave", "Se esperaba solo la clase incluida");
    var practicas = clases[0]["practicas"]!.AsArray();
    Afirmar(practicas.Count == 10, $"Se esperaban 10 prácticas y hay {practicas.Count}");
    Afirmar((string?)practicas[0]!["id"] == "01-movimiento" && (string?)practicas[9]!["id"] == "09-seguidor-linea", "Orden incorrecto");
    Afirmar((string?)practicas[0]!["urlBase"] == "https://app.makerlab/clases/introduccion-dave/practicas/01-movimiento/", "urlBase incorrecta");
    Afirmar((string?)clases[0]["robot"] == "dave" && (string?)clases[0]["origen"] == "incluida", "Robot u origen incorrecto");
    Afirmar(libres.Count == 1 && (string?)libres[0]["robot"] == "dave", "Falta el proyecto libre de DAVE");
});

Prueba("CP-02", "Una clase copiada en la carpeta del docente aparece en la lista", () =>
{
    var usuario = Temporal();
    CrearClase(usuario, "mi-clase", "laberinto", "carrera");
    var mia = Repo(usuario).Listar().Single(c => (string?)c["id"] == "mi-clase");
    Afirmar((string?)mia["origen"] == "agregada", "Origen incorrecto");
    Afirmar(mia["practicas"]!.AsArray().Count == 2, "Deberían cargarse sus dos prácticas");
    Afirmar((string?)mia["robot"] == "dave", "Sin robot indicado, la clase es para DAVE");
});

Prueba("CP-03", "Una práctica mal escrita se omite sin detener el programa, y una clase sin prácticas válidas no aparece", () =>
{
    var usuario = Temporal();
    CrearClase(usuario, "con-una-rota", "buena", "rota");
    File.WriteAllText(Path.Combine(usuario, "con-una-rota", "practicas", "rota", "practica.json"), "{ esto no es json");
    CrearClase(usuario, "vacia", "unica");
    File.Delete(Path.Combine(usuario, "vacia", "practicas", "unica", "practica.json"));
    var repo = Repo(usuario);
    var clases = repo.Listar();
    Afirmar(clases.Count == 2, "Deberían quedar la incluida y la que tiene una práctica buena");
    Afirmar(clases.Single(c => (string?)c["id"] == "con-una-rota")["practicas"]!.AsArray().Count == 1, "La práctica rota no debería cargarse");
    Afirmar(repo.Advertencias.Count == 3, "Deberían informarse las dos prácticas y la clase vacía: " + string.Join("; ", repo.Advertencias));
});

Prueba("CP-04", "La validación rechaza clases y prácticas incompletas", () =>
{
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarPractica("""{"formato":"makerlab-practica","titulo":"x","bloques":["a"]}"""), "id");
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarPractica("""{"formato":"makerlab-practica","id":"x","bloques":["a"]}"""), "titulo");
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarPractica("""{"formato":"makerlab-practica","id":"x","titulo":"x","bloques":[]}"""), "bloques");
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarPractica("""{"formato":"otro","id":"x","titulo":"x","bloques":["a"]}"""), "formato");
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarPractica("""{"formato":"makerlab-practica","id":"../x","titulo":"x","bloques":["a"]}"""), "id");
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarClase("""{"formato":"makerlab-clase","id":"c","titulo":"C","practicas":[]}"""), "al menos una");
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarClase("""{"formato":"makerlab-clase","id":"c","titulo":"C","practicas":["a","a"]}"""), "repetida");
    Falla<ClaseInvalidaException>(() => RepositorioClases.ValidarClase("""{"formato":"makerlab-clase","titulo":"C","practicas":["a"]}"""), "id");
    Afirmar(RepositorioClases.ValidarPractica(PracticaJson("vieja", "makerlab-leccion"))["id"]!.ToString() == "vieja", "Debe aceptar el formato anterior");
});

Prueba("CP-05", "Agregar una clase desde un .zip (con carpeta interna e imágenes)", () =>
{
    var usuario = Temporal();
    var zip = Path.Combine(Temporal(), "clase.zip");
    using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
    {
        using (var w = new StreamWriter(z.CreateEntry("mi-carpeta/clase.json").Open())) w.Write(ClaseJson("laberintos", "laberinto-1", "laberinto-2"));
        using (var w = new StreamWriter(z.CreateEntry("mi-carpeta/practicas/laberinto-1/practica.json").Open())) w.Write(PracticaJson("laberinto-1"));
        using (var w = new StreamWriter(z.CreateEntry("mi-carpeta/practicas/laberinto-1/img/mapa.txt").Open())) w.Write("imagen");
        using (var w = new StreamWriter(z.CreateEntry("mi-carpeta/practicas/laberinto-2/practica.json").Open())) w.Write(PracticaJson("laberinto-2"));
    }
    var repo = Repo(usuario);
    var id = repo.ImportarZip(zip);
    Afirmar(id == "laberintos", "Id incorrecto");
    Afirmar(File.Exists(Path.Combine(usuario, "laberintos", "clase.json")), "No se extrajo clase.json");
    Afirmar(File.Exists(Path.Combine(usuario, "laberintos", "practicas", "laberinto-1", "img", "mapa.txt")), "No se extrajeron los recursos");
    var clase = repo.Listar().Single(c => (string?)c["id"] == "laberintos");
    Afirmar(clase["practicas"]!.AsArray().Count == 2, "La clase agregada debería tener sus dos prácticas");
});

Prueba("CP-06", "Un .zip malicioso no puede escribir fuera de la carpeta de clases", () =>
{
    var usuario = Temporal();
    var zip = Path.Combine(Temporal(), "malo.zip");
    using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
    {
        using (var w = new StreamWriter(z.CreateEntry("clase.json").Open())) w.Write(ClaseJson("mala", "p"));
        using (var w = new StreamWriter(z.CreateEntry("practicas/p/practica.json").Open())) w.Write(PracticaJson("p"));
        using (var w = new StreamWriter(z.CreateEntry("../../afuera.txt").Open())) w.Write("x");
    }
    Falla<ClaseInvalidaException>(() => Repo(usuario).ImportarZip(zip), "rutas no permitidas");
    Afirmar(!File.Exists(Path.Combine(usuario, "..", "afuera.txt")), "Se escribió fuera del destino");
    Afirmar(!Directory.Exists(Path.Combine(usuario, "mala")), "No debería quedar la clase a medio agregar");
});

Prueba("CP-07", "No se puede agregar una clase con el id de una incluida ni una clase sin prácticas", () =>
{
    var zip = Path.Combine(Temporal(), "dup.zip");
    using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
    using (var w = new StreamWriter(z.CreateEntry("clase.json").Open())) w.Write(ClaseJson("introduccion-dave", "x"));
    Falla<ClaseInvalidaException>(() => Repo(Temporal()).ImportarZip(zip), "ya existe");

    var usuario = Temporal();
    var vacia = Path.Combine(Temporal(), "vacia.zip");
    using (var z = ZipFile.Open(vacia, ZipArchiveMode.Create))
    using (var w = new StreamWriter(z.CreateEntry("clase.json").Open())) w.Write(ClaseJson("sin-practicas", "falta"));
    Falla<ClaseInvalidaException>(() => Repo(usuario).ImportarZip(vacia), "ninguna práctica");
    Afirmar(!Directory.Exists(Path.Combine(usuario, "sin-practicas")), "No debería quedar la clase vacía");
});

Prueba("CP-08", "Guardar y abrir un programa guardado conserva el contenido", () =>
{
    var ruta = Path.Combine(Temporal(), "mi-programa.makerlab");
    var contenido = """{"formato":"makerlab-proyecto","version":2,"clase":"introduccion-dave","practica":"01-movimiento","bloques":{"blocks":{"blocks":[]}}}""";
    AlmacenProyectos.Guardar(ruta, contenido);
    Afirmar(AlmacenProyectos.Abrir(ruta) == contenido, "El contenido cambió");
    File.WriteAllText(ruta, "basura");
    Falla<ProyectoInvalidoException>(() => AlmacenProyectos.Abrir(ruta), "dañado");
});

Prueba("CP-09", "Se interpretan los puertos de arduino-cli 1.x y 0.x", () =>
{
    var v1 = """{"detected_ports":[{"port":{"address":"COM4","protocol":"serial"}},{"port":{"address":"COM3","protocol":"serial"},"matching_boards":[{"name":"Arduino Uno","fqbn":"arduino:avr:uno"}]},{"port":{"address":"192.168.0.2","protocol":"network"}}]}""";
    var p = CargadorArduino.ParsearPuertos(v1);
    Afirmar(p.Count == 2, "Debería ignorar los puertos de red");
    Afirmar(p[0].Puerto == "COM3" && p[0].Placa == "Arduino Uno", "La placa reconocida debe ir primero");
    var v0 = """[{"port":{"address":"COM7","protocol":"serial"}}]""";
    Afirmar(CargadorArduino.ParsearPuertos(v0).Single().Puerto == "COM7", "Formato 0.x");
    Afirmar(CargadorArduino.ParsearPuertos("").Count == 0, "Salida vacía");
});

Prueba("CP-10", "Los errores de carga se explican en lenguaje claro", () =>
{
    Afirmar(CargadorArduino.TraducirError("avrdude: stk500_recv(): programmer is not responding").Contains("no responde"), "No responde");
    Afirmar(CargadorArduino.TraducirError("avrdude: ser_open(): can't open device \"\\\\.\\COM3\": Access is denied.").Contains("ocupado"), "Puerto ocupado");
    Afirmar(CargadorArduino.TraducirError("Error during build: Platform 'arduino:avr' not found").Contains("paquete"), "Falta core");
});

Prueba("CP-11", "Sin arduino-cli, MakerLab informa el problema y el simulador sigue disponible", () =>
{
    var c = new CargadorArduino(Temporal(), Temporal());
    Afirmar(!c.Disponible, "No debería estar disponible");
    var ex = Falla2(() => c.ListarPuertosAsync().GetAwaiter().GetResult());
    Afirmar(ex.Message.Contains("simulador"), ex.Message);
});

Prueba("CP-12", "El puente responde a la interfaz y rechaza comandos desconocidos", () =>
{
    var ui = new UiSimulada();
    var proc = new ProcesadorMensajes(Repo(Temporal()), new CargadorArduino(Temporal(), Temporal()), ui, (_, _) => { });
    var r = JsonNode.Parse(proc.ProcesarAsync("""{"id":"7","comando":"clases.listar"}""").Result)!;
    Afirmar((bool)r["ok"]! && (string?)r["id"] == "7", r.ToJsonString());
    Afirmar(r["resultado"]!["clases"]!.AsArray().Count == 1 && r["resultado"]!["proyectosLibres"]!.AsArray().Count == 1, r.ToJsonString());
    var d = JsonNode.Parse(proc.ProcesarAsync("""{"id":"8","comando":"borrar.todo"}""").Result)!;
    Afirmar(!(bool)d["ok"]! && ((string?)d["error"])!.Contains("desconocido"), d.ToJsonString());
    var s = JsonNode.Parse(proc.ProcesarAsync("""{"id":"9","comando":"robot.subir","datos":{"codigo":"x","puerto":"COM3"}}""").Result)!;
    Afirmar(!(bool)s["ok"]!, "Sin arduino-cli no debería poder subir");
});

Prueba("CP-13", "Guardar desde la interfaz usa el diálogo y valida el contenido", () =>
{
    var ui = new UiSimulada { RutaGuardar = Path.Combine(Temporal(), "p.makerlab") };
    var proc = new ProcesadorMensajes(Repo(Temporal()), new CargadorArduino(Temporal(), Temporal()), ui, (_, _) => { });
    var contenido = JsonValue.Create("""{"formato":"makerlab-proyecto","bloques":{}}""")!.ToJsonString();
    var r = JsonNode.Parse(proc.ProcesarAsync("""{"id":"1","comando":"proyecto.guardar","datos":{"nombre":"p.makerlab","contenido":""" + contenido + "}}").Result)!;
    Afirmar((bool)r["ok"]! && File.Exists(ui.RutaGuardar), r.ToJsonString());
    var mal = JsonNode.Parse(proc.ProcesarAsync("""{"id":"2","comando":"proyecto.guardar","datos":{"contenido":"hola"}}""").Result)!;
    Afirmar(!(bool)mal["ok"]!, "Debería rechazar contenido inválido");
});

Prueba("CP-14", "Los borradores de cada práctica se guardan en archivos y sobreviven al cerrar", () =>
{
    var carpeta = Temporal();
    var almacen = new AlmacenBorradores(carpeta);
    almacen.Guardar("introduccion-dave.07-ultrasonido", """{"blocks":{"blocks":[{"type":"dave_inicio"}]}}""");
    almacen.Guardar("introduccion-dave.07-ultrasonido", """{"blocks":{"blocks":[{"type":"dave_inicio","id":"nuevo"}]}}""");
    var leidos = new AlmacenBorradores(carpeta).LeerTodos();
    Afirmar(leidos.Count == 1 && leidos["introduccion-dave.07-ultrasonido"]!.ToJsonString().Contains("nuevo"), "Debería quedar la última versión: " + leidos.ToJsonString());
    Falla<ProyectoInvalidoException>(() => almacen.Guardar("../fuera", "{}"), "inválido");
    Falla<ProyectoInvalidoException>(() => almacen.Guardar(".oculto", "{}"), "inválido");
    Falla<ProyectoInvalidoException>(() => almacen.Guardar("introduccion-dave.08-mientras", "[1,2]"), "formato");
    File.WriteAllText(Path.Combine(carpeta, "danado.json"), "{ no es json");
    Afirmar(new AlmacenBorradores(carpeta).LeerTodos().Count == 1, "Un borrador dañado se ignora");

    var proc = new ProcesadorMensajes(Repo(Temporal()), new CargadorArduino(Temporal(), Temporal()), new UiSimulada(), (_, _) => { }, almacen);
    var contenido = JsonValue.Create("""{"blocks":{}}""")!.ToJsonString();
    var g = JsonNode.Parse(proc.ProcesarAsync("""{"id":"1","comando":"borrador.guardar","datos":{"id":"introduccion-dave.01-movimiento","contenido":""" + contenido + "}}").Result)!;
    Afirmar((bool)g["ok"]!, g.ToJsonString());
    var l = JsonNode.Parse(proc.ProcesarAsync("""{"id":"2","comando":"borradores.leer"}""").Result)!;
    Afirmar((bool)l["ok"]! && l["resultado"]!["introduccion-dave.01-movimiento"] is JsonObject, l.ToJsonString());
});

Prueba("CP-15", "Con una carpeta \"Datos\" junto al programa, todo se guarda ahí (modo portátil)", () =>
{
    var programa = Temporal();
    Afirmar(!RutasApp.PorDefecto(programa).Portatil, "Sin carpeta Datos no debería ser portátil");
    var datos = Directory.CreateDirectory(Path.Combine(programa, "Datos")).FullName;
    var r = RutasApp.PorDefecto(programa);
    Afirmar(r.Portatil, "Con carpeta Datos debería ser portátil");
    foreach (var ruta in new[] { r.CarpetaBorradores, r.CarpetaNavegador, r.CarpetaClasesUsuario, r.CarpetaLeccionesAnteriores, r.CarpetaTemporal })
        Afirmar(ruta.StartsWith(datos), "Fuera de la carpeta Datos: " + ruta);
});

Prueba("CP-16", "Un .zip con una práctica suelta de versiones anteriores se agrega como clase de una práctica", () =>
{
    var usuario = Temporal();
    var zip = Path.Combine(Temporal(), "vieja.zip");
    using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
    {
        using (var w = new StreamWriter(z.CreateEntry("carpeta/leccion.json").Open())) w.Write(PracticaJson("carrera", "makerlab-leccion"));
        using (var w = new StreamWriter(z.CreateEntry("carpeta/img/pista.txt").Open())) w.Write("imagen");
    }
    var repo = Repo(usuario);
    Afirmar(repo.ImportarZip(zip) == "carrera", "Id incorrecto");
    Afirmar(File.Exists(Path.Combine(usuario, "carrera", "practicas", "carrera", "practica.json")), "La práctica debería quedar como practica.json");
    Afirmar(File.Exists(Path.Combine(usuario, "carrera", "practicas", "carrera", "img", "pista.txt")), "No se extrajeron los recursos");
    var clase = repo.Listar().Single(c => (string?)c["id"] == "carrera");
    Afirmar((string?)clase["titulo"] == "Prueba carrera" && clase["practicas"]!.AsArray().Count == 1, clase.ToJsonString());
});

Prueba("CP-17", "Las lecciones sueltas de versiones anteriores se convierten en clases sin borrar las originales", () =>
{
    var anterior = Temporal();
    Directory.CreateDirectory(Path.Combine(anterior, "mi-leccion"));
    File.WriteAllText(Path.Combine(anterior, "mi-leccion", "leccion.json"), PracticaJson("mi-leccion", "makerlab-leccion"));
    var usuario = Temporal();
    var repo = Repo(usuario);
    Afirmar(repo.MigrarLeccionesSueltas(anterior) == 1, "Debería crear una clase");
    Afirmar(repo.MigrarLeccionesSueltas(anterior) == 0, "La segunda vez no debería repetirla");
    Afirmar(File.Exists(Path.Combine(anterior, "mi-leccion", "leccion.json")), "No debería borrar la lección original");
    Afirmar(repo.Listar().Any(c => (string?)c["id"] == "mi-leccion"), "La clase convertida no aparece");
});

int ok = 0;
foreach (var (id, nombre, prueba) in pruebas)
{
    try { prueba(); ok++; Console.WriteLine($"  OK     {id}  {nombre}"); }
    catch (Exception ex) { Console.WriteLine($"  FALLA  {id}  {nombre}\n         {ex.Message}"); }
}
Console.WriteLine($"\n{ok} de {pruebas.Count} pruebas superadas.");
return ok == pruebas.Count ? 0 : 1;

static Exception Falla2(Action a) { try { a(); } catch (Exception ex) { return ex; } throw new Exception("Se esperaba una excepción"); }

sealed class UiSimulada : IServiciosUi
{
    public string? RutaGuardar { get; set; }
    public string? RutaAbrir { get; set; }
    public string? ElegirArchivoGuardar(string nombreSugerido, string descripcion, string extension) => RutaGuardar;
    public string? ElegirArchivoAbrir(string descripcion, string extension) => RutaAbrir;
    public void AbrirCarpeta(string ruta) { }
}
