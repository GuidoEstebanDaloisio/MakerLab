using System.Text.Json.Nodes;

namespace MakerLab.Core.Proyectos;

/// <summary>
/// Borradores automáticos: el programa de cada práctica se guarda solo, en un
/// archivo por práctica, para que siga ahí al volver a abrir MakerLab.
/// El identificador de un borrador es "clase.práctica" (por ejemplo,
/// "introduccion-dave.01-movimiento"), porque dos clases pueden tener
/// prácticas con el mismo id.
/// Antes se guardaban en el almacenamiento del navegador (localStorage), pero
/// WebView2 escribe esos datos en el disco con demora y los últimos cambios se
/// perdían si se cerraba la ventana enseguida.
/// </summary>
public sealed class AlmacenBorradores(string carpeta)
{
    public string Carpeta { get; } = carpeta;

    /// <summary>Guarda el borrador de una práctica. <paramref name="contenido"/> es el JSON de Blockly.</summary>
    public void Guardar(string idBorrador, string contenido)
    {
        var ruta = Ruta(idBorrador);
        if (JsonNode.Parse(contenido) is not JsonObject)
            throw new ProyectoInvalidoException("El borrador no tiene un formato válido.");
        Directory.CreateDirectory(Carpeta);
        // Se escribe en un archivo aparte y después se reemplaza: si la
        // computadora se apaga en medio, queda el borrador anterior entero.
        var temporal = ruta + ".tmp";
        File.WriteAllText(temporal, contenido);
        File.Move(temporal, ruta, overwrite: true);
    }

    /// <summary>Devuelve los borradores guardados: id del borrador → JSON de Blockly.</summary>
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
            catch (Exception) { /* un borrador dañado se ignora: la práctica arranca con su programa inicial */ }
        }
        return resultado;
    }

    private string Ruta(string idBorrador)
    {
        if (!IdValido(idBorrador)) throw new ProyectoInvalidoException("Identificador de borrador inválido.");
        return Path.Combine(Carpeta, idBorrador + ".json");
    }

    // Letras, números, guiones, guiones bajos y puntos (separan clase y práctica):
    // el id se usa como nombre de archivo. No puede empezar con punto ni tener "..".
    private static bool IdValido(string id) =>
        id.Length is > 0 and <= 140 && id[0] != '.' && !id.Contains("..")
        && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}
