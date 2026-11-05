# Fluidez al explorar y coherencia del protagonista

La revisión del 5 de noviembre de 2026 corrige picos de generación al avanzar y la mezcla de apariencias entre caminar, saltar, recibir daño y caer. Las pruebas se ejecutaron en una copia aislada del proyecto con Unity 6000.3.11f1 antes de incorporar los nuevos atlas a Assets.

## Vegetación y colisiones

- Se conserva la cobertura inicial de 81 zonas de 20 m y el mismo contenido de cada zona. La generación se divide en pasos con un presupuesto objetivo de 1.25 ms, separando también la creación de las dos mallas. Las llamadas individuales de Unity no son interrumpibles; el presupuesto no es un límite absoluto de tiempo de fotograma.
- Las zonas terminadas se muestran completas. Al avanzar, las zonas lejanas se desactivan y se conservan en una caché de hasta 160 entradas. Las menos recientes se retiran al alcanzar ese límite. Regresar a zonas recientes reutiliza sus mallas y objetos.
- El plan de generación se actualiza al cambiar de celda. Permanecer quieto no reconstruye el terreno. La carga inicial puede completarse durante el menú; la generación posterior se detiene durante la pausa.
- Retirar una zona destruye únicamente sus mallas de pradera y camino. Los troncos, tocones y arbustos conservan sus modelos compartidos; antes se destruían por error las mallas de todos los hijos.
- Los accesos a las casas incluyen límites espaciales para descartar consultas lejanas. Se mantiene la comprobación precisa de los segmentos cercanos y las mismas reservas de casas, milpas, caminos y huerto.
- La revisión de reservas de árboles se repite cuando cambian las reservas o los árboles convertidos. El optimizador reconoce conversiones a 3D posteriores a su caché inicial y mantiene apagados el sprite y el collider sustituidos.

## Sprites del protagonista

La carpeta activa es `Assets/Resources/Sprites/Player/Dyanatro20261105Coherencia/`. La caminata revisada, los reposos y el arma dibujada conservan sus recursos anteriores. Las tres primeras columnas de ataque de cada vista se mantienen píxel por píxel.

Se incorporan 25 poses de reacción: cinco vistas por cinco fases, con salto ascendente, descenso, daño, inicio de caída y caída completa. Se prepararon con image_gen usando como referencia las poses actuales y la misma paleta, con camisa y pantalón claros, chaleco oscuro, morral y cabello consistentes. El material fuente y el prompt se conservan en `Tools/Art/Source/Dyanatro20261105Coherencia/`; la normalización reproducible está en `Tools/Art/Prepare-DyanatroReactions.py`.

La escala es común entre poses, con celdas de 128 px y apoyo a la altura 116. Agacharse o caer cambia la postura sin estirarla hasta la altura de pie. El alfa es binario y la importación usa Point, sin mipmaps ni compresión. La serie nueva evita cargar la hoja antigua de salto. El arma se sujeta al punto registrado de la mano durante el salto y el daño; su inclinación la coloca fuera de la cara. Al caer se oculta el equipo que quedaría flotando. El destello temporal de daño se conserva como respuesta de combate.

## Verificaciones y mediciones

Los resultados completos, con hashes de los archivos comparados, están en `output/qa/verificacion-fluidez-skin-20261105.json`.

| Medición de CPU | Antes | Después |
| --- | ---: | ---: |
| Mayor paso de generación medido | 25.2354 ms | 1.2727 ms |
| Trabajo medio total por zona, seis muestras | 15.44195 ms | 1.98512 ms |
| 6144 consultas de caminos | 716.8221 ms | 8.6752 ms |
| Malla compartida después de retirar una zona | Destruida | Conservada |

Son mediciones del componente en el editor, con la misma escena y puntos de muestra. No equivalen a FPS del ejecutable ni garantizan ausencia de tirones en todo equipo. El contador de asignaciones de Mono informó cero en ambas ejecuciones y no se utiliza como evidencia de ausencia de asignaciones.

- `output/qa/exploration-verified-20261105.log`: EXPLORATION STREAMING PASS. Comprueba 8192 comparaciones de reservas frente al recorrido preciso, cobertura, avance y regreso, reutilización, ausencia de reconstrucción al quedarse quieto, pausa, propiedad de mallas y límite de caché. El recorrido amplio construyó 288 zonas, reutilizó 65 y retiró 128, manteniendo 160 en caché.
- `output/qa/coherent-motion-verified-20261105.log`: WALK ANIMATION PASS. Conserva la caminata frontal aprobada y revisa las ocho direcciones, fases, ataques, arma, salto, respiración, pausa, movimiento reducido, partículas, daño y caída. Incluye 80 capturas de reacciones con y sin arma.
- `output/qa/settlement-final-20261105.log`: SETTLEMENT VALIDATION PASS. Comprueba 18 casas, 10 milpas, 19 accesos, 500 plantas de maíz y 24 plantas medicinales de seis especies dentro del huerto, además de las reservas y la coherencia de escala.

Las comparaciones visuales están en `Exports/Sprites_DYANATRO_20261105Coherencia/`. Los recursos históricos se conservan. No se modificaron las escenas ni los prefabs para esta revisión. Para aplicar los recursos nuevos a una sesión ya iniciada, hay que detener y volver a iniciar Play.
