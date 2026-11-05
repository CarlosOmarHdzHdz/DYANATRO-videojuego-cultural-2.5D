# Caminata y respiración de DYANATR’O

Se incorporó la caminata preparada a partir de caminando1.png, caminando2.png y caminando3.png. La hoja nueva contiene cinco vistas de ocho poses; las diagonales y perfiles izquierdos se reflejan para cubrir las ocho direcciones. Cada vista mantiene una escala constante y los apoyos se registran sobre el suelo. El ritmo continúa dependiendo de la distancia recorrida. La importación conserva píxeles sin filtro, sin compresión y con alfa binario. Los puntos de la mano pertenecen a cada pose. La hoja anterior permanece disponible como respaldo del cargador.

La respiración de reposo dura 3.2 segundos por ciclo y se aplica con y sin arma. Eleva ligeramente el pecho y los hombros y ensancha de forma sutil el torso. Los pies y la parte baja de las piernas permanecen quietos. Trece poses de reposo reciben una malla de 85 vértices, creada una sola vez durante el ciclo de actualización de Unity. Las coordenadas que sigue el arma aplican la misma deformación del cuerpo. No cambia la posición ni la escala del objeto físico del jugador. Se congela durante la pausa y se desactiva al seleccionar movimiento reducido.

## Archivos principales

- Assets/Scripts/Player/XunjuuCompleteSpriteAnimator.ArtSet.cs
- Assets/Scripts/Player/XunjuuCompleteSpriteAnimator.Breathing.cs
- Assets/Scripts/Player/XunjuuCompleteSpriteAnimator.cs
- Assets/Resources/XunjuuAtlasSprite.shader
- Assets/Resources/Sprites/Player/Dyanatro20261103/
- Assets/Editor/Importers/DyanatroCoherentSpriteImporter.cs

## Evidencia de verificación

Primero se probaron los cambios en la copia aislada output/qa/windows-20261016/project. El resultado aprobado está en output/qa/walk-breathing-ready-20261103.log, con el marcador WALK ANIMATION PASS. Se comprobaron la selección de la hoja nueva, 40 poses diferentes, las ocho direcciones, el ritmo por distancia, la sujeción del arma, los ataques, los saltos, el daño, la derrota, la pausa y el movimiento reducido. No se detectaron errores de compilación ni de shader en esta ejecución; permanecen advertencias de campos sin uso ya existentes.

Se capturaron ciclos de respiración desde frente, espalda y perfil, con y sin arma. Tools/Art/Review-DyanatroMotion.py compara las capturas renderizadas: en los seis casos el torso cambia y el 20% inferior de la silueta conserva exactamente los mismos píxeles. Es evidencia del renderizado del editor; no sustituye una revisión extensa de jugabilidad.

Las vistas previas están en Exports/Sprites_DYANATRO_20261103. La procedencia, las imágenes originales y el prompt se conservaron en Tools/Art/Source/Dyanatro20261103. La preparación técnica reproducible está en Tools/Art/Prepare-DyanatroWalkReferences.py. Los doce archivos de ejecución, importación, arte y validación promovidos se compararon por SHA-256 con la copia probada. Los archivos anteriores que se sustituyeron se respaldaron en output/qa/before-walk-breathing-20261103.

Referencia técnica de la malla: [Unity 6.3 — Sprite.OverrideGeometry](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/sprite/overridegeometry). Los vértices de entrada se expresan en píxeles relativos al rectángulo del sprite; Unity aplica el pivote y la conversión de unidades.
