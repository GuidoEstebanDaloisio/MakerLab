using System.Text.Json.Nodes;

namespace MakerLab.Core.Proyectos;

/// <summary>
/// Borradores automáticos: el programa de cada lección se guarda solo, en un
/// archivo por lección, para que siga ahí al volver a abrir MakerLab.
/// Antes se guardaban en el almacenamiento del navegador (localStorage), pero
/// WebView2 escribe esos datos en el disco con demora y los últimos cambios se
/// perdían si se cerraba la ventana enseguida.
/// </summary>
public sealed class AlmacenBorradores(string carpeta)
{
    public string Carpeta { get; } = carpeta;

    /// <summary>Guarda el borrador de una lección. <paramref name="contenido"/> es el JSON de Blockly.</summary>
    public void Guardar(string idLeccion, string contenido)
    {
        var ruta = Ruta(idLeccion);
        if (JsonNode.Parse(contenido) is not JsonObject)
            throw new ProyectoInvalidoException("El borrador no tiene un formato válido.");
        Directory.CreateDirectory(Carpeta);
        // Se escribe en un archivo aparte y después se reemplaza: si la
        // computadora se apaga en medio, queda el borrador anterior entero.
        var temporal = ruta + ".tmp";
        File.WriteAllText(temporal, contenido);
        File.Move(temporal, ruta, overwrite: true);
    }

    /// <summary>Devuelve los borradores guardados: id de la lección → JSON de Blockly.</summary>
    public JsonObject LeerTodos()
    {
        var resultado = new JsonObject();
        if (!Directory.Exists(Carpeta)) return resultado;
        foreach (var archivo in Directory.EnumerateFiles(Carpeta, "*.json"))
        {
            var id = Path.GetFileNameWithoutExtension(archivo);
            if (!IdValido(id)) continue;
            try
            {
                if (JsonNode.Parse(File.ReadAllText(archivo)) is JsonObject programa) resultado[id] = programa;
            }
            catch (Exception) { /* un borrador dañado se ignora: la lección arranca con su programa inicial */ }
        }
        return resultado;
    }

    private string Ruta(string idLeccion)
    {
        if (!IdValido(idLeccion)) throw new ProyectoInvalidoException("Identificador de lección inválido.");
        return Path.Combine(Carpeta, idLeccion + ".json");
    }

    // Solo letras, números, guiones y guiones bajos: el id se usa como nombre de archivo.
    private static bool IdValido(string id) =>
        id.Length is > 0 and <= 100 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
