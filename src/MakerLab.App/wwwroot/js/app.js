/* Lógica principal de la interfaz de MakerLab. */
(function () {
  'use strict';

  const $ = (sel) => document.querySelector(sel);
  const estado = {
    clases: [],            // clases disponibles, cada una con sus prácticas (clase.practicas)
    libres: [],            // proyecto libre de cada robot (todos los bloques, sin meta)
    practicas: [],         // todas las prácticas juntas, para buscarlas por su clave
    actual: null,          // práctica abierta
    programas: {},         // programa de cada práctica mientras la app está abierta, por clave
    borradores: {},        // borradores guardados en disco (app de escritorio), por clave
  };

  // ---------- Editor de bloques ----------
  const espacio = Blockly.inject('blockly', {
    toolbox: Bloques.construirCajaHerramientas([]),
    theme: Bloques.tema,
    media: 'lib/blockly/media/',
    renderer: 'zelos',
    trashcan: true,
    zoom: { controls: true, wheel: true, startScale: 1, maxScale: 2, minScale: 0.4 },
    grid: { spacing: 24, length: 2, colour: '#e3dfd3', snap: true },
    move: { scrollbars: true, drag: true, wheel: false },
  });
  espacio.addChangeListener(Blockly.Events.disableOrphans);

  // Selección de varios bloques (Mayús + clic o Mayús + arrastrar): ver seleccion.js
  const seleccion = SeleccionMultiple.activar(espacio, document.querySelector('.editor'));

  // Bloques que no llegan a hacer efecto (por ejemplo, un giro de 0 segundos): ver avisos.js
  Avisos.activar(espacio);

  let temporizador = null;
  espacio.addChangeListener((e) => {
    if (e.isUiEvent) return;
    clearTimeout(temporizador);
    temporizador = setTimeout(() => {
      actualizarCodigo();
      guardarBorrador();
    }, 250);
  });

  function bloqueInicio() {
    return espacio.getTopBlocks(true).find((b) => b.type === 'dave_inicio') || null;
  }

  function asegurarInicio() {
    let inicio = bloqueInicio();
    if (!inicio) {
      inicio = espacio.newBlock('dave_inicio');
      inicio.initSvg(); inicio.render();
      inicio.moveBy(40, 40);
    }
    inicio.setDeletable(false);
    return inicio;
  }

  function codigoArduino() {
    return GeneradorArduino.generar(espacio, bloqueInicio(), estado.actual && estado.actual.titulo);
  }

  function actualizarCodigo() {
    $('#codigo').textContent = codigoArduino();
  }

  // ---------- Simulador ----------
  let avisoTimer = null;
  const sim = new Simulador($('#lienzo'), {
    alResaltar: (id) => espacio.highlightBlock(id),
    alCambiarLeds: (leds) => {
      document.querySelectorAll('.led').forEach((el) => {
        el.classList.toggle('on', !!leds[el.dataset.led.toUpperCase()]);
      });
    },
    alSonar: (on) => $('#buzzer').classList.toggle('on', on),
    alLecturas: (l) => {
      $('#lecDist').textContent = l.distancia >= 400 ? 'sin obstáculo' : l.distancia + ' cm';
      $('#lecLinea').innerHTML = '<span class="sensor-linea' + (l.lineaIzq ? ' ve' : '') + '">Izq.</span>' +
        '<span class="sensor-linea' + (l.lineaDer ? ' ve' : '') + '">Der.</span>';
      $('#lecTiempo').textContent = l.tiempo.toFixed(1).replace('.', ',') + ' s';
    },
    alAviso: (texto, tipo) => mostrarAviso(texto, tipo),
    alTerminar: (r) => {
      botonesEjecucion(false);
      if (r && r.error) return;
      const meta = estado.actual && estado.actual.escenario && estado.actual.escenario.meta;
      if (meta && !sim.logrado && !sim.chocado) mostrarAviso('El programa terminó, pero DAVE no llegó a la meta. ¡Probá de nuevo!', 'info');
      else if (!meta && !sim.chocado && r && r.motoresEncendidos) mostrarAviso('El programa terminó y los motores siguen encendidos', 'info');
      else if (!meta && !sim.chocado) mostrarAviso('Programa terminado', 'info');
    },
  });

  function mostrarAviso(texto, tipo) {
    const el = $('#aviso');
    clearTimeout(avisoTimer);
    if (!texto) { el.hidden = true; return; }
    el.textContent = texto;
    el.className = 'aviso ' + (tipo || '');
    el.hidden = false;
    if (tipo !== 'exito') avisoTimer = setTimeout(() => { el.hidden = true; }, tipo === 'consejo' ? 8000 : 4000);
  }

  function botonesEjecucion(corriendo) {
    $('#btnEjecutar').disabled = corriendo;
    $('#btnDetener').disabled = !corriendo;
  }

  function ejecutar() {
    if (!bloqueInicio()) return;
    const codigo = GeneradorSimulador.generar(espacio, bloqueInicio());
    botonesEjecucion(true);
    sim.ejecutar(codigo);
    const consejo = Avisos.mostrarPrimero(espacio);
    if (consejo) mostrarAviso(consejo, 'consejo');
  }

  // ---------- Clases y prácticas ----------
  // Toda práctica pertenece a una clase (clase.json + practicas/<id>/practica.json).
  // Como dos clases pueden tener prácticas con el mismo id, cada práctica se
  // identifica por su clave "clase.práctica" (por ejemplo, "introduccion-dave.03-algoritmos").
  // El proyecto libre de cada robot no pertenece a ninguna clase: su clave es "libre.<robot>".
  const esLibre = (p) => p.libre === true;

  // Datos guardados por versiones anteriores, cuando las prácticas se llamaban "lecciones"
  // y se identificaban solo por su id: se siguen leyendo para no perder borradores.
  const ID_LIBRE_ANTERIOR = '10-libre';
  function claveAnterior(p) {
    if (esLibre(p)) return p.robot === 'dave' ? ID_LIBRE_ANTERIOR : null;
    return p.clase && p.clase.origen === 'incluida' ? p.id : null;
  }
  function buscarPorIdAnterior(id) {
    if (!id) return null;
    if (id === ID_LIBRE_ANTERIOR) return estado.libres.find((l) => l.robot === 'dave') || null;
    return estado.practicas.find((p) => !esLibre(p) && p.clase.origen === 'incluida' && p.id === id) || null;
  }

  function prepararPracticas(datos) {
    const conClase = (p, clase, clave) => {
      // "clase" no se enumera para que la práctica se pueda convertir a JSON sin referencias circulares.
      Object.defineProperty(p, 'clase', { value: clase, enumerable: false, configurable: true });
      p.clave = clave;
      return p;
    };
    estado.clases = datos.clases || [];
    estado.clases.forEach((c) => c.practicas.forEach((p) => conClase(p, c, `${c.id}.${p.id}`)));
    estado.libres = (datos.proyectosLibres || []).map((l) => Object.assign(conClase(l, null, `libre.${l.robot}`), { libre: true }));
    estado.practicas = estado.clases.flatMap((c) => c.practicas).concat(estado.libres);
    (datos.advertencias || []).forEach((a) => console.warn(a));
  }

  const buscarPractica = (clave) => estado.practicas.find((p) => p.clave === clave) || null;
  const practicasDe = (p) => (esLibre(p) ? [p] : p.clase.practicas);
  const proyectoLibre = () => estado.libres[0] || null;   // por ahora hay un solo robot: DAVE

  function describir(p) {
    if (esLibre(p)) return 'Proyecto libre';
    return `${p.clase.titulo} · Práctica ${practicasDe(p).indexOf(p) + 1} de ${practicasDe(p).length}`;
  }

  function llenarSelector(practica) {
    const sel = $('#selPractica');
    sel.innerHTML = '';
    practicasDe(practica).forEach((p, i) => {
      const op = document.createElement('option');
      op.value = p.clave;
      op.textContent = esLibre(p) ? 'Proyecto libre' : `${i + 1}. ${p.titulo}`;
      sel.appendChild(op);
    });
    sel.value = practica.clave;
  }

  async function cargarClases() {
    try { estado.borradores = (await Puente.leerBorradores()) || {}; } catch (e) { estado.borradores = {}; }
    try {
      prepararPracticas(await Puente.listarClases());
    } catch (e) {
      mensaje('No se pudieron cargar las clases', e.message);
      prepararPracticas({});
    }
    actualizarInicio();
  }

  function seleccionarPractica(clave, programa) {
    const practica = buscarPractica(clave);
    if (!practica) return;
    if (estado.actual) estado.programas[estado.actual.clave] = Blockly.serialization.workspaces.save(espacio);
    estado.actual = practica;
    llenarSelector(practica);
    try { localStorage.setItem('makerlab.practica', clave); } catch (e) { /* sin almacenamiento */ }
    mostrarInicio(false);

    $('#lecNivel').textContent = describir(practica);
    $('#lecTitulo').textContent = practica.titulo;
    $('#lecConsigna').textContent = practica.consigna || '';
    const pistas = $('#lecPistas');
    pistas.hidden = !(practica.pistas && practica.pistas.length);
    pistas.open = false;
    pistas.querySelector('ol').innerHTML = '';
    (practica.pistas || []).forEach((t) => {
      const li = document.createElement('li'); li.textContent = t; pistas.querySelector('ol').appendChild(li);
    });

    espacio.updateToolbox(Bloques.construirCajaHerramientas(practica.bloques || []));
    mostrarComponentes(practica.bloques || []);
    espacio.clear();
    const guardado = programa || estado.programas[clave] || leerBorrador(practica) || practica.programaInicial;
    try {
      if (guardado) Blockly.serialization.workspaces.load(guardado, espacio);
    } catch (e) {
      console.warn('No se pudo cargar el programa guardado', e);
      espacio.clear();
    }
    asegurarInicio();
    espacio.clearUndo();   // Ctrl+Z no debe traer bloques de la práctica anterior
    espacio.scrollCenter();
    sim.cargarEscenario(practica.escenario || {});
    botonesEjecucion(false);
    actualizarCodigo();
  }

  // En el tablero solo se muestran los componentes que la práctica usa:
  // en las primeras prácticas, únicamente el reloj y la velocidad.
  const COMPONENTES = {
    led: ['dave_led'],
    sonido: ['dave_sonido'],
    boton: ['dave_boton', 'dave_esperar_boton'],
    distancia: ['dave_distancia', 'dave_obstaculo'],
    linea: ['dave_linea'],
  };
  function mostrarComponentes(bloques) {
    document.querySelectorAll('.grupo[data-comp]').forEach((g) => {
      g.hidden = !COMPONENTES[g.dataset.comp].some((b) => bloques.includes(b));
    });
  }

  // ---------- Pantalla de inicio ----------
  function mostrarInicio(visible) {
    document.body.classList.toggle('en-inicio', visible);
    $('#inicio').hidden = !visible;
    if (visible) {
      sim.detener();
      botonesEjecucion(false);
      menu.hidden = true;
      verVistaInicio('principal');
      actualizarInicio();
    } else {
      // El editor estuvo tapado: se recalcula su tamaño por si cambió la ventana.
      requestAnimationFrame(() => { Blockly.svgResize(espacio); espacio.resize(); });
    }
  }

  function verVistaInicio(vista) {
    $('#vistaInicio').hidden = vista !== 'principal';
    $('#vistaClases').hidden = vista !== 'clases';
    const foco = vista === 'clases' ? $('#listaClases button') : ($('#opSeguir').hidden ? $('#opEntrar') : $('#opSeguir'));
    if (foco) foco.focus();
  }

  function actualizarInicio() {
    let ultima = null;
    try {
      ultima = buscarPractica(localStorage.getItem('makerlab.practica')) || buscarPorIdAnterior(localStorage.getItem('makerlab.leccion'));
    } catch (e) { /* sin almacenamiento */ }
    $('#opSeguir').hidden = !ultima;
    if (ultima) {
      $('#opSeguirDetalle').textContent = esLibre(ultima) ? 'Proyecto libre'
        : `${ultima.clase.titulo} · Práctica ${practicasDe(ultima).indexOf(ultima) + 1}: ${ultima.titulo}`;
      $('#opSeguir').dataset.clave = ultima.clave;
    }
    $('#opLibre').hidden = !proyectoLibre();
    $('#opEntrar').disabled = !estado.clases.length;
    dibujarClases();
  }

  // Lista de clases: cada una muestra sus prácticas para entrar directamente a la que se quiera.
  function dibujarClases() {
    const lista = $('#listaClases');
    lista.innerHTML = '';
    estado.clases.forEach((clase) => {
      const tarjeta = document.createElement('section');
      tarjeta.className = 'clase';
      // textContent en todo lo que viene de la clase: puede haberla escrito otro docente.
      const titulo = document.createElement('h2');
      titulo.textContent = clase.titulo;
      const cantidad = document.createElement('p');
      cantidad.className = 'clase-cantidad';
      cantidad.textContent = (clase.practicas.length === 1 ? '1 práctica' : `${clase.practicas.length} prácticas`) +
        (clase.origen === 'agregada' ? ' · agregada' : '') + (clase.autor && clase.autor !== 'MakerLab' ? ` · ${clase.autor}` : '');
      const descripcion = document.createElement('p');
      descripcion.className = 'clase-descripcion';
      descripcion.textContent = clase.descripcion || '';
      descripcion.hidden = !clase.descripcion;
      const ol = document.createElement('ol');
      ol.className = 'practicas';
      clase.practicas.forEach((l) => {
        const li = document.createElement('li');
        const b = document.createElement('button');
        b.className = 'practica';
        b.textContent = l.titulo;
        b.addEventListener('click', () => seleccionarPractica(l.clave));
        li.appendChild(b);
        ol.appendChild(li);
      });
      tarjeta.append(titulo, cantidad, descripcion, ol);
      lista.appendChild(tarjeta);
    });
  }

  async function agregarClase() {
    try {
      const r = await Puente.importarClase();
      if (!r) return;
      await cargarClases();
      const clase = estado.clases.find((c) => c.id === r.id);
      mensaje('Clase agregada', clase
        ? `Se agregó la clase «${clase.titulo}», con ${clase.practicas.length === 1 ? '1 práctica' : clase.practicas.length + ' prácticas'}.`
        : 'Se agregó la clase.');
      verVistaInicio('clases');
    } catch (e) { mensaje('No se pudo agregar', e.message); }
  }

  async function acercaDe() {
    try {
      const info = await Puente.info();
      mensaje('MakerLab', `Versión ${info.version}. Entorno de programación por bloques y simulación para el robot educativo DAVE. Funciona sin conexión a internet.`);
    } catch (e) { mensaje('No se pudo completar la acción', e.message); }
  }

  // ---------- Tamaño de la interfaz ----------
  // A−/A+ cambian el tamaño base del texto (toda la interfaz está en rem)
  // y, en la misma proporción, la escala del área de bloques.
  const TAMANOS = [14, 16, 18, 20, 22, 24];
  let tamano = 16;
  try { tamano = Number(localStorage.getItem('makerlab.tamano')) || 16; } catch (e) { /* sin almacenamiento */ }
  function aplicarTamano(nuevo) {
    const anterior = tamano;
    tamano = Math.min(TAMANOS[TAMANOS.length - 1], Math.max(TAMANOS[0], nuevo));
    document.documentElement.style.fontSize = tamano + 'px';
    if (anterior !== tamano) espacio.setScale(Math.min(2, Math.max(0.4, espacio.scale * tamano / anterior)));
    $('#btnAchicar').disabled = tamano === TAMANOS[0];
    $('#btnAgrandar').disabled = tamano === TAMANOS[TAMANOS.length - 1];
    requestAnimationFrame(() => {
      const caja = espacio.getToolbox && espacio.getToolbox();
      if (caja && caja.position) caja.position();
      Blockly.svgResize(espacio);
      espacio.resize();
      if (anterior !== tamano) espacio.scrollCenter();
    });
    try { localStorage.setItem('makerlab.tamano', String(tamano)); } catch (e) { /* sin almacenamiento */ }
  }
  function cambiarTamano(paso) {
    const i = TAMANOS.indexOf(tamano);
    aplicarTamano(TAMANOS[Math.min(TAMANOS.length - 1, Math.max(0, (i < 0 ? 1 : i) + paso))]);
  }

  // Borrador automático por práctica (se conserva al cerrar la app).
  // En la app de escritorio se guarda en un archivo por práctica, a través del
  // puente: el almacenamiento del navegador (localStorage) de WebView2 se
  // escribe en el disco con demora y perdía los últimos cambios al cerrar.
  // En un navegador común se sigue usando localStorage.
  function borradorActual() {
    if (!estado.actual) return null;
    return { id: estado.actual.clave, contenido: Blockly.serialization.workspaces.save(espacio) };
  }
  function guardarBorrador() {
    const b = borradorActual();
    if (!b) return;
    if (Puente.esEscritorio) {
      estado.borradores[b.id] = b.contenido;
      Puente.guardarBorrador(b.id, JSON.stringify(b.contenido)).catch((e) => console.warn('No se pudo guardar el borrador', e));
      return;
    }
    try { localStorage.setItem('makerlab.borrador.' + b.id, JSON.stringify(b.contenido)); } catch (e) { /* sin almacenamiento: no es grave */ }
  }
  function leerBorrador(practica) {
    const anterior = claveAnterior(practica);
    for (const clave of [practica.clave, anterior]) {
      if (!clave) continue;
      if (estado.borradores[clave]) return estado.borradores[clave];
      // Borradores que se guardaban solo en localStorage (navegador o versiones anteriores).
      try { const t = localStorage.getItem('makerlab.borrador.' + clave); if (t) return JSON.parse(t); } catch (e) { /* sin almacenamiento */ }
    }
    return null;
  }

  // ---------- Programas guardados (.makerlab) ----------
  // En el código y en el archivo se sigue usando "proyecto" (formato makerlab-proyecto)
  // para que los archivos guardados con versiones anteriores se puedan abrir.
  async function guardarProyecto() {
    if (!estado.actual) return;
    const proyecto = {
      formato: 'makerlab-proyecto', version: 2,
      clase: esLibre(estado.actual) ? null : estado.actual.clase.id,
      practica: estado.actual.id,
      robot: esLibre(estado.actual) ? estado.actual.robot : estado.actual.clase.robot,
      fecha: new Date().toISOString(),
      bloques: Blockly.serialization.workspaces.save(espacio),
    };
    try {
      const r = await Puente.guardarProyecto(`${estado.actual.id}.makerlab`, JSON.stringify(proyecto, null, 2));
      if (r && r.ruta) mostrarAviso('Programa guardado', 'exito');
    } catch (e) { mensaje('No se pudo guardar', e.message); }
  }

  async function abrirProyecto() {
    try {
      const r = await Puente.abrirProyecto();
      if (!r) return;
      const p = JSON.parse(r.contenido);
      if (p.formato !== 'makerlab-proyecto') throw new Error('El archivo no es un programa guardado de MakerLab.');
      // Si la práctica del programa guardado no está en esta computadora, se abre en la actual
      // o, desde la pantalla de inicio, en la práctica libre (tiene todos los bloques).
      // Versión 2: clase + práctica. Versión 1: solo el id de la "lección".
      const guardada = p.clase ? buscarPractica(`${p.clase}.${p.practica}`)
        : p.practica && p.robot ? buscarPractica(`libre.${p.robot}`)
        : buscarPorIdAnterior(p.leccion);
      const destino = guardada || estado.actual || proyectoLibre() || estado.practicas[0];
      if (!destino) throw new Error('No hay prácticas disponibles para abrir el programa.');
      seleccionarPractica(destino.clave, p.bloques);
    } catch (e) { mensaje('No se pudo abrir el programa', e.message); }
  }

  // ---------- Envío al robot ----------
  async function buscarPuertos() {
    const sel = $('#selPuerto');
    sel.innerHTML = '<option>Buscando…</option>';
    try {
      const puertos = await Puente.listarPuertos();
      sel.innerHTML = '';
      if (!puertos.length) sel.innerHTML = '<option value="">No se encontró ninguna placa. ¿Está conectado el cable?</option>';
      puertos.forEach((p) => {
        const op = document.createElement('option');
        op.value = p.puerto; op.textContent = p.puerto + (p.placa ? ' — ' + p.placa : '');
        sel.appendChild(op);
      });
    } catch (e) {
      sel.innerHTML = '<option value="">—</option>';
      $('#logEnvio').textContent = e.message;
    }
  }

  async function abrirEnvio() {
    $('#logEnvio').textContent = '';
    $('#dlgEnviar').showModal();
    if (!Puente.esEscritorio) {
      $('#logEnvio').textContent = 'Para enviar el programa al robot hay que usar la aplicación de escritorio de MakerLab.';
      return;
    }
    await buscarPuertos();
  }

  async function confirmarEnvio() {
    const puerto = $('#selPuerto').value;
    if (!puerto) return;
    const log = $('#logEnvio');
    log.textContent = 'Preparando el programa…\n';
    $('#btnConfirmarEnvio').disabled = true;
    try {
      await Puente.enviarAlRobot(codigoArduino(), puerto);
      log.textContent += '\n¡Listo! El programa ya está en el robot. Desconectá el cable y encendelo.';
    } catch (e) {
      log.textContent += '\nNo se pudo enviar: ' + e.message;
    } finally {
      $('#btnConfirmarEnvio').disabled = false;
    }
  }
  Puente.alRecibir('robot.progreso', (linea) => {
    const log = $('#logEnvio');
    log.textContent += linea + '\n';
    log.scrollTop = log.scrollHeight;
  });

  // ---------- Mensajes ----------
  function mensaje(titulo, texto) {
    $('#msgTitulo').textContent = titulo;
    $('#msgTexto').textContent = texto;
    $('#dlgMensaje').showModal();
  }

  // ---------- Eventos de la interfaz ----------
  $('#btnEjecutar').addEventListener('click', ejecutar);
  $('#btnDetener').addEventListener('click', () => { sim.detener(); botonesEjecucion(false); });
  $('#btnReiniciar').addEventListener('click', () => { sim.reiniciar(); botonesEjecucion(false); espacio.highlightBlock(null); });
  $('#btnEnviar').addEventListener('click', abrirEnvio);
  $('#btnBuscarPuertos').addEventListener('click', buscarPuertos);
  $('#btnConfirmarEnvio').addEventListener('click', confirmarEnvio);
  $('#btnGuardar').addEventListener('click', guardarProyecto);
  $('#btnAbrir').addEventListener('click', abrirProyecto);
  $('#selPractica').addEventListener('change', (e) => seleccionarPractica(e.target.value));
  $('#btnAchicar').addEventListener('click', () => cambiarTamano(-1));
  $('#btnAgrandar').addEventListener('click', () => cambiarTamano(1));
  $('#selVelocidad').addEventListener('change', (e) => { sim.factor = Number(e.target.value); });

  document.querySelectorAll('.pestana').forEach((p) => p.addEventListener('click', () => {
    document.querySelectorAll('.pestana').forEach((q) => {
      q.classList.toggle('activa', q === p); q.setAttribute('aria-selected', q === p);
    });
    $('#vistaSim').hidden = p.dataset.pestana !== 'sim';
    $('#vistaCodigo').hidden = p.dataset.pestana !== 'codigo';
  }));

  document.querySelectorAll('.boton-robot').forEach((b) => {
    const poner = (v) => { sim.botones[b.dataset.boton] = v; b.classList.toggle('presionado', v); };
    b.addEventListener('pointerdown', () => poner(true));
    ['pointerup', 'pointerleave', 'pointercancel'].forEach((ev) => b.addEventListener(ev, () => poner(false)));
  });

  const menu = $('#menu');
  $('#btnMenu').addEventListener('click', (e) => { e.stopPropagation(); menu.hidden = !menu.hidden; });
  document.addEventListener('click', () => { menu.hidden = true; });
  menu.addEventListener('click', async (e) => {
    const accion = e.target.dataset.accion;
    try {
      if (accion === 'importar') {
        await agregarClase();
      } else if (accion === 'carpeta') {
        await Puente.abrirCarpetaClases();
      } else if (accion === 'acerca') {
        await acercaDe();
      }
    } catch (err) { mensaje('No se pudo completar la acción', err.message); }
  });

  document.addEventListener('keydown', (e) => {
    if (e.key === 'F5') { e.preventDefault(); if (!$('#btnEjecutar').disabled && !document.body.classList.contains('en-inicio')) ejecutar(); }
  });

  $('#btnInicio').addEventListener('click', () => mostrarInicio(true));
  $('#opSeguir').addEventListener('click', (e) => seleccionarPractica(e.currentTarget.dataset.clave));
  $('#opEntrar').addEventListener('click', () => verVistaInicio('clases'));
  $('#btnVolverInicio').addEventListener('click', () => verVistaInicio('principal'));
  $('#opLibre').addEventListener('click', () => { const l = proyectoLibre(); if (l) seleccionarPractica(l.clave); });
  $('#opAgregar').addEventListener('click', agregarClase);
  $('#opDisenar').addEventListener('click', () => mensaje('Diseñar una clase',
    'Esta opción todavía no está disponible. Mientras tanto, una clase nueva se puede crear copiando una carpeta de clase y editando sus archivos clase.json y practica.json (ver docs/formato-clases.md).'));
  $('#opAbrir').addEventListener('click', abrirProyecto);
  $('#opAcerca').addEventListener('click', acercaDe);

  // Tamaño guardado: se aplica al abrir; los bloques se escalan en la misma proporción.
  (function () { const t = tamano; tamano = 16; document.documentElement.style.fontSize = t + 'px'; aplicarTamano(t); })();

  // borradorActual lo usa la ventana de escritorio al cerrar (MainWindow.AlCerrar).
  window.MakerLab = { espacio, sim, estado, seleccionarPractica, ejecutar, codigoArduino, borradorActual, mostrarInicio };
  // El programa siempre arranca en la pantalla de inicio.
  mostrarInicio(true);
  cargarClases();
})();
