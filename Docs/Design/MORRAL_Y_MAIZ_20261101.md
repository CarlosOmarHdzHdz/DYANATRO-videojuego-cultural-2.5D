# Revisión de morral, sprites y maíz — 1 de noviembre de 2026

El inventario usa una silueta de morral de tela: asa, solapa, herrajes, costuras,
trama y bordado lateral. La geometría es nativa de UI, sin ampliar una fotografía.
Conserva filtros, selección, desplazamiento, ingredientes y preparación de infusiones.
El escalado Expand permite mostrarlo completo en pantallas anchas y en 4:3.

Se reparan durante la importación los huecos diminutos de alfa encerrados en la
ropa de la caminata. Los PNG originales se conservan. La importación mantiene
píxeles sin filtro, sin mipmaps y sin compresión. El primer golpe sigue la vista
del protagonista; el arma no aparece en el origen al terminar la órbita durante
un salto. El agarre acompaña respiración y reacción al daño, y la hoja se lleva
fuera de las piernas al caminar.

El maíz conserva colisión sólida después de ejecutar los optimizadores. Su cápsula
tiene dimensiones en unidades del mundo, independientes de la escala del dibujo.
Dos golpes despejan una planta madura o joven; solo la madura entrega mazorcas.
La plantación manual y el rebrote automático esperan si el personaje ocupa el paso.
El efecto del golpe no mueve la planta ni su colisión. Los generadores de milpas
comparten ejes y separaciones. Atacar detiene el deslizamiento horizontal y conserva
la velocidad vertical del salto; los pasos requieren desplazamiento efectivo.

## Comprobaciones completadas en una copia del proyecto

- `XunjuuHerbalLearningValidation.Run`: PASS. Inventario, recetas, pausa, recuperación
  y capturas del morral en 16:9, 4:3, 16:10 y formato ultrapanorámico.
- `XunjuuWalkAnimationValidation.Run`: PASS. Ocho orientaciones, fases de caminata,
  ataques, saltos con y sin arma, respiración, daño, derrota y partículas. Incluye
  regresiones para huecos de alfa, primer golpe y fin de órbita en el aire.
- `XunjuuCornPassageValidation.Run`: PASS. Maíz generado en la escena principal,
  optimizadores activos, dos golpes mediante la consulta real del jugador,
  paso libre, protección de ocupación, rebrote y corte del tallo joven.
- Auditoría de fauna: seis atlas, 96 poses distintas y no vacías, alfa binario.
  Inspección visual de plantas, objetos y fotogramas renderizados del protagonista.

Evidencias: `output/qa/review-20261101/`. Los registros de Unity están en
`output/qa/`, con sufijo `20261101.log`. Estas comprobaciones no equivalen a una
partida completa de todas las misiones ni a una medición de rendimiento.
