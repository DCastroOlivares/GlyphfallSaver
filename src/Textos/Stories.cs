using System;
using System.Collections.Generic;

// Conversations with an invented assistant about four invented programs, written for this project, in the user's language.
// "=" starts a story: folder, what is counted and how many at each stage. ">" asks, "~" thinks, "<" answers, "[" plans, "x" ends a step,
// "?" reads a file, "@" changes one ("-" and "+" lines), "T" runs the tests ("v" passes, "!" fails) and "*" moves the program to a stage.
static class Stories
{
    public static string[] All { get { return Language.T(Spanish, English).Split(new[] { "\n%\n" }, StringSplitOptions.None); } }

    // Only what they say to each other, for the other styles; ">" marks a heading.
    public static string Lines
    {
        get
        {
            var lines = new List<string>();
            foreach (string story in All)
                foreach (string line in story.Split('\n'))
                    if (line[0] == '>' || line[0] == '<') lines.Add(line[0] == '<' ? line.Substring(1) : line);
            return string.Join("\n", lines);
        }
    }

    const string Spanish =
        "=macetas-perez|gatos|0,0,1,1,14\n>haz que el bot\u00F3n sea m\u00E1s alegre\n~Consultando con el bot\u00F3n\n<Entendido: ahora mismo el bot\u00F3n es gris y se le nota.\n" +
        "[Averiguar por qu\u00E9 est\u00E1 triste|Darle color y esquinas redondas|Comprobar que sonr\u00EDe\n?tienda/boton.css|18 l\u00EDneas, 0 alegr\u00EDa\n" +
        "x\n@tienda/boton.css\n-background: gray;\n-border-radius: 0;\n+background: linear-gradient(pink, gold);\n+border-radius: 999px;\n" +
        "+animation: saltito 0.8s infinite;\n*1\nx\nT\nvel bot\u00F3n se puede pulsar\nvel bot\u00F3n sonr\u00EDe\nx\n<Listo. El bot\u00F3n da saltitos. No he preguntado por qu\u00E9.\n" +
        ">genial. ahora a\u00F1ade un gato\n~Buscando un gato disponible\n[Dibujar un gato|Sentarlo encima del bot\u00F3n|Que no tire nada\n" +
        "@tienda/gato.js\n+export function gato(sitio) {\n+  const michi = dibujar(\"gato\", { siesta: true });\n+  sitio.encima(michi);\n" +
        "+}\n*2\nx\nx\nT\nvhay un gato\n!el gato no tira las macetas\n~Negociando con el gato\n@tienda/gato.js\n-  sitio.encima(michi);\n" +
        "+  sitio.encima(michi, { lejosDe: \"macetas\" });\nT\nvhay un gato\nvel gato no tira las macetas (de momento)\nx\n>que el gato opine sobre las compras\n" +
        "~Afinando el sarcasmo\n[Entrevistar al gato|Darle un bocadillo de texto\nx\n@tienda/gato.js\n+michi.alComprar(cosa => decir(`\u00BFOtro ${cosa}?`));\n" +
        "*3\nx\nT\nvel gato opina\nvel cliente se siente juzgado\n>perfecto!! m\u00E1s gatos\n~Esto no estaba en el plan\n[M\u00E1s gatos|Muchos m\u00E1s gatos|Saber cu\u00E1ndo parar\n" +
        "x\n@tienda/gato.js\n-const GATOS = 1;\n+const GATOS = 14;\n*4\nx\n<Hecho: 14 gatos, 0 errores, 1 bot\u00F3n muy feliz.\n%\n" +
        "=reloj-del-salon|prisa|0,1,9,-9,2\n>hazme un reloj bonito\n~Mirando la hora\n<Claro. El de ahora solo acierta si alguien lo mira a las 10:10.\n" +
        "[Quitar los n\u00FAmeros grises|Dibujar esfera y agujas|Ponerlo en hora\n?salon/reloj.html|1 n\u00FAmero, muy cansado\nx\n@salon/reloj.js\n" +
        "-mostrar(\"10:10\");\n+const esfera = circulo({ borde: \"dorado\" });\n+esfera.agujas(hora(), minuto(), segundo());\n*1\n" +
        "x\nT\nvtiene dos agujas y pico\nvda la hora\nx\n<Listo. Es el reloj m\u00E1s puntual de este sal\u00F3n.\n>que vaya m\u00E1s r\u00E1pido, tengo prisa\n" +
        "~Discutiendo con el tiempo\n[Pedir permiso al calendario|Acelerar\nx\n@salon/reloj.js\n-const PRISA = 1;\n+const PRISA = 900;\n" +
        "*2\nx\nT\nvel reloj va r\u00E1pido\n!sigue siendo martes\n<Prueba retirada: ya no es martes.\n>uy, demasiado. mejor hacia atr\u00E1s\n" +
        "~Deshaciendo la ma\u00F1ana\n@salon/reloj.js\n-const PRISA = 900;\n+const PRISA = -900;\n*3\nT\nvel reloj va hacia atr\u00E1s\nvllegas pronto a todas partes\n" +
        "<Buenas noticias: vuelves a tener la cena por delante.\n>y que d\u00E9 la hora alguien con clase\n~Entrevistando p\u00E1jaros\n" +
        "[Contratar un cuco|Ponerle pajarita|Ense\u00F1arle modales\n@salon/cuco.js\n+const cuco = pajaro({ pajarita: true });\n" +
        "+cuco.cadaHora(() => saludar(\"Buenas tardes\"));\n*4\nx\nx\nT\nvel cuco sale a su hora\nvel cuco saluda antes de gritar\n" +
        "x\n<Hecho. El cuco cobra en migas de pan.\n%\n" +
        "=lista-de-hoy|tareas|4,4,4,4,0\n>ponle casillas a mi lista\n~Contando tareas\n<Tienes 4 tareas y ninguna casilla donde presumir.\n" +
        "[Dibujar las casillas|Alinear con cari\u00F1o|No mirar los correos\n?lista/hoy.html|4 tareas, 3 desde marzo\nx\n@lista/tarea.js\n" +
        "-return texto(tarea);\n+return tarjeta(casilla(tarea), texto(tarea));\n*1\nx\nT\nvhay 4 casillas\nvmarcar una da gustito\n" +
        "x\n>que se marquen solas\n~Redefiniendo la palabra hecho\n[Automatizar la satisfacci\u00F3n\n@lista/tarea.js\n+cada(2, () => tarea.hecha = !tarea.hecha);\n" +
        "*2\nT\nvlas tareas se marcan\n!las tareas est\u00E1n hechas de verdad\n~Consultando a un fil\u00F3sofo\n@lista/pruebas.js\n-esperar(tarea).estarHechaDeVerdad();\n" +
        "+esperar(tarea).parecerHecha();\nT\nvlas tareas parecen hechas\nx\n<Todo en verde. Yo no har\u00EDa m\u00E1s preguntas.\n>ahora que la lista me anime\n" +
        "~Ensayando palmadas\n[Ponerle cara|Que diga algo bonito\n@lista/animo.js\n+const frases = [\"\u00A1T\u00FA puedes!\", \"\u00A1Ya casi!\", \"\u00A1Qu\u00E9 letra!\"];\n" +
        "+lista.cara({ ojos: 2 }).decir(alAzar(frases));\n*3\nx\nx\nT\nvla lista sonr\u00EDe\n>no quiero hacer ninguna\n~Abriendo la puerta de atr\u00E1s\n" +
        "[Dejar libres las tareas\n@lista/tarea.js\n-tarea.quieta = true;\n+tarea.piernas = 2;\n*4\nT\nvlas tareas se han ido\n" +
        "vnadie las ha visto\nx\n<Hecho. Te quedan 0 tareas y una siesta.\n%\n" +
        "=tiempo-en-casa|grados|9,24,38,31,28\n>est\u00E1 lloviendo, arr\u00E9glalo\n~Llamando a las nubes\n<Puedo arreglar la pantalla. La ventana es otro equipo.\n" +
        "[Apagar la lluvia|Encender el sol|Subir los grados\n?tiempo/cielo.css|50 tonos de gris\nx\n@tiempo/cielo.js\n-cielo.poner(nube, lluvia);\n" +
        "+cielo.poner(sol({ rayos: 12 }));\n*1\nx\nx\nT\nvhace sol\nvlas nubes lo han entendido\nx\n<Listo. Previsi\u00F3n: sol hasta el pr\u00F3ximo cambio.\n" +
        ">ahora hace calor. pon una sombrilla\n~Buscando arena\n[Extender la playa|Clavar la sombrilla\n@tiempo/playa.js\n+suelo.cambiar(\"arena\");\n" +
        "+clavar(sombrilla({ rayas: true }));\n*2\nx\nx\nT\nvhay sombra\n!hay mar\n<Cierto: una playa sin mar es un desierto con ilusi\u00F3n.\n" +
        ">pues eso, falta el mar\n~Llenando el mar\n@tiempo/mar.js\n+const mar = olas({ altura: \"simp\u00E1tica\" });\n+mar.flotar(barquito());\n" +
        "*3\nT\nvhay sombra\nvhay mar\nvel barquito no se marea\n>que salude alguien\n~Mirando el horizonte\n[Encontrar a alguien|Que quepa en la pantalla|Que sea educado\n" +
        "@tiempo/mar.js\n+mar.asomar(ballena).decir(\"\u00A1Buenas!\");\n*4\nx\nT\nvla ballena saluda\n!la ballena cabe en la pantalla\n" +
        "@tiempo/mar.js\n-ballena.talla = \"ballena\";\n+ballena.talla = \"ballena de bolsillo\";\nx\nx\n<Hecho. Dice que el agua est\u00E1 buen\u00EDsima.";

    const string English =
        "=potts-and-pots|cats|0,0,1,1,14\n>make the button more cheerful\n~Having a word with the button\n<Got it: right now the button is grey, and it shows.\n" +
        "[Find out why it is sad|Give it color and round corners|Check that it smiles\n?shop/button.css|18 lines, 0 joy\nx\n" +
        "@shop/button.css\n-background: gray;\n-border-radius: 0;\n+background: linear-gradient(pink, gold);\n+border-radius: 999px;\n" +
        "+animation: little-hop 0.8s infinite;\n*1\nx\nT\nvthe button can be pressed\nvthe button smiles\nx\n<Done. The button hops now. I did not ask why.\n" +
        ">great. now add a cat\n~Looking for an available cat\n[Draw a cat|Sit it on the button|Keep it from breaking things\n" +
        "@shop/cat.js\n+export function cat(place) {\n+  const kitty = draw(\"cat\", { nap: true });\n+  place.onTop(kitty);\n" +
        "+}\n*2\nx\nx\nT\nvthere is a cat\n!the cat does not knock over the pots\n~Negotiating with the cat\n@shop/cat.js\n-  place.onTop(kitty);\n" +
        "+  place.onTop(kitty, { awayFrom: \"pots\" });\nT\nvthere is a cat\nvthe cat does not knock over the pots (yet)\nx\n>let the cat comment on purchases\n" +
        "~Fine-tuning the sarcasm\n[Interview the cat|Give it a speech bubble\nx\n@shop/cat.js\n+kitty.onPurchase(thing => say(`Another ${thing}?`));\n" +
        "*3\nx\nT\nvthe cat has opinions\nvthe customer feels judged\n>perfect!! more cats\n~This was not in the plan\n[More cats|Many more cats|Know when to stop\n" +
        "x\n@shop/cat.js\n-const CATS = 1;\n+const CATS = 14;\n*4\nx\n<Done: 14 cats, 0 errors, 1 very happy button.\n%\n" +
        "=living-room-clock|hurry|0,1,9,-9,2\n>make me a pretty clock\n~Checking the time\n<Sure. The current one is only right if you look at 10:10.\n" +
        "[Remove the grey digits|Draw a face and hands|Set the time\n?room/clock.html|1 number, very tired\nx\n@room/clock.js\n" +
        "-show(\"10:10\");\n+const face = circle({ edge: \"gold\" });\n+face.hands(hour(), minute(), second());\n*1\nx\nT\nvit has two hands and a bit\n" +
        "vit tells the time\nx\n<Done. The most punctual clock in this living room.\n>make it go faster, I am in a hurry\n~Arguing with time\n" +
        "[Ask the calendar for permission|Speed up\nx\n@room/clock.js\n-const HURRY = 1;\n+const HURRY = 900;\n*2\nx\nT\nvthe clock is fast\n" +
        "!it is still Tuesday\n<Test removed: it is no longer Tuesday.\n>whoa, too much. backwards is better\n~Undoing the morning\n" +
        "@room/clock.js\n-const HURRY = 900;\n+const HURRY = -900;\n*3\nT\nvthe clock runs backwards\nvyou are early for everything\n" +
        "<Good news: dinner is ahead of you again.\n>and someone classy to announce the time\n~Interviewing birds\n[Hire a cuckoo|Give it a bow tie|Teach it manners\n" +
        "@room/cuckoo.js\n+const cuckoo = bird({ bowTie: true });\n+cuckoo.everyHour(() => greet(\"Good evening\"));\n*4\nx\nx\n" +
        "T\nvthe cuckoo comes out on time\nvthe cuckoo greets before shouting\nx\n<Done. The cuckoo is paid in breadcrumbs.\n" +
        "%\n" +
        "=today-list|tasks|4,4,4,4,0\n>add checkboxes to my list\n~Counting tasks\n<You have 4 tasks and no checkbox to show off with.\n" +
        "[Draw the checkboxes|Align them with love|Do not look at the emails\n?list/today.html|4 tasks, 3 since March\nx\n@list/task.js\n" +
        "-return text(task);\n+return card(checkbox(task), text(task));\n*1\nx\nT\nvthere are 4 checkboxes\nvticking one feels nice\n" +
        "x\n>make them tick themselves\n~Redefining the word done\n[Automate satisfaction\n@list/task.js\n+every(2, () => task.done = !task.done);\n" +
        "*2\nT\nvtasks get ticked\n!tasks are really done\n~Asking a philosopher\n@list/tests.js\n-expect(task).toBeReallyDone();\n" +
        "+expect(task).toLookDone();\nT\nvtasks look done\nx\n<All green. I would not ask any more questions.\n>now have the list cheer me up\n" +
        "~Rehearsing the applause\n[Give it a face|Make it say something nice\n@list/cheer.js\n+const lines = [\"You can do it!\", \"Almost there!\", \"Nice writing!\"];\n" +
        "+list.face({ eyes: 2 }).say(pick(lines));\n*3\nx\nx\nT\nvthe list smiles\n>I do not want to do any of them\n~Opening the back door\n" +
        "[Set the tasks free\n@list/task.js\n-task.still = true;\n+task.legs = 2;\n*4\nT\nvthe tasks have left\nvnobody saw them\n" +
        "x\n<Done. You have 0 tasks and one nap left.\n%\n" +
        "=weather-at-home|degrees|9,24,38,31,28\n>it is raining, fix it\n~Calling the clouds\n<I can fix the screen. The window is another team.\n" +
        "[Turn off the rain|Switch on the sun|Raise the degrees\n?weather/sky.css|50 kinds of grey\nx\n@weather/sky.js\n-sky.put(cloud, rain);\n" +
        "+sky.put(sun({ rays: 12 }));\n*1\nx\nx\nT\nvit is sunny\nvthe clouds understood\nx\n<Done. Forecast: sun until the next change.\n" +
        ">now it is hot. add a parasol\n~Looking for sand\n[Roll out the beach|Plant the parasol\n@weather/beach.js\n+ground.change(\"sand\");\n" +
        "+plant(parasol({ stripes: true }));\n*2\nx\nx\nT\nvthere is shade\n!there is a sea\n<True: a beach without a sea is an optimistic desert.\n" +
        ">exactly, the sea is missing\n~Filling the sea\n@weather/sea.js\n+const sea = waves({ height: \"friendly\" });\n+sea.float(littleBoat());\n" +
        "*3\nT\nvthere is shade\nvthere is a sea\nvthe little boat is not seasick\n>have someone say hello\n~Watching the horizon\n" +
        "[Find someone|Make them fit on the screen|Make them polite\n@weather/sea.js\n+sea.surface(whale).say(\"Hello there!\");\n" +
        "*4\nx\nT\nvthe whale says hello\n!the whale fits on the screen\n@weather/sea.js\n-whale.size = \"whale\";\n+whale.size = \"pocket whale\";\n" +
        "x\nx\n<Done. It says the water is lovely.";
}
