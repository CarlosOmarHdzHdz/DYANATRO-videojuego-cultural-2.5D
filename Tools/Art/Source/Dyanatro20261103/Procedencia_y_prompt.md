# Caminata basada en referencias — 3 de noviembre de 2026

Referencias del usuario: caminando1.png, caminando2.png y caminando3.png. Se conservaron las tres imágenes en esta carpeta. Las dos primeras orientan las poses; la tercera orienta la apariencia de la caminata frontal. También se proporcionaron al generador el sprite y la hoja de locomoción actuales del protagonista.

Arte de origen: WalkFromReferences.png, generado con image_gen. No se usa directamente en Unity. Preparación técnica: Tools/Art/Prepare-DyanatroWalkReferences.py; recorte de celdas, registro de escala/suelo, paleta del personaje, alfa binario y puntos de sujeción. Exportación: Exports/Sprites_DYANATRO_20261103. Las animaciones de reposo, salto, ataque y daño conservan sus hojas anteriores.

## Prompt exacto

PRODUCTION PIXEL-ART SPRITESHEET EDIT / WALK-CYCLE RETARGET.
Use the first two attached pink mannequin sheets ONLY as anatomical motion/foot-placement references. Use the third attached sheet of the dressed front-view character as the eight-phase gait reference (low grounded steps and opposite arm swing). Use the fourth small sprite and fifth existing character atlas as the exact appearance/style/proportion reference for the current DYANATR’O protagonist. We are replacing ONLY his walking poses, not redesigning him. Same small adult chibi face/head-to-body proportions as the existing current atlas, same spiky dark brown hair, warm skin, cream rolled-sleeve shirt and loose cream trousers, opaque near-black/navy embroidered waistcoat, red waist sash, brown sandals, diagonal shoulder strap and small brown woven satchel. NO headband/bandana, NO weapon. All cloth opaque; no green holes or colored matte.

Create ONE usable transparent spritesheet with EXACTLY 8 columns and 5 rows, 40 individual full-body frames, with no titles, numbers, grid lines or extra images. Canvas aspect ratio 8:5 (for example 1280x800); each equal cell square. One figure centered in each cell with consistent scale, head size, costume and stable ground line. Each character fits entirely inside its own cell with clear transparent padding. Crisp pixel art, hard opaque outlines and flat pixel clusters with rich 64-color shading matching the current reference. Do not use smoothing, blur, sketchy lines or semi-transparent clothing. Background MUST be genuine transparent alpha.

ROW DIRECTIONS, TOP TO BOTTOM:
Row 1: FRONT, walking toward the viewer/screen south, face visible.
Row 2: FRONT-RIGHT three-quarter, walking toward screen lower right.
Row 3: RIGHT PROFILE, walking to screen right.
Row 4: BACK-RIGHT three-quarter, walking toward screen upper right.
Row 5: BACK, walking away toward screen north, back of hair and vest visible.
Keep every frame of a row in that exact same view; never turn during a row. Opposite directions will be mirrored in the game.

Each row is the SAME anatomically coherent eight-frame NORMAL WALK CYCLE, following the stepping poses and phase progression of the attached user guides:
1 left heel contacts forward / right leg trailing;
2 weight moves over left planted foot, right heel lifts;
3 right foot passes forward close beside left support ankle, knee flexed;
4 right foot swings modestly forward while left foot supports;
5 right heel contacts forward / left leg trailing (opposite of frame 1);
6 weight moves over right planted foot, left heel lifts;
7 left foot passes forward beside right support ankle, knee flexed;
8 left foot swings modestly forward, ready to loop seamlessly into frame 1.
Clear alternation of LEFT and RIGHT legs and opposite arm swings. Frames 1 and 5 MUST have opposite leading legs. Frames 3 and 7 MUST visibly have opposite passing legs. No repeating four images twice. All 8 frames per view genuinely different. This is walking, not running, kicking, marching or jumping. Keep knee lift low, planted soles level, slight vertical hip/shoulder bob of one or two game pixels. Maintain the same head-to-ground height across the cycle apart from this small authored bob; arms hang and swing naturally, never rigid fists. Satchel and sash move subtly with body motion, remaining attached.
Prioritize the supplied mannequin poses and the supplied front walk's grounded phase timing. Natural cyclic foot motion is the critical output. Keep the current game's clothing, face and pixel style completely consistent.
