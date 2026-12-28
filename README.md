# GlyphfallSaver

**English** | [Español](README.es.md)

Animated writing screensaver (falling code, Elvish script traced by fire, holographic reports, runes carved in stone, a retro terminal, a hacker's screen, a vibe coding session and chronicles that drift away among the stars) for Windows 10 and 11. Written in C#, no dependencies.

![Preview](images/vista-previa.png)

![Elvish script and custom text](images/vista-tengwar.png)

![Hologram](images/vista-holograma.png)

![Stone runes](images/vista-runas.png)

![Retro terminal](images/vista-terminal.png)

![Hacker](images/vista-hacker.png)

![Vibe coding](images/vista-vibe.png)

![Star chronicle](images/vista-cronica.png)

## Build

It uses the .NET Framework compiler that already ships with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
```

`crear-instalador.ps1` also builds the installer. The version number is at the beginning of `src/Program.cs`.

The code is in `src`: `Escenas` has one file per style, `Textos` the original texts, `Fuentes` the fonts and `Ventanas` the windows.

## Install

1. Download `GlyphfallSaver-…-Setup.exe` from the [latest release](https://github.com/DCastroOlivares/GlyphfallSaver/releases/latest) and open it.
2. Press **Install**. It needs no administrator rights: it is installed only for your user, with every font except Matrix Code NFI and Tengwar Artano.
3. Change the mode and the colors from "GlyphfallSaver" in the Start menu.

The installer is not signed, so Windows may warn that it does not recognize the app. To check the file, compare its hash with the one on the release page: `Get-FileHash .\GlyphfallSaver-*-Setup.exe`.

Remove it from *Installed apps* in Windows. That brings back the screensaver you had before and deletes the settings; fonts you added yourself stay in their folder.

### Without the installer

Build it and keep `GlyphfallSaver.scr` and the `fonts` folder together in a permanent place, right-click it and choose **Install**.
If you move or delete the file, Windows stops showing the screensaver.

## Options

In *Screen Saver Settings* > **Settings**, choose "Classic code", "Elvish engraving", "Hologram", "Stone runes", "Retro terminal", "Hacker", "Vibe coding", "Star chronicle" or "Custom".
"Star chronicle" comes in two variants, cinematic and galactic (in Aurebesh), and lets you choose its text right there: endless chronicles, "Lorem ipsum", your own or any of the others.
"Custom" can recreate any of the other modes and lets you adjust:

- **Motion:** speed, density and direction.
- **Style:** rain with a trail, soft engraving, fire with embers, a hologram with flicker and interference on a lit or plain backdrop, glowing runes that carve themselves in stone, an old monitor with scan lines, a blinking cursor and an optionally curved screen, a desktop with one to four windows, where code is typed at full speed or an assistant keeps changing a program as you ask, in varied colors or tones of a single one, or text in perspective that drifts away among stars, with adjustable tilt, number of stars and nebula.
- **Letters:** size, bold, italic, and spacing on a grid or joined like handwriting (horizontal only).
- **Color:** background (the tint of the rock in the stone style), and letters in a single color, cycling, or a rainbow with one color per letter.
- **Font:** classic, Elvish, Aurebesh, stone runes, terminal, code, chronicle, or custom (a system font or a .ttf/.otf file).
- **Text:** random, an original Elvish tale, original hologram reports, original verses for the runes, original terminal logs, "Lorem ipsum", invented hacker programs, original chats with the assistant, original star chronicles, or your own (one paragraph per line, titles starting with ">"), with an approximate transcription into Tengwar or runes.
- **Characters:** those of the font, binary, letters and numbers, or your own.

You can also show it on every monitor or only on the main one. The window has a live preview, and **View full screen** shows your current choices on your monitors without saving them. The version, the author and a link to this project are at the bottom.

The window appears in Spanish if Windows is in Spanish, and in English for any other language.

## Fonts

Font files go in the `fonts` folder, next to `GlyphfallSaver.scr`.

- **Classic** uses Matrix Code NFI if it is installed or its `.otf` file is in `fonts`; otherwise it uses MS Gothic.
- **Elvish (Alcarin)** uses Alcarin Tengwar, which is included in this repository.
- **Elvish (Artano)** uses Tengwar Artano if it is installed or in `fonts`; otherwise it uses Alcarin Tengwar.
- **Hologram (Aurebesh)** uses Aurebesh AF, also included.
- **Stone (runes)** uses Calligraphy Dragon Runes, also included.
- **Terminal (VT323)** uses VT323, also included.
- **Code (JetBrains Mono)** uses JetBrains Mono, also included.
- **Chronicle (News Cycle)** uses News Cycle, also included.

If a font is missing, the settings window lets you download Alcarin Tengwar, Tengwar Artano, Aurebesh AF, Calligraphy Dragon Runes, VT323, JetBrains Mono or News Cycle, open the Matrix Code NFI website,
and add a file you have downloaded (`.zip` works too). If a font has no katakana, choose "Letters and numbers".

## Credits

- [Alcarin Tengwar](https://github.com/Tosche/Alcarin-Tengwar) by Toshi Omagari, [SIL Open Font License 1.1](fonts/AlcarinTengwar-OFL.txt). Included.
- [Aurebesh AF](https://aurekfonts.github.io/?font=AurebeshAF) by AurekFonts, dedicated to the public domain (CC0). Included.
- [Calligraphy Dragon Runes](https://fontlibrary.org/en/font/fountain-pen-dragon-runes), published by hiith under the
  [SIL Open Font License 1.1](fonts/CalligraphyDragonRunes-OFL.txt). Included. The alphabet it draws was designed by Bethesda Softworks.
- [VT323](https://fonts.google.com/specimen/VT323) by Peter Hull, [SIL Open Font License 1.1](fonts/VT323-OFL.txt). Included.
- [JetBrains Mono](https://github.com/JetBrains/JetBrainsMono) by JetBrains, [SIL Open Font License 1.1](fonts/JetBrainsMono-OFL.txt). Included.
- [News Cycle](https://fonts.google.com/specimen/News+Cycle) by Nathan Willis, [SIL Open Font License 1.1](fonts/NewsCycle-OFL.txt). Included.
- [Tengwar Artano](https://github.com/shankarsivarajan/TengwarArtano) by Shankar Sivarajan, with glyphs from Johan Winge's *Tengwar Annatar Italic*.
  Its repository states no license. Not included.
- [Matrix Code NFI](https://www.fontspace.com/matrix-code-nfi-font-f11467) © 2003 Norfok Incredible Font Design.
  Free for private use; commercial use requires buying a license from the author. Not included.

The "Hacker" mode is only decoration: its programs, tools and data are invented, it never connects to anything, and the addresses it shows are reserved for documentation.

In "Vibe coding", Nimbo is an invented assistant: there is no AI behind it, and its conversations, programs and drawings are original.

This is an unofficial project, not affiliated with or endorsed by Lucasfilm, Disney, Bethesda Softworks or any other rights holder.

## License

[MIT](LICENSE) © 2026 Daniel Castro Olivares ([Spanish translation](LICENCIA.md)), for the code only. The fonts belong to their authors and are not covered by this license.
