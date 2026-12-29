# Glosario de MakerLab

Términos que usan la interfaz, la documentación y el informe. La última
columna indica el nombre que usan el código y los archivos.

| Término | Qué es | Nombre en código o archivos |
|---|---|---|
| **Clase** | Conjunto ordenado de prácticas sobre un tema, pensado para un robot. Toda práctica pertenece a una clase, y una clase tiene al menos una práctica. Es la unidad que se comparte entre docentes. Ejemplo: «Introducción a la robótica con DAVE». | `clase.json`, formato `makerlab-clase`, `RepositorioClases` |
| **Práctica** | Ejercicio con una consigna, un escenario y los bloques habilitados. Es la unidad de trabajo del estudiante. | `practicas/<id>/practica.json`, formato `makerlab-practica` |
| **Proyecto libre** | Práctica sin meta ni consigna fija, con todos los bloques del robot, para que el estudiante invente su propio programa. Hay uno por robot, viene con MakerLab y no pertenece a ninguna clase. Se abre desde la pantalla de inicio. | `robots/<robot>/proyecto-libre.json` |
| **Clase incluida / agregada** | Origen de una clase: incluida si viene con MakerLab; agregada si la sumó un docente desde un .zip o copiándola en la carpeta de clases. | `origen: "incluida"` / `"agregada"` |
| **Robot** | Robot para el que está pensada una clase. Hoy, DAVE. | Campo `robot` (`"dave"`) |
| **Escenario** | Superficie del simulador donde se mueve el robot, medida en centímetros, con sus elementos. | Campo `escenario` |
| **Elementos del escenario** | Meta, marcas (A, B…), obstáculos y líneas negras. | `meta`, `marcas`, `obstaculos`, `lineas` |
| **Consigna** | Texto que lee el estudiante: qué tiene que lograr. | Campo `consigna` |
| **Objetivo** | Lo que el docente busca que el estudiante aprenda con la práctica. | Campo `objetivo` |
| **Pistas** | Ayudas que el estudiante abre a pedido con «Necesito una pista». | Campo `pistas` |
| **Programa** | Lo que el estudiante arma con bloques debajo de «Al iniciar el robot». | — |
| **Programa guardado** | Archivo `.makerlab` con el programa de una práctica, que el estudiante guarda y vuelve a abrir. | Formato `makerlab-proyecto` (se conserva para abrir los archivos anteriores) |
| **Borrador** | Copia automática del programa de cada práctica. Permite «Seguir donde quedé». | `AlmacenBorradores`; se identifica como `clase.práctica` |
| **Probar** | Ejecutar el programa en el simulador. | `ejecutar` |
| **Enviar al robot** | Compilar el programa y cargarlo en la placa del robot por USB. | `robot.subir`, `CargadorArduino` |
| **Tablero** | Panel debajo del simulador con el reloj del programa y los componentes que usa la práctica. | Clase CSS `.tablero` |
| **Al iniciar el robot** | Bloque obligatorio de arranque: el programa empieza debajo de él. | `dave_inicio` |
| **Lección** | Nombre anterior de la práctica. Ya no se usa; MakerLab solo lo reconoce para abrir archivos de versiones anteriores. | `leccion.json`, formato `makerlab-leccion` |
