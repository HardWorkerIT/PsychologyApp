namespace PsychologyApp.Application.Articles;

public static partial class ArticleContent
{
    private static readonly Article[] AdditionalArticlesEs =
    [
        new(
            ArticleIds.CallNerves,
            "Nervios antes de una llamada",
            "Prepara una conversación, no una actuación perfecta",
            "TipsAndUpdates",
            2,
            [
                P("Necesitas llamar al taller para saber si algo que dejaste allí está listo. Marcas el número, lo borras y vuelves a pensar cómo empezar. Decide qué resultado quieres obtener. En este caso basta con saber cuándo puedes recoger el encargo o acordar quién te avisará y cuándo."),
                H("Ten a mano una nota breve"),
                P("Anota el número de pedido, tu pregunta y la primera frase. Por ejemplo: «Hola, llamo por una reparación. ¿Cuándo puedo pasar a recogerla?». Si te cuesta apuntar mientras escuchas, abre una nota o prepara papel antes de llamar. Anota lo que te hará falta después, como el día, la hora y la dirección."),
                H("Prepara una frase para hacer una pausa"),
                P("Si te responden muy rápido, pide que repitan lo que no oíste: «¿Podría decirme otra vez a qué hora cierran?». Si te piden elegir una hora y necesitas mirar tu agenda, di: «Un momento, voy a consultar el calendario». Al final confirma el acuerdo con tus propias palabras. Aunque sigas sintiendo nervios, puedes obtener la información."),
                H("Elige qué hacer después de la llamada"),
                P("Apunta el resultado en una línea. Si no contestan, decide cuándo volver a llamar o si puedes obtener respuesta por escrito. Si la llamada no es accesible o resulta demasiado agotadora, prueba el chat, el correo o la ayuda de alguien de confianza. Si los nervios te impiden con frecuencia resolver asuntos importantes, puedes comentarlo con un profesional.")
            ]),
        new(
            ArticleIds.WaitingForReply,
            "Esperar una respuesta",
            "Tolerar la incertidumbre y elegir el siguiente paso",
            "TipsAndUpdates",
            2,
            [
                P("Al esperar una respuesta es fácil empezar a imaginar: «He dicho algo mal», «Me están ignorando» o «Esto es urgente». Pero el silencio, por sí solo, no explica por qué alguien no responde. Puede estar ocupado, lejos del móvil, pensando qué decir o no tener ganas de contestar todavía. Hasta saber más, intenta no tratar una explicación como si fuera un hecho."),
                H("Separa el hecho de la interpretación"),
                P("Por ejemplo, el mensaje aparece como leído, pero no hay respuesta. Los hechos son la confirmación de lectura y la hora. Pensar «la relación se ha acabado» es una interpretación posible, no una prueba. Nombra otras dos posibilidades, incluida una neutra. No tienes que convencerte de que todo va bien; basta con reconocer que aún tienes poca información."),
                H("Comprueba si hace falta actuar ahora"),
                P("¿Hay un plazo, una cuestión de seguridad o una consecuencia que no pueda esperar? Si es así, no dependas solo del chat: usa otro canal adecuado, contacta con alguien que pueda ayudarte o, si existe un peligro inmediato, con los servicios locales de emergencia. Si no es urgente, decide cuándo volverás a mirar. No hay un tiempo de espera universal: ten en cuenta la situación y los acuerdos que hayáis hecho."),
                H("Un plan en vez de comprobar una y otra vez"),
                List(
                    "Di lo que sabes sin sacar conclusiones: «Todavía no hay respuesta».",
                    "Pregúntate qué información necesitas realmente y si puedes conseguirla de otra forma.",
                    "Elige cuándo mirarás de nuevo y aparta el chat hasta entonces.",
                    "Haz una tarea breve que no dependa de recibir una notificación."),
                P("Si la respuesta es importante y ya ha pasado el plazo acordado, puedes enviar un único mensaje breve y sin reproches: «¿Puedes decirme si podrás responder hoy? Si no, buscaré otra opción». Así expresas lo que necesitas y dejas espacio para una respuesta sincera."),
                H("Si ocurre con frecuencia"),
                P("Fíjate en el patrón, no en una sola pausa. En un momento tranquilo podéis hablar de qué plazos de respuesta son importantes para cada uno y qué hacer cuando alguien no está disponible. Puedes decidir con la información que tienes. El silencio de otra persona no mide tu valor, y una explicación neutral no te obliga a esperar indefinidamente.")
            ]),
        new(
            ArticleIds.AfterSocialEvent,
            "Después de un encuentro: no repases cada frase",
            "Reflexiona sin convertir la conversación en una crítica hacia ti",
            "TipsAndUpdates",
            2,
            [
                P("Después de una reunión importante, la conversación puede volver una y otra vez a la mente. Es fácil fijarse en las pausas, las frases incómodas o la expresión de alguien y concluir que todo salió mal. Pero la memoria no es una grabación completa: el cansancio, la ansiedad y lo que ahora parece importante influyen en lo que recuerdas."),
                H("Separa lo observado de lo que interpretas"),
                P("Anota un momento concreto: ¿qué dijiste o hiciste realmente? Después escribe aparte la conclusión sobre ti, como «soy aburrido» o «se decepcionaron». Eso es una interpretación. ¿Qué otras explicaciones caben? Quizá la conversación terminó pronto, la otra persona tenía prisa o el tema era difícil. No tienes que elegir la explicación más positiva; basta con no tratar la versión ansiosa como si estuviera demostrada."),
                H("¿Hace falta dar algún paso?"),
                P("Comprueba si hay una promesa concreta, una pregunta o un error que realmente debas atender. Si lo hay, apunta qué harás y cuándo volverás al asunto: por ejemplo, aclarar un detalle mañana. Si no hay un paso así, repetir la escena probablemente no aporte información. Puedes decirte: «Ya he revisado lo que podía; todavía no hay datos nuevos»."),
                H("Una forma breve de cerrar el encuentro"),
                List(
                    "Nombra un momento neutro o agradable sin juzgarte por completo.",
                    "Si tienes una pregunta, guárdala para aclararla con calma.",
                    "Elige una transición al presente: agua, silencio, un paseo o una tarea pequeña.",
                    "Si vuelve el pensamiento, reconócelo y deja el repaso para el momento que elegiste."),
                P("El objetivo no es demostrar que el encuentro fue perfecto. Basta con decidir si queda una acción útil y permitir que lo demás siga siendo incierto. Si estas preocupaciones afectan a menudo a tus relaciones o al descanso, puedes hablarlo con un profesional."),
            ]),
        new(
            ArticleIds.FearOfMistakes,
            "Un error no es una sentencia",
            "Define qué significa suficientemente bien",
            "TipsAndUpdates",
            2,
            [
                P("El miedo a equivocarse puede convertir una tarea normal en un examen: revisar todo varias veces, esperar a tener plena seguridad o aplazar el comienzo. No se trata de restar importancia a los errores. Puede ayudar decidir de antemano qué importa, qué riesgo hay que comprobar y dónde está un punto razonable para parar."),
                H("Define de antemano qué es suficiente"),
                P("Describe el resultado de forma observable: enviar un mensaje con los datos necesarios, preparar un borrador o cumplir los requisitos esenciales. Después pregúntate qué consecuencia real tendría un error y qué comprobación reduciría ese riesgo. En temas de seguridad, salud, dinero o documentos importantes pueden aplicarse normas específicas y revisiones cuidadosas; el criterio de «suficientemente bien» no las sustituye."),
                H("Si el error ya ocurrió"),
                P("Separa el hecho de la valoración sobre ti. En vez de «lo he estropeado todo», nombra lo ocurrido: «el archivo tiene una fecha incorrecta». Averigua a quién afecta, si se puede corregir y a quién hay que avisar. Hacerse responsable significa dar un paso útil para reparar, no castigarse sin fin."),
                H("Un repaso breve sin atacarte"),
                List(
                    "¿Qué ocurrió, descrito como hechos?",
                    "¿Cuál es el impacto real y qué sigo suponiendo?",
                    "¿Qué paso puede corregir o limitar el efecto?",
                    "¿Qué puedo ajustar la próxima vez sin exigirme ser infalible?"),
                P("Si el miedo a equivocarte dificulta de forma habitual el trabajo, los estudios o las relaciones, puedes hablarlo con un profesional. No significa que haya algo mal en ti; puede servir para encontrar un apoyo adecuado."),
            ]),
        new(
            ArticleIds.ChangeAnxiety,
            "Cuando los cambios inquietan",
            "Separa lo conocido, lo incierto y lo que puedes influir",
            "TipsAndUpdates",
            2,
            [
                P("Un cambio puede inquietar incluso si lo deseas: cambia la rutina y el resultado no está claro. Planear todas las posibilidades agota sin hacer previsible el futuro. Separa lo que puedes hacer hoy de las preguntas que aún no tienen respuesta."),
                H("Usa tres columnas"),
                P("Anota qué sabes, qué no sabes y qué puedes influir. Por ejemplo, la fecha de una mudanza puede estar decidida, la ruta no, y hoy puedes reunir documentos. Investiga una duda primero si su respuesta cambiaría tu próxima decisión."),
                H("Elige el paso más próximo"),
                P("¿Qué acción pequeña ayudaría en las próximas 24 horas: confirmar un plazo, preparar algo, hablar con alguien implicado o reservar tiempo para descansar? Si ahora no puedes actuar, fija un momento para volver al tema. No garantiza el resultado, pero evita cargar con la pregunta todo el día."),
                List(
                    "Nombra qué ha cambiado de hecho.",
                    "Elige una pregunta que afecte a una decisión.",
                    "Define una acción o cuándo volverás a comprobarlo.",
                    "Deja lo demás pendiente hasta tener nuevos datos."),
                P("Si el cambio implica peligro o consecuencias graves, confirma los hechos y busca ayuda adecuada."),
            ]),
        new(
            ArticleIds.WorryBeforeTask,
            "Antes de una tarea difícil",
            "Empieza con un paso seguro y acotado",
            "TipsAndUpdates",
            2,
            [
                P("Antes de una tarea importante, la ansiedad puede decirte que esperes a tener plena seguridad o un plan perfecto. La disposición no siempre aparece antes de empezar. Primero identifica qué la hace difícil: un resultado poco claro, demasiado volumen, falta de información, la posibilidad de equivocarte o una conversación."),
                H("Elige la primera parte"),
                P("Escoge un paso seguro de 5 a 15 minutos: abrir un documento, reunir materiales, leer las instrucciones o hacer una pregunta para aclarar algo. Decide de antemano dónde pararás. Si necesitas permiso, conocimientos o el acuerdo de alguien, no lo adivines: anota a quién puedes preguntar."),
                H("Revisa el plan, no tu valor"),
                P("Después del primer paso, comprueba qué está más claro y qué sigue siendo una incógnita. Puedes continuar, hacer una pausa o cambiar el plan. Parar en el punto previsto también es respetar el acuerdo contigo. Si la tarea sigue siendo demasiado grande, divídela más o pide apoyo en vez de atribuir la dificultad a falta de voluntad.")
            ]),
        new(
            ArticleIds.AvoidedFirstStep,
            "Da solo el primer paso",
            "Empezar puede llevar dos minutos",
            "TipsAndUpdates",
            2,
            [
                P("Cuando una tarea parece grande o poco clara, es fácil evitarla entera. No siempre es pereza: quizá no sabes por dónde empezar, tienes poca energía o equivocarte parece demasiado costoso. No necesitas prometerte que lo terminarás todo. Haz que el comienzo sea visible y limitado."),
                H("Convierte el objetivo en una acción"),
                P("«Ponerme con el informe» no indica qué hacer ahora. «Abrir el archivo y anotar tres preguntas» sí. Un buen primer paso es breve, concreto y posible en este momento. Si todavía te bloquea, hazlo más pequeño: abrir el documento, encontrar la página o escribir un título."),
                H("Quita un obstáculo"),
                P("Observa qué estorba más: no encontrar un archivo, tener demasiados materiales, no saber cuándo estará terminado o las distracciones del móvil. Elimina solo una barrera. Organizar todo el proceso puede convertirse en otra manera de posponerlo."),
                H("Una prueba, no una promesa"),
                P("Pon un temporizador de cinco o diez minutos y permítete parar cuando suene. Después comprueba qué ha cambiado: ¿está más claro?, ¿tienes energía para seguir?, ¿necesitas información o ayuda? Parar según lo previsto también completa un paso."),
                H("Un plan para los próximos minutos"),
                List(
                    "Escribe el resultado deseado en una frase.",
                    "Elige una acción que puedas ver o comprobar.",
                    "Prepara una cosa necesaria y quita un obstáculo.",
                    "Después del inicio breve, decide si sigues, simplificas o pides ayuda."),
                P("Si incluso las tareas pequeñas siguen pareciendo inabordables durante mucho tiempo y esto afecta a tu día a día, habla con alguien de confianza o con un profesional sobre la carga y los apoyos disponibles."),
            ]),
        new(
            ArticleIds.CheckingLoop,
            "Comprueba y detente",
            "Define el objetivo sin omitir las medidas de seguridad necesarias",
            "TipsAndUpdates",
            2,
            [
                P("Comprobar repetidamente puede aliviar la inquietud un momento y después vuelve la duda: «¿Y si se me pasó algo?». Algunas comprobaciones son obligatorias. No se trata de dejar de revisar todo, sino de distinguir una revisión necesaria de repetirla sin motivos nuevos."),
                H("Antes de comprobar"),
                P("Antes, define qué necesitas confirmar, qué fuente es fiable y qué significará que has terminado. Para un billete, quizá baste con comparar fecha y destino con el documento oficial. Si una norma exige una segunda revisión, síguela: un límite personal no sustituye un procedimiento obligatorio."),
                H("Si vuelve la duda"),
                P("Si vuelve la duda, pregunta si cambiaron las circunstancias, hay datos nuevos o existe un requisito distinto. Si es así, revisa esa parte. Si no, anota que comprobaste según la regla elegida y sigue con otra cosa. No hace falta esperar a sentir calma total."),
                H("Una comprobación con límites claros"),
                List(
                    "Nombra el objetivo.",
                    "Elige una fuente fiable y el número de revisiones necesario.",
                    "Marca la tarea como terminada.",
                    "Vuelve a comprobar si aparecen datos o requisitos de seguridad nuevos."),
                P("Si las comprobaciones ocupan mucho tiempo o limitan tu vida, busca apoyo profesional. No omitas controles necesarios para la seguridad.")
            ]),
        new(
            ArticleIds.PublicPlaceAnxiety,
            "Ansiedad en un lugar concurrido",
            "Reduce la carga y conserva la posibilidad de elegir",
            "TipsAndUpdates",
            2,
            [
                P("El ruido, la cercanía, la espera o sentir que no puedes salir pueden aumentar la ansiedad. No tienes que obligarte a aguantar ni considerar que irte es fracasar. Primero observa la situación y elige un paso adecuado."),
                H("Encuentra un apoyo disponible"),
                P("Si puedes, ve a un lugar más tranquilo y localiza la salida. Puedes nombrar objetos o notar los pies en el suelo. Son opciones, no un ritual; omite la atención al cuerpo si te resulta incómoda."),
                H("Decide qué hacer ahora"),
                P("Pregúntate si cambiar de lugar o ritmo te permitiría quedarte. ¿Ayudaría una pausa, aplazar el plan o llamar a alguien? Elige un paso en vez de exigirte calma inmediata. Si hay peligro, pide ayuda para llegar a un sitio seguro."),
                H("Un plan breve"),
                List(
                    "Busca un sitio seguro y localiza la salida.",
                    "Reduce un estímulo si puedes.",
                    "Elige quedarte, pausar, salir o pedir apoyo.",
                    "Deja un ejercicio si aumenta el malestar."),
                P("Si estas situaciones interfieren a menudo con tu vida, háblalo con un profesional. Ante un peligro inmediato, contacta con emergencias.")
            ]),
        new(
            ArticleIds.MorningWorry,
            "Una mañana sin lista de preocupaciones",
            "Elige la prioridad de hoy y asigna un momento al resto",
            "TipsAndUpdates",
            2,
            [
                P("Por la mañana, todas las tareas pendientes pueden parecer urgentes. Repasar mentalmente la semana entera aumenta la carga y dificulta ver qué requiere atención hoy. Un plan breve ayuda a elegir el siguiente paso en vez de intentar controlarlo todo."),
                H("Separa lo urgente de lo importante"),
                P("Anota lo que te preocupa y marca una tarea con plazo o consecuencia real para hoy. Elige el primer paso y una hora. Si depende de otra persona, apunta a quién preguntar o qué apoyo pedir. Pasa el resto a un momento concreto."),
                H("Comprueba necesidades básicas"),
                P("Antes de exigirte rendir mucho, piensa qué facilitaría empezar: agua, comida, medicación prescrita, calma o ropa cómoda. Reduce el plan si cambia tu salud o situación."),
                H("Un plan para unos minutos"),
                List(
                    "¿Qué requiere realmente una acción hoy?",
                    "¿Cuál es el paso más pequeño?",
                    "¿Cuándo volveré a las otras cuestiones?",
                    "¿Qué me ayudaría físicamente ahora?"),
                P("Si la preocupación matutina altera a menudo tus actividades o el sueño, háblalo con un profesional.")
            ]),
        new(
            ArticleIds.SensoryOverload,
            "Cuando hay demasiados sonidos y tareas",
            "Reduce estímulos y recupera opciones",
            "TipsAndUpdates",
            2,
            [
                P("Las conversaciones, avisos, pantallas brillantes y peticiones simultáneas pueden sobrecargar la atención. Puede costar seguir lo que dicen o continuar una actividad habitual. Es una señal de carga, no de falta de esfuerzo. Empieza por un cambio posible."),
                H("Reduce una fuente de carga"),
                P("Ve a un lugar más tranquilo, silencia un aviso no esencial, baja el brillo o pide que hablen de uno en uno. Si no puedes salir, reduce tareas y pide que repitan una instrucción. Elige cambios seguros y realistas."),
                H("Conserva la opción de parar"),
                P("Si respirar de cierta forma, cerrar los ojos o centrarte en el cuerpo aumenta el malestar, para y elige un punto externo o una pausa. Puedes decir: «Necesito menos ruido; responderé después». No tienes que explicar más."),
                H("Plan para reducir estímulos"),
                List(
                    "Observa qué te afecta más.",
                    "Cambia un factor: sonido, luz, ritmo o distancia.",
                    "Aplaza una decisión no esencial.",
                    "Pide ayuda si no puedes salir o parar por tu cuenta."),
                P("Si aparece de repente con síntomas intensos o no puedes mantenerte a salvo, busca ayuda.")
            ]),
        new(
            ArticleIds.EveningTension,
            "Termina el día con suavidad",
            "Anota lo pendiente sin seguir planificando toda la noche",
            "TipsAndUpdates",
            2,
            [
                P("Por la noche, las tareas pendientes pueden parecer una prueba de que el día no fue suficiente. Intentar resolverlo todo mentalmente antes de dormir puede alargar la jornada. Una nota breve y una transición clara ayudan a dejar las tareas por ahora."),
                H("Cierra los asuntos abiertos"),
                P("Anota qué está hecho, qué necesita realmente un siguiente paso y qué puede esperar. Para una tarea importante, escribe el primer paso concreto para mañana y una hora aproximada. Si debes hablar de un plazo o pedir ayuda, apunta a quién y cuándo. No hace falta planificar toda la semana."),
                H("Elige una señal de cierre"),
                P("Guarda la nota y cierra la lista. Después elige una acción sencilla para marcar el final del día: bajar la luz, guardar los materiales, asearte o sentarte en silencio. No garantiza dormir, pero ayuda a no seguir resolviendo tareas en la cama."),
                H("Tres notas para la noche"),
                List(
                    "¿Qué he hecho ya hoy?",
                    "¿Qué tarea necesita un siguiente paso?",
                    "¿Qué puede esperar al momento previsto?"),
                P("Si la preocupación interfiere habitualmente con el sueño, consulta con un profesional sanitario.")
            ]),
        new(
            ArticleIds.AnxietyComedown,
            "Después de un pico de ansiedad",
            "Recupera seguridad y apoyo antes de decidir si analizarlo",
            "TipsAndUpdates",
            2,
            [
                P("Después de una ansiedad intensa quizá quieras entender enseguida la causa y evitar que vuelva. Pero analizarlo estando agotado puede añadir carga. Primero comprueba que estás a salvo y date tiempo para recuperar tu ritmo habitual."),
                H("Vuelve a condiciones sencillas"),
                P("Si estás a salvo, elige algo familiar y poco exigente: sentarte, beber agua, comer, abrigarte o ir a un lugar tranquilo. No tienes que hacer un ejercicio de respiración ni cerrar los ojos. Deja cualquier cosa que aumente el malestar y prueba otra opción."),
                H("Analiza solo lo que pueda ayudar"),
                P("Más tarde, cuando te resulte más fácil concentrarte, anota qué ocurría, qué ayudó aunque fuera un poco y si queda una cuestión práctica para otra ocasión. No tienes que encontrar una única causa ni culparte. Si hace falta actuar, escribe el siguiente paso o con quién hablarlo."),
                H("Una recuperación gradual"),
                List(
                    "Comprueba que estás en un lugar seguro.",
                    "Elige una necesidad sencilla o una actividad conocida.",
                    "Aplaza el análisis si añade tensión.",
                    "Vuelve poco a poco a las tareas habituales."),
                P("Si estos episodios se repiten, afectan mucho a tu vida o incluyen síntomas intensos, busca ayuda profesional.")
            ]),
        new(
            ArticleIds.SafePractice,
            "La práctica no es un examen",
            "Puedes adaptar el ejercicio o parar y conservar el control",
            "TipsAndUpdates",
            2,
            [
                P("Una práctica solo es útil si encaja contigo en ese momento. Completar todos los pasos a cualquier precio no es el objetivo. Puedes cambiar el ritmo, omitir una parte o terminar."),
                H("Conserva opciones antes de empezar"),
                P("Decide cómo pararás y hacia dónde llevarás la atención. Puedes mantener los ojos abiertos, acortar el tiempo, cambiar de postura o elegir un punto externo. Los ejercicios de respiración y atención corporal no sirven a todo el mundo; elige algo que no aumente el malestar."),
                H("Si aparece incomodidad"),
                P("Detente, vuelve a tu respiración natural y mira alrededor. Si es seguro, cambia de postura o pasa a una actividad sencilla y conocida. No tienes que aguantar para terminar. Si el malestar persiste o aumenta, pide apoyo."),
                H("Comprueba antes de practicar"),
                List(
                    "¿Este ejercicio me encaja ahora?",
                    "¿Cómo sabré que debo parar?",
                    "¿Qué haré en su lugar si me incomoda?"),
                P("La práctica no sustituye la ayuda profesional ni la asistencia urgente ante un peligro inmediato.")
            ]),

        new(
            ArticleIds.ThoughtLabel,
            "Ponle nombre al pensamiento",
            "Obsérvalo sin discutir con él",
            "TipsAndUpdates",
            2,
            [
                P("Un pensamiento puede parecer muy convincente, sobre todo cuando estás cansado o con ansiedad. Prueba a anteponer: «Estoy notando el pensamiento de que…». No demuestra que sea falso; separa un evento mental de un hecho comprobado y puede dejar un pequeño espacio para elegir qué hacer."),
                H("Comprueba qué sabes"),
                P("Anota brevemente qué ocurrió y qué interpretaste. Pregúntate: «¿Qué observé directamente? ¿Qué sigue siendo una interpretación?». No hace falta analizar cada pensamiento ni convencerte de lo contrario. Si se refiere a una decisión importante, busca solo información que pueda cambiar de verdad el siguiente paso."),
                H("Vuelve a una acción elegida"),
                P("Elige una acción pequeña relacionada con tu tarea o tus valores: abrir un documento, hacer una pregunta o parar un momento. El pensamiento puede seguir ahí; no tienes que eliminarlo antes. Si el ejercicio aumenta tu malestar, detente y elige un apoyo que te resulte más adecuado."),
                H("Cuando un pensamiento dificulta una conversación"),
                P("Vas a enseñar un borrador a alguien del equipo y te descubres pensando: «Me va a dar vergüenza enseñarlo». Nómbralo una vez: «Me doy cuenta de que estoy pensando que me dará vergüenza». Después, elige una acción que te venga bien. Puedes enseñar el primer párrafo y preguntar si se entiende la idea principal. Decide qué parte te sientes cómodo compartiendo ahora."),
                P("Si vuelve el pensamiento, no hace falta repetir el ejercicio cada vez. Puedes dejarlo sin respuesta y volver a prestar atención al borrador o a lo que te dice la otra persona. Si quieres comprobar una duda concreta, pregunta algo que se pueda responder: «¿Qué parte de este párrafo sigue sin entenderse?»")
            ]),
        new(
            ArticleIds.MindReading,
            "No adivines lo que piensan los demás",
            "Separa lo que observaste de lo que supones",
            "TipsAndUpdates",
            2,
            [
                P("Cuando alguien guarda silencio o responde brevemente, la mente puede completar la historia: «Está enfadado» o «Lo he estropeado». Son posibilidades, pero no las únicas. Ayuda separar lo que realmente viste u oíste del significado que le atribuiste."),
                H("Acláralo si merece la pena"),
                P("Si la relación y la pregunta importan, pregunta con calma y de forma concreta: «¿He entendido bien que…?» o «¿Cuándo te vendría bien hablar?». No exijas una respuesta inmediata si la otra persona está ocupada. Si aclararlo ahora no aporta, reconoce la duda y espera a tener más información."),
                H("No conviertas una suposición en sentencia"),
                P("Mantén abiertas varias explicaciones: quizá la persona está ocupada, cansada o no ha visto el mensaje. Ninguna tiene por qué ser la correcta. El objetivo no es sustituir una certeza por otra, sino no tratar una suposición como prueba. Después decide si hace falta un paso concreto o puedes volver a tus asuntos.")
            ]),
        new(
            ArticleIds.WorstVsLikely,
            "Lo peor no es lo más probable",
            "Prepárate sin vivirlo por adelantado",
            "TipsAndUpdates",
            2,
            [
                P("La ansiedad puede presentar el resultado más difícil como si ya estuviera a punto de ocurrir. En vez de discutir contigo, considera tres opciones: un resultado difícil, uno favorable y el más plausible según los datos disponibles. No es una predicción ni una promesa de que todo saldrá bien; permite incluir más de una posibilidad."),
                H("Distingue prepararte de darle vueltas"),
                P("Para el resultado más plausible, elige un paso útil. Si el peor resultado tendría consecuencias serias, prepara un plan breve y razonable: qué harías y a quién acudirías. No necesitas planear en detalle cada escenario imaginado. Pregúntate qué información nueva cambiaría tu valoración y busca solo esa información."),
                H("Deja abierta la incertidumbre"),
                P("Si te ayuda, anota un dato a favor y otro en contra de cada opción. Si aún no hay datos, escribe «no lo sé». Después vuelve a algo que sí puedas hacer ahora. Ante un peligro real, actúa según los hechos y busca ayuda práctica; este ejercicio no la sustituye.")
            ]),
        new(
            ArticleIds.EvidenceAndUnknown,
            "Lo que sé y lo que todavía no",
            "No llenes un vacío con una suposición ansiosa",
            "TipsAndUpdates",
            2,
            [
                P("Has enviado un archivo a una persona del equipo para que lo apruebe y al anochecer sigue sin haber respuesta. Es fácil pensar «seguro que no le gustó mi trabajo». Si el plazo de mañana depende de esa aprobación, la espera resulta incómoda. Empieza anotando qué sabes y qué tienes que decidir."),
                H("Escribe tres líneas"),
                P("Empieza con un hecho comprobable: «Envié el archivo ayer a las 15:00. Hoy son las 17:00 y no tengo respuesta». Anota después tu suposición: «Quizá el archivo no le convenció». Por último, formula la pregunta pendiente: «¿Ha visto el archivo? ¿Podrá revisarlo antes del mediodía de mañana?». Si das vueltas a lo mismo, basta con un hecho y una pregunta pendiente. No necesitas enumerar todos los motivos posibles del retraso."),
                H("Pregunta por lo que cambiaría tu decisión"),
                P("Piensa qué harías de otra manera si tuvieras respuesta. Si tienes que organizar el trabajo de mañana, envía un solo mensaje concreto: «¿Puedes revisar el archivo antes de las 12:00? Si vas justo de tiempo, avisaré al equipo de que la aprobación se va a demorar». Cuando lo que importa es el plazo, preguntar por él suele servir más que preguntar si todo va bien."),
                H("Prepara un paso si no hay respuesta"),
                P("Decide de antemano qué puedes hacer sin respuesta. Si a las 12:00 no hay aprobación, avisa al equipo de que el plazo es incierto y avanza con una parte independiente. Si el horario es flexible, mira los mensajes a la hora habitual. Cuando vuelvas a sentir ganas de comprobar el chat, recuerda cuándo te hará falta la información."),
                P("Antes de dejar la pregunta para más tarde, comprueba si hay un plazo real o un riesgo que exija actuar antes. Si es así, contacta por la vía adecuada con alguien que pueda ayudarte a resolverlo.")
            ]),
        new(
            ArticleIds.NegativityFilter,
            "Ver la situación completa",
            "Añade un dato que falta sin quitar importancia a lo difícil",
            "TipsAndUpdates",
            2,
            [
                P("Después de un error, la atención puede reducir todo el día a un solo momento. No tienes que buscar «algo positivo» ni decirte que todo está bien. Separa el hecho observable de la conclusión sobre ti: «llegué tarde a una reunión» es un hecho; «siempre decepciono a todo el mundo» es una generalización."),
                H("Comprueba qué más sabes"),
                P("Anota qué ocurrió exactamente, qué estás concluyendo y qué dato ayudaría a comprobar esa conclusión. Por ejemplo: «Llegué tarde a una reunión y avisé de que me retrasaba. Aun así, la otra persona tuvo que esperar; puedo disculparme y dejar más margen la próxima vez». Incluye solo lo que realmente pasó; un detalle neutral basta."),
                H("Responde a la situación"),
                P("Elige lo que hace falta: reparar el efecto, pedir apoyo, aprender para la próxima vez o dejar que el episodio termine. El contexto adicional no elimina la responsabilidad ni justifica el daño. Si hay peligro real o un trato dañino repetido, no busques un dato que lo compense: prioriza tu seguridad y el apoyo. El objetivo no es obligarte a sentirte mejor, sino decidir el siguiente paso con más precisión.")
            ]),
        new(
            ArticleIds.ConversationReplay,
            "Deja de repetir la conversación sin parar",
            "Comprueba si hay datos nuevos o una acción",
            "TipsAndUpdates",
            2,
            [
                P("Después de hablar con alguien, es fácil repasar cada frase e imaginar qué pensó. Un repaso breve puede servir si aporta claridad o permite reparar algo. Repetirlo sin datos nuevos suele agotarte."),
                H("Separa la conclusión del siguiente paso"),
                P("Prueba a hacer una nota breve de tres líneas: qué viste u oíste realmente; qué estás suponiendo y aún no sabes; y si hay una pregunta, un compromiso o una acción concreta que requiera un paso. «Respondió con una frase» es algo observable; «está enfadado conmigo» es una suposición. Si hace falta actuar, elige un paso: preguntar algo por mensaje, cumplir lo prometido o disculparte por una conducta concreta. Evita enviar varios mensajes seguidos solo para sentir certeza."),
                H("Si no hay nada nuevo, haz una pausa"),
                P("Después, pregúntate: ¿hay información nueva o un siguiente paso concreto? Si no, date cuenta y vuelve a lo que estabas haciendo; no hace falta obligarte a dejar de pensar en ello. Si esperas una respuesta, anota cuándo volverás a comprobarlo en vez de revisar continuamente. Si darle vueltas te ocupa mucho tiempo o afecta al sueño y a la vida diaria, puedes hablarlo con un profesional de salud mental.")
            ]),
        new(
            ArticleIds.DecisionFatigue,
            "Simplifica una decisión pequeña",
            "Decide de antemano qué es suficiente",
            "TipsAndUpdates",
            2,
            [
                P("Es la hora de comer y llevas diez minutos mirando el menú. Si te pasa a menudo, puedes adelantar parte de la decisión. Pregúntate si la elección se puede cambiar con facilidad y qué ocurriría si sale mal. Para una comida corriente quizá baste una regla sencilla. Una compra importante o una decisión que afecte a la seguridad de alguien merece su propia comprobación."),
                H("Define qué te sirve hoy"),
                P("Elige dos condiciones que importen hoy. Quizá tienes media hora para comer y quieres respetar tu presupuesto habitual. Mira dos opciones disponibles. Si las dos encajan, elige la que puedas conseguir antes. Si ninguna encaja, prueba en la cafetería de al lado o prepara algo con lo que ya tienes."),
                H("Ten una alternativa preparada"),
                P("Para las decisiones repetidas, establece una regla que puedas cumplir. Por ejemplo: «Los días de trabajo elijo uno de dos platos conocidos. Si no queda ninguno o la espera es larga, voy a la tienda de al lado». Apunta la regla si así te resulta más fácil recordarla. Puede servirte cuando tengas prisa. Si dispones de tiempo, puedes elegir con más libertad."),
                H("Revisa la regla después de probarla varias veces"),
                P("Comprueba si te ayuda a respetar el tiempo y el presupuesto. Si vuelves de la tienda con hambre o casi nunca encuentras algo adecuado, cambia la alternativa. Si las condiciones siguen igual y la elección cumple su función, puedes mantener la regla otra semana.")
            ]),
        new(
            ArticleIds.GoodEnough,
            "Suficientemente bien también es un resultado",
            "Limita los retoques innecesarios",
            "TipsAndUpdates",
            2,
            [
                P("El correo está listo, pero ya has cambiado tres veces la primera frase. Todas las versiones se entienden y aun así cuesta enviarlo. Para reconocer cuándo has terminado, fija de antemano unos requisitos comprobables. En un correo para acordar una reunión pueden ser una petición clara, la fecha correcta y la persona destinataria adecuada."),
                H("Separa lo necesario de lo deseable"),
                P("Lee el mensaje desde el punto de vista de quien lo recibe. ¿Puede entender qué le pides y para cuándo? ¿Coincide la fecha con el calendario? Son comprobaciones útiles. Si ves una fecha incorrecta o falta un adjunto, corrígelo y revisa ese cambio. Si solo quieres sustituir «¿Te viene bien?» por «¿Te resulta cómodo?», puedes dejar la frase como está."),
                H("Pruébalo en algo de poca importancia"),
                P("Elige un mensaje fácil de aclarar después, como invitar a alguien del trabajo a tomar un café. Anota qué temes que ocurra: «No va a entender que le pido que proponga una hora». Comprueba tus requisitos y envía el mensaje. Cuando responda, observa qué pasó. Si pregunta algo, aclara ese punto. Mientras no haya respuesta, el resultado sigue abierto."),
                H("Decide cuándo volver a la tarea"),
                P("Retoma la tarea si encuentras un error, cambian las circunstancias o te hacen una pregunta concreta. Si un fallo tendría consecuencias graves o afectaría a la seguridad, incluye desde el principio las comprobaciones y aprobaciones necesarias. En las tareas cotidianas puedes terminar en cuanto el resultado cumpla su propósito, aunque todavía te apetezca mejorarlo.")
            ]),
        new(
            ArticleIds.ControlInfluence,
            "Lo que puedo influir y lo que no",
            "Enfócate en una acción disponible",
            "TipsAndUpdates",
            2,
            [
                P("Cuando una situación también depende de otras personas o de las circunstancias, intentar controlarlo todo puede agotarte. Separar lo que está en tu mano no vuelve justa la situación ni elimina las limitaciones reales, pero ayuda a decidir dónde poner energía."),
                H("Encuentra tu margen de acción"),
                P("Pregúntate: ¿qué puedo decir, preparar, pedir o decidir? Elige un paso concreto. Para lo que queda fuera, piensa en un límite, apoyo o momento para volver a comprobar. A veces, el paso posible es negarte, pedir ayuda o comunicar un problema."),
                H("Separa tu acción de la decisión de otras personas"),
                P("Imagina que necesitas un sitio tranquilo en una oficina compartida. Puedes describir el problema y proponer algo: «Por la tarde hay llamadas a mi lado. ¿Puedo usar una sala libre durante una hora para redactar el informe?». Que puedas usarla depende del equipo. Mientras esperas, puedes preguntar cuándo habrá respuesta y planificar tareas para las que el ruido importe menos."),
                P("Si la sala no está disponible, pregunta por otro sitio u horario. Si el problema se repite, habla de las condiciones de trabajo con alguien que pueda cambiarlas. Pedir apoyo también está a tu alcance."),
                H("No cargues con la responsabilidad ajena"),
                P("Puedes formular una petición clara, pero no garantizar la respuesta. Observa dónde termina tu parte y no conviertas la decisión de otra persona en una medida de tu valor. Si hay un peligro real o una vulneración de derechos, busca apoyo práctico; no basta con cambiar de perspectiva.")
            ]),
        new(
            ArticleIds.SelfTalkReset,
            "Cambia el tono de tu diálogo interno",
            "Háblate con respeto y de forma concreta",
            "TipsAndUpdates",
            2,
            [
                P("A veces la autocrítica se disfraza de motivación: «si me exijo más, espabilaré». Pero insultarte no explica qué hacer después. Hablarte con respeto no significa justificar una conducta ni ignorar sus consecuencias. Ayuda a describir la situación con precisión y a conservar la posibilidad de actuar."),
                H("Cambia una etiqueta por un hecho observable"),
                P("Prueba a cambiar «soy irresponsable» por «no cumplí el plazo y todavía no he avisado al equipo». La primera frase juzga todo tu carácter; la segunda nombra un hecho y una acción que puedes abordar. Cuanto más concreta sea la descripción, más fácil será elegir el siguiente paso."),
                H("Una frase para un momento difícil"),
                P("Usa tres partes: qué ocurrió, a qué afectó y qué harás ahora. Por ejemplo: «Respondí de forma brusca, la conversación se tensó, así que volveré al tema y aclararé lo que quería decir». Si has hecho daño, reconocerlo e intentar repararlo importa más que hacer que la frase suene positiva."),
                H("Comprueba que haya honestidad y respeto"),
                List(
                    "Nombra el hecho sin «siempre» ni «nunca».",
                    "Reconoce una emoción o consecuencia sin tratarla como prueba de que eres un fracaso.",
                    "Elige un paso posible: reparar, aclarar, disculparte o pedir apoyo.",
                    "Háblate como hablarías a alguien querido, sin dejar de ser sincero."),
                P("No tienes que creer enseguida una frase nueva. Basta con que sea más precisa y útil. Si la autocrítica se vuelve constante o dolorosa, puede ayudar el apoyo profesional."),
            ]),
        new(
            ArticleIds.WorryAboutWorry,
            "Preocuparte por estar preocupado",
            "No te exijas calmarte enseguida",
            "TipsAndUpdates",
            2,
            [
                P("Al notar ansiedad puede aparecer un segundo pensamiento: «No debería reaccionar así». Eso puede añadir presión. La primera reacción ya está ahí; no tienes que reprochártela también. El objetivo no es forzarte a sentir calma, sino elegir una acción manejable mientras la ansiedad está presente."),
                H("Pon nombre a las dos reacciones"),
                P("Prueba a notar: «Siento ansiedad y ahora me preocupa sentir ansiedad». No hace falta discutir con ello ni encontrar las palabras perfectas. Después comprueba si hay una razón práctica para actuar: prepararte, pedir apoyo o resolver una cuestión concreta."),
                H("Cuando temes que se note el nerviosismo"),
                P("Vas a ver a unas personas conocidas. Primero aparece «Me incomoda llegar sin compañía» y luego «¿Y si todo el mundo nota que estoy nervioso?». La primera frase describe cómo te sientes. La segunda se refiere a lo que podrían notar los demás. Observa ambas un momento y recuerda por qué querías ir. Tal vez te apetecía ver a alguien con quien hace tiempo que no hablas."),
                P("Si te apetece ir, elige un paso que puedas dar. Puedes escribir antes a alguien: «¿Ya estás allí? ¿Nos vemos en la entrada?». Una vez allí, saluda y decide si te sientes a gusto quedándote. Si la ansiedad sigue, no necesitas examinar cada silencio. Atiende a la próxima decisión: seguir conversando, hacer una pausa o marcharte."),
                H("Mide el avance por el paso elegido"),
                P("Pregúntate qué querías hacer antes de que apareciera la ansiedad y elige una versión más pequeña. Después fíjate en la acción o la pausa, no en cuánto te has calmado. Si la ansiedad limita a menudo tu vida diaria, puedes hablarlo con un profesional.")
            ]),
        new(
            ArticleIds.CompareHighlightReel,
            "No compares tu vida con el escaparate de otra persona",
            "Una publicación muestra momentos elegidos, no una vida entera",
            "TipsAndUpdates",
            2,
            [
                P("Miras las redes al salir del trabajo y ves fotos del viaje de otra persona. Al minuto estás pensando: «Todo el mundo tiene una vida más interesante que la mía». Haz una pausa y pregúntate qué te ha dolido. Quizá llevas tiempo sin descansar o echas de menos pasar tiempo con alguien."),
                H("Separa la imagen de lo que concluyes sobre ti"),
                P("Describe lo visible: «Unas personas conocidas han publicado fotos del mar». La imagen dice poco sobre sus días normales. De tu propio día conoces también todo lo que queda fuera de cuadro. Si la comparación despierta envidia o tristeza, ponle nombre a la emoción y pregúntate qué te gustaría para ti en este momento."),
                H("Mira qué paso está a tu alcance"),
                P("Si echas de menos la compañía, invita a alguien a dar un paseo corto. Si te gustaría viajar y ahora no te da el dinero o el tiempo, reconoce ese límite. Puedes valorar si hablar de unas vacaciones más adelante o dejar ese deseo para otro momento. No tienes que encontrar enseguida un sustituto para lo que ahora no está a tu alcance."),
                H("Prueba a cambiar una parte de lo que ves"),
                P("Si las publicaciones de una cuenta suelen llevarte a compararte, silénciala durante unos días o deja de mirar en cuanto notes la primera comparación. Observa cómo va tu tarde con ese pequeño cambio. Conserva lo que te deje más tiempo para las actividades y la compañía que tú elijas.")
            ]),
        new(
            ArticleIds.IntrusiveThoughts,
            "Un pensamiento no deseado no es una intención",
            "Ten en cuenta las acciones, el contexto y la seguridad",
            "TipsAndUpdates",
            2,
            [
                P("A veces aparecen pensamientos perturbadores, aterradores o contrarios a tus valores. Tener un pensamiento no demuestra por sí solo que quieras llevarlo a cabo. No tienes que comprobar sin parar si eres una «buena persona» ni buscar una certeza completa una y otra vez."),
                H("Evita alimentar las comprobaciones"),
                P("Si estás a salvo, prueba a etiquetarlo brevemente como «un pensamiento no deseado», sin analizarlo repetidamente. Vuelve a una actividad cotidiana o a un punto externo de atención. Si está relacionado con una intención real, un plan o un riesgo inmediato para ti u otra persona, trátalo como una cuestión de seguridad: aléjate de los medios de daño y contacta urgentemente con alguien de confianza, un profesional o emergencias."),
                H("Busca apoyo si interfiere en tu vida"),
                P("Si estos pensamientos te asustan con frecuencia, consumen mucho tiempo o interfieren en tu vida diaria, coméntalo con un profesional de salud mental. Puedes explicar la frecuencia, el impacto y qué te ayuda, sin intentar diagnosticarte.")
            ]),
        new(
            ArticleIds.OneThingAtATime,
            "Una tarea cada vez",
            "Haz que el foco sea concreto y limitado",
            "TipsAndUpdates",
            2,
            [
                P("Cambiar entre mensajes, pestañas y tareas puede dar sensación de actividad y, a la vez, dificultar que notes cuándo terminas algo. No hace falta concentrarse todo el día. Prueba un bloque corto con un resultado visible: revisar tres líneas, responder un correo o leer unas páginas."),
                H("Facilita la vuelta"),
                P("Antes de empezar, silencia solo los avisos y cierra solo las ventanas que suelen distraerte, si es posible. Ten cerca una nota de «después»: apunta las tareas nuevas en vez de cambiar enseguida. Si las interrupciones son inevitables, deja una indicación breve de dónde paraste y qué toca hacer después."),
                H("Déjate una nota para volver tras una interrupción"),
                P("Imagina que revisas una hoja de cálculo con el chat de trabajo abierto al lado. Elige un resultado para los próximos diez minutos: comprobar las primeras cinco filas con el documento original. Si entra una llamada urgente, anota antes de cambiar de tarea: «Dos primeras filas comprobadas. Seguir por la tercera y revisar la fecha». Así sabrás por dónde retomar."),
                P("Si las interrupciones se suceden, proponte revisar una sola fila o busca otro rato cuando sea posible. Si tienes que estar localizable, mantén abierto el canal urgente. Al terminar, apunta qué has hecho y por dónde continuarás."),
                H("Cierra el bloque con intención"),
                P("Cuando suene el temporizador o alcances el resultado elegido, para un momento y decide si sigues, cambias de tarea o descansas. Si no lograste concentrarte, reduce el paso o comprueba si influyen el cansancio, el hambre o el entorno. No es una competición de productividad: es una forma de reducir el ruido mental y elegir con más claridad.")
            ]),

        new(
            ArticleIds.MoodMovement,
            "Un poco de movimiento cuando falta energía",
            "Prueba un paso suave sin exigirte animarte",
            "TipsAndUpdates",
            2,
            [
                P("Cuando falta energía, hasta un movimiento cotidiano puede parecer otra obligación. No necesitas convencerte de que un paseo breve mejorará el ánimo. Puedes comprobar qué acción te resulta posible y cómo te sienta. El objetivo no es entrenar, sino atender con cuidado a las necesidades del cuerpo."),
                H("Elige algo asumible"),
                P("Puedes estirarte sentado, acercarte a una ventana, cambiar de postura o salir unos minutos. Decide tú la duración y deja abierta la posibilidad de parar. Si tienes limitaciones de salud, sigue las recomendaciones médicas; el movimiento no debe doler ni exigirte forzarte."),
                H("Observa sin ponerte nota"),
                P("Después, pregúntate si algo resulta más cómodo, sigue igual o te cansa más. Cualquier respuesta es útil y no significa que hayas hecho algo mal. Si ahora necesitas descanso, elígelo. Si la falta de energía persiste o aparece de forma repentina, considera comentarlo con un profesional de salud.")
            ]),
        new(
            ArticleIds.PleasureMastery,
            "Disfrute y sensación de haber terminado",
            "Observa de qué distintas maneras puede ayudarte una actividad",
            "TipsAndUpdates",
            2,
            [
                P("Algunas actividades resultan agradables mientras las haces; otras dan sensación de cierre o te conectan con algo importante. Son experiencias distintas y ninguna tiene que aparecer después de cada tarea. Cuando estás cansado, puede ser más útil observar el efecto real que esperar una alegría inmediata."),
                H("Planifica sin sobrecargarte"),
                P("Elige una opción pequeña que encaje: para disfrutar, escuchar una canción o tomar un té; para cerrar algo, ordenar una superficie o responder un correo; para conectar, escribir brevemente a alguien de confianza. Basta con una. Ten en cuenta el tiempo, la energía, el acceso y tus ganas reales."),
                H("Revisa la experiencia con amabilidad"),
                P("Después, anota por separado si fue agradable y si sentiste «he terminado algo». Si nada cambió, no es un fracaso ni un motivo para obligarte a repetirlo. Quizá necesitas descanso, otro formato o un paso menor. Lo observado sirve para hacer planes más realistas, no para medir tu valor.")
            ]),
        new(
            ArticleIds.EnergyBudget,
            "Distribuye la energía, no solo el tiempo",
            "Reserva espacio para recuperarte junto a las obligaciones",
            "TipsAndUpdates",
            2,
            [
                P("Dos tareas de la misma duración pueden requerir esfuerzos muy distintos. Al planificar, cuenta también los desplazamientos, la preparación, la concentración y la carga emocional. Un horario sin transiciones ni pausas puede estar demasiado lleno aunque el calendario parezca libre."),
                H("Deja un margen"),
                P("Elige una tarea importante y, si tienes capacidad, otra pequeña. Entre las más exigentes, coloca una pausa sencilla o algo más ligero. No hace falta ocupar cada hueco. Si dependes de otras personas para organizarte, conserva una alternativa o pregunta qué tareas tienen prioridad."),
                H("Mira qué implica cada punto del plan"),
                P("Imagina que tienes una cita en la ciudad y varias tareas en casa. En el calendario la cita ocupa media hora. Con el desplazamiento, la espera y la vuelta, ocupa casi toda la mañana. Piensa cómo es probable que llegues a casa. Puedes hacer de la cita lo principal del día, reservar tiempo para comer y decidir por la tarde si te quedan fuerzas para poner la lavadora."),
                P("Decide de antemano qué recortarías primero. Si la cita se alarga, prepara una cena sencilla con lo que ya tienes y aplaza la colada. Si alguien depende de una tarea en casa, avísale y pregunta qué se puede mover. En un día que va bien, puedes añadir una tarea si te apetece. La pausa también puede quedarse en el plan."),
                H("Ajusta según lo que observes"),
                P("Al final del día, fíjate en qué tareas exigieron más energía de la prevista y si hubo tiempo suficiente para recuperarte. Usa esa información para el siguiente plan, no para criticarte. En un día imprevisible, reduce la lista a lo más importante y aplaza lo demás.")
            ]),
        new(
            ArticleIds.RestBreak,
            "Descansa sin sentir culpa",
            "El descanso puede ayudarte a elegir lo siguiente",
            "TipsAndUpdates",
            2,
            [
                P("Cuando hay mucho que hacer, el descanso puede parecer un premio que primero hay que ganarse. Sin embargo, una pausa puede ser una parte normal de gestionar el esfuerzo, no una señal de debilidad. No tiene que hacerte más productivo: puede darte un momento para notar cómo estás y decidir qué viene después."),
                H("Adapta la pausa al tipo de cansancio"),
                P("Si tienes cansados los ojos y la atención, quizá te ayuden unos minutos de silencio sin pantalla. Si el cuerpo está rígido, cambia de postura o estira suavemente si te resulta cómodo. Si te abruman los sonidos, busca un lugar más tranquilo. Tal vez encajen mejor beber agua, comer algo, salir al aire o hablar con alguien de confianza. No hay una fórmula universal: elige algo seguro y disponible."),
                H("No conviertas la pausa en otra tarea"),
                P("Elige una duración aproximada y una actividad sencilla: sentarte cinco minutos junto a la ventana o dar un paseo corto. No hace falta evaluar si estás descansando bien. Al terminar, puedes dar un paso, aplazar algo, pedir ayuda o parar por hoy."),
                H("Cuando nunca hay sitio para descansar"),
                P("El agotamiento persistente no siempre se soluciona con una planificación más estricta. Mira si puedes reducir, mover o dividir alguna tarea; hablar de plazos; o pedir apoyo. No todo depende únicamente de la disciplina personal."),
                H("Un plan amable para la pausa"),
                List(
                    "Observa qué está cansado: la atención, el cuerpo o las emociones.",
                    "Elige una pausa breve que encaje ahora.",
                    "Deja en suspenso una exigencia hacia ti mientras descansas.",
                    "Después decide qué necesita continuar de verdad."),
                P("Si el cansancio dura, interfiere con tus actividades cotidianas o te preocupa por tu salud, consulta a un profesional sanitario. Este artículo no sustituye una atención individual."),
            ]),
        new(
            ArticleIds.StartFriction,
            "Quita un obstáculo antes de empezar",
            "Prepara el siguiente paso, no todo el proceso",
            "TipsAndUpdates",
            2,
            [
                P("Cuando cuesta empezar, «organízate mejor» no siempre aclara qué lo impide. Quizá la tarea no está clara, cuesta encontrar el archivo, faltan materiales o el primer paso es demasiado grande. Elige un obstáculo concreto que puedas comprobar en vez de reorganizar todo el día."),
                H("Facilita la entrada"),
                P("Si no está claro el objetivo, anota una pregunta o pide que lo aclaren. Si falta preparación, abre el documento o deja el material a la vista. Si te distrae el móvil, apártalo durante un bloque corto cuando sea posible. No conviertas la preparación en otra tarea enorme."),
                H("Localiza el punto en el que te detienes"),
                P("Quieres coser un botón. La última vez sacaste la camisa y la dejaste a un lado porque no encontrabas hilo del color adecuado. Prueba a dejar un carrete junto a la camisa y guardar la aguja en un lugar seguro. Mira si la próxima vez te cuesta menos empezar. Si vuelves a atascarte, fíjate en qué punto. Quizá cueste enhebrar la aguja."),
                P("Puedes usar un enhebrador o pedir ayuda solo para esa parte. Si descubres que falta el botón, buscar uno de repuesto puede ser un paso aparte. Cambia una cosa cada vez para saber qué te ayuda."),
                H("Comprueba si ayudó"),
                P("Prueba a empezar después de cambiar una sola condición y observa si resulta más fácil. Si no, deshaz lo que no sirvió y comprueba otra causa posible. El obstáculo quizá dependa de otra persona: puede que necesites acceso, una decisión o ayuda. Entonces el siguiente paso es hacer una petición clara, no intentar resolverlo todo a solas.")
            ]),
        new(
            ArticleIds.TransitionRitual,
            "Haz una pausa al cambiar de tarea",
            "Anota lo pendiente y nombra el siguiente paso",
            "TipsAndUpdates",
            2,
            [
                P("Después de una interrupción puede costar recordar dónde lo dejaste, mientras lo pendiente sigue ocupando atención. Una transición breve ayuda a anotarlo y empezar lo siguiente con más calma. No es un ritual obligatorio ni una forma de trabajar sin descansos; es una ayuda opcional."),
                H("Cierra la tarea anterior"),
                P("Escribe en una línea qué has hecho y qué queda. Guarda el archivo o deja los materiales en un sitio fácil de encontrar. Si esperas una respuesta, anota de quién y cuándo volverás a comprobarlo. No hace falta ordenar todo el espacio."),
                H("Elige qué viene ahora"),
                P("Nombra la primera acción visible de la siguiente tarea y deja a un lado la anterior. La transición puede durar menos de un minuto: guardar, anotar, nombrar. Si la pausa aumenta la tensión o necesitas descansar, no te obligues a seguirla. Tras probarla unas veces, conserva solo lo que realmente te ayude.")
            ]),
        new(
            ArticleIds.TaskActivation,
            "Cuando cuesta empezar",
            "Une una acción mínima a una señal habitual",
            "TipsAndUpdates",
            2,
            [
                P("Llevas varios días queriendo empezar una tarea de clase. En tu lista pone «hacer la presentación», pero detrás de esa línea hay varias decisiones. Elige una acción que aclare el siguiente paso. Por ejemplo, abre las instrucciones y anota una pregunta que deba responder tu presentación."),
                H("Vincula el paso a algo que ya ocurre"),
                P("Elige un momento que suelas notar. Por ejemplo: «Cuando guarde la taza después del desayuno, abriré la tarea y leeré el primer párrafo». Deja el enlace a la vista la noche anterior para no tener que buscarlo. Si la mañana sale de otra manera, elige otro momento cómodo, como después de comer. Puedes retomar el plan sin compensar lo que no hiciste."),
                H("Mira en qué punto te atascas"),
                P("Puede que abras la tarea y sigas sin saber qué resultado esperan. Puedes anotar el requisito que no entiendes y preguntar por él. Si te falta un archivo o permiso, solicítalo primero. Si pesa el cansancio, prueba a cambiar de hora o a reducir el paso."),
                H("Decide cuánto más hacer después del primer paso"),
                P("Puedes seguir cinco minutos, hacer una pausa o parar y dejar una nota: «Instrucciones leídas. Siguiente paso: elegir un ejemplo». Así sabrás por dónde retomar. Si empezar incluso tareas conocidas te cuesta a menudo y esto afecta a tu día a día, puedes hablar con un profesional sobre qué apoyo te vendría bien.")
            ]),
        new(
            ArticleIds.GentleRoutine,
            "Una rutina flexible, no perfecta",
            "Conserva un punto estable, no un horario rígido",
            "TipsAndUpdates",
            2,
            [
                P("Quieres desconectar al acabar el trabajo, pero tus turnos terminan a distintas horas. Es fácil saltarse un horario estricto el primer día. Empieza por una acción que facilite una transición concreta. Si te cuesta dejar el trabajo al llegar a casa, dedica un minuto a apuntar por dónde seguirás mañana."),
                H("Busca un momento que se repita"),
                P("Vincula la acción a algo que ocurra aunque cambie el horario. «Cuando deje el bolso en su sitio, anotaré una tarea para mañana». Deja una libreta cerca o fija una nota donde puedas abrirla fácilmente. Si trabajas en casa, cerrar el portátil de trabajo puede ser ese momento."),
                H("Prepara una versión para días de cansancio"),
                P("Una tarde normal puedes apuntar la tarea y lo que necesitas para hacerla. Tras un turno duro, quizá baste una palabra que te recuerde por dónde empezar. Si hoy no hay nada que apuntar o necesitas descansar ya, salta el paso. Puedes retomarlo cuando te venga bien sin hacer una lista doble."),
                H("Comprueba si te ha facilitado algo"),
                P("Después de unos días, pregúntate si te cuesta menos dar por terminada la jornada. Si olvidas el paso a menudo, vincúlalo a un momento más visible. Si al anotar vuelves a meterte de lleno en el trabajo, prueba otra forma de cerrar el turno, como guardar tus cosas de trabajo. Quédate con lo que te sirva en tu día a día.")
            ]),
        new(
            ArticleIds.WakeAtNight,
            "Si te despiertas durante la noche",
            "Reduce la presión y deja que el sueño vuelva a su ritmo",
            "TipsAndUpdates",
            2,
            [
                P("Despertarte de noche no significa que el resto de la noche esté perdido. Mirar la hora repetidamente y contar las horas puede añadir presión. Si puedes, evita mirar el reloj y no te exijas dormirte de inmediato. Procura que el entorno sea tan tranquilo y seguro como te resulte posible."),
                H("Elige una actividad tranquila"),
                P("Si estar en la cama resulta desagradable y no vuelve el sueño, puedes levantarte un rato y hacer algo tranquilo con luz tenue. Vuelve cuando tengas sueño. No tienes que seguir una recomendación que te incomode: ten en cuenta la seguridad, cómo te encuentras y las indicaciones de tu profesional de salud."),
                H("Deja para mañana las preocupaciones de mañana"),
                P("Si se repiten los pensamientos sobre tareas, anota una tarea o una pregunta y déjala para la mañana. Al levantarte, mantén tu rutina habitual en la medida de lo posible, sin imponerte demasiado para compensar la noche. Si los problemas de sueño afectan de manera persistente a tu bienestar o vida diaria, coméntalo con un profesional sanitario.")
            ]),
        new(
            ArticleIds.SmallDayPlan,
            "Un plan diario con margen",
            "Elige lo importante y deja espacio para la vida",
            "TipsAndUpdates",
            2,
            [
                P("Un plan orienta cuando tiene en cuenta tu energía real y deja sitio a los imprevistos. Una lista larga no suele mostrar cuánto tiempo ocupan los desplazamientos, las transiciones y el descanso. Empieza por preguntar: ¿qué es realmente importante hoy y qué puede esperar sin consecuencias graves?"),
                H("Haz un plan breve"),
                P("Anota una tarea principal, un pequeño paso cotidiano y una pausa para comer o recuperarte. Deja un intervalo libre entre ellos. Si una tarea es vaga, define un resultado visible: no «ocuparme de los papeles», sino «encontrar el formulario que necesito». Guarda lo demás en otra lista."),
                H("Decide qué harás si se agota el tiempo de reserva"),
                P("Imagina que quieres presentar una solicitud por la mañana, recoger un paquete al mediodía y dejar un rato libre después de comer. En la solicitud te piden un documento que no esperabas. Comprueba el plazo y averigua si puedes conseguirlo hoy. Si puedes, usa el rato libre para eso y aplaza la recogida del paquete después de comprobar hasta cuándo lo guardan."),
                P("Si el documento solo estará listo mañana, anota cuándo puedes recogerlo y guarda el borrador de la solicitud. Luego mira qué sigue teniendo sentido hacer hoy. Al final del día, deja una línea para mañana: «Recoger el documento después de las diez y enviar la solicitud». Así sabrás por dónde continuar."),
                H("Revisa el plan durante el día"),
                P("Si cambian las circunstancias o baja tu energía, ajusta el plan: reduce un paso, aplaza una tarea o pide ayuda. Al final, pregúntate si el plan te orientó, no cuántas casillas marcaste. Es un apoyo que puedes cambiar, no una promesa de hacerlo todo.")
            ]),
        new(
            ArticleIds.AskForHelpTask,
            "Pide ayuda con una parte concreta",
            "Describe la tarea para que sea fácil responder",
            "TipsAndUpdates",
            2,
            [
                P("Necesitas terminar un correo, pero no sabes si la petición se entiende a la primera. «¿Me ayudas con el correo?» deja muchas preguntas abiertas. Piensa en qué punto te atascaste y qué te permitiría continuar por tu cuenta."),
                H("Concreta la tarea, el alcance y el plazo"),
                P("Por ejemplo: «Tengo un borrador. ¿Puedes leer el primer párrafo antes de las cinco y decirme si queda claro lo que pido? Yo termino el resto». Si necesitas hablar sobre una decisión, propón una llamada breve y menciona una pregunta concreta. Si el borrador contiene datos privados, comparte solo el fragmento que puedas mostrar."),
                H("Aclara qué ayuda necesitas"),
                P("Si la otra persona ofrece reescribir todo y prefieres conservar tu forma de decirlo, puedes responder: «Gracias. Por ahora me basta con saber qué frase no se entiende». Si solo puede verlo mañana, comprueba si te sirve. Si ya había aceptado, avísale cuando la tarea se resuelva o cambie el plazo."),
                H("Ten una alternativa"),
                P("Si la persona se niega o no responde, puedes reducir la tarea, revisar el plazo o preguntar a alguien más. En el caso del correo, lee el párrafo en voz alta y comprueba si queda claro qué debe hacer quien lo reciba. Si la ayuda es urgente o está en juego la seguridad de alguien, recurre a un canal adecuado para urgencias y sigue buscando ayuda mientras la necesites.")
            ]),
        new(
            ArticleIds.MeaningfulActivity,
            "Elige una acción pequeña que te importe",
            "Conecta un paso con algo que valoras",
            "TipsAndUpdates",
            2,
            [
                P("Cuando tienes poca energía, puede desaparecer el sentido de una tarea grande. En vez de preguntarte solo «¿qué debería terminar?», prueba con «¿qué me importa en esta situación?». Puede ser cuidar, conectar con alguien, tener curiosidad, cumplir o descansar. Un valor no es una casilla ni una medida de productividad, sino una dirección para elegir qué hacer."),
                H("Haz visible ese valor"),
                P("Elige una acción de cinco o diez minutos relacionada: enviar un mensaje amable, abrir el documento necesario, regar una planta o acostarte antes. Reduce el paso lo suficiente para empezar sin esperar a sentir motivación. Si ahora lo más importante es recuperarte, descansar también puede ser una acción con sentido."),
                H("Observa la experiencia, no solo el resultado"),
                P("Después, fíjate en qué apareció: interés, cansancio, alivio o nada en particular. No tienes que forzar una sensación de satisfacción. Si la acción no era adecuada o no estaba disponible, ajústala o déjala para más tarde. El sentido no exige un gran resultado ni elimina las limitaciones reales.")
            ]),
        new(
            ArticleIds.FlexibleGoals,
            "Conserva la dirección y cambia el método",
            "Un objetivo puede adaptarse cuando cambian las circunstancias",
            "TipsAndUpdates",
            2,
            [
                P("A menudo hacemos un plan en unas condiciones y tenemos que llevarlo a cabo en otras. Si se ha vuelto inabarcable, es motivo para revisarlo, no para culparte. Separa tres cosas: la dirección que te importa, el objetivo concreto y el método para alcanzarlo. El sentido puede mantenerse aunque cambien el plazo o la cantidad de trabajo."),
                H("Elige un nivel viable"),
                P("Puedes definir tres versiones: un mínimo para los días difíciles, el paso habitual y algo más si tienes energía. Para preparar un examen, por ejemplo: abrir los apuntes y leer una página, repasar un tema o estudiar toda la sección. Elige un mínimo que te ayude a avanzar y no se convierta en un castigo."),
                H("Revisa plazos y acuerdos"),
                P("Si otras personas dependen del objetivo, avisa pronto del retraso y propón una fecha realista. Observa qué obstáculos se repiten: no saber cuál es el siguiente paso, falta de tiempo, cansancio o recursos insuficientes. Revisar el plan ayuda a responder a las condiciones; a veces también es razonable cambiar el objetivo o pedir ayuda.")
            ]),
        new(
            ArticleIds.CelebrateCompletion,
            "Reconoce un paso terminado antes de seguir",
            "Una pausa breve hace visible el esfuerzo",
            "TipsAndUpdates",
            2,
            [
                P("Al terminar algo, la atención suele saltar enseguida a lo que queda pendiente. Así, el día puede parecer una cadena continua de tareas sin acabar. Haz una pausa y nombra un hecho sin exagerarlo: «Envié el correo», «Pedí ayuda» o «Descansé cuando estaba cansado». No es un ritual obligatorio de gratitud ni una forma de fingir que todo va bien."),
                H("Observa qué te ayudó"),
                P("Si te sirve, añade una observación: qué paso funcionó, qué requirió esfuerzo o qué apoyo fue útil. Así, reconocer lo hecho aporta información para otra ocasión, en vez de convertirse en un juicio sobre tu valor. No compares tu ritmo con el de otras personas ni desprecies lo que hiciste porque aún quede más."),
                H("Elige la siguiente transición"),
                P("Después de la pausa, decide qué encaja ahora: continuar, cambiar de tarea, pedir apoyo o terminar por hoy. Acabar no siempre significa hacerlo todo a la perfección; a veces basta con detenerse en un punto acordado y seguro. En un día difícil, puedes reconocer el esfuerzo sin tener que sentir alegría.")
            ]),

        new(
            ArticleIds.NameEmotion,
            "Pon un nombre más preciso a lo que sientes",
            "Puede ayudarte a ver qué apoyo necesitas",
            "TipsAndUpdates",
            2,
            [
                P("«Me siento mal» transmite que algo cuesta, pero no siempre indica qué podría ayudar. Si puedes, añade un matiz: preocupación, soledad, irritación, vergüenza, dolor o cansancio. No necesitas encontrar la palabra perfecta ni explicárselo a nadie."),
                H("Separa la emoción de la situación"),
                P("Pregúntate: ¿qué ha pasado, qué siento ahora y qué me importa? El enfado puede convivir con el agotamiento; la ansiedad, con la falta de información. Anota lo que observas sin convertirlo en un juicio sobre ti o sobre las intenciones de otra persona. Si no encuentras una palabra, empieza por lo que notas en el cuerpo o alrededor."),
                H("Elige una respuesta pequeña"),
                P("Piensa si necesitas una pausa, más claridad, contactar con alguien de confianza o ir a un lugar más seguro. Poner nombre a una emoción no obliga a actuar de inmediato bajo su influencia. A veces basta con reconocerla y aplazar una decisión. Si el malestar es insoportable o no puedes mantenerte a salvo, pide ayuda urgente.")
            ]),
        new(
            ArticleIds.MixedFeelings,
            "Puedes sentir dos cosas distintas a la vez",
            "Las reacciones contradictorias pueden coexistir",
            "TipsAndUpdates",
            2,
            [
                P("Los cambios, las relaciones cercanas y las decisiones rara vez provocan una sola reacción. Puedes ilusionarte por una oportunidad y sentir tristeza por lo que dejas atrás; querer compañía y necesitar tiempo a solas. Tener sentimientos mezclados no demuestra que seas incoherente ni que hayas elegido mal."),
                H("Deja espacio para ambas partes"),
                P("Prueba a completar dos frases: «Me alegra porque…» y «Me entristece o preocupa porque…». No hace falta que una parte anule la otra ni decidir cuál es la emoción «verdadera». Si tienes las ideas enredadas, escríbelas por separado o habla con alguien que no te apresure a decidir."),
                H("Qué puedes aclarar mientras conviven emociones distintas"),
                P("Imagina que te ofrecen un trabajo. Te hace ilusión probar algo nuevo y te apena dejar a tu equipo. Anota qué hay detrás de cada emoción. Quizá la ilusión tiene que ver con aprender y la pena con dejar de ver a personas con las que compartes el día. Puedes conservar ambas notas mientras reúnes información para decidir."),
                P("Elige una pregunta cuya respuesta sí te importe. Por ejemplo, pregunta a quien sería tu responsable cómo es la primera semana y quién te ayudará a incorporarte. Si ya has tomado la decisión, piensa qué vínculos quieres mantener. Puedes acordar una comida con antiguos compañeros o despedirte con calma. La ilusión por lo nuevo y la tristeza por lo que dejas pueden seguir presentes después de la decisión."),
                H("Decide teniendo en cuenta tus valores y circunstancias"),
                P("Las emociones aportan información, pero también puedes considerar la seguridad, los hechos, los compromisos y lo que te importa. Elige un siguiente paso que no te obligue a negar ninguna parte. Quizá te ayude esperar, reunir información o hablar de la decisión con alguien de confianza.")
            ]),
        new(
            ArticleIds.AngerPause,
            "Haz una pausa antes de responder con enfado",
            "Reduce primero el riesgo y luego decide qué decir",
            "TipsAndUpdates",
            2,
            [
                P("Fíjate en las primeras señales: calor, mandíbula apretada, hombros tensos o ganas de enviar un mensaje de inmediato. Son avisos para bajar el ritmo, no un diagnóstico. Si es seguro, detén la conversación y concreta cuándo volverás: «Quiero hablarlo, pero ahora podría contestar mal. Necesito 20 minutos. Volveré a las 19:30; si no puedo, te escribiré». Elige un plazo que de verdad puedas cumplir."),
                H("Haz una pausa, no un castigo"),
                P("Ve a un lugar más tranquilo y elige una acción sencilla y neutral: bebe agua, camina por un sitio seguro o nombra algunas cosas que tienes alrededor. No hace falta obligarte a dejar de sentir enfado; el objetivo es recuperar algo de capacidad para elegir qué dices y haces. No envíes después amenazas o mensajes hirientes, no uses alcohol para calmarte ni conduzcas si estás muy alterado."),
                H("Retoma un solo tema cada vez"),
                P("Cuando baje la intensidad, describe un hecho concreto sin poner etiquetas: «Cuando pasó…, me sentí… Para mí es importante… ¿Podríamos…?». Formula una petición y procura escuchar la respuesta de la otra persona. Si la conversación vuelve a calentarse, acuerda con la otra persona el siguiente paso o toma otra pausa. Retómala solo si es seguro."),
                H("La seguridad va antes que reconciliarse"),
                P("Si hay amenazas, violencia, acoso o temes hacerte daño o hacérselo a alguien, deja de intentar resolver la discusión. Si puedes hacerlo sin ponerte en peligro, ve a un lugar donde haya otras personas y contacta con alguien de confianza. Si el peligro es inmediato, llama a los servicios de emergencia de tu zona. No os quedéis a solas si no es seguro. Si los estallidos de ira llevan repetidamente a insultos, amenazas o conductas destructivas, puedes hablarlo con un profesional; observar las situaciones y las señales tempranas te ayudará a llevar ejemplos concretos.")
            ]),
        new(
            ArticleIds.ShameKindness,
            "Responde a la vergüenza sin humillarte",
            "Puedes reparar un error sin castigarte",
            "TipsAndUpdates",
            2,
            [
                H("Separa el sentimiento de los hechos"),
                P("La vergüenza puede convertir una acción concreta en un juicio sobre toda tu persona: «Me equivoqué» pasa a ser «Soy una mala persona». Describe la situación con precisión y sin etiquetas: qué dijiste o hiciste, qué ocurrió después y quién se vio afectado. Esto no elimina la responsabilidad; ayuda a ver qué se puede abordar."),
                H("Reconoce el impacto sin adivinar"),
                P("Si tus palabras o acciones afectaron a alguien, reconócelo de forma directa y breve. Puedes decir: «Te interrumpí y entiendo que pudo parecer que no te escuchaba». No hace falta empezar explicando tus intenciones ni pedir perdón de inmediato. Pregunta si quiere hablar de qué podría ayudar a reparar la situación y respeta su respuesta."),
                H("Elige una reparación realista"),
                P("Puede ser adecuado disculparte, corregir un error o cambiar una conducta concreta. Algunas consecuencias no pueden deshacerse enseguida; en ese caso, los cambios sostenidos importan. Elige un paso posible y no prometas lo que no puedes garantizar. Castigarte no recupera la confianza ni repara el daño."),
                H("Mantén el respeto por ti"),
                P("Prueba a hablarte como a una persona responsable que también merece respeto: «Lamento lo que hice. Puedo reconocerlo y decidir qué hacer ahora». Tratarte con amabilidad no es justificarte. Puede ayudarte a mantener la atención en la responsabilidad y en una acción concreta, en vez de repetir insultos contra ti."),
            ]),
        new(
            ArticleIds.GuiltRepair,
            "Culpa: reparar algo o dejarla ir",
            "Separa la responsabilidad del reproche interminable",
            "TipsAndUpdates",
            2,
            [
                P("La culpa puede señalar que cruzaste un límite propio o hiciste daño. Pero sentir culpa no demuestra que seas responsable de todo. Examina una acción concreta en lugar de emitir un juicio sobre toda tu persona."),
                H("Si hiciste daño"),
                P("Nombra lo que ocurrió y qué se puede reparar de forma realista. Si corresponde, ofrece una disculpa concreta y sin excusas, y pregunta qué desea la persona afectada. Disculparte no obliga a la otra persona a perdonarte ni a mantener el contacto. Da un paso razonable y cambia lo que esté en tu mano."),
                H("Si no te corresponde o ya reparaste lo posible"),
                P("Comprueba si estás cargando con los sentimientos, circunstancias o decisiones de otra persona. Una vez hecha una reparación razonable, castigarte sin fin no ayuda a quien sufrió. Puedes reconocer el arrepentimiento, aprender y elegir tu siguiente conducta. Si la situación es compleja o dolorosa, puedes comentarla con un profesional.")
            ]),
        new(
            ArticleIds.EnvyInformation,
            "La envidia puede señalar lo que deseas",
            "Convierte la comparación en una dirección propia",
            "TipsAndUpdates",
            2,
            [
                P("La envidia puede resultar incómoda y llevarte a juzgarte. Ese sentimiento no determina si eres buena persona. A veces señala un deseo que no has atendido: más libertad, reconocimiento, cercanía o tiempo para algo importante."),
                H("Nombra la necesidad detrás de la comparación"),
                P("Pregúntate qué envidias exactamente y qué parte querrías de verdad para tu vida. Separa el valor que deseas de la manera en que otra persona lo busca. Puede importarte la autonomía aunque su camino para conseguirla no encaje contigo."),
                H("Da un paso manejable sin imitar"),
                P("Piensa en una acción para esta semana: pedir más responsabilidad, escribir a alguien cercano o reservar tiempo para practicar una habilidad. Quizá descubras que el deseo nació de la comparación y no de tus valores; puedes dejarlo pasar. No se trata de convertirte en otra persona, sino de escuchar con más claridad tu propia dirección.")
            ]),
        new(
            ArticleIds.AllowSadness,
            "La tristeza no tiene que desaparecer enseguida",
            "Dale espacio al sentimiento y elige apoyo",
            "TipsAndUpdates",
            2,
            [
                P("Una pérdida, una ruptura, una decepción o el cansancio pueden venir acompañados de tristeza. No tienes que explicarla enseguida ni obligarte a estar animado. Puedes reconocer «ahora mismo esto es difícil», aunque aún no sepas qué hacer."),
                H("Elige un apoyo amable"),
                P("Pregúntate qué tienes disponible: un rato a solas, escribir a alguien cercano, comer, descansar o hacer una tarea necesaria. No tienes que hacerlo todo de una vez. Si pides apoyo, puedes ser claro: «No necesito soluciones, ¿puedes estar conmigo?» o «¿Me ayudas con una tarea concreta?»."),
                H("Cuando ya no os veis como antes"),
                P("Después de que una amistad se mude, notas que las tardes se hacen más tristes. Antes solíais veros a esa hora. Puedes decirte: «Echo de menos nuestras quedadas». Si te apetece retomar el contacto, propone una llamada corta un día que os venga bien a ambos. Si hoy no tienes fuerzas para hablar, elige algo que te sostenga durante la próxima hora. Puedes calentar la cena o pedir a alguien que te mande un mensaje de voz."),
                P("Después es posible que sigas sintiendo tristeza. No tienes que sentir alivio antes de una fecha concreta. Fíjate si hoy te vendría bien una conversación o si te gustaría acordar un contacto más regular."),
                H("Cuídate sin exigir que cambie el ánimo"),
                P("Las necesidades básicas importan aunque la tristeza no cambie después de un paso. Si sigue interfiriendo en tu vida o se hace más pesada, busca apoyo profesional. Pedir ayuda no significa que hayas fracasado; puede ser una forma posible de recibir apoyo.")
            ]),
        new(
            ArticleIds.Numbness,
            "Cuando cuesta sentir algo",
            "No te obligues a abrirte enseguida",
            "TipsAndUpdates",
            2,
            [
                P("El entumecimiento o la sensación de vacío pueden desconcertar. Por sí solos no explican su causa. No tienes que forzarte a llorar, volver a recuerdos ni explicar todo enseguida. Empieza por un punto de referencia neutral y por lo que podría ayudarte durante los próximos minutos."),
                H("Comprueba necesidades sencillas"),
                P("Fíjate en dónde estás, qué hora es y qué puede necesitar tu cuerpo: agua, comida, abrigo, descanso o un lugar más tranquilo. Elige solo lo que esté a tu alcance. Puedes escribir a alguien cercano: «Ahora no encuentro las palabras; ¿puedes quedarte en contacto un rato?»."),
                H("Elige una referencia neutral"),
                P("Si te ayuda, nombra algunos detalles cotidianos de tu entorno: el color de un objeto, un sonido conocido o lo que ves desde donde estás. Puedes mantener los ojos abiertos y omitir cualquier detalle que te incomode. No tienes que hacer desaparecer el entumecimiento; la idea es que los próximos minutos sean un poco más llevaderos."),
                H("Busca apoyo si persiste"),
                P("Si el entumecimiento te asusta, dura o dificulta cuidarte y hacer tareas cotidianas, coméntalo con un profesional. No atribuyas automáticamente a un estado emocional los síntomas nuevos, intensos o dolorosos; busca una valoración médica cuando corresponda.")
            ]),
        new(
            ArticleIds.EmotionWave,
            "Una emoción puede cambiar, aunque no enseguida",
            "Obsérvala sin cronómetro",
            "TipsAndUpdates",
            2,
            [
                P("Una emoción intensa puede parecer permanente, sobre todo mientras estás en medio de ella. Puede cambiar poco a poco, por oleadas o seguir igual de momento. No tienes que esperar a que desaparezca para cuidarte o elegir un siguiente paso seguro."),
                H("Obsérvala sin exigirte una cifra menor"),
                P("Si te sirve, nombra la emoción y valora su intensidad de cero a diez. No es un examen: no tienes que reducir la cifra. También puedes notar dónde estás, qué ocurrió antes y qué te ofrece algo de apoyo ahora."),
                H("Si la emoción se intensifica"),
                P("Comprueba primero si hay un peligro inmediato o necesitas atención médica urgente; si es así, céntrate en conseguir ayuda. Si no, pregúntate qué podría ayudarte durante los próximos minutos y elige una acción pequeña o a alguien a quien contactar. Omite la cifra si te añade presión. Si una decisión puede esperar sin riesgo, puedes retomarla cuando tengas más espacio para pensar."),
                H("Elige algo para los próximos minutos"),
                P("Prueba un apoyo sencillo: sentarte, beber agua, alejarte del ruido o contactar con alguien de confianza. Más tarde puedes observar de nuevo y comparar solo con tu experiencia anterior. Si sigue igual, no es un fracaso; prueba otro apoyo o busca ayuda si te cuesta afrontarlo.")
            ]),
        new(
            ArticleIds.BodyNoticingChoice,
            "Observa tu cuerpo a un ritmo cómodo",
            "También puedes elegir un apoyo externo",
            "TipsAndUpdates",
            2,
            [
                P("Prestar atención a la respiración y al cuerpo ayuda a algunas personas y aumenta el malestar de otras. Puedes detener la observación corporal en cualquier momento. No se trata de encontrar la sensación correcta, sino de elegir una forma segura y adecuada de orientarte ahora."),
                H("Haz una comprobación breve"),
                P("Si te resulta cómodo, nota un detalle neutral: los pies en el suelo, la espalda apoyada o la temperatura del aire. No tienes que cambiar la respiración ni conseguir relajarte. Quédate con la observación solo mientras te resulte bien."),
                H("Cambia el foco si aumenta el malestar"),
                P("Si centrarte en el cuerpo aumenta la ansiedad, abre los ojos y nombra algunos objetos, sus colores o formas. No tienes que volver a las sensaciones corporales. No atribuyas automáticamente a la ansiedad síntomas nuevos, intensos o dolorosos; consúltalos con un profesional de salud. Un apoyo externo no tiene que ser visual: puedes nombrar un sonido conocido, mirar la hora en el teléfono o fijarte en un objeto cercano. Elige solo lo que sea accesible y cómodo; si ninguna opción te ayuda, puedes parar sin sustituir el ejercicio.")
            ]),
        new(
            ArticleIds.PauseBeforeReact,
            "Haz una pausa entre el impulso y la respuesta",
            "Primero decide si es seguro esperar",
            "TipsAndUpdates",
            2,
            [
                P("Una emoción intensa puede empujarte a enviar un mensaje, aceptar o negarte de inmediato. Una pausa breve permite comprobar si tu respuesta encaja con lo que quieres conseguir. Pero esperar no siempre ayuda: si retrasa algo importante o crea un riesgo, responde ahora de forma breve y clara."),
                H("Guarda un borrador"),
                P("Aclara tu objetivo: comunicar un hecho, hacer una pregunta, poner un límite o acordar un momento. Si es seguro esperar, escribe un borrador y déjalo unos minutos. Después quita los reproches y las frases que no ayudan al objetivo. Soltar el aire despacio puede darte una pausa, pero no tiene que cambiar lo que sientes."),
                H("Elige según la situación"),
                P("Relee el mensaje y comprueba si queda claro qué pides o comunicas. Puedes responder brevemente, pedir tiempo o retomar la conversación después. Si hay un tema de seguridad, un plazo o una necesidad urgente de ayuda, no uses la pausa para evitarlo: comunica lo necesario o busca apoyo."),
                P("Por ejemplo: «He leído tu mensaje. Necesito tiempo para pensarlo y te responderé mañana por la tarde». O: «No puedo aceptar eso, pero sí podemos hablar de otra opción». Da una hora solo si crees que podrás cumplirla; basta con una respuesta breve y sincera.")
            ]),
        new(
            ArticleIds.EmotionalBoundary,
            "No te toca arreglar los sentimientos de otras personas",
            "Puedes acompañar y mantener tus límites",
            "TipsAndUpdates",
            2,
            [
                P("Cuando alguien cercano lo pasa mal, es fácil sentir que debes encontrar una solución o quitarle todo el malestar. Apoyar no significa hacerte responsable de los sentimientos y decisiones de otra persona. Tu cuidado puede ser cálido y tener límites a la vez."),
                H("Pregunta qué ayuda necesita"),
                P("Puedes preguntar: «¿Quieres que te escuche, que te ayude con algo concreto o que pensemos en opciones?». Ofrece solo lo que realmente puedes hacer, como hablar diez minutos o ayudar con una tarea. No prometas estar siempre disponible si no puedes cumplirlo."),
                H("Expresa tu límite con claridad"),
                P("Puedes decir: «Me importas y puedo hablar ahora, pero no puedo resolverlo por ti». Si no puedes ayudar, sugiere otro recurso solo si procede. Si hay peligro inmediato, no dependas únicamente del apoyo personal: contacta con alguien de confianza, un profesional o emergencias.")
            ]),
        new(
            ArticleIds.SupportWithoutFixing,
            "Acompaña sin arreglarlo todo",
            "Pregunta qué tipo de apoyo hace falta",
            "TipsAndUpdates",
            2,
            [
                P("Una amistad escribe: «Hoy se me ha venido todo encima». Puede que quieras ofrecer una solución enseguida. Empieza por mostrar que puedes acompañarla: «Parece que ha sido un día duro. ¿Quieres contármelo o prefieres que sigamos en contacto un rato?». Si quiere hablar, pregunta qué clase de apoyo le vendría bien ahora."),
                H("Escucha y comprueba si has entendido"),
                P("Deja que la persona termine. Puedes decir: «Por lo que me dices, lo más duro fue pasar por eso sin compañía. ¿Lo he entendido bien?». Si te corrige, acepta la aclaración. Si prefiere no contar más, respeta su elección. Podéis sentaros juntos, salir a pasear o hablar en otro momento."),
                H("Ofrece ayuda que puedas cumplir"),
                P("Por ejemplo: «Ahora tengo quince minutos para una llamada. Si quieres, esta tarde puedo llevarte algo de comer». Espera la respuesta antes de actuar en su nombre. Si te quedan pocas fuerzas, di cuándo puedes retomar el contacto o pregunta si hay alguien más a quien se sienta capaz de acudir. Promete solo lo que puedas hacer."),
                H("Busca ayuda si hay peligro inmediato"),
                P("Si la persona o alguien cercano está en peligro inmediato, ponte en contacto enseguida con los servicios de emergencia locales. Si es seguro, también puedes avisar a una persona adulta de confianza o a alguien que pueda ayudar allí. Evita prometer que guardarás una amenaza inmediata en secreto.")
            ]),
        new(
            ArticleIds.AfterCrying,
            "Después de llorar, date tiempo",
            "Empieza por lo básico, no por buscar una explicación",
            "TipsAndUpdates",
            2,
            [
                P("Después de llorar intensamente, puedes sentir cansancio, temblor, vacío o alivio; cada persona reacciona de forma distinta. No tienes que explicar las lágrimas ni obligarte a calmarte. Comprueba lo inmediato: ¿estás en un lugar seguro? ¿Necesitas agua, abrigo, una postura cómoda o que alguien te acompañe? Elige solo lo que te venga bien."),
                H("Haz muy pequeño el siguiente paso"),
                P("Puedes lavarte la cara, beber agua, taparte con algo o simplemente sentarte. Si esas acciones no ayudan o te resultan incómodas, no tienes que hacerlas «bien». Aplaza las decisiones importantes hasta tener más energía. Si quieres, escribe a alguien de confianza: «Lo estoy pasando mal. ¿Puedes estar pendiente un rato?»"),
                H("Vuelve poco a poco a las actividades"),
                P("Cuando estés preparado, elige una tarea pequeña o descansa. Llorar no significa que seas débil ni que hayas vuelto al principio. Si llorar interfiere a menudo en tu vida, tu estado empeora o no puedes mantenerte a salvo, pide apoyo profesional; si el peligro es inmediato, busca ayuda urgente.")
            ]),

        new(
            ArticleIds.SpecificRequest,
            "Formula una petición concreta",
            "Contexto breve, una acción y un momento adecuado",
            "TipsAndUpdates",
            2,
            [
                P("Las indirectas y las explicaciones largas pueden ocultar qué estás pidiendo. Prueba una estructura sencilla: contexto breve, acción concreta y momento. Por ejemplo: «Quiero hablar del horario. ¿Tienes diez minutos hoy después de cenar?». No garantiza que acepten, pero permite responder con claridad."),
                H("Deja espacio para elegir"),
                P("Pregunta si ahora viene bien y acepta que te digan que no o propongan otro momento. Si no es urgente, ofrece dos opciones. No añadas amenazas ni culpa para obtener un sí. Si estás marcando un límite, explica también qué harás tú."),
                H("Aclara qué significa la respuesta"),
                P("Si la respuesta afirmativa es vaga, concreta la hora o el siguiente paso. Si aún no hay respuesta, acuerda cuándo volver a preguntarlo o decide qué puedes hacer por tu cuenta. Ante una situación insegura, una conversación normal puede no bastar: elige una vía más segura para conseguir apoyo.")
            ]),
        new(
            ArticleIds.ListenReflect,
            "Comprende primero y responde después",
            "Comprueba el sentido antes de aconsejar",
            "TipsAndUpdates",
            2,
            [
                P("En una conversación tensa es fácil preparar la respuesta mientras la otra persona sigue hablando. Reflejar brevemente lo que has oído ayuda a comprobar si entendiste y permite que te corrijan. No es una técnica para ganar una discusión, sino una forma de no responder a algo que la persona no dijo."),
                H("Resume una idea principal"),
                P("Elige una idea: «Si te he entendido bien, te molestó que los planes cambiaran sin avisarte». Luego para y deja que la otra persona aclare. No añadas enseguida una defensa, un diagnóstico o una solución. Si no estás seguro, pregunta qué se te ha escapado."),
                H("Deja que la otra persona corrija tu interpretación"),
                P("Alguien del equipo dice: «Me cuesta este horario». Preguntas: «¿He entendido bien que te cuesta empezar tan temprano?». Te responde: «La hora de entrada me va bien. Me avisan de los turnos demasiado tarde». Puedes decir: «Entiendo. Necesitas saber antes qué días trabajas». Ahora es más fácil concretar qué hacer con el plazo de aviso."),
                P("Si haces el horario, pregunta con cuántos días de antelación necesita saberlo antes de prometer cambios. Si lo prepara otra persona, puedes ofrecerte a ayudar a redactar una petición."),
                H("Pregunta qué ayudaría ahora"),
                P("Puedes preguntar: «¿Quieres que te escuche o pensamos juntos qué hacer?». Reflejar una idea no significa aceptar todas las valoraciones ni renunciar a tus límites. Si la conversación se vuelve insegura o demasiado intensa, haz una pausa y retómala solo en condiciones adecuadas.")
            ]),
        new(
            ArticleIds.BoundarySentence,
            "Un límite habla de lo que tú harás",
            "Di qué te parece aceptable y cómo actuarás",
            "TipsAndUpdates",
            2,
            [
                P("Un límite no sirve para obligar a otra persona a comportarse de cierta manera. Explica con claridad qué es aceptable para ti y qué harás si la situación continúa. Elige un episodio concreto en vez de explicar toda la relación. Si hablar directamente podría provocar amenazas o violencia, no ensayes a solas: piensa primero en tu seguridad y en el apoyo disponible."),
                H("Exprésalo brevemente y en primera persona"),
                P("Prueba esta estructura: «Cuando pasa X, me cuesta Y. Te pido Z; si continúa, haré W». Por ejemplo: «Puedo hablar de esto sin insultos. Si siguen, terminaré la llamada». Comprométete solo con una acción que dependa de ti y que puedas cumplir. No necesitas demostrar que tienes derecho a poner un límite ni conseguir que la otra persona esté de acuerdo."),
                H("Repítelo una vez y actúa"),
                P("Si te llevan a discutir si puedes poner un límite, repítelo con calma, sin añadir nuevas justificaciones. Después haz lo que dijiste, si es seguro. Puede que a alguien le moleste el límite y aun así sea importante. Si cambian las circunstancias, puedes revisarlo o pedir apoyo para mantenerlo.")
            ]),
        new(
            ArticleIds.NoWithoutEssay,
            "Puedes decir que no sin dar largas explicaciones",
            "Sé claro sin demostrar que tus motivos son suficientes",
            "TipsAndUpdates",
            2,
            [
                P("Decir que no puede decepcionar a alguien o provocar preguntas, y quizá temas que la relación empeore. Si negarte es seguro, basta con una frase clara. Puedes tener en cuenta a la otra persona y aun así rechazar la petición. Decide qué puedes ofrecer de verdad; no prometas algo que no quieres o no puedes hacer solo para aliviar la presión."),
                H("Elige una frase que te encaje"),
                P("Puedes decir: «Gracias por contar conmigo, pero esta vez no puedo», «Ahora mismo no tengo capacidad para esto» o «Ese momento no me viene bien». Si quieres, puedes proponer otra opción, pero no es obligatorio. Tampoco tienes que compartir todos tus motivos personales. Ser amable no significa ser ambiguo."),
                H("Responde a la insistencia"),
                P("No tienes que inventar una explicación nueva cada vez que la persona insiste. Puedes repetir con calma: «Entiendo que esperabas otra respuesta, pero mi respuesta sigue siendo no». Si lo necesitas, termina la conversación o contesta más tarde. Si negarte puede provocar amenazas, control o daño, no intentes mantener el límite a solas: elige una forma más segura de comunicarlo, pide apoyo a alguien de confianza y aléjate si puedes. Si el peligro es inmediato, contacta con los servicios de emergencia de tu zona.")
            ]),
        new(
            ArticleIds.DifficultTalkOpening,
            "Pon un objetivo pequeño a una conversación difícil",
            "Empieza por un hecho concreto y una petición",
            "TipsAndUpdates",
            2,
            [
                P("Un tema difícil puede convertirse enseguida en un juicio sobre toda la relación. Antes de hablar, anota un objetivo: ¿qué quieres aclarar, resolver o simplemente hacer saber? Después elige un episodio concreto y una petición. Si estás enfadado, agotado o tienes miedo, puedes esperar; no hace falta hablar de inmediato."),
                H("Describe lo ocurrido y su efecto"),
                P("Busca un momento en que ambos estén algo tranquilos y tengan tiempo. Explica qué observaste, cómo te afectó y qué cambio te gustaría probar. Por ejemplo: «Cuando los planes cambian a última hora, me cuesta organizar quién recoge a los niños. ¿Podemos avisarnos antes?». Evita atribuir intenciones con frases como «Siempre haces» o «No te importa»."),
                H("Deja espacio para responder"),
                P("Escucha cómo lo ha entendido la otra persona, aclara un malentendido o acuerden un siguiente paso posible. Si la conversación se calienta, pacta una pausa y cuándo retomarla. Si hablar directamente puede provocar violencia o represalias, no confíes en las técnicas de comunicación como protección: busca ayuda de alguien de confianza o de un servicio profesional.")
            ]),
        new(
            ArticleIds.RepairAfterConflict,
            "Retoma la conversación después de una discusión",
            "Comprueba si hay disposición y elige un punto para aclarar",
            "TipsAndUpdates",
            2,
            [
                P("Después de una discusión quizá quieras explicarlo todo enseguida o no volver a hablar del tema. Antes de intentar aclararlo, pregunta si la otra persona está dispuesta a hablar y comprueba también si tú te sientes preparado. La primera conversación puede tener un objetivo modesto: entender un episodio, no resolver toda la relación."),
                H("Céntrate en un momento concreto"),
                P("Describe lo ocurrido sin etiquetas ni suposiciones sobre las intenciones. Reconoce tu parte, si la hay, y pregunta cómo lo vio la otra persona. Escuchar su versión no significa estar de acuerdo automáticamente. Si las versiones difieren, aclara primero un hecho o el sentido de una frase, en vez de discutirlo todo a la vez."),
                H("Empieza por un momento y un acuerdo pequeño"),
                P("Durante un paseo, una de las dos personas miró varias veces los mensajes del trabajo y acabasteis discutiendo. Cuando tengas disposición para retomar el tema, pregunta: «¿Podemos hablar diez minutos esta noche sobre lo que pasó en el paseo?». Si la otra persona aún no quiere hablar, dale tiempo. Puedes preguntarle si prefiere proponer ella un momento."),
                P("Durante la conversación, nombra una acción concreta: «Respondí a varios mensajes del trabajo mientras me contabas tu día. ¿Cómo lo viviste tú?». Escucha la respuesta y aclara lo que necesites entender. Si os encaja a los dos, acordad avisar de antemano cuando alguien tenga que estar localizable y buscar un momento para pasear sin mensajes del trabajo. Si todavía no hay acuerdo, podéis terminar recordando lo que ya habéis entendido de la otra persona."),
                H("Termina con cuidado"),
                P("Di qué ha quedado más claro y qué podría venir después: un pequeño acuerdo, otra conversación o tiempo para pensarlo. Si aumenta la tensión, acuerden una pausa. Si hay amenazas, intimidación o miedo, no busques reconciliarte a cualquier precio: termina la conversación, ve a un lugar seguro y pide apoyo.")
            ]),
        new(
            ArticleIds.ApologyResponsibility,
            "Discúlpate con responsabilidad y límites",
            "Nombra la acción concreta sin justificar su efecto",
            "TipsAndUpdates",
            2,
            [
                P("En una reunión interrumpiste a alguien del equipo y la conversación pasó a otro tema. Puedes decir qué hiciste y qué ocurrió: «Te interrumpí y no pudimos oír tu propuesta entera. Lo siento». Si no sabes qué efecto tuvo, deja espacio para que esa persona te lo cuente cuando quiera."),
                H("Repara lo que todavía esté a tu alcance"),
                P("Ofrece un paso que dependa de ti: «Si te apetece retomar la propuesta en la próxima reunión, pediré que le hagan sitio en el orden del día». Si a raíz de la interrupción los demás pensaron que no había objeciones, puedes ofrecerte a aclararlo ante quienes estaban presentes, con el permiso de esa persona. Pregúntale qué opción le viene bien."),
                H("Deja que decida si quiere responder"),
                P("Si quiere decirte cómo le afectó, escucha hasta el final. Si pide una pausa, respétala. Puedes decir: «Entiendo. Te daré tiempo». Las explicaciones y pedir perdón pueden esperar. Cumple con lo que puedes cambiar. Por ejemplo, en la próxima reunión espera a que termine quien esté hablando."),
                H("Respeta los límites de ambas partes"),
                P("Si la otra persona te ha pedido que no la contactes, respétalo también a través de amistades en común. Puedes reconocer tu error y poner fin a una conversación si aparecen amenazas o insultos. Retoma la reparación cuando sea seguro y puedas respetar la distancia que te han pedido.")
            ]),
        new(
            ArticleIds.FeedbackAsInformation,
            "Separa los comentarios sobre tu trabajo de tu valor",
            "Busca información concreta, no una sentencia sobre ti",
            "TipsAndUpdates",
            2,
            [
                P("Un comentario sobre un resultado puede sonar como un juicio sobre toda tu persona, sobre todo si es inesperado o se expresa con dureza. Para y separa tres cosas: las palabras exactas, un hecho comprobable y la conclusión que sacaste sobre ti. «Al informe le falta un ejemplo» describe el trabajo; «no hago nada bien» es una generalización."),
                H("Aclara el comentario"),
                P("Si es vago, pide un ejemplo y pregunta qué cambio se podría observar. Elige un punto realista para probar en el próximo trabajo. No todas las formas de comunicar sirven: los insultos y la humillación no se vuelven constructivos por llamarlos comentarios."),
                H("Convierte un comentario impreciso en un cambio comprobable"),
                P("Imagina que te dicen: «El informe parece sin terminar». Puedes preguntar: «¿A qué sección te refieres? ¿Qué debería incluir la versión final?». Si falta el periodo en la tabla, añádelo y comprueba si quien la lea puede saber a qué mes corresponden las cifras. A veces basta una pregunta para que haya una tarea concreta."),
                P("Si dos personas piden cambios opuestos, pregunta a quien aprueba el trabajo qué criterio tiene prioridad. Si vuelves a recibir un ataque personal en lugar de un ejemplo, puedes terminar la conversación y pedir comentarios sobre el trabajo por escrito. Puedes valorar tanto la utilidad del comentario como el trato que recibes."),
                H("Decide qué hacer después"),
                P("No tienes que responder de inmediato. Puedes anotar la parte útil, pensarla más tarde o consultar con alguien que conozca el contexto. Si el comentario contradice los hechos o un acuerdo, acláralo con calma. Un trabajo y una valoración no definen todas tus capacidades.")
            ]),
        new(
            ArticleIds.ReceiveNo,
            "Cuando alguien te dice que no",
            "Rechazar una petición no siempre es rechazarte",
            "TipsAndUpdates",
            2,
            [
                H("Aclara a qué se refiere la respuesta"),
                P("Un «no» puede referirse a una petición concreta, al momento o a una opción. No saques enseguida conclusiones sobre la relación o sobre tu valor si la persona no ha dicho eso. Si es apropiado, puedes preguntar con calma: «¿Quieres decir que ahora no te viene bien?»"),
                H("Respeta el límite"),
                P("Si la respuesta es clara, no conviertas la aclaración en presión. La otra persona puede negarse o no explicar el motivo. Tú puedes sentir decepción, hacer una pausa y decidir qué hacer después. Aceptar la respuesta no significa considerarla justa en todos los sentidos; significa no intentar conseguir el acuerdo presionando."),
                H("Busca otra opción"),
                P("Si la necesidad continúa, sepárala de esta fuente concreta de ayuda. Si la otra persona parece abierta, puedes preguntar una vez por otro momento o alternativa. Si no, piensa a quién más puedes acudir, qué parte puedes resolver por tu cuenta o si la tarea puede esperar."),
                H("Deja espacio a la decepción"),
                P("Nombra lo que sientes sin complicarlo: «Me decepciona; contaba con esa ayuda». No tienes que convencerte de que no importa ni calmarte enseguida. Cuando baje la primera reacción, revisa tus opciones y elige un paso. Que rechacen una petición no define tu valor."),
            ]),
        new(
            ArticleIds.CheckAssumption,
            "Comprueba una suposición con una pregunta",
            "Aclara el sentido antes de construir una historia",
            "TipsAndUpdates",
            2,
            [
                P("Un mensaje ambiguo deja espacio a las suposiciones: una respuesta breve puede parecer fría y una pausa, intencionada. Pero una sola señal rara vez muestra todo el contexto. Antes de sacar conclusiones, separa lo que observaste de lo que interpretaste."),
                H("Haz una pregunta neutral"),
                P("Si la respuesta importa, pregunta: «¿Entendí bien que…?» o «¿Querías decir…?». Evita acusaciones y no envíes varios mensajes seguidos. Si no es urgente, dale tiempo a la otra persona; decide cuándo volver a mirar en vez de actualizar el chat sin parar."),
                H("Decide si necesitas más claridad"),
                P("Si aclararlo no cambiaría lo que vas a hacer, puedes dejar la duda abierta. Si sí cambia algo, espera la respuesta o explica qué necesitas saber y para cuándo. Si la conversación no es segura, elige otra vía o busca apoyo. El objetivo es obtener claridad útil, no certeza absoluta."),
                H("Cuando no sabes si el encuentro sigue en pie"),
                P("Propones quedar el sábado y recibes un «Ya veremos». Si necesitas organizar el día, pregunta por el plan: «¿Dejamos el sábado como opción o hacemos planes por separado de momento?». Así la otra persona puede aclarar su respuesta sin tener que explicar su estado de ánimo ni por qué escribió tan poco."),
                P("Si quieres hablar de cómo te sonó el intercambio, sácalo aparte en un momento en que podáis conversar. Puedes decir: «No supe cómo interpretar la respuesta tan breve. ¿Qué querías decir?». Si la conversación vuelve una y otra vez a las mismas suposiciones, acordad cómo vais a confirmar los planes la próxima vez.")
            ]),
        new(
            ArticleIds.AskSupport,
            "Pide apoyo diciendo qué te ayudaría",
            "Una petición concreta puede facilitar el comienzo",
            "TipsAndUpdates",
            2,
            [
                P("Pedir ayuda puede costar cuando ya lo estás pasando mal. Quizá temes que te rechacen, te juzguen o piensen que eres una carga. Empieza por identificar qué necesitas ahora: que te escuchen, pensar opciones juntos, ayuda práctica o simplemente no estar a solas. La petición puede ser pequeña y tener un límite de tiempo."),
                H("Di qué apoyo necesitas y cuándo"),
                P("Sé concreto: «Hoy ha sido difícil. ¿Puedes escucharme diez minutos sin dar consejos?» o «¿Me ayudas a pedir una cita? Me cuesta empezar». Pregunta si ahora le viene bien a la otra persona. Puede aceptar, decir que no o proponer otra opción. No necesitas contar toda la historia para justificar que pidas ayuda."),
                H("Si esta vez no puede"),
                P("Un no o un mal momento no siempre significa que no te valoren. Puedes preguntar a otra persona de confianza, buscar otro tipo de apoyo o hacer la petición más pequeña. Si hay peligro inmediato o no puedes mantenerte a salvo, no dependas de una sola persona cercana: recurre a servicios profesionales o de emergencia.")
            ]),
        new(
            ArticleIds.ConflictNotFailure,
            "Un desacuerdo no siempre significa que la relación terminó",
            "Fíjate en cómo se tratan",
            "TipsAndUpdates",
            2,
            [
                P("Puede haber diferencias incluso en relaciones cercanas. Importa lo que se dice durante el desacuerdo, pero también lo que ocurre después: si hay escucha, responsabilidad y cambios concretos. Una discusión aislada no responde por sí sola a todas las preguntas sobre el futuro de la relación."),
                H("Hablad de un asunto cada vez"),
                P("Si ambos estáis a salvo y queréis hablar, elegid un episodio o una petición concreta. Describe qué ocurrió, cómo te afectó y qué cambio específico ayudaría. Pregunta cómo lo vivió la otra persona. No hace falta estar de acuerdo en todo ni resolverlo en una sola conversación."),
                H("No pongas la reconciliación por encima de la seguridad"),
                P("El respeto y la responsabilidad deben ser mutuos; no dependen solo de ti. Si hay amenazas, violencia, control o miedo por tu seguridad, busca primero protección y apoyo. No estás obligado a tener una conversación de reconciliación si no es segura.")
            ]),
        new(
            ArticleIds.MakeExpectationsClear,
            "Expresa las expectativas con antelación",
            "No esperes que la otra persona lo adivine",
            "TipsAndUpdates",
            2,
            [
                P("Has acordado con alguien cercano que vais a ordenar antes de que lleguen las visitas. Al anochecer ha recogido la mesa, pero tú contabas con que el fregadero quedara libre. Puede que «ordenar» significara cosas distintas para cada persona. Si el resultado importa, explica de antemano qué necesitas y para cuándo."),
                H("Concreta el resultado, el plazo y tu parte"),
                P("Explica por qué importa la hora: «Las visitas llegan a las siete. ¿Puedes quitar los platos de la mesa y despejar el fregadero antes de las seis y media? Yo limpio la mesa y traigo las sillas». Pregunta si puede ocuparse de las dos cosas. Si solo tiene tiempo de recoger la mesa, podéis repartir el resto con antelación o dejar parte de los platos para después."),
                H("Comprueba a qué os habéis comprometido"),
                P("Resúmelo con tus palabras: «Tú recoges la mesa y yo me encargo del fregadero y las sillas. ¿Lo tendremos listo a las seis y media?». En una conversación cotidiana suele bastar con esa confirmación. Si hay más personas o la tarea dura varios días, un mensaje corto con el reparto sirve de referencia."),
                H("Actualiza el plan si cambia algo"),
                P("Si la otra persona te avisa de que se retrasa, decidid qué podéis hacer todavía. Si acepta con frecuencia y acabas haciéndolo todo, habla de ese patrón en un momento tranquilo: «Esta vez volví a acabar las dos partes. Busquemos un reparto que cada cual pueda cumplir». Hasta llegar a un nuevo acuerdo, cuenta con lo que puedas asumir y di con antelación de qué te vas a encargar.")
            ]),
        new(
            ArticleIds.DigitalBoundaries,
            "Límites en los mensajes",
            "Las notificaciones no tienen que dirigir tu día",
            "TipsAndUpdates",
            2,
            [
                P("Te sientas a cenar, el chat familiar se anima y aparece también un mensaje del trabajo. Antes de silenciarlo todo, piensa de dónde podría llegar una petición que sí necesite una respuesta inmediata. Quizá el chat familiar pueda esperar y en cambio necesites oír la llamada de alguien que está a tu cuidado."),
                H("Acuerda cómo pueden localizarte"),
                P("Empieza con una parte del día y explica tu disponibilidad. Por ejemplo: «A partir de las siete apenas miro el chat. Si hay que resolver algo hoy, llámame». Para el trabajo, revisa las reglas del equipo y los turnos de guardia. Si se espera que respondas por la noche, aclara qué peticiones necesitan respuesta y quién puede encargarse de las demás. Comprométete con un plazo que puedas cumplir."),
                H("Ajusta un chat y comprueba la vía urgente"),
                P("Prueba a silenciar unos días un chat muy activo cuyos mensajes puedan esperar. Deja abierto el canal acordado para asuntos importantes. Si usas «No molestar», pide a alguien cercano que te llame a una hora cómoda para comprobar que oyes la llamada. Decide también cuándo podrás leer y responder de una vez a los mensajes pendientes."),
                H("Revisa qué conviene ajustar"),
                P("Si se te pasó una petición importante, averigua qué canal u horario conviene cambiar. Si te llega lo importante, pero sigues abriendo el chat durante la cena, prueba a dejar el teléfono boca abajo y leer los mensajes después. Si alguien te amenaza o revisa tu teléfono, piensa primero si es seguro cambiar los ajustes. Si puedes, pide apoyo en persona o desde un dispositivo al que esa persona no tenga acceso.")
            ]),
        new(
            ArticleIds.FamilyPressure,
            "Cuando la familia insiste con sus consejos",
            "Agradece y di que decidirás",
            "TipsAndUpdates",
            2,
            [
                P("En una cena familiar hablas del trabajo y vuelves a oír: «Ya deberías haber dimitido». Quizá solo querías que alguien te escuchara. Antes de responder, piensa qué quieres de la conversación: apoyo, consejo sobre una cuestión concreta o cambiar de tema."),
                H("Di de qué temas estás dispuesto a hablar"),
                P("Puedes decir: «Veo que te preocupa. Yo tomaré la decisión sobre el trabajo. ¿Por ahora puedes escucharme?». Si te vendría bien un consejo concreto, marca hasta dónde: «Me ayudaría que me dieras tu opinión sobre el currículum. Hoy no quiero hablar de dejar el trabajo». Usa palabras que te resulten naturales."),
                H("Elige un paso si la presión continúa"),
                P("Si vuelve a insistir, puedes repetir una frase breve: «Ya he dicho que ahora no quiero hablar de esto». Propón otro tema o haz una pausa si puedes salir de la conversación con seguridad. Elige algo que dependa de ti: terminar la llamada, dejar sin responder los mensajes sobre el tema o retomar la conversación más tarde."),
                H("Si responder directamente puede ponerte en riesgo"),
                P("Ante amenazas, violencia o riesgo de perder la vivienda o un apoyo esencial, busca una forma segura de proceder. Puedes aplazar la conversación y hablar de lo que sucede con alguien de confianza o con un servicio de apoyo en un lugar seguro. Empieza por pensar con quién puedes contactar y dónde podrías hablar con libertad.")
            ]),
        new(
            ArticleIds.FriendshipInvitation,
            "Invita a alguien sin organizar un gran plan",
            "Una invitación pequeña es más fácil de aceptar o rechazar",
            "TipsAndUpdates",
            2,
            [
                P("Llevas tiempo queriendo ver a una amistad, pero la conversación siempre acaba en «Tenemos que quedar algún día». Prueba a proponer un encuentro breve que también te resulte fácil encajar. Así la otra persona puede valorar mejor si tiene tiempo, energía y ganas."),
                H("Propón una opción concreta"),
                P("Di el día, la actividad y cuánto duraría. Por ejemplo: «¿Te apetece dar un paseo de veinte minutos el jueves al salir del trabajo? Puedo quedar a las seis junto al parque». Si el desplazamiento o el paseo es difícil para alguna de las dos personas, podéis hablar diez minutos por teléfono o tomar algo cerca de casa. Basta con una opción viable. Puedes añadir: «Si el jueves no te viene bien, buscamos otro día»."),
                H("Confirma los detalles después del sí"),
                P("Si acepta, confirma en pocas palabras la hora y el lugar. Si propone otro día, comprueba si te viene bien antes de comprometerte. Ante un «Esta semana no puedo», puedes decir: «Gracias por avisar. Escríbeme si te apetece quedar en otra ocasión». Puedes aceptar un no claro sin enviar más propuestas ni pedir explicaciones."),
                H("Reserva tiempo para tus propios planes"),
                P("Si nadie ha confirmado, no tienes por qué reservar toda la tarde. Si necesitas respuesta antes de una hora, indícalo al invitar: «Avísame el miércoles por la tarde para que pueda organizar el jueves». Si pasa ese momento, organiza el día a tu manera. El silencio deja sin aclarar si le apetecería quedar más adelante. Si varias invitaciones quedan sin respuesta, puedes dejar que la otra persona tome la iniciativa y dedicar tiempo a quienes tienen disponibilidad ahora.")
            ]),
        new(
            ArticleIds.SmallConnection,
            "Empieza por un contacto pequeño",
            "No hace falta empezar con una conversación profunda",
            "TipsAndUpdates",
            2,
            [
                P("La soledad puede hacer que el primer paso parezca especialmente difícil. No tienes que volverte sociable de golpe ni encontrar enseguida una amistad íntima. Elige un contacto de poca presión: enviar una frase a alguien conocido, saludar a un vecino, estar cerca de otras personas en un lugar familiar o hablar de un tema neutral. Un paso pequeño es un intento, no un examen."),
                H("Adapta el contacto a tu energía"),
                P("Piensa qué suele resultarte más llevadero: un mensaje, una llamada breve, una actividad en grupo o simplemente un lugar público conocido. Puedes limitar el tiempo y pensar cómo irte si te cansas. Elige una persona y un entorno con menos presión. Si no recibes respuesta, no uses un solo momento para juzgar tu valor; prueba en otro momento o formato."),
                H("Observa qué te sienta bien"),
                P("Después, fíjate en qué fue cómodo, qué te quitó energía y cuánto tardaste en recuperarte. El objetivo no es contar conversaciones ni aguantar un entorno desagradable. Si la soledad interfiere durante mucho tiempo en tu vida o empeora tu bienestar, considera pedir apoyo a alguien de confianza o a un profesional.")
            ]),

        new(
            ArticleIds.OrientNow,
            "Comprueba dónde estás ahora",
            "Una forma suave de orientarte al presente",
            "TipsAndUpdates",
            2,
            [
                H("Oriéntate sin prisa"),
                P("Cuando la atención se va al pasado o a un futuro que preocupa, a veces ayuda notar lo que hay alrededor. No es una forma de obligarte a calmarte ni una prueba de concentración. El objetivo es más sencillo: observar algunos datos neutros del presente y después elegir dónde poner la atención."),
                H("Nombra datos sencillos"),
                P("Mantén los ojos abiertos si te resulta más cómodo. Mira alrededor y nombra el lugar donde estás, aproximadamente qué momento del día es y un objeto cercano. Puedes describir su color, forma o función. Después, observa otra referencia neutra: un sonido de fuera, una línea de la pared o la luz sobre una superficie. No hace falta buscarle un significado."),
                H("Adapta el ejercicio"),
                P("Elige solo observaciones que no te sobrecarguen. No tienes que enumerar muchos detalles, moverte, tocar nada ni prestar atención a la respiración. Puede bastar una frase: «Estoy aquí, es por la mañana y tengo una mesa delante». Si no te salen palabras, basta con mirar un objeto."),
                H("Comprueba si te viene bien"),
                P("Al cabo de unos segundos, pregúntate si todo se siente algo más claro, igual o más incómodo. Cualquier respuesta está bien. Si aumenta el malestar, para y elige algo que te resulte más seguro; puedes pedir a alguien de confianza que te acompañe. No tienes que conseguir calma ni continuar a la fuerza."),
            ]),
        new(
            ArticleIds.GroundingChoice,
            "Elige un anclaje que te venga bien",
            "No a todo el mundo le resulta cómodo enfocarse en el cuerpo",
            "TipsAndUpdates",
            2,
            [
                H("El anclaje es una opción, no una regla"),
                P("A menudo se llama anclaje a un ejercicio breve para notar el presente, pero no hay una única versión adecuada para todo el mundo. Algunas personas prefieren mirar objetos o escuchar un sonido; a otras les resulta incómodo centrarse en la respiración o el cuerpo. Puedes omitir cualquier método y parar cuando quieras."),
                H("Empieza por algo externo"),
                P("Elige un detalle sencillo cercano: nombra un color, busca un objeto con líneas rectas o describe para qué sirve. También puedes notar un sonido de fondo constante sin intentar averiguar de dónde viene. Quédate unos segundos con una sola referencia y después comprueba cómo te sientes."),
                H("Atiende al cuerpo solo si quieres"),
                P("Si te resulta cómodo, nota el apoyo de la silla, la posición de los pies o la tela de una manga. No hace falta recorrer todo el cuerpo, cambiar de postura ni cerrar los ojos. Si prestar atención al cuerpo trae dolor, entumecimiento, mucha tensión o recuerdos no deseados, déjalo y elige un objeto externo."),
                H("Conserva el derecho a cambiar"),
                P("Pregúntate: ¿esto es tolerable, neutro o me hace sentir peor? Si es tolerable, puedes seguir un poco. Si nada cambia, es información, no un fracaso. Si empeora, para. La meta no es garantizar alivio, sino elegir un apoyo adecuado sin presionarte."),
            ]),
        new(
            ArticleIds.AfterNightmare,
            "Después de una pesadilla, vuelve con calma al presente",
            "No tienes que interpretar ni repetir el sueño",
            "TipsAndUpdates",
            2,
            [
                P("Después de una pesadilla, el cuerpo puede seguir reaccionando como si el peligro continuara. No te exijas dormirte de inmediato ni entender el significado del sueño. Si te resulta cómodo, enciende una luz, mira alrededor y recuérdate: «Era un sueño; ahora estoy despierto». Puedes nombrar el lugar, la fecha de hoy o un objeto conocido. Si centrarte en el entorno o en el cuerpo aumenta el malestar, para y elige otra cosa."),
                H("Elige un paso tranquilo"),
                P("Siéntate cómodamente, bebe agua o haz algo tranquilo y conocido. Si ayuda, escribe a alguien de confianza; si no quieres despertar a nadie, puedes dejar una luz encendida. No tienes que anotar ni hablar del sueño durante la noche. Vuelve a la cama cuando te sientas preparado, sin seguir un horario rígido."),
                H("Si las pesadillas se repiten"),
                P("Observa solo lo que pueda servirte para hablar con un profesional, como la frecuencia y el efecto en el sueño y el día. No necesitas buscar por tu cuenta una explicación simbólica. Si las pesadillas alteran el descanso con frecuencia o se relacionan con una experiencia difícil, coméntalo con un profesional sanitario o de salud mental. Ante un peligro inmediato, prioriza la seguridad y la ayuda urgente.")
            ]),
        new(
            ArticleIds.AnniversaryReaction,
            "Una fecha difícil puede necesitar un plan más amable",
            "La reacción puede llegar antes, durante o después",
            "TipsAndUpdates",
            2,
            [
                P("Las fechas relacionadas con una pérdida, un cambio o un hecho doloroso pueden despertar reacciones distintas. El malestar puede aparecer antes, ese mismo día o después; algunas personas apenas notan una reacción. Ninguna de estas respuestas significa que estés afrontándolo «mal». No tienes que explicar a nadie por qué esa fecha es importante para ti."),
                H("Decide cómo quieres pasar el día"),
                P("Si puedes, deja menos compromisos y piensa de antemano a quién podrías escribir o llamar. Puedes recordar a alguien o algo a tu manera, hacer vida normal o no seguir ningún ritual. Prepara una alternativa por si el día se hace demasiado difícil: irte antes, hacer una pausa o pedir compañía."),
                H("Reserva tiempo para recuperarte"),
                P("Piensa qué te ayudaría después: una comida sencilla, dormir, una tarde libre o hablar con alguien cercano. No compares tus sentimientos con los de otras personas ni te obligues a conmemorar la fecha. Si el malestar afecta durante mucho tiempo a tu vida diaria, consulta con un profesional; si tu seguridad corre peligro inmediato, pide ayuda urgente.")
            ]),
        new(
            ArticleIds.PaceRecovery,
            "Recupérate a tu propio ritmo",
            "No conviertas el autocuidado en una maratón",
            "TipsAndUpdates",
            2,
            [
                H("Descansar no es otra tarea que completar"),
                P("Cuando las cosas cuestan, los consejos de autocuidado pueden convertirse en una larga lista de obligaciones. Si tienes poca energía, incluso una práctica útil puede sentirse como otra exigencia. Recuperarse no tiene que ser rápido ni igual cada día. Puedes elegir un apoyo pequeño o no añadir nada hoy."),
                H("Elige un mínimo posible"),
                P("Pregúntate qué está a tu alcance: beber agua, comer algo, apartar el móvil un momento, abrir una ventana o escribir a alguien de confianza. Elige una acción que encaje con tus circunstancias reales. No necesitas un temporizador ni una cuota si eso añade presión; los límites solo sirven si te ayudan a parar."),
                H("Observa el efecto sin ponerte nota"),
                P("Después, fíjate en qué cambió: ¿algo más fácil, igual o más difícil? No es una puntuación de tu disciplina. Si una práctica no te viene bien, déjala o elige otro tipo de apoyo. A veces lo útil es descubrir que necesitas silencio, comida, sueño, ayuda práctica o compañía."),
                H("Pide apoyo antes de agotarte"),
                P("Si durante un tiempo las tareas cotidianas siguen siendo muy difíciles, no hace falta esperar a poder con todo a solas. Cuéntale a alguien cercano qué se ha complicado o habla con un profesional sobre cómo te sientes. Pedir ayuda es un paso práctico, como descansar; no tienes que demostrar antes que lo intentaste todo."),
            ]),
        MiniArticle(ArticleIds.SafetyFirst, "La seguridad importa más que el ejercicio", "La autoayuda no exige quedarse en peligro", "Primero pregúntate si hay un peligro inmediato y qué te haría estar más seguro ahora. Si puedes hacerlo sin aumentar el riesgo, ve a un lugar público con personal, a casa de un vecino de confianza o a otro sitio donde haya gente, y contacta con alguien que pueda ayudarte. Si marcharte pudiera aumentar el peligro, no te obligues a salir; pide ayuda por teléfono o solicita a alguien cercano que contacte con emergencias. Explica claramente qué ocurre, dónde estás y qué necesitas. Respirar o anclarte no sustituye la protección, la atención médica ni los servicios de emergencia. Deja cualquier ejercicio que te distraiga del peligro o dificulte actuar. Tus pertenencias y terminar una práctica pueden esperar."),
        new(
            ArticleIds.ChooseTrustedPerson,
            "Elige a alguien a quien pedir apoyo",
            "Pide una ayuda concreta y manejable",
            "TipsAndUpdates",
            2,
            [
                P("Puede costar hablar de lo que pasa, sobre todo si aún no sabes qué ayuda necesitas. Piensa en la próxima hora. ¿Quieres que alguien te escuche, te acompañe o te ayude a encontrar a un profesional? Puedes compartir solo lo necesario para que se entienda tu petición."),
                H("Recuerda cómo ha reaccionado esa persona antes"),
                P("¿Quién te ha dejado terminar, ha aceptado que no quieras responder y ha tratado tus asuntos personales con cuidado? Puede ser una buena opción aunque no habléis a menudo. Si necesitas compañía en persona, piensa quién está cerca y puede llegar ahora. Una amiga puede escuchar bien por teléfono y otra persona puede acompañarte adonde necesites ir."),
                H("Haz breve el primer contacto"),
                P("Por ejemplo: «Estoy teniendo una tarde difícil. ¿Puedes hablar diez minutos hoy? Por ahora me vendría bien desahogarme». Si hablar te cuesta, manda un mensaje sin detalles o propone un lugar donde puedas hablar con comodidad. Si te mete prisa o pide detalles que aún no quieres contar, puedes repetir tu petición o acabar la conversación."),
                H("Piensa de antemano con quién contactar después"),
                P("Si esa persona no está disponible o el apoyo no te ha servido, prueba con alguien más, un profesional de tu zona o un servicio de apoyo. Puedes elegir antes dos contactos para situaciones distintas. Si hay peligro inmediato, recurre de inmediato a los servicios de emergencia locales sin esperar respuesta al mensaje.")
            ]),
        new(
            ArticleIds.AfterStressRecovery,
            "Después de un evento estresante",
            "Date tiempo para volver a las tareas habituales",
            "TipsAndUpdates",
            2,
            [
                P("Después de un evento estresante, quizá tengas menos energía y concentración. No hace falta analizarlo todo enseguida ni recuperar de inmediato tu ritmo habitual. Primero comprueba qué necesitas durante la próxima hora y qué tarea realmente no puede esperar."),
                H("Empieza por un apoyo sencillo"),
                P("Elige algo a tu alcance: beber agua, comer, cambiarte de ropa, estar un rato en silencio o escribir a alguien cercano. Si la lista de tareas pesa, aplaza una que no sea urgente hasta una hora concreta. No te exijas sentirte mejor después de cada paso."),
                H("Piensa solo en la próxima hora"),
                P("Imagina que llegas a casa después de una conversación difícil en el trabajo. Sigues dándole vueltas a algunas frases y tenías varias cosas previstas para la tarde. Pregúntate qué hace falta hoy, qué puede esperar y qué puede hacer alguien más. Por ejemplo, confirma el turno de mañana con un mensaje y aplaza la compra si no necesitas nada antes de la mañana."),
                P("Reserva un rato sin añadir tareas. Puedes cambiarte y cenar o pedir a alguien cercano que se encargue de una cosa. Si vuelves una y otra vez a la conversación, anota una pregunta para mañana y guarda la nota. Si algo requiere actuar antes, como avisar de un problema antes de la hora acordada para esa tarde, haz ese paso por separado y decide qué harás después."),
                H("Valora si necesitas más apoyo"),
                P("Si las consecuencias siguen interfiriendo en el sueño, el trabajo, los estudios o la vida diaria, habla con un profesional de salud. No atribuyas automáticamente al estrés síntomas físicos nuevos o intensos. Puedes pedir ayuda antes de llegar al límite.")
            ]),
        MiniArticle(ArticleIds.FlashbackGrounding, "Cuando el pasado parece estar cerca otra vez", "Oriéntate al presente y conserva la capacidad de elegir", "Primero comprueba si hay algún peligro en tu entorno actual. Si existe una amenaza ahora, céntrate en llegar a un lugar seguro y pedir ayuda, no en hacer un ejercicio. Si estás físicamente a salvo y te resulta útil, di dónde estás y la fecha de hoy, o busca un objeto conocido y describe su color o forma. También puedes pedir a alguien de confianza que te recuerde con calma dónde estás y se quede cerca. No tienes que cerrar los ojos, cambiar la respiración, tocar nada ni explicar lo ocurrido. Para si orientarte intensifica la experiencia; prueba otro punto neutral o contacta con alguien de confianza. Si estas experiencias se repiten o afectan a tu vida diaria, puedes hablar de ellas a tu ritmo con un profesional cualificado."),
        new(
            ArticleIds.RecoveryNotLinear,
            "La recuperación no es una línea recta",
            "Un día difícil no borra lo que has avanzado",
            "TipsAndUpdates",
            2,
            [
                P("Las emociones intensas pueden volver tras un periodo tranquilo por cansancio, un recuerdo o nuevas circunstancias. Eso no demuestra que tus esfuerzos hayan desaparecido ni que vuelvas al principio. En vez de juzgarte por completo, mira qué ocurre hoy y qué podría ayudarte en este tramo."),
                H("Haz que el siguiente paso sea posible"),
                P("Pregúntate qué puedes simplificar, aplazar o hacer con alguien hoy. Elige una necesidad básica y una tarea manejable. Recurre a algo que ya te ayudó solo si aún te sirve; tienes derecho a probar otra opción."),
                H("Observa qué ha cambiado en varios días"),
                P("Imagina que empezabas a dejar el trabajo con más facilidad al final de la jornada. Tras una semana de urgencias, cuesta desconectar otra vez y piensas: «He vuelto al punto de partida». Fíjate en días concretos. ¿Ha sido una tarde difícil o llevas varios días durmiendo mal y te cuestan las tareas de la mañana? En ambos casos puede venirte bien una pausa. Si la dificultad reaparece o va a más, considera ajustar la carga y buscar apoyo."),
                P("Elige algo que te haya servido y siga a tu alcance. Si antes acordabas con alguien del equipo qué podía esperar hasta el día siguiente, retomad esa conversación sobre las prioridades. Si el método anterior ya no encaja, cambia una parte del plan. Para hablar con un profesional, puedes anotar cuándo aumentó la dificultad, qué cambió en tu día a día y qué ayuda ya te ha resultado útil."),
                H("Vuelve a pedir apoyo si hace falta"),
                P("Si la carga aumenta, interfiere en tu vida diaria o cuesta manejarla a solas, contacta con alguien de confianza o un profesional. Pedir apoyo otra vez forma parte del cuidado, no borra tus avances. Si hay peligro inmediato, busca ayuda urgente.")
            ]),

        new(
            ArticleIds.BreathIsOptional,
            "La práctica de respiración es opcional",
            "No te obligues a cambiar la respiración",
            "TipsAndUpdates",
            2,
            [
                H("No tienes que centrarte en respirar"),
                P("Los ejercicios de respiración no son adecuados para todo el mundo ni hacen falta en cada momento difícil. Prestar atención a cada respiración puede aumentar la tensión o generar sensaciones desagradables. Puedes omitir la práctica, dejar que la respiración siga natural y elegir otro apoyo. Eso no significa que lo estés haciendo mal."),
                H("Si quieres probar"),
                P("Ponte cómodo y observa durante unos segundos tu respiración habitual, sin contar, retener el aire ni intentar inspirar más profundamente. Puedes fijarte en el movimiento de la ropa sobre el pecho solo si te resulta cómodo. Basta con probar un momento; no hay un ritmo ni una duración obligatorios."),
                H("Para si aparece malestar"),
                P("Si te mareas, aumenta la ansiedad, te falta el aire o te incomoda centrarte en respirar, detén el ejercicio y vuelve a tu respiración habitual. Cambia a una referencia externa, como un color u objeto. No intentes «corregir» la sensación respirando más hondo o reteniendo el aire."),
                H("Cuándo importa una valoración médica"),
                P("Esta práctica no identifica la causa de la falta de aire ni sustituye la atención médica. Una dificultad respiratoria nueva, importante o que empeora rápidamente requiere valoración; ante un empeoramiento grave y repentino o peligro inmediato, contacta con los servicios locales de emergencia. Si un profesional te indicó una técnica por motivos médicos, sigue sus instrucciones personalizadas."),
            ]),
        new(
            ArticleIds.GroundingCanChange,
            "Si el anclaje no ayuda",
            "Cambia de método o para",
            "TipsAndUpdates",
            2,
            [
                H("Que no funcione no es culpa tuya"),
                P("Puede que un ejercicio de anclaje no te venga bien ahora. No tiene por qué cambiar tu estado de ánimo enseguida, y no sentir alivio no significa que lo hayas hecho mal. A veces centrarse en sensaciones, respiración o recuerdos aumenta la ansiedad. Si ocurre, presta atención a tu respuesta en lugar de insistir."),
                H("Haz una pausa y vuelve a elegir"),
                P("Para si te sientes peor, mareado, desconectado o simplemente quieres parar. Abre los ojos si los tenías cerrados y mira un objeto neutro, solo si te resulta cómodo. No tienes que respirar hondo, contar sensaciones ni repetir pasos hasta obtener un resultado «correcto»."),
                H("Prueba una opción que requiera menos"),
                P("Si quieres continuar, elige una referencia externa más sencilla: lee un letrero, nombra un color o fíjate en dónde está la puerta. También puedes dejar los ejercicios y hacer una actividad cotidiana y tranquila. Evita probar varias técnicas seguidas si eso añade presión."),
                H("Cuándo puede ayudar otra persona"),
                P("Si te cuesta mantenerte a salvo por tu cuenta, contacta con alguien de confianza y dile qué necesitas: compañía, ayuda con algo práctico o apoyo para contactar con un profesional. Si hay peligro inmediato, llama a los servicios de emergencia locales. Puedes rechazar un ejercicio y seguir mereciendo apoyo."),
            ]),
        new(
            ArticleIds.MovementAnchor,
            "Usa el movimiento como apoyo",
            "Un movimiento pequeño puede devolverte opciones",
            "TipsAndUpdates",
            2,
            [
                H("Moverte es solo una opción"),
                P("Un movimiento pequeño puede servirte de apoyo si ahora resulta cómodo para tu cuerpo. No tiene que mejorar tu estado de ánimo ni parecer ejercicio. Puedes elegir una acción mínima, observar algo que se mueve o preferir un objeto quieto; todas son opciones válidas."),
                H("Elige una posición estable"),
                P("Primero asegúrate de estar sentado o de pie con seguridad, sin riesgo de perder el equilibrio. Si te resulta cómodo, abre y cierra los dedos despacio, gira suavemente las muñecas o nota el apoyo bajo los pies. Basta con un movimiento dentro de un rango cómodo; no necesitas estirarte, levantarte ni repetir un número concreto."),
                H("Observa cómo respondes"),
                P("Fíjate en lo que ocurre mientras te mueves. Si resulta neutro o agradable, puedes continuar unos segundos. Para si aparece dolor, mareo, debilidad o más ansiedad. No fuerces un síntoma por seguir una práctica; puedes cambiar a una referencia visual o pedir ayuda."),
                H("Termina sin juzgar el resultado"),
                P("Cuando quieras, deja de moverte y elige qué hacer después: descansar sentado, volver a una actividad habitual o contactar con alguien. No necesitas comparar tus movimientos actuales con los de antes. Si síntomas físicos nuevos o importantes dificultan el movimiento, consúltalo con un profesional sanitario."),
            ]),
        new(
            ArticleIds.SensesAnchor,
            "Un apoyo a través de los sentidos",
            "Elige una señal neutral de tu entorno",
            "TipsAndUpdates",
            2,
            [
                H("Una sola señal basta"),
                P("Cuando el entorno está lleno de estímulos, puedes elegir una sola señal neutral en vez de seguir una lista larga. Por ejemplo, observar un color, la forma de un objeto, un sonido constante o la temperatura del aire. No hace falta encontrar cinco cosas, cerrar los ojos ni usar todos los sentidos."),
                H("Elige algo tolerable"),
                P("La referencia debe resultarte suficientemente neutra. La luz intensa, el ruido, los olores o el contacto pueden distraerte o molestarte. Si una señal resulta desagradable, no te obligues a mantenerla. Puedes ir a un lugar más tranquilo, mirar un objeto familiar o dejar la práctica."),
                H("Adáptalo a lo que te resulta accesible"),
                P("Si mirar alrededor te cuesta, puedes nombrar mentalmente un objeto conocido o notar un sonido suave. Si el sonido distrae, elige una forma o un color. Si tienes limitaciones de visión, audición o movilidad, usa cualquier referencia accesible; no tienes que depender de la vista, el oído o el tacto en particular."),
                H("Comprueba si te viene bien ahora"),
                P("Quédate unos segundos con la referencia y pregúntate si te resulta más cómodo, igual o más difícil. No necesitas alcanzar un estado concreto. Si aumenta el malestar, cambia o para. Elegir otra señal no es un error: es una forma de respetar tus límites."),
            ]),
        MiniArticle(ArticleIds.EarlyStressSigns, "Observa las primeras señales de sobrecarga", "Notarlas antes te da más opciones", "Elige una señal que hayas notado varias veces, como tensión, irritabilidad o dificultad para concentrarte. Durante unos días, anota brevemente qué ocurría antes, cómo se manifestaba y qué te ayudó aunque fuera un poco. Busca patrones sin atribuirlo todo a una sola causa: el sueño, la salud, las tareas y lo que sucede alrededor pueden influir a la vez. Después elige una respuesta que esté realmente a tu alcance: parar un momento, aclarar qué se espera, aplazar o reducir una tarea, o pedir ayuda concreta. No tienes que registrarlo todo; si tomar notas se convierte en otra carga, déjalo. Estas observaciones pueden servir para planificar una conversación o un ajuste, pero no son un diagnóstico ni una medida de lo bien que estás afrontando la situación."),
        MiniArticle(ArticleIds.RelaxWithoutForce, "Relájate sin forzarte", "No tienes que alcanzar una calma total", "Elige un pequeño ajuste que te resulte posible: apoyar la espalda, aflojar las manos, bajar el volumen o cambiar a una postura más cómoda. Deja la respiración tal como está; no hace falta respirar hondo ni obligarte a calmarte. Haz una pausa y observa si algo se siente un poco más fácil, igual o peor. Cualquiera de las respuestas aporta información, no una nota. Si prestar atención al cuerpo aumenta el malestar, para y mira un objeto neutro o elige una acción práctica. Relajarte es opcional y quizá no sea lo que necesitas ahora. Si la tensión persiste o aparece junto con síntomas físicos preocupantes, puedes consultarlo con un profesional sanitario."),
        MiniArticle(ArticleIds.BasicCareWithoutRules, "Cuidados básicos sin reglas estrictas", "Elige lo que necesitas ahora", "Haz una pausa y pregúntate qué podría ayudarte más durante la próxima hora: comer, beber agua, abrigarte, descansar, tomar la medicación según la pauta, recibir ayuda práctica o estar acompañado. Elige solo lo que encaje con tu situación; son opciones, no una lista que tengas que completar. Haz que el paso sea pequeño y concreto, por ejemplo, dejar una bebida a mano o enviar un mensaje: «¿Podrías traerme algo de comer?». Si no es posible, identifica el obstáculo sin culparte y piensa en otra vía o en pedir ayuda. Después observa si algo cambió, aunque sea un poco. No tienes que sentirte mejor para que el paso cuente. El autocuidado no resuelve todos los problemas ni sustituye la atención médica, pero una acción posible puede facilitar el momento siguiente."),
        new(
            ArticleIds.NewSymptomsCare,
            "Síntomas nuevos o poco habituales",
            "No te diagnostiques con un artículo",
            "TipsAndUpdates",
            2,
            [
                H("Valora primero la urgencia"),
                P("Un síntoma físico nuevo puede tener muchas causas y un artículo no puede determinar la tuya con fiabilidad. Si es intenso, empeora rápidamente o parece peligroso, no retrases la atención médica para hacer un ejercicio o buscar explicaciones en internet. Ante un peligro inmediato o un empeoramiento grave y repentino, contacta con los servicios de emergencia locales."),
                H("Anota lo que observas, si puedes hacerlo"),
                P("Para hablar con un profesional puede servir una nota breve: cuándo empezó, qué ha cambiado, con qué frecuencia ocurre y qué más has observado. Menciona los medicamentos y los cambios recientes si son relevantes. No tienes que buscar un diagnóstico por tu cuenta ni llevar un registro detallado si te supone demasiado esfuerzo."),
                H("Describe cómo afecta a tu día"),
                P("Fíjate en si el síntoma afecta al sueño, el movimiento, la alimentación, el trabajo o las actividades habituales. Explica qué te preocupa más y qué temes que pueda significar. Puedes preparar preguntas o pedir a alguien de confianza que te acompañe."),
                H("La autoayuda no sustituye una valoración médica"),
                P("Una actividad relajante puede acompañarte mientras organizas la atención, si te resulta cómoda, pero no identifica la causa del síntoma. Ante un empeoramiento repentino, dolor intenso, dificultad para respirar, pérdida del conocimiento u otra señal urgente, busca ayuda según las pautas locales. Si no sabes cuánta urgencia hay, contacta con un servicio sanitario y describe lo que ocurre."),
            ]),
        new(
            ArticleIds.FindTherapist,
            "Cómo elegir a un profesional para una primera cita",
            "Busca una forma de trabajo clara y segura",
            "TipsAndUpdates",
            2,
            [
                P("Empezar la búsqueda puede costar: los perfiles se parecen y no puedes saber de antemano si surgirá confianza. No hace falta encontrar a la persona perfecta a la primera. Comprueba primero aspectos prácticos: formación y habilitación pertinentes, experiencia con tu motivo de consulta, formato, coste y disponibilidad. Si la duda tiene que ver con la salud física o la medicación, pregunta qué profesional sanitario puede valorarla."),
                H("Haz preguntas prácticas"),
                P("Antes de reservar o en la primera cita, pregunta cómo suele organizarse el trabajo, cómo se acuerdan los objetivos y cómo puedes decir que el formato no te está ayudando. Confirma el coste, las cancelaciones, el contacto entre sesiones y cómo funciona la confidencialidad y cuáles son sus límites. No tienes que contar detalles personales por teléfono para conocer las condiciones."),
                H("Valora la colaboración con el tiempo"),
                P("Después de la cita, piensa si entendiste el proceso, pudiste preguntar y se respetaron tus límites. Sentirte incómodo al principio no demuestra por sí solo que el profesional no encaje; también importan la claridad y la seguridad. Si la relación de trabajo no mejora, puedes hablarlo o buscar a otra persona. Si hay peligro inmediato, no esperes a una cita ordinaria: pide ayuda urgente.")
            ]),
        new(
            ArticleIds.FirstAppointment,
            "En la primera cita basta con un ejemplo",
            "No tienes que contar toda tu historia perfectamente",
            "TipsAndUpdates",
            2,
            [
                P("Antes de la primera cita es fácil intentar preparar toda la historia y encontrar las palabras exactas. No es necesario. Si te ayuda, anota una situación reciente que muestre qué te preocupa y qué te gustaría cambiar. Puedes llevar la nota, leerla o pedir al profesional que te haga una pregunta cada vez."),
                H("Lleva las preguntas que te importan"),
                P("Puedes preguntar cómo serán las sesiones, qué es confidencial y en qué casos podrían compartir información, cómo se acuerdan los objetivos y qué hacer si empeoras entre citas. También puedes consultar el coste, la duración y las cancelaciones. No hace falta preguntarlo todo de una vez; empieza por lo más importante para ti."),
                H("Conserva la opción de parar"),
                P("Puedes decir que aún no quieres hablar de un tema, pedir que te expliquen una pregunta o hacer una pausa. La primera cita sirve para conocer el formato, no es una prueba de lo bien que cuentas tu historia. Después, piensa si te sentiste suficientemente seguro y si entendiste cómo se trabajaría. Puedes decidir más adelante si continúas.")
            ]),
        new(
            ArticleIds.DescribeSymptoms,
            "Describe lo que te ocurre con ejemplos reales",
            "Cuándo empezó, cómo se repite y cómo afecta tu día a día",
            "TipsAndUpdates",
            2,
            [
                P("No necesitas términos técnicos ni una explicación preparada para hablar de algo difícil. Empieza con un ejemplo reciente: qué pasaba, qué notaste y qué se volvió más difícil. Puedes decir «no estoy seguro» o «todavía no sé explicarlo mejor». La idea es comprenderlo juntos, no adivinar un diagnóstico de antemano."),
                H("Reúne algunos datos útiles"),
                P("Si lo recuerdas, anota cuándo empezó, con qué frecuencia ocurre, cuánto dura y en qué situaciones cambia. Cuenta cómo afecta al sueño, los estudios, el trabajo, las relaciones o el cuidado personal. Añade qué has probado y qué ayudó un poco o empeoró las cosas. No hace falta llevar un diario detallado si resulta agotador."),
                H("Prepara preguntas e información relevante"),
                P("Puedes anotar medicamentos, cambios de salud u otros detalles que quizá estén relacionados; si no lo sabes, pregunta al profesional qué información sirve. No cambies un tratamiento por lo que diga un artículo o cuestionario. Los síntomas físicos nuevos o intensos requieren valoración sanitaria; ante un peligro inmediato, busca ayuda urgente.")
            ]),
        new(
            ArticleIds.SelfHelpLimits,
            "Cuando la autoayuda no basta",
            "El apoyo profesional es un siguiente paso válido",
            "TipsAndUpdates",
            2,
            [
                H("Observa si la dificultad se mantiene"),
                P("La autoayuda puede servir para dificultades cotidianas, pero no tiene que resolverlo todo. El apoyo profesional puede ser útil si la situación afecta durante bastante tiempo al sueño, el trabajo, los estudios, las relaciones o el autocuidado; si empeora; o si cada vez dejas más actividades importantes. No hace falta esperar a que sea insoportable."),
                H("No necesitas tener un diagnóstico"),
                P("Basta con explicar qué ha cambiado y desde cuándo. Según lo que tengas disponible, puedes empezar por un profesional de atención primaria, un psicólogo u otro profesional cualificado. Si no sabes a quién acudir, pregunta a un servicio sanitario cuál podría ser el primer paso."),
                H("Prepara un resumen breve"),
                P("Antes de hablar, apunta algunos datos: qué te preocupa más, cuándo empezó, cómo afecta a tu vida diaria y qué has probado. Añade preguntas sobre las opciones de apoyo. No tienes que contarlo todo de una vez; puedes pedir que te expliquen los términos y acordar un siguiente paso."),
                H("Pedir ayuda ya es una acción"),
                P("No tienes que demostrar que te has esforzado bastante por tu cuenta. Si te cuesta pedir cita o iniciar la conversación, pide a alguien cercano que te ayude a encontrar un contacto o que te acompañe. Si hay peligro inmediato para ti o para otra persona, contacta con los servicios de emergencia locales."),
            ]),

        new(
            ArticleIds.ScreeningNotDiagnosis,
            "Un cuestionario no es un diagnóstico",
            "El resultado puede iniciar una conversación, no ponerte una etiqueta",
            "TipsAndUpdates",
            2,
            [
                H("Qué puede mostrar un resultado"),
                P("Un cuestionario reúne respuestas sobre cómo te has sentido durante un periodo concreto y ante unas preguntas determinadas. La puntuación puede sugerir temas para conversar, pero por sí sola no explica la causa de lo que sientes. Los acontecimientos recientes, la salud, el sueño y la interpretación de las preguntas pueden influir en las respuestas."),
                H("Qué no puede establecer una puntuación"),
                P("El resultado no confirma ni descarta un diagnóstico y no sustituye una conversación con un profesional. Los umbrales o colores pertenecen a esa herramienta; no son un juicio definitivo sobre ti. Una puntuación alta no define qué «te pasa», y una baja no invalida dificultades que afectan a tu vida."),
                H("Úsalo como nota para hablar"),
                P("Si el resultado te preocupa, guárdalo con la fecha y piensa qué ocurría durante ese periodo. Puedes anotar qué preguntas te llamaron la atención y qué quieres consultar con un profesional. No hace falta repetir el cuestionario muchas veces para obtener una cifra concreta."),
                H("No cambies la atención por una puntuación"),
                P("No empieces, suspendas ni cambies un tratamiento basándote solo en una puntuación de la aplicación. Consulta tus dudas con un profesional cualificado que pueda considerar las respuestas en contexto. Si tu estado empeora de repente o hay peligro inmediato, no esperes a repetir el cuestionario: busca ayuda urgente."),
            ]),
        MiniArticle(ArticleIds.SupportPlan, "Prepara un plan breve de apoyo", "Anota señales, pasos y contactos", "Escribe el plan cuando tengas un momento para pensar con calma. Anota algunas señales tempranas de que la situación se complica, qué te ha ayudado antes y un paso pequeño para la próxima hora. Incluye a una persona de confianza y una forma concreta de localizarla, además de contactos profesionales y emergencias locales. Comprueba que los datos siguen vigentes y guarda el plan donde sea fácil encontrarlo. Si quieres, compártelo con alguien de confianza y acuerden qué tipo de apoyo te serviría. El plan es una referencia para momentos difíciles, no una prueba que tengas que seguir a la perfección, y puede cambiar contigo."),
        MiniArticle(ArticleIds.CrisisSteps, "Si ahora mismo no estás a salvo", "Conecta con ayuda en tiempo real", "Si estás en peligro inmediato, deja de leer e intenta llegar a un lugar más seguro. Contacta con los servicios de emergencia locales o pide a una persona concreta que llame por ti. Puedes decir: «No es seguro que me quede a solas. Estoy en … Llama a emergencias y quédate conmigo». Si te cuesta hablar, enseña este mensaje a alguien cercano o pídele que hable por ti. Comparte tu ubicación si puedes y no te acerques al origen del peligro. Si no hay peligro inmediato pero temes que la situación empeore, contacta hoy con alguien de confianza o un profesional sanitario."),
        MiniArticle(ArticleIds.MedicationWithClinician, "Consulta con un profesional las dudas sobre medicación", "No cambies una receta por tu cuenta", "Antes de contactar con quien la recetó o con un farmacéutico, anota el nombre y la concentración del medicamento, cómo lo tomas, cuándo empezó la preocupación y qué has observado. Incluye otros medicamentos o suplementos si es relevante y escribe la pregunta que más necesitas resolver. Pregunta qué hacer después, qué efectos conviene vigilar y cuándo buscar atención urgente. No empieces, suspendas, cambies la dosis ni dupliques una toma olvidada basándote en una app o un artículo: las indicaciones dependen del medicamento y de tu salud. Ante una reacción grave o que empeora rápidamente, contacta con un servicio sanitario; si puede haber riesgo vital, llama a emergencias locales. Lleva la lista o los envases a la consulta."),
        new(
            ArticleIds.DeadlineConversation,
            "Si no llegarás al plazo, avisa pronto",
            "Comparte los hechos, una estimación realista y opciones",
            "TipsAndUpdates",
            2,
            [
                P("Cuando un plazo corre peligro, la preocupación puede llevarte a callar hasta el final o a prometer más de lo que puedes cumplir. Avisa en cuanto veas el riesgo, aunque todavía no puedas dar una nueva fecha segura: informar pronto deja margen para ajustar el plan. Antes de escribir, comprueba qué está terminado, qué falta, de qué personas o materiales depende el trabajo y cómo afecta el retraso a los demás. Distingue los hechos de las suposiciones. Si el plazo ya pasó, dilo con claridad y asume tu parte sin menospreciarte ni redactar una larga defensa."),
                H("Propón opciones viables"),
                P("Di brevemente qué está hecho, qué falta, cuál es tu estimación realista y qué opciones hay. Por ejemplo: «Las secciones 1 y 2 están listas; aún tengo que revisar la 3. Creo que necesitaré dos días laborables más. Puedo enviar hoy la parte terminada o todo el jueves. ¿Qué opción te viene mejor?». Ofrece solo opciones que de verdad puedas cumplir y acordar con las personas implicadas. Si todavía no puedes calcularlo con fiabilidad, dilo y concreta cuándo podrás dar una actualización más clara."),
                H("Confirma lo acordado"),
                P("Confirma qué opción se eligió, qué incluye exactamente la entrega, quién debe saberlo y cuándo volverás a informar. Si la fecha depende de una respuesta o de una entrega, acuerda un aviso intermedio en vez de dar esa dependencia por segura. Si aparece otro riesgo, comunícalo pronto con un plan actualizado; no esperes a incumplir también la segunda fecha. No recuperes tiempo renunciando al sueño u otras necesidades básicas. Si esto se repite, revisa por separado el volumen, los recursos disponibles y las prioridades. Así puedes mejorar el proceso sin convertirlo en culpa personal.")
            ]),
        new(
            ArticleIds.DifficultMessageReply,
            "Haz una pausa antes de responder a un mensaje difícil",
            "Decide primero qué quieres conseguir con tu respuesta",
            "TipsAndUpdates",
            2,
            [
                P("Un mensaje brusco o ambiguo puede hacer que quieras contestar de inmediato. Si no hay una necesidad práctica urgente, date tiempo. Separa las palabras exactas de lo que has supuesto sobre la intención: un texto puede sonar frío, pero por sí solo no siempre explica el motivo. Espera a saber qué quieres conseguir con la respuesta."),
                H("Elige el objetivo y el formato"),
                P("Puedes querer aclarar un hecho, marcar un límite, comunicar una decisión o aplazar la conversación. Escribe un borrador y quita lo que solo vaya a aumentar la discusión. Por ejemplo: «He visto tu mensaje. Mañana te respondo a esa pregunta» o «Puedo hablar de esto sin insultos». Para un tema complejo, quizá sea mejor llamar o hablar en persona que seguir escribiendo, si es seguro."),
                H("Cuídate y guarda lo importante"),
                P("Si el mensaje incluye amenazas, acoso o coacción, no tienes que responder ni mantener el contacto. Guarda la información que puedas necesitar, usa las opciones para bloquear o denunciar y pide apoyo. Si hay una amenaza inmediata, ve a un lugar más seguro y contacta con emergencias o con alguien de confianza.")
            ]),
        new(
            ArticleIds.CancelPlans,
            "Cancela los planes con claridad y cuidado",
            "Avisa pronto y comparte solo lo que quieras",
            "TipsAndUpdates",
            2,
            [
                P("A veces hay que cambiar los planes por salud, circunstancias o falta de energía. Avísale a la otra persona en cuanto puedas, sobre todo si ya cuenta con el encuentro. Di con claridad qué plan cancelas y cuándo; un «quizá no pueda ir» deja a la otra persona en la incertidumbre. Por ejemplo: «Perdona por avisar tan tarde, pero hoy no puedo ir». Puedes reservarte el motivo; un mensaje claro y breve no necesita una larga explicación."),
                H("Propón otra fecha si de verdad quieres"),
                P("Propón otra fecha si de verdad quieres ver a la otra persona y puedes planificarla. Si aún no lo sabes, dilo con claridad: «Me gustaría verte, pero ahora no puedo prometer un día. Revisaré mi agenda y te escribo mañana». Reconoce un inconveniente concreto, como que la otra persona se haya reservado la tarde o haya comprado entradas. Si compartís gastos o una reserva, hablad de una solución práctica. No prometas otra fecha o una compensación solo por culpa; la otra persona puede sentirse decepcionada o no querer cambiar la fecha."),
                H("Prioriza la seguridad y el bienestar"),
                P("Si cancelas porque la situación no es segura, no tienes que ir por comodidad de otra persona ni explicar tu decisión con detalle. Elige una forma de avisar que no aumente el riesgo; puedes pedir a alguien de confianza que transmita el mensaje. Si temes presiones o amenazas, no quedes a solas y busca apoyo. Si cancelas a menudo y te preocupa, piensa sin reproches qué lo está dificultando: quizá ayuden los encuentros más cortos, un lugar más cómodo o acordar de antemano que se puede cambiar la fecha.")
            ]),
    ];
}
