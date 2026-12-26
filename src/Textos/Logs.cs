using System.Collections.Generic;

// Text for the retro terminal: the logs of imaginary, forgotten installations, in the user's language.
// "=" starts a session with its title, ">" is a command, "|" fills the gap with dots, "~" dumps some memory and "#" is a random digit.
static class Logs
{
    public static string Text { get { return Language.T(Spanish, English); } }

    // The same logs for the styles that only write lines, where ">" marks a heading.
    public static string Lines
    {
        get
        {
            var lines = new List<string>();
            foreach (string line in Text.Split('\n'))
                if (line != "" && line[0] != '~' && line[0] != '>') lines.Add(line[0] == '=' ? ">" + line.Substring(1) : line.Replace("|", ": "));
            return string.Join("\n", lines);
        }
    }

    const string Spanish =
        "=ESTACI\u00D3N METEOROL\u00D3GICA 04 - TERMINAL DE GUARDIA\nMemoria: 64 KB   Reloj: 03:17   Operador: ninguno\n\n" +
        ">revisar estado\nGenerador auxiliar|correcto\nAntena norte|sin se\u00F1al\nDep\u00F3sito de agua|## %\nPuerta exterior|cerrada\n\n" +
        ">leer diario\nD\u00EDa 212. Ha vuelto a nevar sobre los paneles.\nLa radio repite una melod\u00EDa que nadie emite.\nDejo la luz del pasillo encendida, por si acaso.\n\n" +
        ">volcar memoria\n~\nVolcado completo. No se han encontrado errores.\n" +
        "=ARCHIVO COMARCAL - CONSULTA DE FICHAS\nFichas en cinta: 48###   \u00DAltima visita: hace 19 a\u00F1os\n\n" +
        ">buscar jard\u00EDn\nFicha 12##|plano del invernadero\nFicha 27##|semillas sin catalogar\nFicha 31##|p\u00E1gina arrancada\n\n" +
        ">abrir nota al margen\nQuien ordene esto despu\u00E9s de m\u00ED: riega el limonero.\nSigue vivo junto a la ventana del segundo piso.\n\n" +
        ">verificar cinta\n~\nCinta legible. Se recomienda hacer una copia.\n" +
        "=CENTRAL DEL VALLE - TURNO DE NOCHE\nCarga de la red: ## %   Turbinas en marcha: 1 de 3\n\n" +
        ">listar avisos\nTurbina 2|parada por limpieza\nCompuerta sur|abierta a medias\nFarolas del pueblo|encendidas\nConsumo del pueblo|0.0# kW\n\n" +
        ">leer parte de guardia\nNo queda nadie, pero las farolas se encienden igual.\nAyer una de ellas parpade\u00F3 tres veces. Respond\u00ED.\n\n" +
        ">probar rel\u00E9s\n~\nTodos los rel\u00E9s responden.\n" +
        "=OBSERVATORIO DEL CERRO - CONTROL DE C\u00DAPULA\nCielo: despejado   Viento: ## km/h   C\u00FApula: abierta\n\n" +
        ">apuntar telescopio\nAscensi\u00F3n recta|1#h 2#m\nDeclinaci\u00F3n|+3# grados\nSeguimiento|activado\n\n" +
        ">leer cuaderno\nNoche 1###. La estrella variable vuelve a su hora.\nEs la \u00FAnica que nunca ha faltado a una cita.\nCaf\u00E9 fr\u00EDo. Buen cielo.\n\n" +
        ">guardar exposici\u00F3n\n~\nImagen guardada en la cinta ##.\n" +
        "=INVERNADERO AUTOM\u00C1TICO 12 - MANTENIMIENTO\nTemperatura: 2# grados   Humedad: ## %   Personal: 0\n\n" +
        ">informe de cultivos\nTomates|maduros\nHelechos|fuera de control\nLimonero|en flor\nRobot de riego|atascado en el pasillo 3\n\n" +
        ">leer mensajes\nMensaje 1 de 1: vuelvo en una semana, no toqu\u00E9is nada.\nRecibido hace 4### d\u00EDas.\n\n" +
        ">reiniciar robot\n~\nRobot en marcha. Los helechos no han dado permiso.";

    const string English =
        "=WEATHER STATION 04 - WATCH TERMINAL\nMemory: 64 KB   Clock: 03:17   Operator: none\n\n" +
        ">check status\nAuxiliary generator|ok\nNorth antenna|no signal\nWater tank|## %\nOuter door|closed\n\n" +
        ">read diary\nDay 212. Snow has covered the panels again.\nThe radio repeats a tune that nobody is sending.\nI leave the corridor light on, just in case.\n\n" +
        ">dump memory\n~\nDump complete. No errors found.\n" +
        "=COUNTY ARCHIVE - CARD LOOKUP\nCards on tape: 48###   Last visitor: 19 years ago\n\n" +
        ">search garden\nCard 12##|greenhouse plans\nCard 27##|seeds, not catalogued\nCard 31##|page torn out\n\n" +
        ">open margin note\nTo whoever sorts this after me: water the lemon tree.\nIt is still alive by the second floor window.\n\n" +
        ">verify tape\n~\nTape is readable. Making a copy is advised.\n" +
        "=VALLEY POWER HOUSE - NIGHT SHIFT\nGrid load: ## %   Turbines running: 1 of 3\n\n" +
        ">list notices\nTurbine 2|stopped for cleaning\nSouth sluice|half open\nVillage street lamps|on\nVillage usage|0.0# kW\n\n" +
        ">read shift log\nNobody is left, but the lamps still come on.\nLast night one of them blinked three times. I answered.\n\n" +
        ">test relays\n~\nAll relays are responding.\n" +
        "=HILLTOP OBSERVATORY - DOME CONTROL\nSky: clear   Wind: ## km/h   Dome: open\n\n" +
        ">point telescope\nRight ascension|1#h 2#m\nDeclination|+3# degrees\nTracking|on\n\n" +
        ">read notebook\nNight 1###. The variable star is back on time.\nIt is the only one that has never missed a date.\nCold coffee. Good sky.\n\n" +
        ">save exposure\n~\nImage saved to tape ##.\n" +
        "=AUTOMATIC GREENHOUSE 12 - MAINTENANCE\nTemperature: 2# degrees   Humidity: ## %   Staff: 0\n\n" +
        ">crop report\nTomatoes|ripe\nFerns|out of control\nLemon tree|in bloom\nWatering robot|stuck in aisle 3\n\n" +
        ">read messages\nMessage 1 of 1: back in a week, do not touch anything.\nReceived 4### days ago.\n\n" +
        ">restart robot\n~\nRobot running. The ferns did not give permission.";
}
