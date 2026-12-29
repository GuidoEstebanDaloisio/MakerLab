# Cómo crear una clase para MakerLab

Una **clase** es un conjunto ordenado de **prácticas** para un robot. Toda
práctica pertenece a una clase, y una clase tiene al menos una práctica. Las
clases son la unidad que se comparte entre docentes.

## Estructura de una clase

Una clase es una carpeta con un archivo `clase.json` y una subcarpeta
`practicas`, con una carpeta por práctica:

```
mi-clase/
  clase.json
  practicas/
    01-primera/
      practica.json
      (imágenes u otros archivos, opcional)
    02-segunda/
      practica.json
```

Para crear una clase nueva:

1. En MakerLab, menú **⋯ → Abrir carpeta de clases**.
2. Copiá ahí una carpeta de clase existente (por ejemplo,
   `wwwroot/clases/introduccion-dave`), cambiale el nombre y cambiá el `id`
   de su `clase.json`.
3. Editá `clase.json` y los `practica.json` con el Bloc de notas y volvé a
   abrir MakerLab.

Para compartirla con otro docente, comprimí la carpeta de la clase en un
`.zip`. El otro docente la incorpora desde la pantalla de inicio con
**Agregar una clase**.

## Campos de `clase.json`

| Campo | Obligatorio | Descripción |
|---|---|---|
| `formato` | sí | Siempre `"makerlab-clase"`. |
| `version` | no | Versión del formato (hoy, `1`). |
| `id` | sí | Identificador único de la clase: minúsculas, números y guiones. Ej.: `"laberintos"`. |
| `titulo` | sí | Nombre de la clase. |
| `descripcion` | no | Qué se trabaja en la clase. Se muestra al elegir una clase. |
| `autor` | no | Quién creó la clase. |
| `robot` | no | Robot para el que está pensada la clase. Si falta, `"dave"`. |
| `orden` | no | Número para ordenar la lista de clases. |
| `practicas` | sí | Lista con el `id` de cada práctica, en el orden en que se hacen. Cada una tiene su carpeta en `practicas/` con el mismo nombre. |

## Campos de `practica.json`

| Campo | Obligatorio | Descripción |
|---|---|---|
| `formato` | sí | Siempre `"makerlab-practica"`. |
| `version` | no | Versión del formato (hoy, `1`). |
| `id` | sí | Identificador de la práctica: minúsculas, números y guiones. Tiene que coincidir con el nombre de su carpeta y con el que figura en `clase.json`. Solo tiene que ser único dentro de su clase. |
| `titulo` | sí | Nombre que ve el estudiante. |
| `autor` | no | Quién creó la práctica. |
| `objetivo` | no | Qué busca el docente que el estudiante aprenda (para el docente). |
| `consigna` | no | Texto que ve el estudiante. |
| `pistas` | no | Lista de pistas que se muestran a pedido. |
| `bloques` | sí | Bloques disponibles en la práctica (ver tabla). |
| `escenario` | no | Escenario del simulador (ver abajo). |
| `programaInicial` | no | Bloques con los que empieza la práctica (formato de Blockly). |

## Proyecto libre

El proyecto libre de cada robot no pertenece a ninguna clase: viene con
MakerLab en `wwwroot/robots/<robot>/proyecto-libre.json` y tiene el mismo
formato que una práctica. Se abre desde la pantalla de inicio.

## Compatibilidad con versiones anteriores

En versiones anteriores, cada práctica se llamaba «lección» (`leccion.json`,
formato `"makerlab-leccion"`) y no pertenecía a ninguna clase. MakerLab sigue
aceptando esos archivos:

- Un `.zip` con una sola lección se agrega como una clase nueva que contiene
  solo esa práctica.
- Las lecciones que estaban en `Documentos\MakerLab\Lecciones` se convierten
  en clases de una práctica al abrir MakerLab. La carpeta anterior no se borra.

### Bloques disponibles

| Valor | Bloque |
|---|---|
| `dave_paso` | avanzar / retroceder / girar un paso |
| `dave_mover`, `dave_detener` | empezar a moverse (los motores quedan encendidos) / detenerse |
| `dave_esperar` | esperar N segundos |
| `controls_repeat_ext` | repetir N veces |
| `dave_siempre` | repetir para siempre |
| `controls_whileUntil` | repetir mientras / hasta |
| `dave_si`, `dave_si_sino` | si… / si… si no (sin engranaje) |
| `dave_segun` | según el valor de… (dos casos y "en cualquier otro caso") |
| `dave_led`, `dave_sonido` | luces y buzzer |
| `dave_esperar_boton`, `dave_boton`, `dave_boton_numero` | botones |
| `dave_obstaculo`, `dave_distancia` | sensor ultrasónico |
| `dave_linea` | sensores de línea |
| `logic_compare`, `logic_operation`, `logic_negate`, `logic_boolean` | lógica |
| `math_number`, `math_arithmetic` | números |
| `variables` | categoría de variables |

### Escenario

Todas las medidas están en centímetros. El escenario mide por defecto 320 × 210 cm
y el origen (0, 0) es la esquina superior izquierda.

```json
"escenario": {
  "ancho": 320, "alto": 210,
  "robot": { "x": 40, "y": 105, "angulo": 0 },
  "meta": { "x": 280, "y": 105, "radio": 12, "detenerse": true, "texto": "META" },
  "marcas": [ { "x": 40, "y": 105, "texto": "A" } ],
  "obstaculos": [ { "x": 150, "y": 40, "ancho": 20, "alto": 130 } ],
  "lineas": [ [[20, 190], [300, 190]] ],
  "anchoLinea": 3
}
```

- `angulo`: 0 mira a la derecha, 90 hacia abajo, -90 hacia arriba, 180 a la izquierda.
- `meta.detenerse`: si es `true`, DAVE tiene que frenar dentro de la meta; si no, alcanza con pasar por ella.
- `verMedida`: si es `true`, el simulador dibuja una línea punteada desde el sensor ultrasónico hasta lo que está midiendo, con la distancia en centímetros. Sirve para que se vea qué mide el sensor (se usa en la práctica 8 de la clase de introducción).
- `lineas`: cada línea es una lista de puntos que se unen con una cinta negra.

Las prácticas escritas con los nombres anteriores `controls_if` y `controls_if_else` siguen funcionando: MakerLab los reemplaza por `dave_si` y `dave_si_sino`.

La categoría Números solo aparece si la práctica incluye `logic_compare`, `math_arithmetic` o `variables`: los demás bloques ya traen su número incorporado.
