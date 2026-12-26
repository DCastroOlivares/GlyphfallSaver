using System;
using System.Collections.Generic;

// Original stories put together at random, with invented places and people, in the user's language.
// {P} and {Q} are places, {O} what the story is about and {H} who sets out.
static class Chronicles
{
    static readonly string[][] Spanish =
    {
        new[] // places
        {
            "Osmera",
            "Tarsin",
            "Belquior",
            "Quelmar",
            "Ithren",
            "Solvane",
            "Maruk",
            "Orlaz",
            "Cendrel",
            "Umbrel",
            "Zafirel",
            "Drevane",
            "Lumiga",
            "Ankarel",
            "Norvex",
            "Hesperal",
        },
        new[] // what
        {
            "el faro de {P}",
            "el archivo hundido de {P}",
            "la \u00FAltima puerta de {P}",
            "el mapa de {P}",
            "la campana de {P}",
            "el invernadero de {P}",
            "el tren orbital de {P}",
            "la biblioteca flotante de {P}",
            "el observatorio de {P}",
            "el gran reloj de {P}",
            "el espejo de {P}",
            "la embajada vac\u00EDa de {P}",
            "el puente de {P}",
            "la orquesta de {P}",
        },
        new[] // who
        {
            "la cart\u00F3grafa Ilen Varo",
            "el relojero Teo Sarrat",
            "la contrabandista Bruna Quill",
            "el bot\u00E1nico Ivo Tamsin",
            "la piloto Sela Drun",
            "el farero Marek Oln",
            "la archivera Uma Festar",
            "el cocinero de a bordo Dario Venn",
            "la arque\u00F3loga Asha Corvel",
            "el cartero Lio Pardal",
            "la aprendiz Nim Ardoz",
            "el capit\u00E1n sin nave Oto Brusel",
        },
        new[] // how it begins
        {
            "Tras nueve inviernos de silencio, {O} ha vuelto a dar se\u00F1ales de vida.",
            "Alguien ha robado {O} y nadie se explica c\u00F3mo ha podido llev\u00E1rselo.",
            "Por tercera vez en un siglo, {O} ha cambiado de sitio sin avisar.",
            "Corren malos tiempos en el cintur\u00F3n de {Q}, y todas las miradas se vuelven hacia {O}.",
            "Hace cien a\u00F1os que hay paz, y toda ella depende de {O}.",
            "Las once lunas de {Q} han firmado una tregua con una sola condici\u00F3n: que nadie se acerque a {O}.",
            "Una se\u00F1al muy antigua cruza el vac\u00EDo. Dice venir de {O}, que todav\u00EDa no se ha construido.",
            "El consejo de {Q} ha puesto precio a {O}, y nadie ha preguntado por qu\u00E9.",
            "De un d\u00EDa para otro, {O} ha desaparecido de todos los mapas menos de uno.",
            "Cada noche, a la misma hora, {O} susurra un nombre distinto. Hoy ha dicho el de alguien que escuchaba.",
        },
        new[] // what people say
        {
            "Nadie en los puertos del borde recuerda qui\u00E9n guardaba la llave.",
            "Los mercaderes cierran sus puestos y las naves viajan con las luces apagadas.",
            "Los sabios discuten, los relojes se atrasan y el t\u00E9 se enfr\u00EDa en todas las estaciones.",
            "Los m\u00E1s viejos dicen que ya pas\u00F3 una vez, y luego cambian de tema.",
            "En {Q} lo celebran con fuegos artificiales, sin saber muy bien qu\u00E9 celebran.",
            "Los gremios piden calma, que es lo que piden siempre antes de salir corriendo.",
            "Las estrellas cercanas, por si acaso, brillan un poco menos.",
            "El \u00FAnico testigo es un robot de limpieza que se niega a declarar.",
        },
        new[] // who sets out
        {
            "{H} zarpa con una tripulaci\u00F3n prestada y un mapa que cambia cada noche.",
            "{H} acepta el encargo sin leer la letra peque\u00F1a, que ocupa cuarenta p\u00E1ginas.",
            "{H} encuentra la primera pista en el fondo de una taza de caf\u00E9.",
            "Desde un muelle olvidado, {H} pone rumbo a {Q} en una nave que solo gira a la izquierda.",
            "{H} es la \u00FAnica persona que sabe la verdad, y nadie le ha preguntado.",
            "Con tres monedas y una br\u00FAjula rota, {H} promete volver antes de la cena.",
            "{H} llevaba a\u00F1os esperando este momento y, aun as\u00ED, llega tarde.",
            "Contra todo consejo, {H} abre la carta que dec\u00EDa: no abrir.",
        },
        new[] // and with whom
        {
            "Le siguen tres naves sin bandera, siempre a la misma distancia.",
            "Le acompa\u00F1a un loro mec\u00E1nico que solo dice la verdad los martes.",
            "A su espalda, una flota entera apaga los motores para no hacer ruido.",
            "En su equipaje viaja un pasajero que no aparece en ninguna lista.",
            "El tiempo corre en su contra, y en {Q} corre m\u00E1s deprisa.",
            "Una voz en la radio le da indicaciones. Es su propia voz.",
            "Los cazadores de recompensas ya tienen su retrato, aunque muy poco favorecido.",
            "Solo hay un camino, y pasa por el lugar que jur\u00F3 no volver a pisar.",
        },
        new[] // how it is left
        {
            "Al otro lado de la niebla, algo ha aprendido a imitar las luces del puerto y llama a los barcos por su nombre",
            "Lo que nadie sospecha es que {o} lleva todo este tiempo esperando compa\u00F1\u00EDa",
            "Muy lejos de all\u00ED, una puerta que nunca tuvo cerradura acaba de cerrarse",
            "Pero el vac\u00EDo no est\u00E1 vac\u00EDo, y tiene muy buena memoria",
            "Y bajo las calles de {P}, despacio, algo enorme empieza a contar hacia atr\u00E1s",
            "Entretanto, la decimotercera estrella de {Q} se ha encendido, y solo hab\u00EDa doce",
            "Nadie ha ca\u00EDdo en la cuenta de que el mapa est\u00E1 dibujado por el otro lado",
            "En la \u00FAltima p\u00E1gina del cuaderno hay una fecha: la de ma\u00F1ana",
            "Porque hay secretos que se guardan solos, y este se ha cansado de hacerlo",
            "Y el silencio, por primera vez en siglos, responde",
        },
    };

    static readonly string[][] English =
    {
        new[] // places
        {
            "Osmera",
            "Tarsin",
            "Belquior",
            "Quelmar",
            "Ithren",
            "Solvane",
            "Maruk",
            "Orlaz",
            "Cendrel",
            "Umbrel",
            "Zafirel",
            "Drevane",
            "Lumiga",
            "Ankarel",
            "Norvex",
            "Hesperal",
        },
        new[] // what
        {
            "the lighthouse of {P}",
            "the sunken archive of {P}",
            "the last gate of {P}",
            "the map of {P}",
            "the bell of {P}",
            "the greenhouse of {P}",
            "the orbital train of {P}",
            "the floating library of {P}",
            "the observatory of {P}",
            "the great clock of {P}",
            "the mirror of {P}",
            "the empty embassy of {P}",
            "the bridge of {P}",
            "the orchestra of {P}",
        },
        new[] // who
        {
            "the mapmaker Ilen Varo",
            "the clockmaker Teo Sarrat",
            "the smuggler Bruna Quill",
            "the botanist Ivo Tamsin",
            "the pilot Sela Drun",
            "the lighthouse keeper Marek Oln",
            "the archivist Uma Festar",
            "the ship's cook Dario Venn",
            "the archaeologist Asha Corvel",
            "the mail carrier Lio Pardal",
            "the apprentice Nim Ardoz",
            "the shipless captain Oto Brusel",
        },
        new[] // how it begins
        {
            "After nine winters of silence, {O} has shown signs of life again.",
            "Someone has stolen {O}, and nobody can explain how it was carried away.",
            "For the third time in a century, {O} has moved without telling anyone.",
            "Times are hard in the belt of {Q}, and all eyes turn to {O}.",
            "There has been peace for a hundred years, and all of it depends on {O}.",
            "The eleven moons of {Q} have signed a truce with a single condition: nobody goes near {O}.",
            "A very old signal crosses the void. It claims to come from {O}, which has not been built yet.",
            "The council of {Q} has put a price on {O}, and nobody has asked why.",
            "Overnight, {O} has vanished from every map but one.",
            "Every night, at the same hour, {O} whispers a different name. Today it was the name of someone listening.",
        },
        new[] // what people say
        {
            "Nobody in the ports of the rim remembers who kept the key.",
            "Merchants close their stalls and ships travel with their lights off.",
            "Scholars argue, clocks run late and the tea grows cold on every station.",
            "The oldest say it happened once before, and then change the subject.",
            "In {Q} they celebrate with fireworks, not quite sure what they are celebrating.",
            "The guilds ask for calm, as they always do just before running away.",
            "The nearby stars, just in case, shine a little less.",
            "The only witness is a cleaning robot that refuses to testify.",
        },
        new[] // who sets out
        {
            "{H} sets sail with a borrowed crew and a map that changes every night.",
            "{H} takes the job without reading the small print, which is forty pages long.",
            "{H} finds the first clue at the bottom of a coffee cup.",
            "From a forgotten dock, {H} heads for {Q} in a ship that only turns left.",
            "{H} is the only one who knows the truth, and nobody has asked.",
            "With three coins and a broken compass, {H} promises to be back before dinner.",
            "{H} has waited years for this moment and still arrives late.",
            "Against all advice, {H} opens the letter that said: do not open.",
        },
        new[] // and with whom
        {
            "Three ships without a flag follow, always at the same distance.",
            "A mechanical parrot comes along. It only tells the truth on Tuesdays.",
            "Far behind, a whole fleet turns off its engines to make no noise.",
            "Among the luggage travels a passenger who is on no list.",
            "Time is running out, and in {Q} it runs faster.",
            "A voice on the radio gives directions. It is strangely familiar.",
            "The bounty hunters already have a portrait, though not a flattering one.",
            "There is only one way, and it crosses the one place best avoided.",
        },
        new[] // how it is left
        {
            "Beyond the fog, something has learned to imitate the harbor lights, and it calls the ships by name",
            "What nobody suspects is that {o} has been waiting for company all this time",
            "Far away, a door that never had a lock has just locked itself",
            "But the void is not empty, and it has a very good memory",
            "And under the streets of {P}, slowly, something huge begins to count down",
            "Meanwhile, the thirteenth star of {Q} has been lit, and there were only twelve",
            "Nobody has noticed that the map is drawn on the other side",
            "On the last page of the notebook there is a date: tomorrow",
            "Because some secrets keep themselves, and this one is tired of doing it",
            "And the silence, for the first time in centuries, answers",
        },
    };

    // A title, marked with ">", and three paragraphs.
    public static string[] Make(Random random)
    {
        string[][] words = Language.T("es", "en") == "es" ? Spanish : English;
        Func<int, string> any = list => words[list][random.Next(words[list].Length)];
        string place = any(0), other = any(0), thing = any(1).Replace("{P}", place), who = any(2);
        while (other == place) other = any(0);
        Func<string, string> fill = text =>
        {
            text = text.Replace("{O}", thing).Replace("{o}", thing).Replace("{P}", place).Replace("{Q}", other).Replace("{H}", who);
            text = text.Replace(" de el ", " del ").Replace(" a el ", " al ");
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        };
        return new[] { ">" + thing.ToUpperInvariant(), fill(any(3)) + " " + fill(any(4)), fill(any(5)) + " " + fill(any(6)), fill(any(7)) + "..." };
    }

    // Several of them, for the other styles.
    public static string Lines
    {
        get
        {
            var random = new Random(11);
            var lines = new List<string>();
            for (int i = 0; i < 6; i++) lines.AddRange(Make(random));
            return string.Join("\n", lines);
        }
    }
}
