/* Avisos sobre bloques que no llegan a hacer efecto.
 *
 * El caso más común: un bloque "empezar a girar" seguido directamente por
 * otro bloque de movimiento. El robot recibe la orden de girar y, en el
 * mismo instante, la de avanzar (o detenerse), así que el giro dura 0
 * segundos y no se ve. Es el mismo comportamiento que tiene DAVE de verdad,
 * por eso no se corrige solo: se le explica al estudiante qué pasa y qué
 * bloque le falta.
 *
 * - En el editor, el bloque queda marcado con el triángulo de advertencia de
 *   Blockly; al hacerle clic se lee la explicación.
 * - Al probar el programa, se abre esa explicación junto al bloque y el
 *   simulador muestra un aviso corto.
 */
(function () {
  'use strict';

  const MOVIMIENTO = new Set(['dave_mover', 'dave_paso', 'dave_detener']);
  const VERBO = { ADELANTE: 'avanzar', ATRAS: 'retroceder', IZQUIERDA: 'girar', DERECHA: 'girar' };

  function explicacion(bloque) {
    const verbo = VERBO[bloque.getFieldValue('DIR')] || 'moverse';
    // Renglones cortos: la burbuja de Blockly no corta el texto sola.
    return [
      `DAVE empieza a ${verbo}, pero enseguida`,
      'el bloque de abajo le da otra orden,',
      `así que no llega a ${verbo}.`,
      '',
      'Poné un bloque "esperar" debajo de este',
      `para decir cuántos segundos tiene que ${verbo}.`,
    ].join('\n');
  }

  /** Marca los bloques con problemas y los devuelve en orden de arriba hacia abajo. */
  function revisar(espacio) {
    const conProblema = [];
    espacio.getAllBlocks(true).forEach((b) => {
      if (b.type !== 'dave_mover') return;
      const siguiente = b.getNextBlock();
      const problema = !!siguiente && MOVIMIENTO.has(siguiente.type) && b.isEnabled();
      const texto = problema ? explicacion(b) : null;
      if (b.avisoMakerLab !== texto) {     // solo se toca el bloque si el aviso cambió
        b.setWarningText(texto);
        b.avisoMakerLab = texto;
      }
      if (problema) conProblema.push(b);
    });
    return conProblema;
  }

  /** Abre la explicación junto al primer bloque con problemas y devuelve un texto corto. */
  function mostrarPrimero(espacio) {
    const lista = revisar(espacio);
    if (!lista.length) return null;
    const b = lista[0];
    espacio.centerOnBlock(b.id);
    const icono = b.getIcon(Blockly.icons.IconType.WARNING);
    if (icono && icono.setBubbleVisible) icono.setBubbleVisible(true);
    const verbo = VERBO[b.getFieldValue('DIR')] || 'moverse';
    return `Ojo: hay un bloque "empezar a ${verbo}" que no llega a hacer efecto. ` +
      'Mirá el bloque marcado con el triángulo.';
  }

  function activar(espacio) {
    let temporizador = null;
    espacio.addChangeListener((e) => {
      if (e.isUiEvent) return;
      clearTimeout(temporizador);
      temporizador = setTimeout(() => revisar(espacio), 200);
    });
  }

  window.Avisos = { activar, revisar, mostrarPrimero, explicacion };
})();
