/* Encastre más fácil de los bloques de valor (condiciones, sensores, números).
 *
 * Blockly solo encastra un bloque de valor en un hueco si el borde izquierdo
 * del bloque (su conector) queda a menos de unos 28 px del hueco. A un chico
 * le resulta natural soltar el bloque "encima" del hueco, con cualquier parte,
 * y ahí Blockly no lo toma.
 *
 * Este módulo amplía la búsqueda: si Blockly no encuentra dónde encastrar,
 * se busca un hueco libre que quede debajo del bloque arrastrado. Sirve el
 * hueco si el bloque lo tapa en parte y el centro vertical del bloque cae a
 * la altura del hueco. Si hay varios, gana el que más tapa el bloque.
 * La vista previa (la sombra donde va a caer) y el encastre los sigue haciendo
 * Blockly, así que el comportamiento es el mismo de siempre.
 */
(function () {
  'use strict';

  const Estrategia = Blockly.dragging && Blockly.dragging.BlockDragStrategy;
  if (!Estrategia || !Estrategia.prototype.getConnectionCandidate) {
    console.warn('arrastre.js: esta versión de Blockly no permite ampliar el encastre');
    return;
  }

  const ANCHO_HUECO_VACIO = 48;   // unidades del espacio de trabajo (sin zoom)
  const ALTO_HUECO = 40;

  const original = Estrategia.prototype.getConnectionCandidate;

  Estrategia.prototype.getConnectionCandidate = function (bloque, delta) {
    const candidato = original.call(this, bloque, delta);
    if (candidato) return candidato;
    const salida = bloque.outputConnection;
    if (!salida || !this.startLoc) return null;
    return huecoDebajo(this, bloque, salida, delta);
  };

  function huecoDebajo(estrategia, bloque, salida, delta) {
    const ws = bloque.workspace;
    const verificador = ws.connectionChecker;
    const tam = bloque.getHeightWidth();
    const x = estrategia.startLoc.x + delta.x;
    const y = estrategia.startLoc.y + delta.y;
    const centroY = y + Math.min(tam.height, ALTO_HUECO) / 2;
    const propios = new Set(bloque.getDescendants(false));

    let mejor = null;
    for (const otro of ws.getAllBlocks(false)) {
      if (propios.has(otro) || otro.isInsertionMarker() || otro.isShadow()) continue;
      for (const entrada of otro.inputList) {
        const con = entrada.connection;
        if (!con || con.type !== Blockly.ConnectionType.INPUT_VALUE || !entrada.isVisible()) continue;
        const ocupante = con.targetBlock();
        if (ocupante && !ocupante.isShadow() && !ocupante.isInsertionMarker()) continue;
        const ancho = ocupante && !ocupante.isInsertionMarker() ? ocupante.getHeightWidth().width : ANCHO_HUECO_VACIO;
        // Rectángulo del hueco, a partir del punto de conexión.
        const hx = con.x, hy = con.y;
        if (centroY < hy - 4 || centroY > hy + ALTO_HUECO + 4) continue;
        const solape = Math.min(x + tam.width, hx + ancho) - Math.max(x, hx);
        if (solape <= 0) continue;
        if (!verificador.canConnect(salida, con, true, Infinity)) continue;
        if (!mejor || solape > mejor.solape) mejor = { solape, con };
      }
    }
    if (!mejor) return null;
    return { local: salida, neighbour: mejor.con, distance: salida.distanceFrom(mejor.con) };
  }
})();
