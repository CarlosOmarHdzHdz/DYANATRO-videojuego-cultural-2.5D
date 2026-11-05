# Revisión de caminata y coherencia del personaje

Se revisaron las grabaciones del usuario del 3 de noviembre, 10:42:58 y 10:44:47. La primera mostraba pasos laterales y diagonales sin alternancia clara; la segunda mostraba el cambio entre la apariencia de caminata y las poses anteriores de puñetazo. El trabajo se realizó primero en la copia aislada de Unity. Los archivos se promovieron después de revisar sus capturas.

## Cambios

- La fila frontal aprobada conserva exactamente sus ocho celdas RGBA y sus puntos de sujeción originales.
- Se sustituyeron las caminatas de perfil, diagonales y espalda. Los pasos se registran con apoyo a la altura 116 dentro de cada celda de 128 píxeles; se conserva una escala constante por vista y un ciclo guiado por la distancia.
- Las diagonales se revisaron por fases. Se descartaron poses que repetían la pierna equivocada y se generó por separado la segunda mitad del ciclo. No se usó la mera existencia de ocho imágenes diferentes como prueba de una buena caminata.
- Se prepararon reposo y tres fases de ataque de una misma serie visual, con chaleco oscuro, camisa y pantalón claros, morral y cabello consistentes. Incluye puñetazo y poses con macuahuitl.
- Las palmas de las caminatas se registraron individualmente. Se eliminó la selección automática que confundía bordados, muñecas o la mano contraria con la palma que sostiene el arma. En una pose de espalda la mano está ocluida y su punto permanece detrás de la manga derecha.
- La inclinación del arma acompaña el brazo al avanzar y retroceder durante el paso, manteniendo el pivote en la mano.
- Se conservan la respiración en reposo, la pausa, el movimiento reducido y las mecánicas existentes. Las hojas anteriores siguen disponibles como respaldo. Esta revisión se centra en caminar, reposar y atacar; las poses de salto, daño y derrota conservan sus recursos anteriores.

## Verificación antes de promover

La última ejecución está en output/qa/motion-skin-final-20261103.log, con el marcador WALK ANIMATION PASS. Comprueba que los recursos nuevos están activos, conserva la fila frontal, valida 40 celdas de caminata, recorre las ocho direcciones y captura las ocho fases con y sin arma. También verifica las tres etapas de puñetazo y ataque equipado, la ausencia de arma visible durante el golpe a mano, las coordenadas de sujeción, el salto en ocho direcciones, los materiales de los sprites, la pausa, las partículas y la respiración.

La revisión visual está en Exports/Sprites_DYANATRO_20261103Revision. Incluye una hoja con las ocho direcciones, comparaciones entre reposo/caminata/golpe, ciclos GIF de cada dirección y transiciones reales renderizadas en Unity. Tools/Art/Review-DyanatroMotionRevision.py confirma además la coincidencia exacta de la fila frontal, el apoyo común de todos los cuadros y un cambio máximo de tres píxeles en la altura superior de la silueta. La respiración conserva sin cambios los píxeles de la parte inferior de los pies en seis casos: frente, perfil y espalda, con y sin arma.

Las pruebas y las capturas se realizaron en el editor en modo Play. No constituyen una prueba extensa de jugabilidad ni una validación de un ejecutable nuevo. La selección de poses y la revisión de las transiciones son parte de la comprobación visual, no una medida automática de naturalidad.

Se promovieron 17 archivos y se compararon sus hashes SHA-256 con la copia probada. Los archivos anteriores sustituidos se conservaron en output/qa/before-motion-skin-revision-20261103.

## Arte y reproducción

Los sprites fueron generados y corregidos con la herramienta integrada image_gen. Las referencias, variantes, guías y los prompts exactos están en Tools/Art/Source/Dyanatro20261103Correccion/Prompts.json y Prompts_adicionales.json. La preparación técnica reproducible está en Tools/Art/Prepare-DyanatroMotionRevision.py. Las variantes no seleccionadas se conservan con el material de origen, fuera de Assets.

La versión activa de las hojas y los manifiestos está en Assets/Resources/Sprites/Player/Dyanatro20261103Revision/. XunjuuCompleteSpriteAnimator.ArtSet.cs selecciona la serie nueva y conserva la carga de respaldo. El importador aplica alfa, píxeles sin filtro, ausencia de mipmaps y textura sin compresión a la nueva carpeta.
