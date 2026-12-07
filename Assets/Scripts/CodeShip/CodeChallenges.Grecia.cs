using System.Collections.Generic;

/// <summary>
/// LOS MICROCOSMOS GRIEGOS (docs/microcosmos/microcosmos-grecia.md; lote M5 de docs/sistemas/portar-codeship-2026-12.md, portado de CodeShip
/// integracion @ 85f426f). Tres microcosmos seguidos, con un COMPAÑERO que responde haciendo (Berón 2026-11-29: «que Platón acompañe al jugador en
/// cada reto… las respuestas de Platón son las acciones que resuelven el reto»):
///  · <see cref="Academia"/>: la vida de Platón en la Academia, verano de 360 a. C. (7 retos + 4 diálogos).
///  · <see cref="Republica"/>: Calípolis, la ciudad de la República, «dentro de la mente de Platón» (9 retos, uno por pasaje del libro).
///  · <see cref="Liceo"/>: el Liceo de Aristóteles, 330 a. C., y la Ética a Nicómaco (9 retos, uno por libro, con su referencia de Bekker).
/// Datos puros, sin Unity: cada paso de la historia (<see cref="Paso"/>) dice su sitio (el nombre del objeto en la escena, que pone
/// StorySceneBuilder.Grecia) y su reto; <see cref="AddSpecs"/> los da a <see cref="CodeChallenges"/>, que los mete en la historia al arrancar.
/// Cada reto: el jugador pregunta (las preguntas de Doménica en CodeShip) y el compañero responde haciéndolo; se ordenan sus respuestas y
/// sobran los bloques falsos (lo que nunca diría) y los valores falsos de los pasos con número («{3|2|5}»: el bueno es el primero).
/// </summary>
public static class GreekMicrocosmos
{
    public const string Academia = "Microcosmos_Academia", Republica = "Microcosmos_Republica", Liceo = "Microcosmos_Liceo";
    /// <summary>El orden del viaje (CodeShip: la Academia abre la República; el Liceo, el último viaje de la iniciación).</summary>
    public static readonly string[] Scenes = { Academia, Republica, Liceo };

    public class Reto
    {
        public readonly string id, title, intro, source; public readonly string[] steps, wrong, asks;
        public Reto(string id, string title, string intro, string[] steps, string[] wrong, string[] asks, string source)
        { this.id = id; this.title = title; this.intro = intro; this.steps = steps; this.wrong = wrong; this.asks = asks; this.source = source; }
    }

    /// <summary>Un paso de la historia: el sitio (objeto de la escena), el reto (vacío si es solo llegar), quién acompaña y qué se hace.</summary>
    public class Paso
    {
        public readonly string id, place, reto, partner, text;
        public Paso(string id, string place, string reto, string partner, string text) { this.id = id; this.place = place; this.reto = reto; this.partner = partner; this.text = text; }
    }

    public class Dialogo
    {
        public readonly string person, id, title, intro, source; public readonly string[] steps, wrong;
        public Dialogo(string person, string id, string title, string intro, string[] steps, string[] wrong, string source)
        { this.person = person; this.id = id; this.title = title; this.intro = intro; this.steps = steps; this.wrong = wrong; this.source = source; }
    }

    public static Paso[] Historia(string scene) => scene == Academia ? PasosAcademia : scene == Republica ? PasosRepublica : scene == Liceo ? PasosLiceo : new Paso[0];
    public static Reto[] RetosOf(string scene) => scene == Academia ? RetosAcademia : scene == Republica ? RetosRepublica : scene == Liceo ? RetosLiceo : new Reto[0];

    public static Reto FindReto(string id)
    {
        foreach (string sc in Scenes) foreach (Reto r in RetosOf(sc)) if (r.id == id) return r;
        return null;
    }

    /// <summary>El objetivo del paso de llegar (el que CodeChallenges busca para meter el reto detrás).</summary>
    public static string ReachGoal(Paso p) => p.text;
    /// <summary>El objetivo del paso de hablar con alguien de la Academia (tras él va su diálogo).</summary>
    public static string TalkGoal(Dialogo d) => $"Habla con {d.person}";

    static readonly System.Text.RegularExpressions.Regex Param = new System.Text.RegularExpressions.Regex(@"\{([^}]+)\}");

    /// <summary>El reto como ejercicio de ordenar: las respuestas del compañero en orden; sobran lo que nunca diría y, por cada paso con
    /// número, ese paso con el primer valor falso.</summary>
    public static CodeExercise Exercise(Reto r, string partner)
    {
        var plain = new string[r.steps.Length];
        var wrong = new List<string>(r.wrong);
        for (int i = 0; i < r.steps.Length; i++)
        {
            plain[i] = ChoreKit.PlainStep(r.steps[i]);
            string s = r.steps[i];
            if (Param.IsMatch(s)) wrong.Add(Param.Replace(s, m => { string[] v = m.Groups[1].Value.Split('|'); return v.Length > 1 ? v[1] : v[0]; }));
        }
        CodeExercise e = ChoreKit.Order(r.id, 1, r.intro, plain);
        var blocks = new List<CodeBlock>(e.blocks);
        for (int i = 0; i < wrong.Count; i++) blocks.Add(ChoreKit.Block("x" + i, wrong[i]));
        e.blocks = blocks.ToArray();
        e.question = $"Tú preguntas y {partner} responde haciéndolo: ordena sus respuestas. Sobran {wrong.Count} bloques.";
        e.source = r.source;
        var talk = new System.Text.StringBuilder();
        for (int i = 0; i < plain.Length; i++) talk.Append(i < r.asks.Length ? $"«{r.asks[i]}» — {plain[i]}. " : $"{plain[i]}. ");
        e.explain = talk.ToString().Trim();
        return e;
    }

    public static CodeExercise Exercise(Dialogo d)
    {
        var plain = new string[d.steps.Length];
        var wrong = new List<string>(d.wrong);
        for (int i = 0; i < d.steps.Length; i++)
        {
            plain[i] = ChoreKit.PlainStep(d.steps[i]);
            if (Param.IsMatch(d.steps[i])) wrong.Add(Param.Replace(d.steps[i], m => { string[] v = m.Groups[1].Value.Split('|'); return v.Length > 1 ? v[1] : v[0]; }));
        }
        CodeExercise e = ChoreKit.Order(d.id, 1, d.intro, plain);
        var blocks = new List<CodeBlock>(e.blocks);
        for (int i = 0; i < wrong.Count; i++) blocks.Add(ChoreKit.Block("x" + i, wrong[i]));
        e.blocks = blocks.ToArray();
        e.dialogue = true; e.speaker = d.person;
        e.question = $"Reto de diálogo: ordena lo que dice {d.person}, turno a turno. Sobra lo que nunca diría ({wrong.Count}).";
        e.source = d.source;
        e.explain = string.Join(". ", plain) + ".";
        return e;
    }

    /// <summary>Da a <see cref="CodeChallenges"/> los retos de las tres historias y los diálogos de la Academia.</summary>
    internal static void AddSpecs(System.Action<CodeChallenges.Spec> add)
    {
        foreach (string sc in Scenes)
            foreach (Paso p in Historia(sc))
            {
                if (string.IsNullOrEmpty(p.reto)) continue;
                Reto r = FindReto(p.reto);
                add(new CodeChallenges.Spec
                {
                    scene = sc, afterGoal = ReachGoal(p), target = p.place, goal = $"Reto: {r.title} (pregunta y {p.partner} responde)", speaker = p.partner,
                    line = ChoreKit.PlainStep(r.steps[r.steps.Length - 1]), exercise = Exercise(r, p.partner),
                });
            }
        foreach (Dialogo d in DialogosAcademia)
            add(new CodeChallenges.Spec
            {
                scene = Academia, afterGoal = TalkGoal(d), target = d.person, goal = $"Reto de diálogo: {d.title}", speaker = d.person,
                line = ChoreKit.PlainStep(d.steps[d.steps.Length - 1]), exercise = Exercise(d),
            });
    }

    // ── DATOS GENERADOS de CodeShip (integracion @ 85f426f: src/modules/microcosmos/data/{retos-academia,republica,liceo,dialogos-academia}.ts).
    //    Se regeneran con el script del doc docs/microcosmos/microcosmos-grecia.md §Datos; no editar a mano lo que viene de allí.
    static readonly Reto[] RetosAcademia =
    {
        new Reto("aca-lucha", "Platón, luchador", "De joven Platón luchó: lo entrenó Aristón de Argos y su nombre vendría de sus anchas espaldas. Pregúntale y te lo enseña en la palestra",
            new[] { "deja la ropa en el vestuario (apodyterion)", "se unta de aceite de oliva en la sala del aceite", "se espolvorea de polvo fino para agarrar y no quemarse al sol", "lucha de pie en el foso de arena: gana quien derriba {3|2|5} veces", "se rasca el aceite y el polvo con el estrígilo", "se lava en las pilas de los baños" },
            new[] { "golpea al caído en el suelo", "lucha con la ropa puesta" },
            new[] { "¿Qué haces antes de luchar?", "¿Y el aceite?", "¿Para qué es ese polvo?", "¿Cómo se gana?", "¿Y después de luchar?", "¿Dónde te lavas?" },
            "Diógenes Laercio III 4 (Aristón de Argos, su maestro de lucha; el nombre por sus espaldas); Miller, S. G., Ancient Greek Athletics (2004); Vitruvio, De architectura V.11"),
        new Reto("aca-tragedias", "Las tragedias al fuego", "Antes de conocer a Sócrates, Platón escribía poemas y tragedias. En el hogar de su casa te cuenta qué hizo con ellos",
            new[] { "saca las tablillas de sus tragedias y poemas", "iba a presentar una tragedia al concurso del teatro de Dioniso", "delante del teatro oye hablar a Sócrates", "echa sus versos al fuego: «Hefesto, ven aquí: Platón te necesita»", "desde entonces, con unos {20|30|40} años, es discípulo de Sócrates" },
            new[] { "gana el concurso de tragedias y deja la filosofía", "quema los libros de Sócrates" },
            new[] { "¿Qué escribías de joven?", "¿Ibas a presentarlas?", "¿Y qué pasó?", "¿Qué hiciste con tus versos?", "¿Y desde entonces?" },
            "Diógenes Laercio III 5–6 (los poemas al fuego, parodiando la Ilíada XVIII 392; discípulo de Sócrates a los veinte años)"),
        new Reto("aca-cuadrado", "Duplicar el cuadrado", "Como Sócrates con el joven esclavo del Menón, Platón dibuja en la arena de la exedra: ¿qué lado tiene un cuadrado del doble de área?",
            new[] { "dibuja en la arena un cuadrado de {2|1|3} pies de lado: su área es 4", "dobla el lado: el área sale {16|8|4}, cuatro veces, no el doble", "prueba con 3 pies de lado: el área sale {9|8|6}, demasiado", "traza la diagonal del cuadrado", "el cuadrado construido sobre la diagonal tiene el doble de área: {8|6|16} pies cuadrados" },
            new[] { "dobla el lado para doblar el área", "suma las dos diagonales y divide entre dos" },
            new[] { "¿Cómo dibujo un cuadrado de área 4?", "¿Y si doblo el lado?", "¿Con tres pies?", "¿Entonces cómo se hace?", "¿Y el cuadrado sobre la diagonal?" },
            "Platón, Menón 82b–85b (la duplicación del cuadrado)"),
        new Reto("aca-jardin", "Cómo nació la Academia", "En su huerto junto a la Academia, Platón te cuenta cómo llegó a tenerlo, mientras lo cuida",
            new[] { "viajó a Sicilia a ver el Etna y la corte de Dionisio de Siracusa", "le habló de la tiranía y el tirano, enfadado, lo hizo vender como esclavo en Egina", "Aníceris de Cirene lo compró por {20|5|100} minas y lo dejó libre", "Aníceris no aceptó que le devolvieran el dinero: con él le compraron este jardín", "aquí, junto al gimnasio de la Academia, abrió su escuela" },
            new[] { "Dionisio le regaló el jardín", "se quedó en Siracusa como consejero" },
            new[] { "¿Siempre viviste aquí?", "¿Y qué pasó con el tirano?", "¿Quién te salvó?", "¿Le devolviste el dinero?", "¿Y la escuela?" },
            "Diógenes Laercio III 18–20 (el viaje, Egina, Aníceris y el jardín de la Academia; algunos dicen 30 minas); Plutarco, Dión 5"),
        new Reto("aca-reloj", "El reloj de agua que silba", "Para despertar a sus discípulos antes del alba, Platón hizo un reloj de agua que silbaba de noche. En el Museo te enseña cómo",
            new[] { "llena de agua la vasija de arriba", "el agua gotea despacio en la de abajo, siempre al mismo paso", "cuando la de abajo se llena, el agua empuja el aire por un tubo", "el tubo silba como una flauta: es el alba", "todos a la exedra: empieza la lección" },
            new[] { "el sol hace sonar el tubo", "la vasija de arriba se vacía de golpe" },
            new[] { "¿Cómo sabes la hora de noche?", "¿Y luego?", "¿Cuándo suena?", "¿Qué se oye?", "¿Y entonces?" },
            "Aristocles, citado por Ateneo, Banquete de los eruditos IV 174c (el reloj nocturno de Platón, como un órgano de agua; tradición); Diels, H., Antike Technik (1914)"),
        new Reto("aca-comida", "La comida sencilla de Platón", "Platón comía con sencillez: tras sus cenas se estaba bien al día siguiente. En su cocina prepara la comida contigo",
            new[] { "saca agua de la cisterna con la hidria", "muele la cebada en el molino de mano", "amasa la maza de cebada con agua y un poco de aceite", "sirve aceitunas, higos secos y queso", "mezcla el vino con agua en la crátera" },
            new[] { "sirve el vino puro, sin agua", "asa carne como en un día de fiesta" },
            new[] { "¿De dónde sale el agua?", "¿Y la harina?", "¿Cómo se hace la maza?", "¿Qué más comemos?", "¿Y el vino?" },
            "Ateneo, Banquete de los eruditos X 419c–d (las cenas sobrias de la Academia, Timoteo); Dalby, A., Siren Feasts (1996)"),
        new Reto("aca-caverna", "La caverna: la puerta a la República", "En el patio de su casa Platón escribe la República, cómo sería una ciudad justa. Te cuenta su imagen más famosa y te invita a entrar en su mente",
            new[] { "unos presos, encadenados desde niños, miran la pared del fondo de una cueva", "detrás arde un fuego y pasan objetos: solo ven sus sombras", "uno se suelta y sube hacia la salida: la luz le duele y al principio no ve", "fuera ve primero reflejos, luego las cosas y al fin el sol", "baja a liberar a los demás, aunque se burlen de él", "«Ven a mi ciudad»: abre la puerta de su mente, la República" },
            new[] { "los presos se sueltan solos y salen todos", "el que sale ya no vuelve nunca" },
            new[] { "¿Qué escribes?", "¿Qué ven los presos?", "¿Y si uno se suelta?", "¿Qué ve fuera?", "¿Vuelve a la cueva?", "¿Puedo ver tu ciudad?" },
            "Platón, República VII 514a–517a (la alegoría de la caverna); la República se escribió hacia 375 a. C."),
    };
    static readonly Paso[] PasosAcademia =
    {
        new Paso("llegar", "Puerta de la Academia (fin del Dromos)", "", "Platón", "Platón te recibe al final del Dromos: id juntos, entre las tumbas, hasta la puerta de la Academia (puedes subir al carro)"),
        new Paso("lucha", "Patio de la palestra de la Academia", "aca-lucha", "Platón", "En la palestra, pregúntale a Platón por su juventud de luchador"),
        new Paso("tragedias", "Cocina de la casa de Platón", "aca-tragedias", "Platón", "En el hogar de su casa, Platón te cuenta qué hizo con sus tragedias al conocer a Sócrates"),
        new Paso("cuadrado", "Exedra bajo los plátanos", "aca-cuadrado", "Platón", "En la exedra, Platón enseña como Sócrates: duplicar un cuadrado"),
        new Paso("jardin", "Huerto de Platón", "aca-jardin", "Platón", "En su huerto, Platón te cuenta cómo nació la Academia"),
        new Paso("reloj", "Museo de las Musas", "aca-reloj", "Platón", "En el Museo, Platón te enseña su reloj de agua que silba al alba"),
        new Paso("comida", "Cocina de la casa de Platón", "aca-comida", "Platón", "En la cocina, prepara con Platón su comida sencilla"),
        new Paso("caverna", "Patio de la casa de Platón", "aca-caverna", "Platón", "En el patio, Platón escribe la República: escucha la caverna y entra en su mente"),
    };
    static readonly Reto[] RetosRepublica =
    {
        new Reto("rep-manadas", "Pastores, rebaños y perros guardianes", "En el redil, Platón cuenta por qué su ciudad necesita pastores y qué tienen que ver los perros con los guardianes",
            new[] { "el labrador necesita bueyes para arar", "el tejedor y el zapatero, lana y cuero: hacen falta vaqueros y pastores", "el perro guarda el rebaño: manso con los suyos y bravo con los extraños", "distingue al amigo del enemigo porque lo conoce: es «amigo del saber»", "los guardianes de la ciudad serán como esos perros" },
            new[] { "los perros mandan sobre el pastor", "el pastor deja el rebaño solo de noche" },
            new[] { "¿Por qué hay pastores en tu ciudad?", "¿Y la lana y el cuero?", "¿Quién cuida el rebaño del lobo?", "¿Cómo sabe a quién ladrar?", "¿Y eso qué tiene que ver con la ciudad?" },
            "Platón, República II 370d–e (pastores y vaqueros) y II 375a–376c (el perro de buena raza, filósofo)"),
        new Reto("rep-necesidades", "Cómo nace una ciudad", "En el mercado, Platón construye la ciudad desde sus necesidades, como en el libro II",
            new[] { "nadie se basta a sí mismo: nos juntamos para ayudarnos", "lo primero: comida, casa y ropa", "un labrador, un albañil, un tejedor y un zapatero", "cada uno hace un solo oficio, el que mejor le va", "carpinteros y herreros para hacer arados y telares", "en el mercado se cambia lo que cada uno hace, con moneda" },
            new[] { "cada uno hace de todo para sí", "se prohíbe la moneda" },
            new[] { "¿Por qué nace una ciudad?", "¿Qué hace falta primero?", "¿Quién lo hace?", "¿Cada uno hace de todo?", "¿Y las herramientas?", "¿Cómo cambian lo que hacen?" },
            "Platón, República II 369b–371e"),
        new Reto("rep-metales", "El mito de los metales", "Junto al templo, Platón cuenta el relato que todos aprenden de niños: el «noble mito»",
            new[] { "todos nacieron de la tierra, como hermanos", "el dios mezcló oro en los que pueden gobernar", "plata en los auxiliares, los guardianes", "hierro y bronce en labradores y artesanos", "si un hijo nace de otro metal, se le pone en su sitio, arriba o abajo", "así cuidan de la ciudad y de los demás como de hermanos" },
            new[] { "el oro pasa siempre de padres a hijos", "los de hierro mandan en la guerra" },
            new[] { "¿Cómo sabe cada uno cuál es su sitio?", "¿Somos todos iguales?", "¿Y los guardianes?", "¿Y los demás?", "¿Y sus hijos?", "¿Para qué sirve el mito?" },
            "Platón, República III 414b–415d"),
        new Reto("rep-guardianes", "La vida de los guardianes", "En la mesa común del campamento, Platón explica cómo viven los que guardan la ciudad",
            new[] { "viven en el campamento, sin casa propia ni puerta cerrada", "no tienen oro ni plata: el suyo lo llevan en el alma", "comen juntos en la mesa común, como soldados", "los demás les dan la comida justa, a cambio de guardarlos", "se busca la felicidad de toda la ciudad, no la de un grupo" },
            new[] { "cada guardián guarda su oro en casa", "comen aparte, cada uno en su casa" },
            new[] { "¿Dónde viven los guardianes?", "¿Tienen oro?", "¿Qué comen?", "¿Quién les paga?", "¿Son felices así?" },
            "Platón, República III 416d–417b y IV 419a–421c"),
        new Reto("rep-musica", "La música y los poetas", "En la escuela de música, Platón toma la lira y explica qué se canta y qué no en su ciudad",
            new[] { "música para el alma y gimnasia para el cuerpo", "solo historias que muestran a los dioses buenos y veraces", "los modos dorio y frigio: fuera los lastimeros y los blandos", "lira y cítara en la ciudad, la siringa para los pastores; fuera el aulós", "al poeta que lo imita todo se le despide con honores, ungido de mirra" },
            new[] { "se cantan los lamentos de Aquiles", "el aulós es el instrumento de los guardianes" },
            new[] { "¿Qué aprenden los niños?", "¿Se cuentan todas las historias?", "¿Qué música?", "¿Qué instrumentos?", "¿Y los poetas que imitan de todo?" },
            "Platón, República II 376e–III 403c"),
        new Reto("rep-gimnasio", "Guardianes y guardianas", "En el gimnasio entrenan juntos hombres y mujeres: Platón explica por qué",
            new[] { "como las perras guardianas, ellas cazan y vigilan como ellos", "aprenden la misma música y la misma gimnasia", "entrenan en el mismo gimnasio, juntos", "lo ridículo cambia con la costumbre: lo útil es lo bello", "van juntos a la guerra y guardan la ciudad" },
            new[] { "las mujeres no pueden ser guardianas", "entrenan solo los más jóvenes" },
            new[] { "¿Las mujeres también guardan la ciudad?", "¿Qué estudian?", "¿Dónde entrenan?", "¿No se reirá la gente?", "¿Y en la guerra?" },
            "Platón, República V 451c–457b"),
        new Reto("rep-crianza", "Los hijos de todos", "En la crianza común, Platón explica la parte más extraña de su ciudad",
            new[] { "las mujeres y los hijos de los guardianes son comunes: nadie sabe cuál es el suyo", "las parejas se forman en fiestas, por un sorteo que preparan los gobernantes", "como el criador de perros y caballos, quiere que tengan hijos los mejores", "ellas de los {20|15|30} a los 40 años, ellos de los 25 a los 55", "los bebés vienen a esta crianza, en un barrio aparte, con nodrizas", "las madres dan el pecho sin saber a quién; las nodrizas velan de noche", "todos se llaman hermanos, padres e hijos según su edad" },
            new[] { "cada madre se lleva a su hijo a casa", "los niños se crían en el campamento con las armas" },
            new[] { "¿Los guardianes tienen familia?", "¿Cómo se forman las parejas?", "¿Por qué así?", "¿A qué edad tienen hijos?", "¿Y los bebés?", "¿Y las madres?", "¿Cómo se llaman entre sí?" },
            "Platón, República V 457c–461e"),
        new Reto("rep-caverna", "La caverna", "Dentro de la cueva, Platón te hace vivir su imagen más famosa",
            new[] { "los presos miran la pared del fondo, atados desde niños", "detrás hay un muro bajo y un fuego; sobre el muro pasan figuras", "los presos creen que las sombras son las cosas de verdad", "suelta a uno y lo gira hacia el fuego: le duelen los ojos", "sube con él por la cuesta hasta la salida", "fuera, el sol: la idea del bien, que hace ver y da la vida", "hay que volver a bajar a ayudar a los demás, aunque cueste" },
            new[] { "las sombras son la verdad y no hay que salir", "el que sale se queda fuera para siempre" },
            new[] { "¿Dónde estamos?", "¿Qué hay detrás?", "¿Qué creen los presos?", "¿Qué hacemos?", "¿Adónde vamos?", "¿Qué es esa luz?", "¿Y los demás?" },
            "Platón, República VII 514a–521b"),
        new Reto("rep-filosofos", "Los reyes filósofos y la justicia", "En la casa de los gobernantes, Platón cuenta cómo se forma quien gobierna y qué es la justicia",
            new[] { "gobiernan los filósofos, o los reyes que filosofen de verdad", "de los 20 a los 30 años: aritmética, geometría, astronomía y armonía", "de los 30 a los {35|40|25}: la dialéctica", "quince años de cargos y de guerra, para ganar experiencia", "desde los 50, por turnos, gobiernan como un deber y vuelven a estudiar", "la justicia: que cada uno haga lo suyo y no se meta en lo de los demás" },
            new[] { "gobierna el más rico", "gobiernan desde los 20 años" },
            new[] { "¿Quién gobierna tu ciudad?", "¿Qué estudian?", "¿Y después?", "¿Ya gobiernan entonces?", "¿Y luego?", "¿Qué es la justicia?" },
            "Platón, República V 473c–d; VII 535a–540c; IV 433a–b"),
    };
    static readonly Paso[] PasosRepublica =
    {
        new Paso("manadas", "Redil de las manadas", "rep-manadas", "Platón", "Junto al redil de las manadas, Platón cuenta qué tienen que ver los perros con los guardianes"),
        new Paso("necesidades", "Mercado del ágora", "rep-necesidades", "Platón", "Entrad por la puerta hasta el mercado: cómo nace una ciudad"),
        new Paso("metales", "Templo de Apolo", "rep-metales", "Platón", "Junto al templo de Apolo, el mito de los metales"),
        new Paso("guardianes", "Mesa común del campamento (syssition)", "rep-guardianes", "Platón", "En la mesa común del campamento, la vida de los guardianes"),
        new Paso("musica", "Escuela de música", "rep-musica", "Platón", "En la escuela de música, qué se canta en la ciudad y qué se hace con los poetas"),
        new Paso("gimnasio", "Patio del gimnasio de Calípolis", "rep-gimnasio", "Platón", "En el gimnasio, guardianes y guardianas entrenan juntos"),
        new Paso("crianza", "Sala de las nodrizas (crianza común)", "rep-crianza", "Platón", "En la crianza común, los hijos de todos"),
        new Paso("caverna", "Fondo de la caverna", "rep-caverna", "Platón", "En la caverna, del fondo de las sombras a la luz"),
        new Paso("filosofos", "Sala del consejo de los gobernantes", "rep-filosofos", "Platón", "En la casa de los gobernantes, los reyes filósofos y la justicia"),
    };
    static readonly Reto[] RetosLiceo =
    {
        new Reto("lic-bien", "Todo tiende a un bien", "Paseando por el perípato, como siempre enseña, Aristóteles empieza su Ética: ¿qué buscamos con todo lo que hacemos?",
            new[] { "todo arte, toda investigación y toda acción tienden a algún bien", "unos fines sirven a otros: la brida a la equitación, la equitación a la estrategia", "el fin último, que se busca por sí mismo, es la felicidad (eudaimonía)", "lo propio del ser humano es vivir según la razón", "la felicidad es la actividad del alma según la virtud, en una vida entera", "una golondrina no hace verano, ni un solo día hace feliz" },
            new[] { "la felicidad es tener mucho dinero", "el fin último es el placer del momento" },
            new[] { "¿Por qué hacemos lo que hacemos?", "¿Unos fines sirven a otros?", "¿Y cuál es el último?", "¿Qué es lo propio del ser humano?", "¿Entonces qué es ser feliz?", "¿Basta un día feliz?" },
            "Aristóteles, Ética a Nicómaco I 1 1094a1–18; I 4 1095a17–20; I 7 1097a15–1098a20"),
        new Reto("lic-habito", "La virtud se hace con la costumbre", "En la palestra, entre los que entrenan, Aristóteles explica de dónde salen las virtudes del carácter",
            new[] { "las virtudes no nacen con nosotros: nacemos capaces de recibirlas", "la piedra lanzada mil veces hacia arriba no se acostumbra a subir", "nos hacemos citaristas tocando la cítara", "nos hacemos justos haciendo cosas justas, y valientes haciendo cosas valientes", "por eso importa tanto acostumbrarse bien desde niños" },
            new[] { "unos nacen virtuosos y otros no", "basta con saber qué es la virtud" },
            new[] { "¿Nacemos ya virtuosos?", "¿No se puede acostumbrar todo?", "¿Cómo se aprende un arte?", "¿Y la virtud?", "¿Desde cuándo?" },
            "Aristóteles, Ética a Nicómaco II 1 1103a14–b25"),
        new Reto("lic-medio", "El término medio, como en la dieta del atleta", "En la pista, junto al entrenador, Aristóteles explica la virtud como un término medio",
            new[] { "en todo hay exceso, defecto y término medio", "si 10 minas de comida son mucho y 2 poco, el entrenador no manda {6|10|2} a todos", "a Milón el luchador, poco; al que empieza a entrenar, mucho", "el medio es relativo a nosotros, no a la cosa", "el valor está entre la cobardía y la temeridad", "acertar el medio es difícil: hay que alejarse del extremo más contrario" },
            new[] { "el medio es siempre la mitad exacta", "el valor es no tener miedo nunca" },
            new[] { "¿Siempre hay un término medio?", "¿Cuánto debe comer un atleta?", "¿Lo mismo para todos?", "¿Entonces el medio de qué es?", "¿Y el valor?", "¿Es fácil acertar?" },
            "Aristóteles, Ética a Nicómaco II 6 1106a26–b7; II 7 1107a33–b4; II 9 1109a24–35"),
        new Reto("lic-deliberar", "Deliberar y elegir", "En el jardín, mientras traza una figura en la tierra, Aristóteles explica cómo elegimos",
            new[] { "elegimos lo que depende de nosotros y se puede hacer", "no deliberamos sobre los fines, sino sobre los medios", "el médico no delibera si curará, ni el orador si persuadirá", "se busca hacia atrás, como al resolver una figura, hasta lo primero que podemos hacer", "lo último del análisis es lo primero en hacerse" },
            new[] { "deliberamos sobre si queremos ser felices", "se elige lo imposible si se desea mucho" },
            new[] { "¿Sobre qué elegimos?", "¿Deliberamos sobre todo?", "¿Ni siquiera el médico?", "¿Cómo se delibera?", "¿Y por dónde se empieza?" },
            "Aristóteles, Ética a Nicómaco III 2–3 1111b20–1112b24"),
        new Reto("lic-justicia", "La justicia y la regla de plomo", "En el mouseion, ante la mesa de los constructores, Aristóteles explica la justicia y la equidad",
            new[] { "la justicia distributiva reparte según el mérito: es proporcional", "la correctiva iguala: el juez quita al que ganó y da al que perdió", "la ley habla en general y no prevé todos los casos", "la equidad corrige la ley donde falla por ser general", "como la regla de plomo de los constructores de Lesbos, que se adapta a la forma de la piedra" },
            new[] { "la justicia es dar a todos lo mismo siempre", "la ley no se equivoca nunca" },
            new[] { "¿Cómo se reparte con justicia?", "¿Y si alguien perjudica a otro?", "¿La ley sirve para todo?", "¿Entonces qué hacemos?", "¿Cómo es eso?" },
            "Aristóteles, Ética a Nicómaco V 3 1131a24–29; V 4 1132a6–30; V 10 1137b11–32"),
        new Reto("lic-prudencia", "La prudencia y las otras formas de saber", "En la biblioteca, entre sus rollos, Aristóteles distingue las maneras de saber",
            new[] { "cinco modos de acertar con la verdad: arte, ciencia, prudencia, sabiduría e intelecto", "el arte produce cosas; la prudencia acierta en cómo vivir bien", "la prudencia trata de lo particular: hace falta experiencia", "por eso un joven puede ser buen geómetra, pero no prudente", "sabe más quien sabe que la carne de ave es sana que quien solo sabe que la ligera lo es", "sin prudencia no hay virtud completa, ni prudencia sin virtud" },
            new[] { "la prudencia se aprende solo en los libros", "el más listo es siempre el más prudente" },
            new[] { "¿Cuántas maneras hay de saber?", "¿Qué diferencia hay entre arte y prudencia?", "¿La prudencia se aprende en los libros?", "¿Por eso los jóvenes…?", "¿Un ejemplo?", "¿Y la virtud sin prudencia?" },
            "Aristóteles, Ética a Nicómaco VI 3 1139b15–17; VI 4–5 1140a1–b6; VI 7–8 1141b14–1142a16; VI 13 1144b30–32"),
        new Reto("lic-akrasia", "Saber y no hacer: el pastel de miel", "En la cocina, delante de los pasteles de miel, Aristóteles explica por qué a veces hacemos lo que sabemos que no conviene",
            new[] { "el incontinente sabe que algo es malo y lo hace igual", "Sócrates decía que nadie obra mal sabiéndolo", "una razón dice: «no conviene probar lo dulce»", "otra: «lo dulce es agradable, y esto es dulce»; y el deseo empuja", "el saber está ahí, pero dormido, como en el que duerme o está borracho", "el continente siente el deseo y lo vence; el templado ya no lo desea así" },
            new[] { "el incontinente no sabe nada", "el templado tiene más deseos que nadie" },
            new[] { "¿Por qué hacemos lo que sabemos que no conviene?", "¿Sócrates no decía otra cosa?", "¿Qué pasa ante este pastel?", "¿Y entonces?", "¿Dónde queda lo que sabíamos?", "¿Y el que se domina?" },
            "Aristóteles, Ética a Nicómaco VII 1–3 1145b8–1147b19; VII 9 1151b32–1152a3"),
        new Reto("lic-amistad", "La amistad: otro yo", "En el andrón, en el banquete con sus discípulos, Aristóteles habla de la amistad",
            new[] { "nadie querría vivir sin amigos, aunque tuviera todos los demás bienes", "hay tres clases: por utilidad, por placer y por virtud", "las de utilidad y placer se acaban cuando acaba lo que se buscaba", "la perfecta es la de los buenos, que quieren el bien del otro por él mismo", "pide tiempo y trato: hay que comer juntos muchas medidas de sal", "el amigo es otro yo" },
            new[] { "los amigos se tienen solo para pedir favores", "la amistad perfecta nace en un día" },
            new[] { "¿Hacen falta amigos?", "¿Hay clases de amistad?", "¿Duran todas?", "¿Cuál es la mejor?", "¿Cómo se hace un amigo así?", "¿Qué es un amigo?" },
            "Aristóteles, Ética a Nicómaco VIII 1 1155a5–6; VIII 3 1156a6–b29; IX 4 1166a31–32"),
        new Reto("lic-contemplar", "La vida feliz y lo que falta", "Bajo los plátanos, junto al río, Aristóteles cierra su Ética y abre la Política",
            new[] { "si la felicidad es actividad según la virtud, la más alta es la del intelecto: contemplar", "contemplar es lo más continuo, lo más placentero y lo que más se basta a sí mismo", "aun así somos humanos: necesitamos salud, comida y amigos", "las palabras no bastan para hacer buenos: hacen falta costumbres y leyes", "por eso hay que estudiar las leyes y las constituciones: la Política" },
            new[] { "el sabio no necesita comer ni amigos", "basta con leer la Ética para ser bueno" },
            new[] { "¿Cuál es la vida más feliz?", "¿Por qué esa?", "¿Y lo demás no importa?", "¿Basta con enseñar esto?", "¿Y entonces?" },
            "Aristóteles, Ética a Nicómaco X 7 1177a12–b26; X 8 1178b33–35; X 9 1179b4–1181b23"),
    };
    static readonly Paso[] PasosLiceo =
    {
        new Paso("bien", "El perípato", "lic-bien", "Aristóteles", "Aristóteles te espera en el perípato: pasea con él y pregúntale qué buscamos con todo lo que hacemos"),
        new Paso("habito", "Patio de la palestra del Liceo", "lic-habito", "Aristóteles", "En la palestra: de dónde salen las virtudes"),
        new Paso("medio", "Pista del Liceo", "lic-medio", "Aristóteles", "En la pista, con el entrenador: el término medio"),
        new Paso("deliberar", "Jardín del Liceo", "lic-deliberar", "Aristóteles", "En el jardín: cómo deliberamos y elegimos"),
        new Paso("justicia", "Mouseion del Liceo", "lic-justicia", "Aristóteles", "En el mouseion: la justicia y la equidad"),
        new Paso("prudencia", "Biblioteca de Aristóteles", "lic-prudencia", "Aristóteles", "En la biblioteca: la prudencia y las otras maneras de saber"),
        new Paso("akrasia", "Cocina de la casa junto al jardín", "lic-akrasia", "Aristóteles", "En la cocina, ante un pastel de miel: saber y no hacer"),
        new Paso("amistad", "Andrón de la casa junto al jardín", "lic-amistad", "Aristóteles", "En el andrón, en el banquete: la amistad"),
        new Paso("contemplar", "Arboleda de plátanos junto al Iliso", "lic-contemplar", "Aristóteles", "Bajo los plátanos, junto al río: la vida feliz"),
    };
    /// <summary>Los diálogos de la Academia que van en su historia (dialogos-academia.ts): con quién y lo que se ordena.</summary>
    public static readonly Dialogo[] DialogosAcademia =
    {
        new Dialogo("Aristóteles", "dialogo-aristoteles", "Hablar con Aristóteles: por qué filosofar", "Aristóteles, con 24 años, anima a estudiar (lo escribirá en su Protréptico)",
            new[] { "todos los seres humanos desean por naturaleza saber", "si hay que filosofar, hay que filosofar", "y si no hay que filosofar, también hay que filosofar para demostrarlo", "así que en cualquier caso hay que filosofar" },
            new[] { "filosofar solo sirve a los ricos", "saber no da ningún gusto" },
            "Aristóteles, Metafísica I 980a; Protréptico, fr. 2 Ross (el argumento citado por Alejandro y Olimpiodoro)"),
        new Dialogo("Espeusipo", "dialogo-espeusipo", "Hablar con Espeusipo: ordenar los seres por su parecido", "Espeusipo clasifica plantas y animales en su libro de las Semejanzas",
            new[] { "fíjate en qué se parecen dos seres", "junta los que se parecen en lo esencial", "sepáralos de los que difieren", "da un nombre a cada grupo y sigue con el siguiente" },
            new[] { "junta los seres por su tamaño solamente", "pon nombre antes de mirarlos" },
            "Diógenes Laercio IV 2–5; Ateneo II–IX (citas de las Semejanzas, Hómoia, de Espeusipo)"),
        new Dialogo("Filipo de Opunte", "dialogo-filipo", "Hablar con Filipo de Opunte: el ciclo de Metón", "Filipo cuenta lunas y años para el calendario",
            new[] { "un mes lunar dura unos {29|35|20} días y medio", "doce meses lunares se quedan cortos para un año del sol", "Metón vio que {19|12|8} años del sol son casi justos 235 meses lunares", "por eso cada 19 años se añaden siete meses y el calendario no se desajusta" },
            new[] { "un año tiene justo doce lunas", "el mes lunar dura 40 días" },
            "Diodoro XII 36 (el ciclo de Metón, 432 a. C.); Diógenes Laercio III 37 (Filipo, astrónomo)"),
        new Dialogo("Axiotea de Fliunte", "dialogo-axiotea", "Hablar con Axiotea: el valor de venir", "Axiotea vino desde Fliunte a estudiar con Platón",
            new[] { "leyó en Fliunte un libro de Platón, la República", "decidió venir a Atenas a estudiar en la Academia", "viste como un hombre para estudiar entre ellos", "estudia y discute como cualquiera de los discípulos" },
            new[] { "vino porque se lo mandaron", "en la Academia solo escucha y nunca habla" },
            "Diógenes Laercio III 46; Temistio, Discurso 23, 295c (Axiotea leyó la República y vino a Atenas)"),
    };
}
