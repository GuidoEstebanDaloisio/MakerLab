/* Puente entre la interfaz (JavaScript) y el núcleo de la aplicación (C#).
 *
 * Dentro de la aplicación de escritorio, la página corre en WebView2 y se
 * comunica con C# mediante mensajes JSON (window.chrome.webview).
 * Si la página se abre en un navegador común (por ejemplo, para desarrollo),
 * se usan alternativas locales: las clases se leen de clases/indice.json,
 * guardar descarga un archivo y "Enviar al robot" no está disponible.
 */
(function () {
  'use strict';

  const webview = window.chrome && window.chrome.webview;
  const pendientes = new Map();
  const oyentes = new Map();
  let siguienteId = 1;

  if (webview) {
    webview.addEventListener('message', (e) => {
      const msg = e.data;
      if (msg && msg.id && pendientes.has(msg.id)) {
        const { resolver, rechazar } = pendientes.get(msg.id);
        pendientes.delete(msg.id);
        if (msg.ok) resolver(msg.resultado); else rechazar(new Error(msg.error || 'Error desconocido'));
      } else if (msg && msg.evento) {
        (oyentes.get(msg.evento) || []).forEach((fn) => fn(msg.datos));
      }
    });
  }

  function enviar(comando, datos) {
    return new Promise((resolver, rechazar) => {
      const id = String(siguienteId++);
      pendientes.set(id, { resolver, rechazar });
      webview.postMessage({ id, comando, datos: datos || {} });
    });
  }

  // ---- Alternativas para el navegador ----
  // Mismo resultado que "clases.listar" en la app de escritorio, pero solo con las clases incluidas.
  async function listarClasesNavegador() {
    const leer = async (url) => (await fetch(url)).json();
    const indice = await leer('clases/indice.json');
    const clases = [];
    for (const carpeta of indice.clases) {
      const base = 'clases/' + carpeta + '/';
      const clase = await leer(base + 'clase.json');
      const practicas = [];
      for (const id of clase.practicas) {
        const urlBase = base + 'practicas/' + id + '/';
        const practica = await leer(urlBase + 'practica.json');
        practica.urlBase = urlBase;
        practicas.push(practica);
      }
      Object.assign(clase, { practicas, urlBase: base, origen: 'incluida', robot: clase.robot || 'dave' });
      clases.push(clase);
    }
    const proyectosLibres = [];
    for (const robot of indice.robots || []) {
      const libre = await leer('robots/' + robot + '/proyecto-libre.json');
      Object.assign(libre, { robot, urlBase: 'robots/' + robot + '/' });
      proyectosLibres.push(libre);
    }
    return { clases, proyectosLibres, advertencias: [] };
  }

  function descargar(nombre, contenido) {
    const blob = new Blob([contenido], { type: 'application/json' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = nombre;
    a.click();
    setTimeout(() => URL.revokeObjectURL(a.href), 2000);
    return { ruta: nombre };
  }

  function elegirArchivo() {
    return new Promise((resolver) => {
      const input = document.createElement('input');
      input.type = 'file';
      input.accept = '.makerlab,.json';
      input.onchange = async () => {
        const f = input.files[0];
        resolver(f ? { contenido: await f.text(), ruta: f.name } : null);
      };
      input.click();
    });
  }

  const noDisponible = () => Promise.reject(new Error('Esta función solo está disponible en la aplicación de escritorio de MakerLab.'));

  window.Puente = {
    esEscritorio: !!webview,
    listarClases: () => webview ? enviar('clases.listar') : listarClasesNavegador(),
    importarClase: () => webview ? enviar('clases.importar') : noDisponible(),
    abrirCarpetaClases: () => webview ? enviar('clases.abrirCarpeta') : noDisponible(),
    guardarProyecto: (nombre, contenido) => webview ? enviar('proyecto.guardar', { nombre, contenido }) : Promise.resolve(descargar(nombre, contenido)),
    abrirProyecto: () => webview ? enviar('proyecto.abrir') : elegirArchivo(),
    // Borradores automáticos: en la app de escritorio se guardan en archivos (ver AlmacenBorradores.cs).
    leerBorradores: () => webview ? enviar('borradores.leer') : Promise.resolve({}),
    guardarBorrador: (id, contenido) => webview ? enviar('borrador.guardar', { id, contenido }) : Promise.resolve(null),
    listarPuertos: () => webview ? enviar('robot.puertos') : noDisponible(),
    enviarAlRobot: (codigo, puerto) => webview ? enviar('robot.subir', { codigo, puerto }) : noDisponible(),
    info: () => webview ? enviar('app.info') : Promise.resolve({ version: 'navegador', arduinoDisponible: false }),
    alRecibir(evento, fn) {
      if (!oyentes.has(evento)) oyentes.set(evento, []);
      oyentes.get(evento).push(fn);
    },
  };
})();
