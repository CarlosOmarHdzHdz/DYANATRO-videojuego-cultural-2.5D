# DYANATR’O: Las sombras del olvido

Guion del prólogo y del cierre, conectado con las misiones implementadas.

La historia es ficticia. Su conflicto es la pérdida de vínculos con las palabras y los conocimientos del territorio. DYANATR’O decide reunirlos para regresar y compartirlos; el combate abre el paso, pero no sustituye ese aprendizaje.

## Prólogo

### 1. Lo que no debe callarse

Al volver por los caminos de su comunidad, DYANATR’O descubre que algunas palabras ya no se escuchan como antes. Recuerda lo aprendido en casa: la memoria vive cuando se comparte. Decide reunir lo que aún reconoce y volver para contarlo.

### 2. El olvido toma forma

En esta aventura, las historias que dejan de contarse se vuelven sombras. Cubren los senderos y dispersan a los animales. DYANATR’O comprende que vencerlas no bastará: también tendrá que reconocer las palabras y los saberes del territorio.

### 3. Cinco flores, cinco palabras

Una flor de memoria brilla junto al camino. Su bordado guarda una palabra. Hay cinco repartidas por el territorio: al reunirlas en su morral, DYANATR’O podrá conservarlas y dar el primer paso para volver a nombrar lo que lo rodea.

### 4. Aprender antes de avanzar

Más adelante encontrará seis animales que deberá registrar sin dañarlos. En el huerto aprenderá a distinguir las plantas y a preparar una infusión del juego. Cada aprendizaje lo ayudará a cuidar su recorrido antes de entrar en el claro de las sombras.

### 5. La promesa del regreso

Una presencia llamada Ocelotl guarda el último paso entre las sombras. DYANATR’O deberá abrir ese camino y regresar con las palabras y los conocimientos reunidos. Su promesa es sencilla: no dejarlos guardados en el morral, sino compartirlos.

## Desarrollo dentro del juego

| Momento | Acción implementada | Sentido dentro de la historia |
| --- | --- | --- |
| Preparar el recorrido | Caminar, saltar, practicar un golpe y abrir el morral | Aprender a actuar antes de iniciar la búsqueda. |
| Cinco flores de memoria | Recoger cinco flores y conservar sus palabras como objetos | Volver a nombrar lo que rodea al protagonista. |
| Seis especies | Registrar fauna con C sin atacarla | Reconocer a los habitantes del territorio y desbloquear sus fichas. |
| Saberes del huerto | Recolectar, consultar dos fichas, distinguir plantas y preparar una infusión | Aprender a cuidar y prepararse antes de continuar. |
| Cinco sombras | Usar el Macuahuitl tras aprender la preparación | Abrir el sendero; atacar fauna no hace avanzar esta parte. |
| Ocelotl | Enfrentar al antagonista ficticio con las capacidades obtenidas | Superar el último obstáculo del regreso. |
| Epílogo y ludoteca | Cerrar el relato y consultar las fichas descubiertas | Cumplir la promesa de compartir lo aprendido y seguir practicando. |

Las milpas, casas y caminos sitúan el viaje en un territorio habitado. El maíz es un recurso interactivo: despejar una planta abre el paso y la cosecha madura entrega mazorcas. No se añadió una misión obligatoria de maíz ni una recompensa que el código no contemple.

El morral conserva flores, ingredientes y preparados por separado. Preparar una infusión pertenece al sistema ficticio del juego; no transforma las flores de memoria en ingredientes ni representa una indicación médica.

## Epílogo

### 1. El sendero vuelve a abrirse

Al disiparse Ocelotl, las sombras dejan libre el camino. DYANATR’O conserva en su morral las palabras reunidas y recuerda las especies y las plantas que aprendió a reconocer. Ha llegado el momento de volver.

### 2. Lo aprendido necesita otras voces

Lo conseguido no queda en una victoria. DYANATR’O vuelve dispuesto a compartir las palabras y los conocimientos del recorrido. La memoria no termina con el viaje: continúa cuando alguien la escucha y la transmite.

### 3. El regreso es un comienzo

El camino de esta aventura queda abierto. En la ludoteca puedes volver a las fichas descubiertas y seguir practicando. Llevar lo aprendido a otras personas es la promesa que DYANATR’O trae de regreso.

## Presentación y controles

El relato se presenta dentro de Unity con imágenes del proyecto, cinco páginas iniciales y tres finales. No requiere video ni servicios externos. El paisaje llena el marco sin deformarse; se mantienen tipografía uniforme, contraste y texto visible.

- Espacio o →: continuar.
- ←: volver a la página anterior.
- A o el botón de lectura: activar o desactivar avance automático.
- Esc o el botón superior: omitir el relato.
- Movimiento reducido: mostrar el cambio de página sin fundido.

El epílogo espera a que se cierre el morral, la pausa, los ajustes o la ludoteca. La lectura no provoca un cambio de escena; al terminar abre la ludoteca si esa opción sigue activada en el Inspector.

## Fuente del texto y alcance

El texto se mantiene en `Assets/Scripts/Core/XunjuuNarrative.cs`. La presentación está en `Assets/Scripts/UI/XunjuuIllustratedPrologue.cs`. Las transiciones de misión toman sus mensajes de la misma fuente narrativa.

Se conservan las mecánicas y el orden existentes. No se incorporaron personajes que deban aparecer en el mapa, nuevas traducciones al mazahua ni afirmaciones históricas sobre Ocelotl o las flores de memoria. La pérdida cultural se trata como el conflicto de esta ficción; ganar el juego no se presenta como haber preservado por sí solo una cultura.

## Verificación del 3 de noviembre de 2026

Las pruebas se realizaron en una copia del proyecto antes de integrar los cambios. Se verificaron las cinco páginas iniciales, texto e imágenes, retroceso y salto del relato, encuadres 4:3 y ultrapanorámico, y orientación de la guía.

Una segunda prueba recorrió los eventos reales de flores, capturas, identificación, receta, derrota de enemigos y jefe final; comprobó también la recuperación de salud, la conservación de las flores y las tres páginas del epílogo. Abrir el morral durante el tutorial ya permite terminar ese paso aun con el mundo pausado.

Estas son comprobaciones programáticas del flujo y revisión visual de pantallas; no sustituyen una partida completa de un usuario ni una medición de rendimiento.

La revisión de interfaces y de la lección del huerto también pasó con
`XunjuuHerbalLearningValidation.Run`: selección de objetos, receta, recuperación
gradual, avisos y pantallas de distintos formatos. Las evidencias del relato
actualizado están en `output/qa/narrative-review-20261103/`.
