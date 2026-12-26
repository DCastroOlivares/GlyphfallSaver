using System;
using System.Text;

// Original texts written for this project: imaginary status reports, in the user's language.
// ">" marks a heading and "#" stands for a random digit.
static class Reports
{
    public static string Text { get { return Language.T(Spanish, English); } }

    public static string Fill(string text, Random random)
    {
        var filled = new StringBuilder(text);
        for (int i = 0; i < filled.Length; i++) if (filled[i] == '#') filled[i] = (char)('0' + random.Next(10));
        return filled.ToString();
    }

    const string Spanish =
        ">Informe de navegaci\u00F3n ####\n" +
        "Rumbo ###.# velocidad estable\nPosici\u00F3n fijada con tres balizas\nSin obst\u00E1culos en la ruta prevista\n" +
        "Llegada estimada en ##:##:##\nCorrecci\u00F3n de deriva: #.## grados\nPiloto autom\u00E1tico activado\n" +
        ">Estado de la nave\n" +
        "Casco \u00EDntegro al ## por ciento\nMotor principal en marcha\nMotor auxiliar en espera\n" +
        "Reserva de energ\u00EDa: ## por ciento\nTemperatura del n\u00FAcleo: ### grados\nPresi\u00F3n normal en cubierta #\n" +
        ">Comunicaciones\n" +
        "Se\u00F1al d\u00E9bil en el sector ##\nEnlace con la baliza perdido\nReintentando contacto...\n" +
        "Canal ## abierto\nMensaje recibido sin remitente\nDescifrando: ## por ciento\n" +
        ">Registro de a bordo ###\n" +
        "Tripulaci\u00F3n: ## a bordo\nCarga asegurada en bodega #\nCambio de guardia completado\n" +
        "Agua y aire para ## d\u00EDas\nTodo en calma esta noche\nFin de la transmisi\u00F3n";

    const string English =
        ">Navigation report ####\n" +
        "Heading ###.# speed steady\nPosition fixed on three beacons\nNo obstacles on the planned route\n" +
        "Estimated arrival in ##:##:##\nDrift correction: #.## degrees\nAutopilot engaged\n" +
        ">Vessel status\n" +
        "Hull intact at ## percent\nMain engine running\nAuxiliary engine on standby\n" +
        "Power reserve: ## percent\nCore temperature: ### degrees\nNormal pressure on deck #\n" +
        ">Communications\n" +
        "Weak signal in sector ##\nBeacon link lost\nRetrying contact...\n" +
        "Channel ## open\nMessage received, sender unknown\nDecoding: ## percent\n" +
        ">Ship's log ###\n" +
        "Crew: ## on board\nCargo secured in hold #\nWatch change completed\n" +
        "Water and air for ## days\nAll quiet tonight\nEnd of transmission";
}
