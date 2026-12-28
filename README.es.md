# GlyphfallSaver

[English](README.md) | **Español**

Salvapantallas de escritura animada (lluvia de código, escritura élfica de fuego, informes holográficos, runas talladas en piedra, un terminal retro, una pantalla de hacker, una sesión de «vibe coding» y crónicas que se alejan entre las estrellas) para Windows 10 y 11. Escrito en C#, sin dependencias.

![Vista previa](images/vista-previa.png)

![Escritura élfica y texto propio](images/vista-tengwar.png)

![Holograma](images/vista-holograma.png)

![Runas de piedra](images/vista-runas.png)

![Terminal retro](images/vista-terminal.png)

![Hacker](images/vista-hacker.png)

![Vibe coding](images/vista-vibe.png)

![Crónica estelar](images/vista-cronica.png)

## Compilar

Usa el compilador de .NET Framework que ya incluye Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
```

`crear-instalador.ps1` genera además el instalador. El número de versión está al principio de `src/Program.cs`.

El código está en `src`: `Escenas` tiene un archivo por estilo, `Textos` los textos originales, `Fuentes` las fuentes y `Ventanas` las ventanas.

## Instalar

1. Descarga `GlyphfallSaver-…-Setup.exe` de la [última versión](https://github.com/DCastroOlivares/GlyphfallSaver/releases/latest) y ábrelo.
2. Pulsa **Instalar**. No pide permisos de administrador: se instala solo para tu usuario, con todas las fuentes menos Matrix Code NFI y Tengwar Artano.
3. Cambia el modo y los colores desde «GlyphfallSaver», en el menú Inicio.

El instalador no está firmado, así que Windows puede avisar de que no reconoce la aplicación. Para comprobar el archivo, compara su huella con la que aparece en la página de la versión: `Get-FileHash .\GlyphfallSaver-*-Setup.exe`.

Se quita desde *Aplicaciones instaladas* de Windows. Al quitarlo vuelve el salvapantallas que tenías antes y se borran los ajustes; las fuentes que hayas añadido tú se conservan en su carpeta.

### Sin instalador

Compílalo y guarda juntos `GlyphfallSaver.scr` y la carpeta `fonts` en un sitio permanente, haz clic derecho sobre el `.scr` y elige **Instalar**.
Si mueves o borras el archivo, Windows deja de mostrar el salvapantallas.

## Opciones

En *Configuración del protector de pantalla* > **Configuración**: eliges «Código clásico», «Grabado élfico», «Holograma», «Runas de piedra», «Terminal retro», «Hacker», «Vibe coding», «Crónica estelar» o «Personalizado».
«Crónica estelar» tiene dos variantes, cinematográfica y galáctica (en Aurebesh), y deja elegir el texto ahí mismo: crónicas que no se acaban, «Lorem ipsum», el tuyo o cualquiera de los demás.
Con «Personalizado» puedes reconstruir cualquiera de los otros modos y ajustar: velocidad, densidad, tamaño de letra, dirección, estilo de aparición y desaparición (lluvia con estela, grabado suave, fuego con brasas, holograma con parpadeos e interferencias sobre ambiente luminoso o fondo plano, runas que se tallan brillando en la piedra, monitor antiguo con líneas de barrido, cursor intermitente y pantalla curvada opcional, o escritorio con una a cuatro ventanas, donde se escribe código a toda velocidad o se conversa con un asistente que va cambiando un programa, con colores variados o tonos de uno solo, o texto en perspectiva que se aleja entre estrellas, con inclinación, cantidad de estrellas y nebulosa a elegir), letras en cuadrícula o unidas como escritura (solo en horizontal), negrita y cursiva, texto (aleatorio, relato élfico original, informes originales del holograma, versos originales de las runas, registros originales del terminal, «Lorem ipsum», programas inventados del hacker, charlas originales con el asistente, crónicas estelares originales o el tuyo, con un párrafo por línea y «>» delante de los títulos, con transcripción aproximada a Tengwar o a runas),
color de fondo (en el estilo de piedra, el tono de la roca), color de las letras (fijo, cambiante o arcoíris por letra), fuente (clásica, élfica, Aurebesh, runas, terminal, código, crónica o personalizada: del sistema o un archivo .ttf/.otf), caracteres (los de la fuente, binario, letras y números o propios) y si se muestra en todos los monitores
o solo en el principal. La ventana muestra una vista previa en vivo, y **Ver a pantalla completa** enseña lo elegido en tus monitores sin guardarlo. Al pie aparecen la versión, el autor y un enlace a este proyecto.

La ventana aparece en español si Windows está en español, y en inglés con cualquier otro idioma.

Los archivos de fuentes van en la carpeta `fonts`, junto a `GlyphfallSaver.scr`.

La opción de fuente «Clásica» usa **Matrix Code NFI** si está instalada o si su archivo `.otf` está en `fonts`;
si no, usa MS Gothic.

La opción «Élfica (Alcarin)» usa Alcarin Tengwar, incluida en este repositorio.

La opción «Élfica (Artano)» usa Tengwar Artano si está instalada o en `fonts`; si no, usa Alcarin Tengwar.

La opción «Holograma (Aurebesh)» usa Aurebesh AF, también incluida.

La opción «Piedra (runas)» usa Calligraphy Dragon Runes, también incluida.

La opción «Terminal (VT323)» usa VT323, también incluida.

La opción «Código (JetBrains Mono)» usa JetBrains Mono, también incluida.

La opción «Crónica (News Cycle)» usa News Cycle, también incluida.

Si falta una de estas fuentes, la ventana de ajustes permite descargar Alcarin Tengwar, Tengwar Artano, Aurebesh AF, Calligraphy Dragon Runes, VT323, JetBrains Mono o News Cycle, abrir la web de Matrix Code NFI
y añadir el archivo descargado (también en `.zip`).

## Créditos

[Alcarin Tengwar](https://github.com/Tosche/Alcarin-Tengwar), de Toshi Omagari, con la [SIL Open Font License 1.1](fonts/AlcarinTengwar-OFL.txt). Incluida.

[Tengwar Artano](https://github.com/shankarsivarajan/TengwarArtano), de Shankar Sivarajan, con trazos de *Tengwar Annatar Italic*
de Johan Winge. Su repositorio no indica licencia. No incluida.

[Aurebesh AF](https://aurekfonts.github.io/?font=AurebeshAF), de AurekFonts, cedida al dominio público (CC0). Incluida.

[Calligraphy Dragon Runes](https://fontlibrary.org/en/font/fountain-pen-dragon-runes), publicada por hiith con la
[SIL Open Font License 1.1](fonts/CalligraphyDragonRunes-OFL.txt). Incluida. El alfabeto que dibuja lo diseñó Bethesda Softworks.

[VT323](https://fonts.google.com/specimen/VT323), de Peter Hull, con la [SIL Open Font License 1.1](fonts/VT323-OFL.txt). Incluida.

[JetBrains Mono](https://github.com/JetBrains/JetBrainsMono), de JetBrains, con la [SIL Open Font License 1.1](fonts/JetBrainsMono-OFL.txt). Incluida.

[News Cycle](https://fonts.google.com/specimen/News+Cycle), de Nathan Willis, con la [SIL Open Font License 1.1](fonts/NewsCycle-OFL.txt). Incluida.

El modo «Hacker» es solo decorativo: sus programas, herramientas y datos son inventados, no se conecta a ninguna parte y las direcciones que muestra están reservadas para documentación.

En «Vibe coding», Nimbo es un asistente inventado: no hay ninguna IA detrás, y sus conversaciones, programas y dibujos son originales.

[Matrix Code NFI](https://www.fontspace.com/matrix-code-nfi-font-f11467) © 2003
[Norfok Incredible Font Design](https://www.fontspace.com/matrix-code-nfi-font-f11467). Es gratuita para uso privado; el uso comercial requiere comprar una licencia al autor.
El proyecto no incluye Matrix Code NFI. Si una fuente no tiene katakana, elige «Letras y números».

Proyecto no oficial, sin relación con Lucasfilm, Disney, Bethesda Softworks ni ningún otro titular de derechos, ni respaldo suyo.

## Licencia

[MIT](LICENSE) © 2026 Daniel Castro Olivares ([traducción al español](LICENCIA.md)), solo para el código. Las fuentes pertenecen a sus autores y no están cubiertas por esta licencia.
