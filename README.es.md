# GlyphfallSaver

[English](README.md) | **Español**

Salvapantallas de escritura animada (lluvia de código y escritura élfica de fuego) para Windows 10 y 11. Un solo archivo C#, sin dependencias.

![Vista previa](vista-previa.png)

![Escritura élfica y texto propio](vista-tengwar.png)

## Compilar

Usa el compilador de .NET Framework que ya incluye Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
```

## Instalar

Guarda `GlyphfallSaver.scr` en una carpeta permanente, haz clic derecho sobre él y elige **Instalar**.
Si mueves o borras el archivo, Windows deja de mostrar el salvapantallas.

## Opciones

En *Configuración del protector de pantalla* > **Configuración**: eliges «Código clásico», «Grabado élfico» o «Personalizado».
Con «Personalizado» puedes ajustar: velocidad, densidad, tamaño de letra, dirección, estilo de aparición y desaparición (lluvia con estela, grabado suave o fuego con brasas), letras en cuadrícula o unidas como escritura (solo en horizontal), negrita y cursiva, texto (aleatorio, relato élfico original o el tuyo, con transcripción aproximada a Tengwar),
color de fondo, color de las letras (fijo, cambiante o arcoíris por letra), fuente (clásica, élfica o personalizada: del sistema o un archivo .ttf/.otf), caracteres (los de la fuente, binario, letras y números o propios) y lluvia en todos los monitores
o solo en el principal. La ventana muestra una vista previa en vivo.

La ventana aparece en español si Windows está en español, y en inglés con cualquier otro idioma.

La opción de fuente «Clásica» usa **Matrix Code NFI** si está instalada o si su archivo `.otf` está junto a `GlyphfallSaver.scr`;
si no, usa MS Gothic.

La opción «Élfica (Tengwar)» usa [Alcarin Tengwar](https://github.com/Tosche/Alcarin-Tengwar), de Toshi Omagari
(SIL Open Font License 1.1), si está instalada o junto al `.scr`.

Si falta una de estas fuentes, la ventana de ajustes permite descargar Alcarin Tengwar, abrir la web de Matrix Code NFI
y añadir el archivo descargado (también en `.zip`).

## Créditos

[Tengwar Artano](https://github.com/shankarsivarajan/TengwarArtano), de Shankar Sivarajan, con trazos de *Tengwar Annatar Italic*
de Johan Winge. Su repositorio no indica licencia; se incluye mientras ningún titular pida lo contrario.
Si eres titular de derechos y quieres que se retire, abre una incidencia.

[Matrix Code NFI](https://www.fontspace.com/matrix-code-nfi-font-f11467) © 2003
[Norfok Incredible Font Design](https://www.fontspace.com/matrix-code-nfi-font-f11467). Es gratuita para uso privado; el uso comercial requiere comprar una licencia al autor.
El proyecto no incluye Matrix Code NFI. Si una fuente no tiene katakana, elige «Letras y números».

## Licencia

[MIT](LICENSE), solo para el código. Las fuentes pertenecen a sus autores y no están cubiertas por esta licencia.
