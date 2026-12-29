using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using MakerLab.Core;
using MakerLab.Core.Arduino;
using MakerLab.Core.Clases;
using MakerLab.Core.Proyectos;
using MakerLab.Core.Puente;
using Microsoft.Web.WebView2.Core;

namespace MakerLab.App;

/// <summary>
/// Ventana principal. Aloja la interfaz web en WebView2 y conecta los
/// mensajes de la interfaz con el núcleo de la aplicación (MakerLab.Core).
/// </summary>
public partial class MainWindow : Window
{
    // Direcciones virtuales: WebView2 sirve las carpetas locales como si fueran
    // sitios web, sin servidor y sin conexión a internet.
    private const string HostApp = "app.makerlab";
    private const string HostClases = "clases.makerlab";

    private readonly RutasApp _rutas = RutasApp.PorDefecto();
    private readonly AlmacenBorradores _borradores;
    private bool _cerrando;
    private ProcesadorMensajes? _procesador;

    public MainWindow()
    {
        InitializeComponent();
        _borradores = new AlmacenBorradores(_rutas.CarpetaBorradores);
        Loaded += async (_, _) => await IniciarAsync();
        Closing += AlCerrar;
    }

    private async Task IniciarAsync()
    {
        try
        {
            CoreWebView2Environment.GetAvailableBrowserVersionString();
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show(
                "Falta el componente Microsoft Edge WebView2, necesario para mostrar MakerLab.\n\n" +
                "Viene incluido en Windows 11 y en Windows 10 actualizado. Si la computadora no lo tiene, " +
                "instalalo con el archivo \"MicrosoftEdgeWebView2RuntimeInstaller\" que se encuentra en la carpeta de MakerLab.",
                "MakerLab", MessageBoxButton.OK, MessageBoxImage.Warning);
            Close();
            return;
        }

        // Los datos del navegador se guardan en la carpeta del usuario (el programa
        // puede estar instalado en una carpeta sin permisos de escritura), o en la
        // carpeta "Datos" junto al programa si se usa el modo portátil (ver RutasApp).
        var datos = _rutas.CarpetaNavegador;
        var entorno = await CoreWebView2Environment.CreateAsync(null, datos);
        await Navegador.EnsureCoreWebView2Async(entorno);

        var web = Navegador.CoreWebView2;
        web.Settings.AreDevToolsEnabled = Debugger.IsAttached;
        web.Settings.AreDefaultContextMenusEnabled = Debugger.IsAttached;
        web.Settings.IsStatusBarEnabled = false;
        web.Settings.IsZoomControlEnabled = false;
        web.Settings.AreBrowserAcceleratorKeysEnabled = Debugger.IsAttached;  // evita recargar la página con F5 o Ctrl+R

        Directory.CreateDirectory(_rutas.CarpetaClasesUsuario);
        web.SetVirtualHostNameToFolderMapping(HostApp, _rutas.CarpetaWeb, CoreWebView2HostResourceAccessKind.DenyCors);
        web.SetVirtualHostNameToFolderMapping(HostClases, _rutas.CarpetaClasesUsuario, CoreWebView2HostResourceAccessKind.Allow);

        var repositorio = new RepositorioClases(
            _rutas.CarpetaClasesIncluidas, _rutas.CarpetaClasesUsuario,
            $"https://{HostApp}/clases", $"https://{HostClases}",
            _rutas.CarpetaRobots, $"https://{HostApp}/robots");
        // Las lecciones sueltas de versiones anteriores pasan a ser clases de una práctica.
        try { repositorio.MigrarLeccionesSueltas(_rutas.CarpetaLeccionesAnteriores); }
        catch (Exception) { /* si no se pudo, MakerLab funciona igual con las clases que haya */ }
        var arduino = new CargadorArduino(_rutas.CarpetaArduinoCli, _rutas.CarpetaTemporal);
        _procesador = new ProcesadorMensajes(repositorio, arduino, new ServiciosUiWpf(this), EmitirEvento, _borradores);

        web.WebMessageReceived += async (_, e) =>
        {
            var respuesta = await _procesador.ProcesarAsync(e.WebMessageAsJson);
            web.PostWebMessageAsJson(respuesta);
        };

        // Solo se permite navegar dentro de MakerLab; los enlaces externos se abren en el navegador del sistema.
        web.NavigationStarting += (_, e) =>
        {
            if (!e.Uri.StartsWith($"https://{HostApp}/", StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                if (e.Uri.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
            }
        };
        web.NewWindowRequested += (_, e) => e.Handled = true;

        web.NavigationCompleted += (_, _) =>
        {
            Cargando.Visibility = Visibility.Collapsed;
            Navegador.Visibility = Visibility.Visible;
        };
        web.Navigate($"https://{HostApp}/index.html");
    }

    /// <summary>
    /// Antes de cerrar se pide a la interfaz el programa que está en pantalla y
    /// se guarda como borrador. Así no se pierde lo último que se hizo, aunque
    /// se cierre la ventana enseguida después de mover un bloque.
    /// </summary>
    private async void AlCerrar(object? sender, CancelEventArgs e)
    {
        if (_cerrando || Navegador.CoreWebView2 is null) return;
        e.Cancel = true;
        _cerrando = true;
        try
        {
            var resultado = await Navegador.CoreWebView2.ExecuteScriptAsync(
                "window.MakerLab && MakerLab.borradorActual ? JSON.stringify(MakerLab.borradorActual()) : null");
            var texto = JsonSerializer.Deserialize<string?>(resultado);
            if (texto is not null && JsonNode.Parse(texto) is JsonObject borrador
                && borrador["id"]?.GetValue<string>() is string id && borrador["contenido"] is JsonObject contenido)
            {
                _borradores.Guardar(id, contenido.ToJsonString());
            }
        }
        catch (Exception)
        {
            // Si no se pudo guardar, igual se cierra: queda el último borrador automático.
        }
        _ = Dispatcher.BeginInvoke(new Action(Close));
    }

    private void EmitirEvento(string evento, object? datos)
    {
        var json = JsonSerializer.Serialize(new { evento, datos });
        Dispatcher.Invoke(() => Navegador.CoreWebView2?.PostWebMessageAsJson(json));
    }
}
