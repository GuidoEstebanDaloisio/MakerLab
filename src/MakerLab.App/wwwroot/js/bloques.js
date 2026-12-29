/* Definición de los bloques de MakerLab y armado de la caja de herramientas.
 *
 * Los bloques están en castellano y pensados para estudiantes que recién
 * empiezan. Cada práctica indica qué bloques se habilitan, de modo que el
 * estudiante solo ve lo que ya aprendió más lo nuevo de esa clase.
 */
(function () {
  'use strict';

  const COLORES = {
    inicio: '#c9a227',
    movimiento: '#3a7bd5',
    tiempo: '#8e5bd1',
    control: '#e8772e',
    lucesSonido: '#c94f9b',
    sensores: '#1f9e99',
    logica: '#5b8c3a',
    numeros: '#5a6578',
    variables: '#d65a5a',
  };

  // Números con coma o con punto: los chicos escriben "0,5" igual que en la
  // escuela. Blockly, en cambio, toma la coma como separador de miles y
  // convertía "0,5" en 5. Acá la coma se toma como decimal, y los números se
  // muestran con coma.
  (function () {
    const FN = Blockly.FieldNumber.prototype;
    const validar = FN.doClassValidation_;
    FN.doClassValidation_ = function (valor) {
      if (typeof valor === 'string') valor = valor.trim().replace(/,/g, '.');
      return validar.call(this, valor);
    };
    FN.getText_ = function () {
      const v = this.getValue();
      return v === null || v === undefined ? null : String(v).replace('.', ',');
    };
    FN.getEditorText_ = function (v) { return String(v).replace('.', ','); };
  })();

  const DIRECCIONES = [
    ['avanzar', 'ADELANTE'],
    ['retroceder', 'ATRAS'],
    ['girar a la izquierda', 'IZQUIERDA'],
    ['girar a la derecha', 'DERECHA'],
  ];

  // Íconos de Lucide (ver iconos.js). Van al principio de cada bloque, en
  // blanco, en lugar de los emojis que se usaban antes.
  const ICONO_DIRECCION = { ADELANTE: 'arrow-up', ATRAS: 'arrow-down', IZQUIERDA: 'rotate-ccw', DERECHA: 'rotate-cw' };
  const icono = (nombre, campo) => Object.assign(
    { type: 'field_image', src: Iconos.uri(nombre), width: 18, height: 18, alt: '' },
    campo ? { name: campo } : {});

  // En los bloques de movimiento el ícono cambia según la dirección elegida.
  Blockly.Extensions.register('icono_direccion', function () {
    const imagen = this.getField('ICONO');
    const poner = (dir) => { if (ICONO_DIRECCION[dir]) imagen.setValue(Iconos.uri(ICONO_DIRECCION[dir])); return dir; };
    this.getField('DIR').setValidator(poner);
    poner(this.getFieldValue('DIR'));
  });

  const BOTONES = [['1', '1'], ['2', '2']];

  Blockly.common.defineBlocksWithJsonArray([
    {
      type: 'dave_inicio',
      message0: '%1 Al iniciar el robot',
      args0: [icono('play')],
      nextStatement: null,
      colour: COLORES.inicio,
      tooltip: 'Todo lo que pongas debajo de este bloque es el programa de DAVE.',
      hat: 'cap',
    },
    {
      type: 'dave_paso',
      message0: '%1 %2 un paso',
      args0: [icono('arrow-up', 'ICONO'), { type: 'field_dropdown', name: 'DIR', options: DIRECCIONES }],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.movimiento,
      extensions: ['icono_direccion'],
      tooltip: 'DAVE se mueve durante 1 segundo y se detiene.',
    },
    {
      type: 'dave_mover',
      message0: '%1 empezar a %2',
      args0: [icono('arrow-up', 'ICONO'), { type: 'field_dropdown', name: 'DIR', options: DIRECCIONES }],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.movimiento,
      extensions: ['icono_direccion'],
      tooltip: 'DAVE empieza a moverse y sigue así hasta que otro bloque le dé una orden nueva. Para decidir cuánto dura el movimiento, poné un bloque "esperar" debajo.',
    },
    {
      type: 'dave_detener',
      message0: '%1 detenerse',
      args0: [icono('hand')],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.movimiento,
      tooltip: 'Apaga los dos motores.',
    },
    {
      type: 'dave_esperar',
      message0: '%1 esperar %2 segundos',
      args0: [icono('hourglass'), { type: 'field_number', name: 'SEG', value: 1, min: 0, max: 60, precision: 0.1 }],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.tiempo,
      tooltip: 'El programa espera. Si los motores estaban encendidos, DAVE sigue moviéndose mientras espera.',
    },
    {
      type: 'dave_siempre',
      message0: '%1 repetir para siempre %2 %3',
      args0: [icono('infinity'), { type: 'input_dummy' }, { type: 'input_statement', name: 'HACER' }],
      previousStatement: null,
      colour: COLORES.control,
      tooltip: 'Repite los bloques de adentro sin parar.',
    },
    // Decisiones: bloques fijos, sin el engranaje (mutador) de Blockly, para
    // que se usen arrastrando como cualquier otro bloque.
    {
      type: 'dave_si',
      message0: '%1 si %2 entonces',
      args0: [icono('circle-help'), { type: 'input_value', name: 'COND', check: 'Boolean' }],
      message1: 'hacer %1',
      args1: [{ type: 'input_statement', name: 'HACER' }],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.control,
      tooltip: 'Si la condición se cumple, DAVE hace los bloques de adentro. Si no, los saltea.',
    },
    {
      type: 'dave_si_sino',
      message0: '%1 si %2 entonces',
      args0: [icono('circle-help'), { type: 'input_value', name: 'COND', check: 'Boolean' }],
      message1: 'hacer %1',
      args1: [{ type: 'input_statement', name: 'HACER' }],
      message2: 'si no %1',
      args2: [{ type: 'input_statement', name: 'SINO' }],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.control,
      tooltip: 'Si la condición se cumple, DAVE hace los bloques de arriba; si no, los de abajo.',
    },
    {
      type: 'dave_segun',
      message0: '%1 según el valor de %2',
      args0: [icono('split'), { type: 'input_value', name: 'VALOR', check: 'Number' }],
      message1: 'cuando vale %1 %2',
      args1: [{ type: 'field_number', name: 'C1', value: 1, precision: 1 }, { type: 'input_statement', name: 'HACER1' }],
      message2: 'cuando vale %1 %2',
      args2: [{ type: 'field_number', name: 'C2', value: 2, precision: 1 }, { type: 'input_statement', name: 'HACER2' }],
      message3: 'en cualquier otro caso %1',
      args3: [{ type: 'input_statement', name: 'OTRO' }],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.control,
      tooltip: 'Elige qué hacer según un número: hace solo los bloques del caso que coincide. Si ninguno coincide, hace los de "en cualquier otro caso".',
    },
    {
      type: 'dave_led',
      message0: '%1 %2 %3',
      args0: [
        icono('lightbulb'),
        { type: 'field_dropdown', name: 'ACCION', options: [['encender', 'ON'], ['apagar', 'OFF']] },
        {
          type: 'field_dropdown', name: 'LED', options: [
            ['LED verde', 'VERDE'], ['LED amarillo', 'AMARILLO'], ['LED rojo', 'ROJO'],
            ['LED azul', 'AZUL'], ['luces blancas', 'BLANCAS'],
          ],
        },
      ],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.lucesSonido,
      tooltip: 'Prende o apaga una luz del robot.',
    },
    {
      type: 'dave_sonido',
      message0: '%1 hacer sonar un tono %2 durante %3 segundos',
      args0: [
        icono('volume-2'),
        { type: 'field_dropdown', name: 'TONO', options: [['grave', 'GRAVE'], ['medio', 'MEDIO'], ['agudo', 'AGUDO']] },
        { type: 'field_number', name: 'SEG', value: 0.5, min: 0.1, max: 10, precision: 0.1 },
      ],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.lucesSonido,
      tooltip: 'Hace sonar el buzzer.',
    },
    {
      type: 'dave_boton',
      message0: '%1 botón %2 presionado',
      args0: [icono('circle-dot'), { type: 'field_dropdown', name: 'BOTON', options: BOTONES }],
      output: 'Boolean',
      colour: COLORES.sensores,
      tooltip: 'Es verdadero mientras el botón está apretado.',
    },
    {
      type: 'dave_boton_numero',
      message0: '%1 número del botón presionado',
      args0: [icono('circle-dot')],
      output: 'Number',
      colour: COLORES.sensores,
      tooltip: 'Vale 1 o 2 según el botón que esté apretado, y 0 si no hay ninguno.',
    },
    {
      type: 'dave_esperar_boton',
      message0: '%1 esperar a que presionen el botón %2',
      args0: [icono('pointer'), { type: 'field_dropdown', name: 'BOTON', options: BOTONES }],
      previousStatement: null,
      nextStatement: null,
      colour: COLORES.sensores,
      tooltip: 'El programa se queda esperando hasta que alguien apriete el botón.',
    },
    {
      type: 'dave_distancia',
      message0: '%1 distancia al obstáculo (cm)',
      args0: [icono('ruler')],
      output: 'Number',
      colour: COLORES.sensores,
      tooltip: 'Lo que mide el sensor ultrasónico, en centímetros.',
    },
    {
      type: 'dave_obstaculo',
      message0: '%1 %2 un obstáculo a menos de %3 cm',
      args0: [
        icono('brick-wall'),
        // "no hay" es la condición opuesta. Los proyectos guardados antes de
        // que existiera esta opción se abren con "hay".
        { type: 'field_dropdown', name: 'HAY', options: [['hay', 'SI'], ['no hay', 'NO']] },
        { type: 'field_number', name: 'CM', value: 20, min: 2, max: 300, precision: 1 }],
      output: 'Boolean',
      colour: COLORES.sensores,
      tooltip: 'Con "hay": es verdadero si el sensor ultrasónico detecta algo más cerca que esa distancia. Con "no hay": es verdadero si el camino está libre hasta esa distancia.',
    },
    {
      type: 'dave_linea',
      message0: '%1 el sensor %2 ve la línea',
      args0: [icono('spline'), { type: 'field_dropdown', name: 'LADO', options: [['izquierdo', 'IZQ'], ['derecho', 'DER']] }],
      output: 'Boolean',
      colour: COLORES.sensores,
      tooltip: 'Es verdadero si el sensor infrarrojo está sobre la línea negra.',
    },
  ]);

  // Tema: los bloques estándar de Blockly toman los colores de MakerLab.
  const tema = Blockly.Theme.defineTheme('makerlab', {
    base: Blockly.Themes.Classic,
    blockStyles: {
      loop_blocks: { colourPrimary: COLORES.control },
      logic_blocks: { colourPrimary: COLORES.logica },
      math_blocks: { colourPrimary: COLORES.numeros },
      variable_blocks: { colourPrimary: COLORES.variables },
    },
    componentStyles: {
      workspaceBackgroundColour: '#fbfaf7',
      toolboxBackgroundColour: '#ffffff',
      toolboxForegroundColour: '#1d2433',
      flyoutBackgroundColour: '#eeebe3',
      flyoutOpacity: 1,
      scrollbarColour: '#c9c3b5',
    },
    fontStyle: { family: '"Segoe UI", system-ui, Arial, sans-serif', weight: '600', size: 12 },
    startHats: true,
  });

  // Catálogo de bloques por categoría, en el orden en que aparecen.
  const num = (n) => ({ shadow: { type: 'math_number', fields: { NUM: n } } });
  const CATALOGO = [
    { nombre: 'Movimiento', color: COLORES.movimiento, bloques: [
      { type: 'dave_paso' }, { type: 'dave_mover' }, { type: 'dave_detener' },
    ] },
    { nombre: 'Tiempo', color: COLORES.tiempo, bloques: [{ type: 'dave_esperar' }] },
    { nombre: 'Repetir y decidir', color: COLORES.control, bloques: [
      { type: 'controls_repeat_ext', inputs: { TIMES: num(4) } },
      { type: 'dave_siempre' },
      { type: 'controls_whileUntil' },
      { type: 'dave_si' },
      { type: 'dave_si_sino' },
      { type: 'dave_segun' },
    ] },
    { nombre: 'Luces y sonido', color: COLORES.lucesSonido, bloques: [
      { type: 'dave_led' }, { type: 'dave_sonido' },
    ] },
    { nombre: 'Sensores', color: COLORES.sensores, bloques: [
      { type: 'dave_esperar_boton' }, { type: 'dave_boton' }, { type: 'dave_boton_numero' }, { type: 'dave_obstaculo' },
      { type: 'dave_distancia' }, { type: 'dave_linea' },
    ] },
    { nombre: 'Lógica', color: COLORES.logica, bloques: [
      { type: 'logic_compare' }, { type: 'logic_operation' }, { type: 'logic_negate' }, { type: 'logic_boolean' },
    ] },
    { nombre: 'Números', color: COLORES.numeros, bloques: [
      { type: 'math_number' }, { type: 'math_arithmetic', inputs: { A: num(1), B: num(1) } },
    ] },
  ];

  /**
   * Arma la caja de herramientas con los bloques que habilita la práctica.
   * Un bloque se habilita si su tipo figura en `permitidos`. La palabra
   * "variables" habilita la categoría de variables.
   */
  function construirCajaHerramientas(permitidos) {
    // Lecciones escritas antes de los bloques de decisión fijos: "controls_if"
    // habilita "si" y "controls_if_else" habilita "si / si no".
    const EQUIVALENTES = { controls_if: 'dave_si', controls_if_else: 'dave_si_sino' };
    const ok = new Set(permitidos.map((b) => EQUIVALENTES[b] || b));
    // El bloque suelto de número solo sirve para completar comparaciones,
    // cuentas o variables. Los demás bloques ya traen su número incorporado,
    // así que en las prácticas sin esos bloques la categoría Números no aparece.
    if (!['logic_compare', 'math_arithmetic', 'variables'].some((b) => ok.has(b))) ok.delete('math_number');
    const contenidos = [];
    for (const cat of CATALOGO) {
      const bloques = cat.bloques
        .filter((b) => ok.has(b.type))
        .map((b) => Object.assign({ kind: 'block' }, b));
      if (bloques.length) contenidos.push({ kind: 'category', name: cat.nombre, colour: cat.color, contents: bloques });
    }
    if (ok.has('variables')) {
      contenidos.push({ kind: 'category', name: 'Variables', colour: COLORES.variables, custom: 'VARIABLE' });
    }
    return { kind: 'categoryToolbox', contents: contenidos };
  }

  // Casos del bloque "según": un valor repetido solo cuenta la primera vez
  // (en C++ dos "case" iguales no compilan).
  function casosSegun(bloque) {
    const vistos = new Set(), casos = [];
    [1, 2].forEach((i) => {
      const v = Math.trunc(Number(bloque.getFieldValue('C' + i)));
      if (!vistos.has(v)) { vistos.add(v); casos.push([v, 'HACER' + i]); }
    });
    return casos;
  }

  window.Bloques = { tema, construirCajaHerramientas, COLORES, casosSegun };
})();
