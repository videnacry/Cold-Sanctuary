using System.Collections.Generic;
using System.Linq;

/// <summary>
/// LO QUE SE LE ENSEÑA AL PULPO GIGANTE (PB-171 lote M2, docs/fauna/pulpo-gigante.md; portado de CodeShip <c>sanctuary-one/data/pulpo-lecciones.ts</c>,
/// commit 85f426f). Berón 2026-11-29: «se le enseñará como a un bebé humano, a hablar, a dibujar, y se le dará un entrenamiento especial para sus
/// capacidades». 12 lecciones EN ORDEN: hablar (hitos de los niños), dibujar (etapas del dibujo infantil) y su entrenamiento de pulpo. Cada lección
/// es una MISIÓN de retos (<see cref="ChoreTemplate"/>, un reto por paso con <see cref="ChoreKit.StepChain"/>, los errores como respuestas malas),
/// que se abre junto a él con «Enseñar al pulpo…» (<see cref="GiantOctopusDirector"/>); el pulpo responde a su modo (<see cref="Show"/>).
/// Su inteligencia humana es ficción; cada hito y cada capacidad, reales: CDC «Learn the Signs. Act Early» (2022); Lowenfeld y Brittain 1987;
/// Gesell; Hanlon y Messenger 2018; Fiorito et al. 1990; Young 1971 y Hochner 2012; Huffard 2006; Derby 2014.
/// </summary>
public static class GiantOctopusLessons
{
    /// <summary>Cómo lo muestra el pulpo mientras aprende (<see cref="GiantOctopusBody"/>): sus colores, su tinta, un brazo trabajando, su camuflaje, fuera del agua.</summary>
    public enum Show { Colors, Ink, Arm, Camouflage, OutOfWater }

    public class Lesson
    {
        public string id, icon, area, title, scenario, source;   // area: «hablar», «dibujar» o «entrenar»
        public Show show;
        public string[] steps, wrong;
        ChoreTemplate _t;
        /// <summary>Su misión de retos: un reto por paso, en orden.</summary>
        public ChoreTemplate Template => _t ?? (_t = Build(this));
    }

    static Lesson L(string id, string icon, string area, Show show, string title, string scenario, string[] steps, string[] wrong, string source) =>
        new Lesson { id = id, icon = icon, area = area, show = show, title = title, scenario = scenario, steps = steps, wrong = wrong, source = source };

    const string CDC = "CDC, «Learn the Signs. Act Early», hitos del desarrollo (revisión de 2022)";
    const string LOW = "Lowenfeld y Brittain 1987, Creative and Mental Growth (8.ª ed.)";

    public static readonly Lesson[] All =
    {
        L("pul-balbuceo", "🗣️", "hablar", Show.Colors, "Balbuceo: hablar por turnos", "El bebé pulpo te mira con sus grandes ojos: háblale como a un bebé y espera su respuesta",
            new[] { "le hablas despacio, mirándolo", "imita tus sonidos con su sifón y con sus colores", "le respondes: hablar por turnos, tú, él, tú", "le sonríes cada vez que te imita" },
            new[] { "le hablas sin mirarlo y sin esperar", "lo regañas cuando no te imita" }, CDC + " (balbuceo y turnos, 6–9 meses); su voz con el sifón y los colores: ficción"),
        L("pul-palabras", "💬", "hablar", Show.Colors, "Primeras palabras", "Ya balbucea: dale nombre a lo que mira",
            new[] { "nombras lo que mira: agua, comida, Doménica", "repite una palabra, a su manera", "la usa para pedir: «comida»", "le das lo que pide y repites bien la palabra" },
            new[] { "le corriges cada sonido", "no le das lo que pide aunque lo nombre" }, CDC + " (primeras palabras, 12–15 meses)"),
        L("pul-frases", "🧩", "hablar", Show.Colors, "Dos palabras juntas", "Junta palabras: enséñale a pedir y a contar",
            new[] { "dices dos palabras juntas: «más comida»", "las repite juntas", "le enseñas «¿dónde está?» y escondes un juguete", "lo busca y dice dónde: «agua, abajo»" },
            new[] { "le hablas solo con palabras sueltas", "le das el juguete sin dejarle buscar" }, CDC + " (frases de dos palabras, 24 meses)"),
        L("pul-conversar", "❓", "hablar", Show.Colors, "Conversar y preguntar", "Ya habla: conversad",
            new[] { "le preguntas qué ha visto hoy", "te lo cuenta con frases de tres o cuatro palabras", "te pregunta «¿por qué?»", "le contestas con calma y le devuelves la pregunta" },
            new[] { "contestas «porque sí»", "no le dejas terminar la frase" }, CDC + " (conversación y preguntas, 3–4 años)"),
        L("pul-garabatos", "🖍️", "dibujar", Show.Ink, "Garabatos con tinta", "Una pizarra blanca junto al globo: que pinte con su tinta",
            new[] { "le das una pizarra blanca a su alcance", "moja la punta de un brazo en su tinta", "hace garabatos: líneas, rayas y espirales", "le pones nombre a lo que hizo y lo cuelgas" },
            new[] { "le quitas la pizarra cuando se mancha", "le dices que lo haga «bien»" }, LOW + " (la etapa del garabato, 2–4 años); la tinta como pintura: ficción"),
        L("pul-formas", "⭕", "dibujar", Show.Ink, "Formas: círculo, cruz y cuadrado", "Ahora, formas: tú dibujas y él copia",
            new[] { "dibujas un círculo y lo copia", "dibujas una cruz y la copia", "dibujas un cuadrado: le cuesta más", "lo repite hasta cerrar las cuatro esquinas" },
            new[] { "le pides el cuadrado antes que el círculo", "le llevas el brazo para que lo haga" }, "Gesell (copiar el círculo hacia los 3 años, la cruz a los 4, el cuadrado hacia los 4–5)"),
        L("pul-ballena", "🐋", "dibujar", Show.Ink, "Dibujar lo que ve: una ballena", "Desde el globo se ven las ballenas: que dibuje una",
            new[] { "miráis juntos una ballena del mar", "la dibuja con un círculo y unas rayas", "le preguntas qué es cada parte", "añade los ojos y la cola, y su nombre" },
            new[] { "le dibujas tú la ballena", "le dices que no se parece" }, LOW + " (preesquema: dibujar lo que se conoce, 4–7 años)"),
        L("pul-camuflaje", "🎨", "entrenar", Show.Camouflage, "Camuflaje a voluntad", "Su piel cambia de color y de textura: que lo haga cuando se lo pidas",
            new[] { "le enseñas un fondo de arena: se vuelve claro y liso", "un fondo de rocas: se vuelve moteado y saca las papilas", "uno de algas: rayas oscuras", "le pides un color y lo pone a voluntad" },
            new[] { "le asustas para que cambie de color", "solo le enseñas fondos lisos" }, "Hanlon y Messenger 2018, Cephalopod Behaviour, 2.ª ed. (cromatóforos, papilas; patrones uniforme, moteado y disruptivo)"),
        L("pul-frasco", "🫙", "entrenar", Show.Arm, "Abrir un frasco", "Dentro de un frasco cerrado, su comida: que aprenda a abrirlo",
            new[] { "le das un frasco con la comida dentro, la tapa floja", "lo prueba con las ventosas y lo gira", "aprietas la tapa: lo intenta otra vez", "lo abre solo, cada vez más rápido" },
            new[] { "le abres tú el frasco", "le das el frasco vacío" }, "Fiorito, von Planta y Scotto 1990, Behaviour 115: 23–40 (Octopus vulgaris aprende a abrir frascos)"),
        L("pul-brazos", "🐙", "entrenar", Show.Arm, "Cada brazo, una tarea", "Dos tercios de sus neuronas están en los brazos: que haga varias cosas a la vez",
            new[] { "le das un objeto distinto a cada brazo", "un brazo sujeta, otro gira, otro tantea", "le pides que ordene ocho piedras por tamaño", "las ordena con varios brazos a la vez" },
            new[] { "le das todo a un solo brazo", "le atas los brazos que no usa" }, "Young 1971 y Hochner 2012, Curr. Biol. 22: R887 (dos tercios de las neuronas en los brazos)"),
        L("pul-fuera", "🏝️", "entrenar", Show.OutOfWater, "Salir del agua y volver", "Para trabajar en los árboles tendrá que salir del agua un rato",
            new[] { "le mojas la piel antes de salir", "sale con los brazos, poco a poco", "cuenta el tiempo fuera: unos {10|60|1} minutos y vuelve", "vuelve al agua antes de secarse" },
            new[] { "lo dejas al sol hasta que se seque", "sale de un salto sin mojarse" }, "Huffard 2006 (pulpos que cruzan por tierra entre charcas); el tiempo fuera de un pulpo gigante: ficción"),
        L("pul-tinta", "🌫️", "entrenar", Show.Ink, "Tinta y chorro: avisar del peligro", "Para hacer guardia: avisar, no solo huir",
            new[] { "le enseñas una sombra de peligro", "suelta tinta y sale a chorro por el sifón", "le enseñas a volver y a avisar con un color", "avisa con su color de alarma y señala con un brazo" },
            new[] { "le asustas de verdad", "le enseñas a esconderse y no avisar" }, "Derby 2014, Mar. Drugs 12: 2700 (la tinta de los cefalópodos); avisar con colores: ficción"),
    };

    /// <summary>Los ids, en orden (las lecciones de su especie, <see cref="GiantOctopus.Species"/>).</summary>
    public static readonly string[] Ids = All.Select(l => l.id).ToArray();

    public static Lesson Find(string id) => All.FirstOrDefault(l => l.id == id);

    static ChoreTemplate Build(Lesson l)
    {
        string area = l.area == "hablar" ? "Hablar" : l.area == "dibujar" ? "Dibujar" : "Su entrenamiento";
        CodeExercise[] ex = ChoreKit.StepChain(l.id, 1, i => $"{area}: {l.title.ToLowerInvariant()}, paso {i + 1}", l.steps, l.wrong);
        foreach (CodeExercise e in ex) if (string.IsNullOrEmpty(e.source)) e.source = l.source;
        return new ChoreTemplate { id = l.id, kind = "programar-animal", category = ChoreCategory.Animales, title = $"{l.icon} {l.title}", scenario = l.scenario, source = l.source, exercises = ex, label = "real" };
    }
}
