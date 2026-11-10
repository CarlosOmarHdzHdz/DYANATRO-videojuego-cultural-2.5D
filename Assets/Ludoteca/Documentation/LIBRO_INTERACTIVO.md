# Ludoteca como libro interactivo

El contenido funciona dentro de Unity con recursos locales: portadilla, índice de ocho secciones, papel, cantos de hojas, lomo, folios y separadores. Las transiciones usan tiempo sin escala y respetan la opción de reducir movimiento. La cámara sigue activa mientras el mundo queda pausado.

## Contenido

- **Lengua:** 63 entradas seleccionadas con palabra mazahua, significado en español, búsqueda en ambos idiomas, índice A–Z por significado, paginación y enlace a la grabación de la fuente. Las letras sin entradas aparecen desactivadas. Se conserva la posesión en formas como «boca (su)». No es un diccionario exhaustivo de la lengua.
- **Cultura:** once capítulos con lectura desplazable, preguntas de reflexión y enlaces documentales. Se presentan los orígenes como un problema histórico abierto y se distinguen el pasado documentado, las interpretaciones y la ficción de DYANATR’O.
- **Galería:** veinte fotografías documentadas, anverso y reverso, contexto, autoría, licencia y enlace a la ficha original. Se cargan bajo demanda y se reutilizan los sprites ya abiertos.
- Se conservan fauna, herbolaria, memorama, sopa de letras, quiz y evaluación.

## Pronunciación: alcance y créditos

Las entradas remiten a **Mazahua Talking Dictionary (2013)**, producido por Verónica Fidencio Núñez, Gregory D. S. Anderson, K. David Harrison y Anna Luisa Daigneault. Voz acreditada: Verónica Fidencio Núñez. Fuente: <https://talkingdictionary.swarthmore.edu/mazahua/?lang=es>.

El botón **ESCUCHAR EN LA FUENTE** abre la ficha pública correspondiente en el navegador y requiere internet. El aviso del diccionario reserva los derechos de sus grabaciones; **no se descargan, incluyen ni redistribuyen los audios**. No se emplea síntesis de voz en español ni una pronunciación inventada. La lectura de entradas funciona sin conexión. Las grafías son las de la fuente; las fichas no identifican localidad y variante, por lo que no se atribuyen automáticamente a San Felipe del Progreso ni se mezclan con el vocabulario de otros recursos.

## Fuentes de historia y contexto

- INPI, *Atlas de los Pueblos Indígenas de México*, «Mazahuas: Etnografía»: <https://atlas.inpi.gob.mx/mazahuas-etnografia/>.
- CEDIPIEM, «Historia»: <https://cedipiem.edomex.gob.mx/historia_mazahua>.
- «Otomíes y mazahuas de Michoacán, siglos XV–XVII: Trazos de una historia», *Tzintzun* (2012): <https://www.scielo.org.mx/scielo.php?pid=S0188-28722012000100002&script=sci_arttext>.
- *En el cruce de los caminos. Etnografía mazahua*, vol. I, apartado 2.3: <https://cieps.edomex.gob.mx/sites/cieps.edomex.gob.mx/files/files/00000001%20mazahuas_CHICO1.pdf>.
- UNAM, *Los mazahuas en la revolución mexicana y postrevolución*: <https://tesiunamdocumentos.dgb.unam.mx/ptd2024/abr_jun/0857601/0857601_A8.pdf>.
- CEDIPIEM, «Usos y Costumbres», «Actividades Económicas» y «Vestimenta»: <https://cedipiem.edomex.gob.mx/usos_costumbres_mazahua>, <https://cedipiem.edomex.gob.mx/actividades_mazahua>, <https://cedipiem.edomex.gob.mx/vestimenta_mazahua>.
- Secretaría de Cultura, Sistema de Información Cultural, «Mazahuas»: <https://sic.cultura.gob.mx/ficha.php?table=grupo_etnico&table_id=8>.
- INALI, *Catálogo de las Lenguas Indígenas Nacionales: mazahua*: <https://www.inali.gob.mx/sitios/clin-inali/html/l_mazahua.html>.

La historia es una síntesis educativa con fuentes, no una investigación exhaustiva ni un testimonio comunitario. No se atribuyen significados universales a motivos textiles ni se presentan ceremonias modernas como vestigios prehispánicos. La ficción del juego no se presenta como historia real.

## Fotografías

Ver **GALERIA_ATRIBUCIONES.json** para los veinte archivos: autoría, licencia, URL original, página de Commons y modificaciones. Las imágenes se redimensionaron para la interfaz. Se conservan las atribuciones y las obligaciones de cada licencia CC BY / CC BY-SA. Las fotografías con ShareAlike conservan esa licencia, independientemente del código del juego. Las fotografías antiguas de indumentaria muestran eventos específicos; no representan a todas las comunidades.

## Edición

Los datos están separados de la presentación en `Resources/Ludoteca/Book/dictionary.json`, `history.json` y `gallery.json`. Los componentes nuevos están en `XunjuuLudotecaBrowser.Book.cs`; los textos utilizan la misma familia tipográfica del juego, con un atlas dinámico para conservar vocales nasales y signos. La evaluación guarda sus respuestas como antes, sin modificar el formato de datos del juego.
