namespace PsychologyApp.Application.Articles;

public static partial class ArticleContent
{
    private static readonly Article[] AdditionalArticlesPt =
    [
        new(
            ArticleIds.CallNerves,
            "Nervosismo antes de uma ligação",
            "Prepare uma conversa, não uma atuação perfeita",
            "TipsAndUpdates",
            2,
            [
                P("Você precisa ligar para a oficina para saber se o que deixou lá está pronto. Digita o número, apaga e volta a pensar em como começar. Escolha um resultado para a ligação. Neste caso, basta saber quando pode buscar o item ou combinar quem vai avisar e quando."),
                H("Deixe uma anotação à vista"),
                P("Anote o número do pedido, a pergunta e a primeira frase. Por exemplo: «Olá, estou ligando sobre um conserto. Quando posso retirar o item?». Se for difícil anotar enquanto escuta, abra uma nota ou deixe papel à mão antes de ligar. Registre o que vai precisar depois, como dia, horário e endereço."),
                H("Prepare uma frase para fazer uma pausa"),
                P("Se a resposta vier rápido, peça para repetir a parte que não ouviu: «Pode me dizer de novo a que horas vocês fecham?». Se pedirem para escolher um horário, você pode dizer: «Um momento, vou conferir minha agenda». No fim, confirme o combinado com suas palavras. Ainda dá para conseguir a informação mesmo com nervosismo."),
                H("Escolha o próximo passo depois da ligação"),
                P("Anote o resultado em uma linha. Se ninguém atender, decida quando tentar de novo ou se pode perguntar por escrito. Se ligar não for acessível ou cansar demais, use o chat, o e-mail ou a ajuda de alguém de confiança. Se o nervosismo atrapalha com frequência tarefas importantes, você pode conversar com um profissional.")
            ]),
        new(
            ArticleIds.WaitingForReply,
            "Esperando uma resposta",
            "Lidar com a incerteza e escolher o próximo passo",
            "TipsAndUpdates",
            2,
            [
                P("Enquanto espera uma resposta, é fácil começar a imaginar: “Falei algo errado”, “Estão me ignorando” ou “É urgente”. Mas o silêncio, por si só, não explica por que alguém ainda não respondeu. A pessoa pode estar ocupada, longe do celular, pensando no que dizer ou sem querer responder naquele momento. Até saber mais, tente não tratar uma interpretação como fato."),
                H("Separe o fato da interpretação"),
                P("Por exemplo: a mensagem foi lida, mas não houve resposta. Os fatos são a confirmação de leitura e o horário. Pensar “a relação acabou” é uma explicação possível, não uma prova. Nomeie outras duas possibilidades, incluindo uma neutra. Você não precisa se convencer de que está tudo bem; basta reconhecer que ainda há pouca informação."),
                H("Veja se é preciso agir agora"),
                P("Existe um prazo, uma questão de segurança ou uma consequência que não pode esperar? Se sim, não dependa apenas da resposta no chat: use outro meio de contato adequado, procure alguém que possa ajudar ou, em perigo imediato, os serviços locais de emergência. Se não for urgente, decida quando vai conferir de novo. Não há um intervalo universal; considere a situação e os combinados que vocês fizeram."),
                H("Faça um plano em vez de conferir repetidamente"),
                List(
                    "Diga o que sabe sem tirar conclusões: “Ainda não recebi resposta”.",
                    "Pergunte a si mesmo de qual informação precisa e se há outra forma de obtê-la.",
                    "Escolha o próximo horário para conferir e deixe o chat fora de vista até lá.",
                    "Faça uma tarefa curta que não dependa de uma notificação."),
                P("Se a resposta é importante e o prazo combinado passou, você pode mandar uma mensagem breve, sem acusação: “Você consegue me dizer se poderá responder hoje? Se não, vou me organizar de outro jeito”. Assim, você comunica sua necessidade e deixa espaço para uma resposta sincera."),
                H("Quando isso se repete"),
                P("Observe o padrão, não apenas uma pausa. Em um momento tranquilo, conversem sobre quais prazos de resposta importam para cada um e o que fazer quando alguém não está disponível. Você pode decidir com base no que sabe. O silêncio de outra pessoa não define seu valor, e uma explicação neutra não obriga você a esperar indefinidamente.")
            ]),
        new(
            ArticleIds.AfterSocialEvent,
            "Depois do encontro: não repasse cada frase",
            "Reflita sem transformar a conversa em autocrítica",
            "TipsAndUpdates",
            2,
            [
                P("Depois de um encontro importante, a conversa pode voltar à mente repetidamente. É fácil focar nas pausas, nas frases desajeitadas ou na expressão de alguém e concluir que tudo correu mal. Mas a memória não é uma gravação completa: cansaço, ansiedade e o que parece importante agora influenciam o que fica em destaque."),
                H("Separe o que observou da conclusão"),
                P("Anote um momento específico: o que você realmente disse ou fez? Depois, registre separadamente o julgamento sobre si, como «sou sem graça» ou «ficaram decepcionados». Isso é uma interpretação. Que outras explicações são possíveis? A conversa pode ter terminado cedo, a outra pessoa podia estar com pressa ou o assunto era difícil. Você não precisa escolher a explicação mais positiva; apenas evite tratar a versão ansiosa como comprovada."),
                H("A conversa precisa de um próximo passo?"),
                P("Veja se há uma promessa concreta, uma pergunta ou um erro que realmente precisa de atenção. Se houver, anote a ação e quando voltará ao assunto, como esclarecer um detalhe amanhã. Se não houver, repassar a cena provavelmente não trará informação nova. Você pode dizer a si: «Já conferi o que podia; ainda não há fatos novos»."),
                H("Um jeito breve de encerrar o encontro"),
                List(
                    "Nomeie um momento neutro ou agradável, sem avaliar você por inteiro.",
                    "Se tiver uma pergunta, guarde-a para esclarecer com calma.",
                    "Escolha uma transição para o presente: água, silêncio, uma caminhada ou uma tarefa pequena.",
                    "Se o pensamento voltar, perceba-o e deixe a revisão para o horário escolhido."),
                P("O objetivo não é provar que o encontro foi perfeito. Basta perceber se resta alguma ação útil e permitir que o resto continue incerto. Se essas preocupações atrapalham com frequência suas relações ou seu descanso, converse com um profissional."),
            ]),
        new(
            ArticleIds.FearOfMistakes,
            "Um erro não é uma sentença",
            "Defina o que é bom o suficiente",
            "TipsAndUpdates",
            2,
            [
                P("O medo de errar pode transformar uma tarefa comum em uma prova: conferir tudo várias vezes, esperar ter certeza absoluta ou adiar o começo. A ideia não é tratar erros como algo sem importância. É decidir antes o que importa, qual risco precisa ser verificado e quando é razoável parar."),
                H("Defina o que é suficiente antes de começar"),
                P("Descreva o resultado de forma observável: enviar uma mensagem com as informações necessárias, preparar um rascunho ou cumprir os requisitos essenciais. Depois, pergunte quais seriam as consequências reais de um erro e qual conferência reduziria esse risco. Segurança, saúde, dinheiro e documentos importantes podem exigir regras específicas e revisão cuidadosa; o critério de «bom o suficiente» não substitui isso."),
                H("Quando o erro já aconteceu"),
                P("Separe o acontecimento de um julgamento sobre você. Em vez de «estraguei tudo», nomeie o fato: «o arquivo está com a data errada». Veja quem foi afetado, se é possível corrigir e quem precisa ser avisado. Assumir responsabilidade é dar um passo útil para reparar, não se punir sem parar."),
                H("Uma revisão breve sem se atacar"),
                List(
                    "O que aconteceu, descrito como fatos?",
                    "Qual foi o impacto real e o que ainda estou supondo?",
                    "Que passo pode corrigir ou limitar as consequências?",
                    "O que posso ajustar na próxima vez sem exigir perfeição?"),
                P("Se o medo de errar atrapalha com frequência o trabalho, os estudos ou as relações, considere conversar com um profissional. Isso não significa que há algo errado com você; pode ajudar a encontrar um apoio adequado."),
            ]),
        new(
            ArticleIds.ChangeAnxiety,
            "Quando mudanças preocupam",
            "Separe o que é conhecido, incerto e o que está ao seu alcance",
            "TipsAndUpdates",
            2,
            [
                P("Uma mudança pode preocupar mesmo quando é desejada: a rotina muda e o resultado não está claro. Planejar todas as possibilidades cansa sem tornar o futuro previsível. Separe o que você pode fazer agora das perguntas que ainda não têm resposta."),
                H("Use três colunas"),
                P("Anote o que sabe, o que não sabe e o que pode influenciar. A data da mudança pode estar definida, o trajeto ainda não, e hoje você pode reunir documentos. Investigue uma dúvida primeiro se a resposta mudar sua próxima decisão."),
                H("Escolha o próximo passo útil"),
                P("Que ação pequena ajudaria nas próximas 24 horas: confirmar um prazo, preparar algo, conversar com alguém envolvido ou reservar tempo para descansar? Se nada puder ser feito agora, marque um horário para retomar. Isso não promete um resultado, mas evita carregar a questão o dia inteiro."),
                List(
                    "Nomeie o que realmente mudou.",
                    "Escolha uma dúvida que afete uma decisão.",
                    "Defina uma ação ou quando vai conferir de novo.",
                    "Deixe o restante em aberto até surgirem novos dados."),
                P("Se a mudança envolve perigo ou consequências graves, confirme os fatos e procure pessoas ou serviços que possam ajudar."),
            ]),
        new(
            ArticleIds.WorryBeforeTask,
            "Antes de uma tarefa difícil",
            "Comece com uma etapa segura e limitada",
            "TipsAndUpdates",
            2,
            [
                P("Antes de uma tarefa importante, a ansiedade pode sugerir que você espere até ter certeza total ou um plano perfeito. Mas a confiança nem sempre vem antes do começo. Primeiro, identifique o que torna a tarefa difícil: resultado pouco claro, volume grande, falta de informação, possibilidade de erro ou uma conversa."),
                H("Escolha a primeira parte"),
                P("Defina uma etapa segura de 5 a 15 minutos: abrir o documento, reunir materiais, ler as instruções ou fazer uma pergunta para esclarecer algo. Decida antes onde vai parar. Se precisar de autorização, conhecimento ou acordo de alguém, não tente adivinhar: anote com quem pode confirmar."),
                H("Revise o plano, não o seu valor"),
                P("Depois da primeira etapa, veja o que ficou mais claro e o que continua desconhecido. Você pode continuar, pausar ou mudar o plano. Parar no ponto combinado também é cumprir o acordo consigo. Se a tarefa ainda parecer grande demais, divida-a em partes menores ou peça apoio, em vez de atribuir a dificuldade à falta de força de vontade.")
            ]),
        new(
            ArticleIds.AvoidedFirstStep,
            "Dê apenas o primeiro passo",
            "O começo pode levar dois minutos",
            "TipsAndUpdates",
            2,
            [
                P("Quando uma tarefa parece grande ou confusa, é fácil evitar tudo. Isso nem sempre é preguiça: talvez não esteja claro por onde começar, falte energia ou o custo de errar pareça alto demais. Você não precisa prometer que vai terminar. Torne o começo visível e limitado."),
                H("Transforme a meta em uma ação"),
                P("«Trabalhar no relatório» não diz o que fazer agora. «Abrir o arquivo e anotar três perguntas» diz. Um bom primeiro passo é breve, específico e possível neste momento. Se ainda parecer difícil, diminua: abrir o documento, encontrar a página certa ou escrever um título."),
                H("Remova um obstáculo"),
                P("Perceba o que mais atrapalha: não encontrar um arquivo, ter material demais, não saber como reconhecer que terminou ou se distrair com o celular. Remova apenas uma barreira. Organizar todo o processo pode virar mais uma forma de adiar."),
                H("Um teste, não uma promessa"),
                P("Marque cinco ou dez minutos e permita-se parar quando o tempo acabar. Depois, veja o que mudou: a tarefa ficou mais clara? Há energia para continuar? Você precisa de informação ou ajuda? Parar como planejado também é concluir uma etapa."),
                H("Um plano para os próximos minutos"),
                List(
                    "Escreva o resultado desejado em uma frase.",
                    "Escolha uma ação que possa ser vista ou conferida.",
                    "Prepare uma coisa necessária e remova um obstáculo.",
                    "Depois do início curto, escolha entre continuar, simplificar ou pedir ajuda."),
                P("Se até tarefas pequenas continuarem parecendo impossíveis por muito tempo e isso afetar o dia a dia, converse com alguém de confiança ou um profissional sobre a carga e o apoio disponível."),
            ]),
        new(
            ArticleIds.CheckingLoop,
            "Confira e pare",
            "Defina um objetivo sem pular verificações de segurança",
            "TipsAndUpdates",
            2,
            [
                P("Conferir repetidamente pode aliviar a preocupação por pouco tempo, até a dúvida voltar: «E se deixei algo passar?». Algumas checagens são obrigatórias. O objetivo não é parar de conferir tudo, mas distinguir uma checagem necessária da repetição sem motivo novo."),
                H("Antes de conferir"),
                P("Antes, defina o que precisa confirmar, qual fonte é confiável e o que indica que terminou. Para uma passagem, pode ser comparar data e destino com o documento oficial. Se uma regra exige segunda checagem, siga-a; um limite pessoal não substitui um procedimento obrigatório."),
                H("Quando a dúvida voltar"),
                P("Se a dúvida voltar, pergunte se mudaram as circunstâncias, surgiram dados ou exigências. Se sim, confira essa parte. Se não, registre que verificou conforme a regra escolhida e passe a outra atividade. Não é preciso esperar ficar totalmente calmo."),
                H("Uma conferência com limites claros"),
                List(
                    "Nomeie o objetivo.",
                    "Escolha uma fonte confiável e o número de checagens necessário.",
                    "Marque como concluído.",
                    "Confira de novo se surgirem fatos ou requisitos de segurança."),
                P("Se as checagens tomam muito tempo ou restringem sua vida, procure apoio profissional. Não omita verificações necessárias à segurança.")
            ]),
        new(
            ArticleIds.PublicPlaceAnxiety,
            "Ansiedade em um lugar movimentado",
            "Reduza a sobrecarga e mantenha opções",
            "TipsAndUpdates",
            2,
            [
                P("Barulho, proximidade, espera ou sentir que não pode sair podem aumentar a ansiedade. Você não precisa se obrigar a aguentar nem ver a saída como fracasso. Primeiro confira a situação e escolha um próximo passo adequado."),
                H("Encontre um apoio possível"),
                P("Se for possível, vá para um lugar mais silencioso e localize a saída. Você pode nomear objetos ou perceber os pés no chão. São opções, não um ritual; ignore o foco no corpo se for desconfortável."),
                H("Decida o próximo passo"),
                P("Pergunte a si: mudar de lugar ou ritmo ajudaria a ficar? Seria melhor pausar, remarcar ou ligar para alguém? Escolha um passo sem exigir calma imediata. Se houver perigo, peça ajuda para chegar a um local seguro."),
                H("Um plano breve"),
                List(
                    "Encontre um local seguro e localize a saída.",
                    "Reduza um estímulo, se possível.",
                    "Escolha ficar, pausar, sair ou pedir apoio.",
                    "Pare o exercício se aumentar o desconforto."),
                P("Se essas situações atrapalham sua vida com frequência, converse com um profissional. Em perigo imediato, contate os serviços de emergência.")
            ]),
        new(
            ArticleIds.MorningWorry,
            "Uma manhã sem lista de preocupações",
            "Escolha a prioridade de hoje e marque um momento para o restante",
            "TipsAndUpdates",
            2,
            [
                P("De manhã, todas as tarefas pendentes podem parecer urgentes. Rever mentalmente a semana aumenta a pressão e dificulta perceber o que precisa de atenção hoje. Um plano breve ajuda a escolher o próximo passo, sem tentar controlar tudo."),
                H("Separe o urgente do importante"),
                P("Anote o que preocupa e marque uma tarefa com prazo ou consequência real para hoje. Escolha o primeiro passo e um horário. Se depender de outra pessoa, registre quem contatar ou que ajuda pedir. Passe o restante para um momento específico."),
                H("Confira necessidades básicas"),
                P("Antes de exigir produtividade, pense no que ajudaria a começar: água, comida, medicamento prescrito, alguns minutos de calma ou roupa confortável. Reduza o plano se sua saúde ou situação mudar."),
                H("Um plano para os próximos minutos"),
                List(
                    "O que realmente precisa de ação hoje?",
                    "Qual é o menor próximo passo?",
                    "Quando volto às outras questões?",
                    "O que ajudaria meu corpo agora?"),
                P("Se a preocupação matinal atrapalha frequentemente as atividades ou o sono, converse com um profissional.")
            ]),
        new(
            ArticleIds.SensoryOverload,
            "Quando há sons e tarefas demais",
            "Reduza estímulos e recupere opções",
            "TipsAndUpdates",
            2,
            [
                P("Conversas, notificações, telas brilhantes e pedidos simultâneos podem sobrecarregar a atenção. Fica mais difícil acompanhar a fala ou continuar uma atividade. Isso sinaliza carga, não falta de esforço. Comece por uma mudança possível."),
                H("Reduza uma fonte de sobrecarga"),
                P("Vá a um lugar mais silencioso, desligue um aviso não essencial, diminua o brilho ou peça para falarem um de cada vez. Se não puder sair, reduza tarefas e peça que repitam uma instrução. Escolha ajustes seguros."),
                H("Mantenha a opção de parar"),
                P("Se um exercício de respiração, fechar os olhos ou focar no corpo piorar o desconforto, pare e escolha um ponto externo ou uma pausa. Você pode dizer: «Preciso de menos barulho; respondo depois»."),
                H("Plano para reduzir estímulos"),
                List(
                    "Perceba o estímulo mais difícil.",
                    "Mude um fator: som, luz, ritmo ou distância.",
                    "Adie uma decisão não essencial.",
                    "Peça ajuda se não puder sair ou pausar sozinho."),
                P("Se a sobrecarga surgir de repente com sintomas intensos ou você não conseguir ficar em segurança, procure ajuda.")
            ]),
        new(
            ArticleIds.EveningTension,
            "Encerre o dia com gentileza",
            "Deixe as tarefas inacabadas para amanhã sem planejar a noite toda",
            "TipsAndUpdates",
            2,
            [
                P("À noite, as tarefas inacabadas podem parecer prova de que o dia não foi bom o bastante. Tentar resolver tudo mentalmente antes de dormir pode prolongar o expediente. Uma anotação breve e uma transição clara ajudam a deixar as tarefas de lado por enquanto."),
                H("Feche as pendências"),
                P("Anote o que foi concluído, o que realmente precisa de uma próxima ação e o que pode esperar. Para uma tarefa importante, registre um primeiro passo concreto para amanhã e um horário aproximado. Se precisar conversar sobre um prazo ou pedir ajuda, anote com quem falar e quando. Não é necessário planejar a semana inteira."),
                H("Escolha um sinal de encerramento"),
                P("Guarde a anotação e feche a lista. Depois, escolha uma ação simples que marque o fim das tarefas de hoje: diminuir a luz, guardar os materiais, lavar o rosto ou sentar em silêncio. Isso não garante o sono, mas pode ajudar a parar de resolver pendências na cama."),
                H("Três perguntas para o fim do dia"),
                List(
                    "O que já fiz hoje?",
                    "Qual tarefa precisa de um próximo passo?",
                    "O que pode esperar até a hora combinada?"),
                P("Se a preocupação atrapalha seu sono com frequência, converse com um profissional de saúde.")
            ]),
        new(
            ArticleIds.AnxietyComedown,
            "Depois de uma onda de ansiedade",
            "Recupere a sensação de segurança antes de decidir se quer refletir",
            "TipsAndUpdates",
            2,
            [
                P("Depois de uma ansiedade intensa, pode surgir a vontade de entender a causa imediatamente e garantir que aquilo nunca se repita. Mas analisar tudo quando você está exausto pode aumentar a sobrecarga. Primeiro, confira se está em segurança e dê a si mesmo tempo para voltar ao seu ritmo."),
                H("Volte ao simples e conhecido"),
                P("Se estiver em segurança, escolha algo familiar e pouco exigente: sente-se, beba água, coma alguma coisa, aqueça-se ou vá para um lugar mais silencioso. Você não precisa fazer um exercício de respiração nem fechar os olhos. Se algo aumentar o desconforto, pare e escolha outra opção."),
                H("Reflita apenas sobre o que pode ajudar"),
                P("Mais tarde, quando estiver mais fácil se concentrar, anote o que estava acontecendo, o que ajudou um pouco e se existe uma questão prática para a próxima vez. Não é preciso encontrar uma única causa nem se culpar. Se houver algo a fazer, registre o próximo passo ou com quem conversar. Sintomas novos ou incomuns merecem avaliação profissional."),
                H("Retome o ritmo aos poucos"),
                List(
                    "Confira se você está em um lugar seguro.",
                    "Atenda a uma necessidade simples ou escolha uma atividade familiar.",
                    "Adie a reflexão se ela aumentar a sobrecarga.",
                    "Volte aos afazeres habituais aos poucos."),
                P("Se os episódios se repetem, atrapalham muito o dia a dia ou envolvem sintomas intensos, procure ajuda profissional.")
            ]),
        new(
            ArticleIds.SafePractice,
            "Uma prática não é uma prova",
            "Adapte o exercício ou pare, mantendo o controle",
            "TipsAndUpdates",
            2,
            [
                P("Uma prática só é útil quando combina com você naquele momento. Completar todas as etapas a qualquer custo não é o objetivo. Você pode mudar o ritmo, pular uma parte ou encerrar o exercício; isso não significa que fez algo errado."),
                H("Mantenha suas opções"),
                P("Antes de começar, decida como pode parar e para onde pode voltar a atenção. Você pode manter os olhos abertos, encurtar o tempo, mudar de posição ou escolher um ponto externo para observar. Exercícios focados na respiração ou no corpo não servem para todo mundo: escolha uma alternativa que não aumente seu desconforto."),
                H("Se o desconforto aparecer"),
                P("Pare, retome a respiração natural e olhe ao redor. Se for seguro, mude de posição ou passe para uma atividade simples e conhecida. Você não precisa aguentar até o fim para provar nada. Se o desconforto continuar ou aumentar, procure apoio."),
                H("Antes de começar"),
                List(
                    "Este exercício é adequado para mim agora?",
                    "Como vou saber quando parar?",
                    "O que posso fazer no lugar se sentir desconforto?"),
                P("Uma prática não substitui o cuidado profissional. Em caso de perigo imediato, procure ajuda urgente.")
            ]),

        new(
            ArticleIds.ThoughtLabel,
            "Dê um nome ao pensamento",
            "Perceba-o sem discutir",
            "TipsAndUpdates",
            2,
            [
                P("Um pensamento pode parecer muito convincente, sobretudo quando você está cansado ou ansioso. Experimente começar com: «Estou percebendo o pensamento de que…». Isso não prova que ele seja falso; ajuda a separar um evento mental de um fato confirmado e abre um pequeno espaço para escolher o que fazer."),
                H("Confira o que é conhecido"),
                P("Anote brevemente o que aconteceu e o que você concluiu. Pergunte: «O que observei diretamente? O que ainda é uma interpretação?». Não é necessário analisar todo pensamento nem convencer-se do contrário. Se ele envolve uma decisão importante, procure apenas informações que possam realmente mudar o próximo passo."),
                H("Volte a uma ação escolhida"),
                P("Escolha uma pequena ação ligada à sua tarefa ou aos seus valores: abrir um documento, fazer uma pergunta ou pausar. O pensamento pode continuar presente; você não precisa eliminá-lo primeiro. Se o exercício aumentar o desconforto, pare e escolha um apoio mais adequado para você."),
                H("Quando um pensamento dificulta a conversa"),
                P("Você vai mostrar um rascunho a alguém da equipe e pensa: «Vou passar vergonha mostrando isso». Dê um nome ao pensamento uma vez: «Estou percebendo o pensamento de que vou passar vergonha». Em seguida, escolha uma ação que funcione para você. Pode mostrar o primeiro parágrafo e perguntar se a ideia principal está clara. Decida o que se sente à vontade para compartilhar agora."),
                P("Se o pensamento voltar, não precisa repetir o exercício toda vez. Você pode deixá-lo sem resposta e voltar a prestar atenção no rascunho ou no que a outra pessoa está dizendo. Se quiser verificar uma dúvida específica, faça uma pergunta possível de responder: «O que ainda ficou confuso neste parágrafo?»")
            ]),
        new(
            ArticleIds.MindReading,
            "Não tente adivinhar o que os outros pensam",
            "Separe observação de suposição",
            "TipsAndUpdates",
            2,
            [
                P("Quando alguém fica em silêncio ou responde brevemente, a mente pode completar a história: «Está com raiva» ou «Estraguei tudo». São possibilidades, mas não as únicas. Ajuda separar o que você realmente viu ou ouviu do significado que atribuiu àquilo."),
                H("Pergunte se isso for importante"),
                P("Se a relação e a questão importam, pergunte com calma e de forma concreta: «Entendi direito que…?» ou «Quando seria um bom momento para conversar?». Não exija resposta imediata se a pessoa estiver ocupada. Se esclarecer agora não ajudar, reconheça a dúvida e espere por mais informações."),
                H("Não transforme suposição em sentença"),
                P("Mantenha mais de uma explicação em aberto: a pessoa pode estar ocupada, cansada ou não ter visto a mensagem. Nenhuma precisa ser a correta. O objetivo não é trocar uma certeza por outra, mas não tratar uma suposição como prova. Depois, decida se há um próximo passo real ou se pode voltar às suas atividades.")
            ]),
        new(
            ArticleIds.WorstVsLikely,
            "O pior resultado não é o mais provável",
            "Prepare-se sem viver a situação antes da hora",
            "TipsAndUpdates",
            2,
            [
                P("A ansiedade pode mostrar o resultado mais difícil como se já estivesse prestes a acontecer. Em vez de discutir consigo, considere três possibilidades: um resultado difícil, um favorável e o mais plausível com base no que você sabe. Isso não é previsão nem promessa de que tudo dará certo; é uma forma de incluir mais de uma possibilidade."),
                H("Separe preparação de preocupação repetitiva"),
                P("Para o cenário mais plausível, escolha uma ação útil. Se o pior resultado tiver consequências graves, faça um plano breve e razoável: o que faria e quem poderia procurar? Não é preciso planejar em detalhes todos os cenários imaginados. Pergunte que informação nova mudaria sua avaliação e busque apenas essa informação."),
                H("Deixe a incerteza em aberto"),
                P("Se ajudar, anote um fato a favor e outro contra cada possibilidade. Se ainda não houver dados, marque como «desconhecido». Depois volte a algo que possa fazer agora. Diante de um risco real, aja com base nos fatos e procure ajuda prática; este exercício não substitui isso.")
            ]),
        new(
            ArticleIds.EvidenceAndUnknown,
            "O que sei e o que ainda não sei",
            "Não preencha uma lacuna com uma suposição ansiosa",
            "TipsAndUpdates",
            2,
            [
                P("Você enviou um arquivo para alguém da equipe aprovar e anoiteceu sem resposta. É fácil pensar «meu trabalho deve ter desagradado». Se o prazo de amanhã depende da aprovação, esperar é mesmo incômodo. Anote rapidamente o que sabe e o que precisa decidir."),
                H("Escreva três linhas"),
                P("Comece por um fato verificável: «Enviei o arquivo ontem às 15h. Hoje são 17h e ainda não recebi resposta». Anote a suposição: «Talvez o arquivo não tenha agradado». Na terceira linha, escreva a pergunta em aberto: «A pessoa viu o arquivo e consegue revisar até o meio-dia de amanhã?». Se estiver pensando em círculos, bastam um fato e uma pergunta. Você não precisa listar todas as explicações possíveis para a demora."),
                H("Pergunte o que mudaria sua decisão"),
                P("Imagine o que faria de outro jeito se tivesse uma resposta. Se for preciso organizar o trabalho de amanhã, mande uma mensagem específica: «Você consegue revisar o arquivo até meio-dia? Se o prazo estiver apertado, aviso à equipe que a aprovação vai demorar mais». Quando o que importa é o prazo, perguntar diretamente sobre ele costuma ajudar mais do que perguntar se está tudo bem."),
                H("Planeje o que fazer se não houver resposta"),
                P("Decida antes o que pode fazer sem a resposta. Se a aprovação não vier até meio-dia, avise à equipe que o prazo está incerto e avance numa parte do trabalho que possa ser feita separadamente. Se o prazo for flexível, veja as mensagens no horário de costume. Se voltar a vontade de conferir, lembre-se de quando realmente vai precisar da informação."),
                P("Antes de deixar a questão para depois, veja se há um prazo real ou um risco que exige ação mais cedo. Se houver, use o canal apropriado para falar com quem pode ajudar.")
            ]),
        new(
            ArticleIds.NegativityFilter,
            "Veja a situação por inteiro",
            "Acrescente um fato que falta sem minimizar o que foi difícil",
            "TipsAndUpdates",
            2,
            [
                P("Depois de um erro, a atenção pode reduzir o dia inteiro a um único momento. Você não precisa encontrar algo “positivo” nem dizer a si que está tudo bem. Separe o que observou da conclusão sobre si: “cheguei atrasado a uma reunião” é um fato; “sempre decepciono todo mundo” é uma generalização."),
                H("Confira o que mais você sabe"),
                P("Anote o que aconteceu, o que está concluindo e que fato poderia verificar essa conclusão. Por exemplo: “Cheguei atrasado a uma reunião e avisei que me atrasaria. Mesmo assim, a outra pessoa precisou esperar; posso pedir desculpas e me planejar para sair com mais tempo da próxima vez.” Inclua apenas o que realmente aconteceu; um detalhe neutro basta."),
                H("Responda à situação"),
                P("Escolha o que é necessário: reparar o impacto, pedir apoio, aprender para a próxima vez ou deixar o episódio terminar. O contexto adicional não apaga a responsabilidade nem justifica um dano causado. Se houver perigo real ou maus-tratos repetidos, não procure um fato para compensar: priorize a segurança e o apoio. A meta não é se obrigar a sentir-se melhor, e sim decidir o próximo passo com mais precisão.")
            ]),
        new(
            ArticleIds.ConversationReplay,
            "Pare de repassar a conversa sem parar",
            "Confira se há informação nova ou uma ação",
            "TipsAndUpdates",
            2,
            [
                P("Depois de uma conversa, é fácil repetir cada frase e imaginar o que a outra pessoa pensou. Uma revisão breve pode ajudar se levar a clareza ou a uma reparação. Repetir sem novos fatos costuma apenas cansar."),
                H("Separe uma conclusão do próximo passo"),
                P("Faça uma anotação breve em três pontos: o que você realmente viu ou ouviu; o que está supondo e ainda não sabe; e se há uma pergunta, compromisso ou ação concreta que exige um passo. “A pessoa respondeu com uma frase” é observável; “ela está com raiva de mim” é uma suposição. Se precisar agir, escolha um passo: perguntar algo por uma mensagem curta, cumprir o que prometeu ou se desculpar por uma atitude específica. Evite enviar várias mensagens seguidas só para se sentir seguro."),
                H("Se nada mudou, faça uma pausa"),
                P("Depois, pergunte a si mesmo: surgiu alguma informação nova ou um próximo passo concreto? Se não, perceba isso e volte ao que estava fazendo; você não precisa forçar o pensamento a desaparecer. Se estiver esperando uma resposta, anote quando vai verificar novamente em vez de conferir o tempo todo. Se repassar a conversa ocupa muito tempo ou atrapalha o sono e as atividades diárias, considere conversar com um profissional de saúde mental.")
            ]),
        new(
            ArticleIds.DecisionFatigue,
            "Simplifique uma escolha pequena",
            "Decida antes o que é suficiente",
            "TipsAndUpdates",
            2,
            [
                P("Chegou a hora do almoço e você já passou dez minutos olhando o cardápio. Se isso acontece muito, dá para antecipar parte da decisão. Pergunte se a escolha é fácil de mudar e o que aconteceria se ela desse errado. Para um almoço comum, uma regra simples pode bastar. Uma compra de valor alto ou uma decisão que afeta a segurança de alguém merece uma verificação própria."),
                H("Defina o que funciona hoje"),
                P("Escolha duas condições que importam agora. Talvez você tenha meia hora para almoçar e queira gastar o valor de sempre. Veja duas opções disponíveis. Se as duas servirem, fique com a que sai mais rápido. Se nenhuma servir, tente no café ao lado ou prepare algo com a comida que já tem."),
                H("Tenha um plano alternativo"),
                P("Para uma escolha que se repete, defina uma regra que você consiga seguir. Por exemplo: «Nos dias de trabalho, escolho um de dois pratos que já conheço. Se nenhum estiver disponível ou a espera for longa, vou à loja ali perto». Anote se isso ajudar a lembrar. A regra pode ser útil nos dias corridos. Quando tiver tempo, você pode escolher com mais liberdade."),
                H("Reveja a regra depois de alguns dias"),
                P("Veja se ela ajuda a respeitar seu tempo e orçamento. Se acaba voltando da loja com fome ou quase nunca encontra algo adequado lá, mude o plano alternativo. Se as condições continuarem iguais e a escolha cumprir a função, você pode manter a regra por mais uma semana.")
            ]),
        new(
            ArticleIds.GoodEnough,
            "Bom o suficiente também é resultado",
            "Limite os retoques desnecessários",
            "TipsAndUpdates",
            2,
            [
                P("O e-mail está pronto, mas você está mudando a primeira frase pela terceira vez. Todas as versões estão claras e ainda assim dá um desconforto enviar. Para perceber quando terminou, defina antes alguns requisitos verificáveis. Num e-mail comum sobre uma reunião, pode ser um pedido claro, a data certa e o destinatário correto."),
                H("Separe o necessário do desejável"),
                P("Leia a mensagem do ponto de vista de quem vai recebê-la. A pessoa vai entender o que você pede e até quando? A data bate com o calendário? Vale a pena conferir esses pontos. Se a data estiver errada ou faltar um anexo, corrija e confira a alteração. Se você só quiser trocar «Esse horário funciona?» por «Esse horário é conveniente?», pode deixar a frase como está."),
                H("Experimente numa tarefa de baixo risco"),
                P("Escolha uma mensagem fácil de esclarecer depois, como um convite para tomar café. Anote o que teme que aconteça: «A pessoa não vai entender que estou pedindo que sugira um horário». Confira os critérios e envie a mensagem. Quando a resposta chegar, observe o que aconteceu. Se surgir uma pergunta, esclareça esse detalhe. Enquanto a resposta não chega, o resultado ainda está em aberto."),
                H("Decida quando retomar a tarefa"),
                P("Volte à tarefa se encontrar um erro, se as circunstâncias mudarem ou se alguém fizer uma pergunta específica. Se um erro puder ter consequências sérias ou afetar a segurança, inclua desde o início as verificações e aprovações exigidas. Nas tarefas do dia a dia, você pode parar quando o resultado já atende ao objetivo, mesmo que ainda tenha vontade de melhorá-lo.")
            ]),
        new(
            ArticleIds.ControlInfluence,
            "O que posso influenciar e o que não posso",
            "Concentre-se em uma ação disponível",
            "TipsAndUpdates",
            2,
            [
                P("Quando uma situação também depende de outras pessoas ou das circunstâncias, tentar controlar tudo pode esgotar. Separar o que está ao seu alcance não torna a situação justa nem remove restrições reais; ajuda a escolher onde investir energia."),
                H("Encontre sua margem de ação"),
                P("Pergunte: o que posso dizer, preparar, pedir ou decidir? Escolha um passo concreto. Para o que está fora do seu controle, considere um limite, apoio ou horário para verificar novamente. Às vezes, a ação possível é recusar, pedir ajuda ou comunicar um problema."),
                H("Separe sua ação da decisão das outras pessoas"),
                P("Imagine que você precisa de um lugar tranquilo num escritório compartilhado. Você pode descrever a dificuldade e sugerir uma opção: «À tarde tem gente fazendo ligações ao meu lado. Posso usar uma sala livre por uma hora para escrever o relatório?». A decisão sobre o uso da sala depende da equipe. Enquanto espera, pergunte quando deve sair a resposta e planeje tarefas para as quais o barulho atrapalha menos."),
                P("Se a sala não estiver disponível, pergunte por outro lugar ou horário. Se o problema se repetir, converse sobre as condições de trabalho com alguém que possa mudá-las. Pedir apoio também está ao seu alcance."),
                H("Não assuma a responsabilidade de outra pessoa"),
                P("Você pode fazer um pedido claro, mas não garantir a resposta. Perceba onde termina sua parte e não use a decisão alheia como medida do seu valor. Se houver perigo real ou violação de direitos, procure apoio prático; mudar sua perspectiva não é suficiente.")
            ]),
        new(
            ArticleIds.SelfTalkReset,
            "Mude o tom da conversa consigo",
            "Fale consigo com respeito e clareza",
            "TipsAndUpdates",
            2,
            [
                P("A autocrítica às vezes parece motivação: «se eu me cobrar bastante, vou me organizar». Mas insultos não explicam o que fazer em seguida. Falar consigo com respeito não significa justificar uma atitude nem ignorar suas consequências. Ajuda a descrever a situação com precisão e a continuar tendo opções."),
                H("Troque um rótulo por um fato observável"),
                P("Experimente trocar «sou irresponsável» por «perdi o prazo e ainda não avisei a equipe». A primeira frase julga seu caráter inteiro; a segunda nomeia um acontecimento e uma ação possível. Quanto mais específica a descrição, mais fácil escolher o próximo passo."),
                H("Uma frase para um momento difícil"),
                P("Use três partes: o que aconteceu, o que foi afetado e o que você fará agora. Por exemplo: «Respondi de forma ríspida, a conversa ficou tensa, então vou retomar o assunto e esclarecer o que eu quis dizer». Se você causou dano, reconhecer isso e tentar reparar importa mais do que tornar a frase positiva."),
                H("Confira se há honestidade e respeito"),
                List(
                    "Nomeie o fato sem «sempre» nem «nunca».",
                    "Perceba o sentimento ou a consequência sem tratá-los como prova de fracasso.",
                    "Escolha um passo possível: reparar, esclarecer, pedir desculpas ou buscar apoio.",
                    "Use consigo o tom que usaria com alguém querido, mantendo a honestidade."),
                P("Você não precisa acreditar de imediato em uma frase nova. Basta que ela seja mais precisa e útil. Se a autocrítica se tornar constante ou dolorosa, o apoio profissional pode ajudar."),
            ]),
        new(
            ArticleIds.WorryAboutWorry,
            "Preocupar-se por estar preocupado",
            "Não exija que a calma chegue imediatamente",
            "TipsAndUpdates",
            2,
            [
                P("Ao notar a ansiedade, pode surgir um segundo pensamento: «Eu não deveria reagir assim». Isso aumenta a pressão. A primeira reação já apareceu; você não precisa se criticar por isso também. O objetivo não é forçar a calma, mas escolher uma ação possível enquanto a ansiedade está presente."),
                H("Nomeie as duas reações"),
                P("Experimente perceber: «Estou ansioso e agora preocupado por estar ansioso». Não é preciso discutir com isso nem encontrar as palavras perfeitas. Depois, veja se existe uma ação prática: preparar-se, pedir apoio ou resolver uma questão específica."),
                H("Quando você teme que percebam seu nervosismo"),
                P("Você vai encontrar algumas pessoas conhecidas. Primeiro vem «Fico sem jeito de chegar só», depois «E se todo mundo perceber meu nervosismo?». A primeira frase descreve como você se sente. A segunda trata do que os outros podem perceber. Perceba as duas por um momento e lembre por que queria ir. Talvez você quisesse rever alguém com quem não fala faz tempo."),
                P("Se o encontro fizer sentido para você, escolha um passo que consiga dar. Você pode mandar uma mensagem antes: «Já chegou? A gente pode se ver na entrada?». Ao chegar, cumprimente as pessoas e decida se quer ficar. Se a ansiedade continuar, você não precisa analisar cada pausa na conversa. Pense na próxima escolha: continuar falando, dar um tempo ou ir embora."),
                H("Meça o avanço pelo passo escolhido"),
                P("Pergunte o que você queria fazer antes de a ansiedade aparecer e escolha uma versão menor desse passo. Depois, observe a ação ou a pausa, não o quanto se acalmou. Se a ansiedade costuma limitar sua vida diária, converse com um profissional de saúde mental.")
            ]),
        new(
            ArticleIds.CompareHighlightReel,
            "Não compare sua vida com a vitrine de alguém",
            "A rede mostra momentos escolhidos, não uma vida inteira",
            "TipsAndUpdates",
            2,
            [
                P("Depois do trabalho, você olha o feed e vê fotos da viagem de outra pessoa. Um minuto depois, pensa: «Todo mundo tem uma vida mais interessante que a minha». Faça uma pausa e veja o que mexeu com você. Talvez faça tempo que você não descansa ou esteja sentindo falta de companhia."),
                H("Separe a foto da conclusão sobre você"),
                P("Descreva o que está visível: «Algumas pessoas conhecidas publicaram fotos do mar». A foto diz pouco sobre os dias comuns delas. Do seu dia, você conhece também tudo o que ficou fora da imagem. Se a comparação trouxer inveja ou tristeza, dê um nome ao sentimento e pense no que gostaria de ter para si agora."),
                H("Veja qual passo está ao seu alcance"),
                P("Se sente falta de companhia, convide alguém para uma caminhada curta. Se quer viajar e o dinheiro ou o tempo está apertado, reconheça esse limite. Você pode pensar se vale conversar sobre férias mais tarde ou deixar o desejo para outra hora. Não precisa encontrar de imediato um substituto para algo que ainda não está ao alcance."),
                H("Teste uma mudança no feed"),
                P("Se as publicações de uma conta costumam fazer você se comparar, silencie as atualizações por alguns dias ou pare de rolar o feed assim que perceber a comparação. Veja como a noite passa com essa pequena mudança. Mantenha o que deixar mais tempo para as atividades e a companhia que você escolher.")
            ]),
        new(
            ArticleIds.IntrusiveThoughts,
            "Um pensamento indesejado não é uma intenção",
            "Considere ações, contexto e segurança",
            "TipsAndUpdates",
            2,
            [
                P("Pensamentos podem ser perturbadores, assustadores ou contrários aos seus valores. A presença de um pensamento, por si só, não prova que você queira agir. Você não precisa testar sem parar se é uma «boa pessoa» nem buscar certeza completa repetidamente."),
                H("Evite alimentar o ciclo de checagem"),
                P("Se estiver em segurança, tente nomeá-lo brevemente como «um pensamento indesejado», sem analisá-lo outra vez e outra vez. Volte a uma atividade comum ou a um ponto externo de atenção. Se ele estiver ligado a uma intenção real, a um plano ou a um risco imediato para você ou outra pessoa, trate isso como uma questão de segurança: afaste-se de meios de causar dano e procure rapidamente alguém de confiança, um profissional ou o serviço de emergência."),
                H("Procure apoio se isso atrapalhar sua vida"),
                P("Se esses pensamentos assustam com frequência, tomam muito tempo ou interferem na vida diária, converse com um profissional de saúde mental. Você pode descrever a frequência, o impacto e o que ajuda, sem tentar fazer um autodiagnóstico.")
            ]),
        new(
            ArticleIds.OneThingAtATime,
            "Uma tarefa de cada vez",
            "Deixe o foco concreto e com um limite",
            "TipsAndUpdates",
            2,
            [
                P("Alternar entre mensagens, abas e tarefas pode parecer produtivo e, ao mesmo tempo, dificultar a percepção de que algo terminou. Você não precisa se concentrar o dia inteiro. Experimente um período curto com um resultado visível: revisar três linhas, responder a um e-mail ou ler algumas páginas."),
                H("Facilite a retomada"),
                P("Antes de começar, silencie apenas os avisos e feche apenas as janelas que costumam distrair, se isso for possível. Deixe uma nota “depois” por perto: registre novas tarefas em vez de mudar de foco na hora. Se interrupções forem inevitáveis, anote rapidamente onde parou e qual é a próxima ação."),
                H("Deixe uma indicação para retomar depois de uma interrupção"),
                P("Imagine que você está conferindo uma planilha com o chat do trabalho aberto ao lado. Escolha um resultado para os próximos dez minutos: comparar as cinco primeiras linhas com o documento original. Se entrar uma ligação urgente, anote antes de trocar de tarefa: «Duas primeiras linhas conferidas. Começar pela terceira e conferir a data». Assim você sabe onde retomar."),
                P("Se as interrupções continuarem, confira só uma linha ou tente outro horário quando puder. Se precisar ficar disponível, mantenha aberto o canal para urgências. No fim, anote o que fez e onde começar da próxima vez."),
                H("Encerre o período com intenção"),
                P("Quando o timer tocar ou você alcançar o resultado escolhido, pare um instante e decida se continua, muda de tarefa ou descansa. Se a concentração não veio, diminua a etapa ou confira se cansaço, fome ou o ambiente estão atrapalhando. Não é uma competição de produtividade: é uma forma de reduzir a confusão mental e escolher o próximo passo com mais clareza.")
            ]),

        new(
            ArticleIds.MoodMovement,
            "Um pouco de movimento quando falta energia",
            "Experimente um passo leve, sem a cobrança de se animar",
            "TipsAndUpdates",
            2,
            [
                P("Quando falta energia, até um movimento comum pode parecer mais uma tarefa. Você não precisa se convencer de que uma caminhada curta vai melhorar o humor. Pode apenas observar o que parece possível agora e como se sente. O objetivo não é treinar, mas cuidar do contato com as necessidades do corpo."),
                H("Escolha uma opção possível"),
                P("Pode ser alongar-se sentado, ir até a janela, mudar de posição ou ficar alguns minutos ao ar livre. Escolha a duração e mantenha a liberdade de parar. Se tiver limitações de saúde, siga a orientação médica; o movimento não deve causar dor nem exigir que você force o corpo."),
                H("Observe sem se avaliar"),
                P("Depois, pergunte-se: algo ficou mais confortável, permaneceu igual ou cansou mais? Qualquer resposta é útil e não significa que você fez algo errado. Se o descanso for mais necessário, escolha descansar. Se a falta de energia persistir ou surgir de repente, considere conversar com um profissional de saúde.")
            ]),
        new(
            ArticleIds.PleasureMastery,
            "Prazer e sensação de conclusão",
            "Perceba diferentes formas de uma atividade ajudar",
            "TipsAndUpdates",
            2,
            [
                P("Algumas atividades são agradáveis enquanto acontecem; outras trazem uma sensação de conclusão ou conexão com algo importante. São experiências diferentes, e nenhuma precisa aparecer depois de cada tarefa. Quando estiver cansado, pode ser mais útil observar o efeito real da atividade do que esperar uma alegria imediata."),
                H("Planeje sem se sobrecarregar"),
                P("Escolha uma opção pequena que combine com o momento: para prazer, ouvir uma música ou tomar chá; para concluir algo, arrumar uma superfície ou responder a um e-mail; para conexão, escrever brevemente a alguém de confiança. Uma opção basta. Considere tempo, energia, acesso e vontade própria."),
                H("Observe a experiência com gentileza"),
                P("Depois, anote separadamente se foi agradável e se surgiu a sensação de “terminei algo”. Se nada mudou, isso não é fracasso nem motivo para se obrigar a repetir. Talvez você precise descansar, experimentar outro formato ou reduzir o passo. Essas observações ajudam a planejar de modo realista, não a medir seu valor.")
            ]),
        new(
            ArticleIds.EnergyBudget,
            "Distribua energia, não só o tempo",
            "Planeje a recuperação junto com as demandas",
            "TipsAndUpdates",
            2,
            [
                P("Duas tarefas com a mesma duração podem exigir esforços bem diferentes. Ao planejar, conte também deslocamentos, preparação, concentração e carga emocional. Uma agenda sem transições nem pausas pode ficar cheia demais, mesmo quando parece haver tempo livre."),
                H("Deixe uma margem"),
                P("Escolha uma tarefa importante e, se houver energia, uma pequena. Entre as tarefas exigentes, coloque uma pausa simples ou uma atividade mais leve. Não é necessário preencher todos os espaços livres. Se o plano depender de outras pessoas, mantenha uma alternativa ou pergunte o que é prioridade."),
                H("Veja o que uma tarefa da lista envolve"),
                P("Imagine que você tem um compromisso na cidade e afazeres em casa. Na agenda, o compromisso ocupa meia hora. Com ida, espera e volta, toma quase toda a manhã. Pense em como você provavelmente vai chegar em casa. Você pode tornar esse compromisso a prioridade do dia, reservar tempo para almoçar e decidir à noite se ainda tem energia para lavar roupa."),
                P("Escolha antes o que reduziria primeiro. Se o compromisso demorar, faça um jantar simples com o que já tem e deixe a roupa para outro dia. Se alguém depende de uma tarefa em casa, avise e veja o que dá para adiar. Num dia que corre bem, você pode incluir uma tarefa se quiser. A pausa também pode continuar no plano."),
                H("Ajuste com base no que percebeu"),
                P("No fim do dia, note quais itens exigiram mais energia do que o esperado e se houve tempo suficiente para se recuperar. Use isso como informação para o próximo plano, não como motivo de autocrítica. Em um dia imprevisível, reduza a lista ao que é mais importante e deixe o restante para depois.")
            ]),
        new(
            ArticleIds.RestBreak,
            "Faça uma pausa sem culpa",
            "O descanso pode ajudar na próxima escolha",
            "TipsAndUpdates",
            2,
            [
                P("Quando há muita coisa para fazer, descansar pode parecer uma recompensa que precisa ser merecida. Mas a pausa pode ser uma parte normal de administrar o esforço, não um sinal de fraqueza. Ela não precisa tornar você mais produtivo; pode apenas ajudar a perceber como está e decidir o que vem depois."),
                H("Escolha a pausa de acordo com o cansaço"),
                P("Se os olhos e a atenção estão cansados, alguns minutos de silêncio sem tela podem ajudar. Se o corpo está rígido, mude de posição ou alongue-se de leve, se isso for confortável. Se o barulho sobrecarrega, procure um lugar mais tranquilo. Água, comida, ar livre ou uma conversa com alguém de confiança podem ser melhores. Não existe uma única maneira: escolha algo seguro e disponível."),
                H("Não transforme a pausa em outra tarefa"),
                P("Escolha uma duração aproximada e uma atividade simples: sentar perto da janela por cinco minutos ou dar uma volta curta. Não é preciso avaliar se você está descansando direito. Depois, pode dar um próximo passo, adiar algo, pedir ajuda ou encerrar por hoje."),
                H("Quando não há espaço para descansar"),
                P("O cansaço que se repete nem sempre se resolve com um planejamento mais rígido. Veja se alguma tarefa pode ser reduzida, adiada ou dividida; se é possível conversar sobre prazos; e que apoio você pode pedir. Nem tudo depende apenas de disciplina pessoal."),
                H("Um plano gentil para a pausa"),
                List(
                    "Perceba o que está cansado: atenção, corpo ou emoções.",
                    "Escolha uma pausa curta que faça sentido agora.",
                    "Suspenda uma exigência pessoal enquanto descansa.",
                    "Depois decida o que realmente precisa continuar."),
                P("Se o cansaço persistir, atrapalhar atividades do dia a dia ou causar preocupação com a saúde, procure um profissional de saúde. Este artigo não substitui atendimento individual."),
            ]),
        new(
            ArticleIds.StartFriction,
            "Remova um obstáculo antes de começar",
            "Prepare o próximo passo, não o processo inteiro",
            "TipsAndUpdates",
            2,
            [
                P("Quando é difícil começar, “organize-se melhor” nem sempre esclarece o que está atrapalhando. Talvez a tarefa esteja pouco clara, o arquivo seja difícil de achar, faltem materiais ou o primeiro passo seja grande demais. Escolha um obstáculo específico para verificar, em vez de reorganizar o dia inteiro."),
                H("Facilite a entrada"),
                P("Se o objetivo não estiver claro, anote uma pergunta ou peça esclarecimentos. Se faltar preparação, abra o documento ou deixe os materiais à vista. Se o celular distrair, afaste-o por um período curto, se isso for possível. Não transforme a preparação em outra tarefa enorme."),
                H("Veja em que ponto a tarefa para"),
                P("Você quer costurar um botão. Da última vez, pegou a camisa e deixou de lado porque não achou uma linha da cor certa. Experimente separar o carretel junto da camisa e guardar a agulha num lugar seguro. Veja se fica mais fácil começar da próxima vez. Se ainda travar, repare em qual etapa. Talvez seja difícil passar a linha na agulha."),
                P("Você pode usar um passador de linha ou pedir ajuda só nessa parte. Se descobrir que falta o próprio botão, deixe a busca por um substituto como um passo separado. Mude uma coisa de cada vez para entender o que ajuda."),
                H("Veja se ajudou"),
                P("Tente começar depois de mudar uma única condição e observe se ficou mais fácil. Se não, desfaça o que não ajudou e verifique outra causa. O obstáculo pode depender de outra pessoa: talvez você precise de acesso, uma decisão ou ajuda. Nesse caso, o próximo passo é fazer um pedido claro, não tentar superar tudo sozinho.")
            ]),
        new(
            ArticleIds.TransitionRitual,
            "Faça uma pausa ao trocar de tarefa",
            "Anote o que falta e nomeie o próximo passo",
            "TipsAndUpdates",
            2,
            [
                P("Depois de uma interrupção, pode ser difícil lembrar onde parou; o trabalho inacabado também continua ocupando a atenção. Uma transição curta ajuda a registrar isso e começar a próxima tarefa com mais calma. Não é um ritual obrigatório nem uma maneira de trabalhar sem descanso; é apenas um recurso opcional."),
                H("Feche a tarefa anterior"),
                P("Escreva em uma linha o que foi feito e o que falta. Salve o arquivo ou guarde os materiais em um lugar fácil de encontrar. Se estiver esperando uma resposta, anote de quem e quando vai conferir. Não é preciso arrumar todo o espaço."),
                H("Escolha o que vem agora"),
                P("Nomeie a primeira ação visível da próxima tarefa e deixe a anterior de lado. A transição pode levar menos de um minuto: salvar, anotar, nomear. Se a pausa aumentar a tensão ou se você precisar descansar, não se force a seguir o ritual. Depois de experimentá-lo, mantenha apenas as partes que realmente ajudam.")
            ]),
        new(
            ArticleIds.TaskActivation,
            "Quando é difícil começar",
            "Ligue uma ação bem pequena a um sinal conhecido",
            "TipsAndUpdates",
            2,
            [
                P("Faz alguns dias que você pretende começar uma tarefa de aula. Na lista está escrito «fazer a apresentação», mas essa linha esconde várias decisões. Escolha uma ação que deixe o próximo passo mais claro. Por exemplo, abra as instruções e anote uma pergunta que a apresentação deve responder."),
                H("Associe o passo a algo que já acontece"),
                P("Escolha um momento que você costuma perceber. Por exemplo: «Depois de guardar a xícara do café da manhã, vou abrir a tarefa e ler o primeiro parágrafo». Na noite anterior, deixe o link à vista para não precisar procurar. Se a manhã tomar outro rumo, escolha outra oportunidade, como depois do almoço. Você pode retomar sem precisar compensar o que passou."),
                H("Veja onde ficou difícil de avançar"),
                P("Pode ser que você abra as instruções e ainda não saiba qual resultado esperam. Nesse caso, anote o que ficou confuso e pergunte. Se falta um arquivo ou uma permissão, solicite primeiro. Se for o cansaço, tente outro horário ou reduza o passo."),
                H("Decida até onde ir depois do primeiro passo"),
                P("Você pode continuar por cinco minutos, fazer uma pausa ou parar e deixar uma nota: «Li as instruções. Depois, escolher um exemplo». Assim fica mais fácil saber por onde retomar. Se começar até tarefas conhecidas costuma ser difícil e isso afeta seu dia a dia, considere conversar com um profissional sobre que apoio pode ajudar.")
            ]),
        new(
            ArticleIds.GentleRoutine,
            "Uma rotina flexível, não perfeita",
            "Mantenha um ponto estável, não um horário rígido",
            "TipsAndUpdates",
            2,
            [
                P("Você quer desacelerar ao sair do trabalho, mas seus turnos acabam em horários diferentes. Um horário rígido pode sair do rumo logo no primeiro dia. Comece por uma ação que facilite uma transição concreta. Se for difícil deixar o trabalho de lado ao chegar em casa, tire um minuto para anotar por onde vai começar amanhã."),
                H("Encontre um momento que se repete"),
                P("Associe a ação a algo que acontece mesmo quando o horário muda. «Quando guardar a bolsa, vou anotar uma tarefa para amanhã». Deixe um caderno por perto ou fixe uma nota fácil de abrir. Se trabalhar de casa, fechar o computador de trabalho pode ser um bom momento."),
                H("Prepare uma versão para os dias cansativos"),
                P("Num fim de tarde comum, você pode anotar a tarefa e o material necessário. Depois de um turno pesado, uma palavra pode bastar para lembrar por onde começar. Se não há nada para anotar ou você precisa descansar logo, pule esse passo. Retome quando houver outra oportunidade, sem dobrar a lista."),
                H("Veja se ficou mais fácil"),
                P("Depois de alguns dias, veja se ficou mais fácil encerrar o expediente. Se você sempre esquece o passo, associe a um momento mais fácil de perceber. Se anotar faz você voltar a pensar no trabalho, experimente outra maneira de encerrar o turno, como guardar os itens de trabalho. Fique com o que ajuda na sua rotina.")
            ]),
        new(
            ArticleIds.WakeAtNight,
            "Se você acordar durante a noite",
            "Reduza a pressão e deixe o sono voltar no próprio ritmo",
            "TipsAndUpdates",
            2,
            [
                P("Acordar à noite não significa que o resto da noite está perdido. Olhar o relógio repetidamente e contar as horas pode aumentar a pressão. Se puder, evite conferir a hora e não exija adormecer imediatamente. Deixe o ambiente o mais calmo e seguro possível."),
                H("Escolha uma atividade tranquila"),
                P("Se ficar na cama for desagradável e o sono não voltar, você pode levantar por pouco tempo e fazer algo calmo com luz baixa. Volte quando sentir sono. Não precisa seguir uma orientação que cause desconforto; considere sua segurança, como está se sentindo e as recomendações médicas."),
                H("Deixe as preocupações de amanhã para amanhã"),
                P("Se os pensamentos sobre tarefas se repetirem, anote uma tarefa ou pergunta e retome pela manhã. Ao acordar, mantenha sua rotina habitual tanto quanto possível, sem se cobrar demais para compensar a noite. Se dificuldades de sono afetarem seu bem-estar ou o dia a dia de forma persistente, converse com um profissional de saúde.")
            ]),
        new(
            ArticleIds.SmallDayPlan,
            "Um plano diário com espaço",
            "Escolha o principal e deixe espaço para a vida",
            "TipsAndUpdates",
            2,
            [
                P("Um plano orienta quando considera sua energia real e deixa espaço para imprevistos. Uma lista longa raramente mostra quanto tempo deslocamentos, transições e descanso exigem. Comece perguntando: o que é realmente importante hoje e o que pode esperar sem consequências sérias?"),
                H("Faça um plano curto"),
                P("Anote uma tarefa principal, um pequeno passo cotidiano e uma pausa para comer ou se recuperar. Deixe um intervalo livre entre eles. Se uma tarefa estiver vaga, defina um resultado visível: não “resolver os papéis”, mas “encontrar o formulário necessário”. Guarde o restante em outra lista."),
                H("Decida o que fazer se o tempo de sobra acabar"),
                P("Imagine que pretende enviar um pedido de manhã, buscar uma encomenda ao meio-dia e deixar um tempo livre depois do almoço. O pedido exige um comprovante que você não esperava. Confira o prazo e veja se consegue o documento hoje. Se conseguir, use o tempo livre para isso e adie a retirada da encomenda depois de conferir até quando ela fica guardada."),
                P("Se o comprovante só ficar pronto amanhã, anote quando buscar e salve o rascunho do pedido. Depois, veja o que ainda faz sentido para hoje. No fim do dia, deixe uma linha para amanhã: «Buscar comprovante depois das dez e enviar o pedido». Assim você sabe por onde retomar."),
                H("Revise o plano ao longo do dia"),
                P("Se as circunstâncias mudarem ou a energia diminuir, ajuste o plano: reduza uma etapa, adie um item ou peça ajuda. No fim do dia, pergunte se o plano ajudou a orientar você, não quantas tarefas concluiu. É um apoio que pode ser alterado, não uma promessa de fazer tudo.")
            ]),
        new(
            ArticleIds.AskForHelpTask,
            "Peça ajuda em uma parte específica",
            "Descreva a tarefa para facilitar a resposta",
            "TipsAndUpdates",
            2,
            [
                P("Você precisa terminar um e-mail, mas não sabe se o pedido fica claro de primeira. «Você me ajuda com esse e-mail?» deixa várias dúvidas para a outra pessoa. Pense em que ponto você travou e no que permitiria continuar por conta própria."),
                H("Diga a tarefa, o tamanho e o prazo"),
                P("Por exemplo: «Fiz um rascunho. Você consegue ler o primeiro parágrafo até as cinco e me dizer se dá para entender o que estou pedindo? Eu termino o resto». Se precisar conversar sobre uma decisão, proponha uma ligação curta e indique uma pergunta. Se o texto tiver dados pessoais, compartilhe só o trecho que pode mostrar."),
                H("Esclareça de que ajuda precisa"),
                P("Se a pessoa oferecer reescrever tudo e você quiser manter suas palavras, diga: «Valeu. Por enquanto, só preciso saber qual frase ficou confusa». Se ela só puder olhar amanhã, veja se o prazo funciona. Se ela já aceitou ajudar, avise caso a tarefa se resolva ou o prazo mude."),
                H("Tenha uma alternativa"),
                P("Se a pessoa recusar ou não responder, reduza a tarefa, reveja o prazo ou peça ajuda a outra pessoa. No caso do e-mail, leia o parágrafo em voz alta e veja se dá para entender o que o destinatário precisa fazer. Se a ajuda for urgente ou envolver a segurança de alguém, use um canal apropriado para urgências e continue buscando ajuda enquanto precisar.")
            ]),
        new(
            ArticleIds.MeaningfulActivity,
            "Escolha uma ação pequena que importa para você",
            "Ligue um passo a algo que você valoriza",
            "TipsAndUpdates",
            2,
            [
                P("Quando a energia está baixa, o sentido de uma tarefa grande pode desaparecer. Em vez de perguntar apenas “o que preciso terminar?”, experimente: “o que importa para mim nesta situação?”. Pode ser cuidado, conexão, curiosidade, responsabilidade ou descanso. Um valor não é um item da lista nem uma medida de produtividade; é uma direção que ajuda a escolher uma ação."),
                H("Transforme o valor em algo concreto"),
                P("Escolha uma ação de cinco a dez minutos nessa direção: enviar uma mensagem carinhosa, abrir o documento necessário, regar uma planta ou dormir mais cedo. Reduza o passo até conseguir começar sem esperar a motivação chegar. Se recuperar as forças for o mais importante agora, descansar também pode ser uma ação significativa."),
                H("Observe a experiência, não só o resultado"),
                P("Depois, perceba o que apareceu: interesse, cansaço, alívio ou nada especial. Você não precisa forçar uma sensação de satisfação. Se a ação não foi adequada ou não estava disponível, ajuste-a ou deixe para depois. O sentido não exige um grande resultado e não apaga limitações reais.")
            ]),
        new(
            ArticleIds.FlexibleGoals,
            "Mantenha a direção e ajuste o caminho",
            "Um objetivo pode se adaptar às mudanças das circunstâncias",
            "TipsAndUpdates",
            2,
            [
                P("Muitas vezes fazemos um plano em certas condições e precisamos executá-lo em outras. Se ele ficou inviável, isso é motivo para revisá-lo, não para se culpar. Separe três coisas: a direção que importa para você, o objetivo específico e a forma de alcançá-lo. O sentido pode continuar, mesmo que o prazo ou o volume de trabalho mudem."),
                H("Escolha um nível possível"),
                P("Você pode definir três versões: um mínimo para dias difíceis, o passo habitual e algo a mais se tiver disposição. Para estudar para uma prova, por exemplo: abrir o material e ler uma página, revisar um tema ou estudar toda a seção. Escolha um mínimo que ainda ajude a avançar, sem virar castigo."),
                H("Revise prazos e combinados"),
                P("Se outras pessoas dependem do objetivo, avise cedo sobre o atraso e sugira um novo prazo realista. Observe obstáculos que se repetem: próximo passo pouco claro, falta de tempo, cansaço ou recursos ausentes. Ajustar o plano ajuda a lidar com as condições; às vezes também é razoável mudar o objetivo ou pedir ajuda.")
            ]),
        new(
            ArticleIds.CelebrateCompletion,
            "Perceba um passo concluído antes de seguir",
            "Uma pausa breve torna o esforço visível",
            "TipsAndUpdates",
            2,
            [
                P("Depois de concluir algo, a atenção costuma pular direto para o que ainda falta. O dia pode parecer uma sequência interminável de tarefas pendentes. Faça uma pausa breve e nomeie um fato sem exagerar: “Enviei o e-mail”, “Pedi ajuda” ou “Descansei quando estava cansado”. Isso não é um ritual obrigatório de gratidão nem uma tentativa de fingir que tudo está bem."),
                H("Observe o que ajudou"),
                P("Se for útil, acrescente uma observação: que passo funcionou, o que exigiu esforço ou que apoio fez diferença. Assim, reconhecer o que fez vira informação para a próxima vez, não uma avaliação do seu valor. Não compare seu ritmo com o de outras pessoas nem diminua o que fez porque ainda há mais tarefas."),
                H("Escolha a próxima transição"),
                P("Depois da pausa, decida o que cabe agora: continuar, mudar de tarefa, pedir apoio ou parar por hoje. Concluir nem sempre significa fazer tudo com perfeição; às vezes basta parar em um ponto combinado e seguro. Em um dia difícil, você pode reconhecer o esforço sem precisar sentir alegria.")
            ]),

        new(
            ArticleIds.NameEmotion,
            "Dê um nome mais preciso ao sentimento",
            "Isso pode mostrar que tipo de apoio está faltando",
            "TipsAndUpdates",
            2,
            [
                P("“Não estou bem” comunica que algo está difícil, mas nem sempre indica o que pode ajudar. Se puder, acrescente um detalhe: preocupação, solidão, irritação, vergonha, mágoa ou cansaço. Não é preciso encontrar a palavra perfeita nem explicar o sentimento a alguém."),
                H("Separe o sentimento da situação"),
                P("Pergunte a si mesmo: o que aconteceu, o que estou sentindo e o que importa para mim agora? A raiva pode vir junto com o cansaço; a ansiedade, com a falta de informação. Anote o que percebe sem transformar isso em julgamento sobre si ou sobre as intenções de outra pessoa. Se não encontrar uma palavra, comece pelo que nota no corpo ou ao redor."),
                H("Escolha uma resposta pequena"),
                P("Pense se precisa de uma pausa, de clareza, de contato com alguém de confiança ou de um lugar mais seguro. Nomear um sentimento não obriga você a agir sob sua influência. Às vezes basta percebê-lo e adiar uma decisão. Se o sofrimento parecer insuportável ou você não conseguir se manter seguro, procure ajuda urgente.")
            ]),
        new(
            ArticleIds.MixedFeelings,
            "É possível sentir duas coisas diferentes ao mesmo tempo",
            "Reações contraditórias podem coexistir",
            "TipsAndUpdates",
            2,
            [
                P("Mudanças, relações próximas e decisões raramente trazem uma única reação. Você pode se animar com uma oportunidade e sentir tristeza pelo que ficou para trás; querer proximidade e também precisar de tempo sozinho. Sentimentos mistos não provam que você é incoerente ou escolheu errado."),
                H("Dê espaço aos dois lados"),
                P("Tente completar duas frases: “Fico contente porque…” e “Fico triste ou preocupado porque…”. Um lado não precisa anular o outro, e você não precisa decidir qual é o sentimento “verdadeiro”. Se os pensamentos estiverem confusos, escreva-os separadamente ou converse com alguém que não apresse uma conclusão."),
                H("O que dá para esclarecer enquanto os sentimentos se misturam"),
                P("Imagine que recebeu uma proposta de emprego. Você tem vontade de experimentar algo novo e sente tristeza por deixar a equipe. Anote o que está por trás de cada sentimento. A empolgação pode vir da chance de aprender, e a tristeza da saudade antecipada das pessoas que vê todo dia. Você pode manter as duas anotações enquanto reúne informações para decidir."),
                P("Escolha uma pergunta cuja resposta realmente importe. Por exemplo, pergunte à futura chefia como seria a primeira semana e quem ajudaria na adaptação. Se já decidiu, pense nos vínculos que quer preservar. Você pode marcar um almoço com antigos colegas ou tirar um tempo para se despedir. A alegria com o que vem e a tristeza pelo que fica podem continuar depois da escolha."),
                H("Decida considerando valores e circunstâncias"),
                P("Sentimentos oferecem informações, e a decisão também pode considerar segurança, fatos, compromissos e o que importa para você. Escolha um próximo passo que não exija negar nenhum dos lados. Talvez ajude esperar, reunir informações ou conversar com alguém de confiança.")
            ]),
        new(
            ArticleIds.AngerPause,
            "Faça uma pausa antes de responder com raiva",
            "Reduza o risco primeiro e depois escolha as palavras",
            "TipsAndUpdates",
            2,
            [
                P("Perceba os primeiros sinais, como calor, mandíbula contraída, ombros tensos ou vontade de enviar uma mensagem imediatamente. Eles são um aviso para desacelerar, não um diagnóstico. Se for seguro, interrompa a conversa e combine um horário: “Quero conversar sobre isso, mas agora posso responder de forma ríspida. Preciso de 20 minutos. Volto às 19h30; se não conseguir, aviso por mensagem”. Escolha um prazo que realmente consiga cumprir."),
                H("Faça uma pausa, não um castigo"),
                P("Vá para um lugar mais tranquilo e escolha uma ação simples e neutra: beba água, caminhe em um local seguro ou nomeie algumas coisas ao seu redor. Você não precisa se obrigar a deixar de sentir raiva; a ideia é recuperar alguma liberdade para escolher o que dizer e fazer. Não envie ameaças ou mensagens agressivas depois, não use álcool para se acalmar e não dirija se estiver muito agitado."),
                H("Retome um assunto de cada vez"),
                P("Quando a tensão diminuir, descreva um episódio específico sem rotular ninguém: “Quando … aconteceu, eu me senti … Para mim é importante … Podemos …?”. Faça um pedido e tente ouvir a resposta da outra pessoa. Se a conversa voltar a esquentar, combinem o próximo passo ou façam outra pausa. Só retomem se for seguro."),
                H("A segurança vem antes da reconciliação"),
                P("Se houver ameaças, violência, perseguição ou medo de machucar a si mesmo ou outra pessoa, pare de tentar resolver a discussão. Se puder fazer isso sem se colocar em risco, vá para um local com outras pessoas por perto e procure alguém de confiança. Se houver perigo imediato, acione os serviços de emergência da sua região. Não fiquem a sós se isso não for seguro. Se episódios de raiva levam repetidamente a insultos, ameaças ou atitudes destrutivas, conversar com um profissional pode ajudar; observar as situações e os primeiros sinais permite levar exemplos concretos.")
            ]),
        new(
            ArticleIds.ShameKindness,
            "Responda à vergonha sem se humilhar",
            "Você pode reparar um erro sem se punir",
            "TipsAndUpdates",
            2,
            [
                H("Separe o sentimento dos fatos"),
                P("A vergonha pode transformar uma atitude específica em um julgamento sobre toda a pessoa: “Cometi um erro” vira “Sou uma pessoa ruim”. Descreva a situação sem rótulos: o que você disse ou fez, o que aconteceu depois e quem foi afetado? Isso não elimina a responsabilidade; ajuda a identificar o que pode ser tratado."),
                H("Reconheça o impacto sem presumir"),
                P("Se suas palavras ou atitudes afetaram alguém, reconheça isso de forma direta e breve. Você pode dizer: “Eu interrompi você e entendo que isso pode ter parecido desrespeitoso.” Não é preciso começar explicando suas intenções nem pedir perdão. Pergunte se a pessoa aceita conversar sobre o que ajudaria a reparar a situação e respeite a resposta."),
                H("Escolha uma reparação possível"),
                P("Pode ser adequado pedir desculpas, corrigir um erro ou mudar um comportamento específico. Algumas consequências não podem ser desfeitas rapidamente; nesse caso, mudanças consistentes ao longo do tempo podem importar mais. Escolha um passo realista e não prometa o que não pode garantir. Punir-se não recupera a confiança nem repara o dano."),
                H("Preserve o respeito por si"),
                P("Tente falar consigo como falaria com alguém responsável que ainda merece respeito: “Lamento o que fiz. Posso reconhecer isso e decidir o que fazer agora.” Tratar-se com gentileza não é justificar o comportamento. Pode ajudar a manter o foco na responsabilidade e na ação, em vez de repetir insultos contra si."),
            ]),
        new(
            ArticleIds.GuiltRepair,
            "Culpa: reparar algo ou deixar passar",
            "Separe responsabilidade de autocobrança sem fim",
            "TipsAndUpdates",
            2,
            [
                P("A culpa pode indicar que você ultrapassou um limite importante ou causou dano. Mas sentir culpa não prova que tudo seja sua responsabilidade. Examine uma atitude específica em vez de condenar a pessoa inteira que você é."),
                H("Se você causou dano"),
                P("Nomeie o que aconteceu e o que pode ser reparado de forma realista. Se for adequado, peça desculpas de modo específico e sem justificativas, e pergunte o que a pessoa afetada deseja. Um pedido de desculpas não obriga a outra pessoa a perdoar nem a manter contato. Faça uma reparação razoável e mude o que estiver ao seu alcance."),
                H("Se não é sua responsabilidade ou você já reparou"),
                P("Veja se está assumindo os sentimentos, circunstâncias ou decisões de outra pessoa. Depois de uma reparação razoável, punir-se sem parar não ajuda quem foi ferido. Você pode reconhecer o arrependimento, aprender e escolher a próxima atitude. Uma situação complexa ou dolorosa pode ser conversada com um profissional.")
            ]),
        new(
            ArticleIds.EnvyInformation,
            "A inveja pode indicar o que você deseja",
            "Transforme comparação em uma direção própria",
            "TipsAndUpdates",
            2,
            [
                P("A inveja pode ser desconfortável e levar à autocrítica. Esse sentimento não determina se você é uma pessoa boa. Às vezes, aponta para um desejo que recebeu pouca atenção: mais liberdade, reconhecimento, proximidade ou tempo para algo importante."),
                H("Nomeie a necessidade por trás da comparação"),
                P("Pergunte o que exatamente inveja e que parte gostaria de ter na própria vida. Separe o valor desejado do caminho que outra pessoa escolheu. A autonomia pode ser importante para você mesmo que a trajetória dela não combine com a sua."),
                H("Dê um passo possível sem copiar"),
                P("Pense em uma ação para esta semana: pedir mais responsabilidade, escrever a alguém próximo ou reservar tempo para desenvolver uma habilidade. Talvez você perceba que o desejo vem mais da comparação do que dos seus valores; então pode deixá-lo de lado. A ideia não é se tornar outra pessoa, mas ouvir melhor sua própria direção.")
            ]),
        new(
            ArticleIds.AllowSadness,
            "A tristeza não precisa sumir agora",
            "Dê espaço ao sentimento e escolha apoio",
            "TipsAndUpdates",
            2,
            [
                P("Uma perda, separação, decepção ou cansaço podem vir acompanhados de tristeza. Você não precisa explicá-la imediatamente nem se obrigar a ficar bem. Pode reconhecer «está difícil agora», mesmo sem saber ainda o que fazer."),
                H("Escolha um apoio gentil"),
                P("Pergunte o que está disponível: ficar um pouco só, escrever a alguém próximo, comer, descansar ou fazer uma tarefa necessária. Não é preciso resolver tudo de uma vez. Ao pedir apoio, seja direto: «Não preciso de uma solução; pode ficar comigo?» ou «Pode me ajudar com uma tarefa específica?»."),
                H("Quando os encontros de sempre acabam"),
                P("Depois que uma amizade muda de cidade, você nota que sente mais tristeza à noite. Era nesse horário que vocês costumavam se ver. Você pode reconhecer: «Sinto falta dos nossos encontros». Se quiser conversar, sugira uma ligação curta num dia que funcione para os dois. Se estiver sem energia para falar hoje, escolha algo que ajude na próxima hora. Pode esquentar a comida ou pedir a alguém que mande uma mensagem de voz."),
                P("É possível continuar triste depois disso. Você não precisa estabelecer um prazo para sentir alívio. Veja se hoje quer apenas uma conversa ou se gostaria de combinar um contato mais frequente."),
                H("Cuide de si sem exigir uma mudança no humor"),
                P("As necessidades básicas continuam importantes mesmo se a tristeza não mudar após um passo. Se ela continuar atrapalhando a vida ou ficar mais pesada, procure apoio profissional. Pedir ajuda não significa que você falhou; pode ser o próximo apoio possível.")
            ]),
        new(
            ArticleIds.Numbness,
            "Quando é difícil sentir alguma coisa",
            "Não se force a se abrir de uma vez",
            "TipsAndUpdates",
            2,
            [
                P("O entorpecimento ou a sensação de vazio podem causar estranhamento. Sozinhos, não explicam a causa. Você não precisa se obrigar a chorar, revisitar lembranças ou explicar tudo imediatamente. Comece por uma referência neutra e pelo que pode ajudar nos próximos minutos."),
                H("Confira necessidades simples"),
                P("Perceba onde está, que horas são e do que seu corpo pode precisar: água, comida, calor, descanso ou um lugar mais tranquilo. Escolha apenas o que estiver disponível. Você pode escrever a alguém próximo: «Não consigo encontrar as palavras agora; pode ficar em contato comigo um pouco?»."),
                H("Escolha uma referência neutra"),
                P("Se ajudar, nomeie alguns detalhes comuns ao seu redor: a cor de um objeto, um som familiar ou o que consegue ver do lugar onde está. Você pode manter os olhos abertos e deixar de lado qualquer detalhe que cause desconforto. Não precisa fazer o entorpecimento desaparecer; a ideia é apenas tornar os próximos minutos um pouco mais manejáveis."),
                H("Busque apoio se isso persistir"),
                P("Se o entorpecimento assusta, continua ou dificulta o autocuidado e as tarefas diárias, converse com um profissional. Não atribua automaticamente sintomas novos, intensos ou dolorosos ao estado emocional; procure avaliação médica quando necessário.")
            ]),
        new(
            ArticleIds.EmotionWave,
            "Um sentimento pode mudar, mesmo que não de imediato",
            "Observe sem cronômetro",
            "TipsAndUpdates",
            2,
            [
                P("Um sentimento intenso pode parecer permanente, sobretudo enquanto você está no meio dele. Ele pode mudar aos poucos, em ondas ou ainda não mudar. Você não precisa esperar que desapareça para cuidar de si ou escolher o próximo passo seguro."),
                H("Perceba sem exigir uma nota menor"),
                P("Se ajudar, dê um nome ao sentimento e avalie a intensidade de zero a dez. Isso não é uma prova; a nota não precisa cair. Você também pode notar onde está, o que aconteceu antes e o que oferece algum apoio agora."),
                H("Se o sentimento ficar mais intenso"),
                P("Primeiro, verifique se há perigo imediato ou necessidade de atendimento médico urgente; se houver, concentre-se em conseguir ajuda. Caso contrário, pergunte-se o que poderia ajudar nos próximos minutos e escolha uma pequena ação ou alguém para contactar. Ignore a nota se ela aumentar a pressão. Se uma decisão puder esperar com segurança, você pode retomá-la quando tiver mais espaço para pensar."),
                H("Escolha algo para os próximos minutos"),
                P("Experimente um apoio simples: sentar, beber água, afastar-se do barulho ou falar com alguém de confiança. Mais tarde, você pode conferir de novo e comparar apenas com a própria experiência anterior. Se não mudou, isso não é fracasso; tente outro apoio ou procure ajuda se estiver difícil lidar.")
            ]),
        new(
            ArticleIds.BodyNoticingChoice,
            "Perceba o corpo em um ritmo confortável",
            "Um apoio externo também é válido",
            "TipsAndUpdates",
            2,
            [
                P("Prestar atenção à respiração e ao corpo ajuda algumas pessoas e aumenta o desconforto de outras. Você pode parar a observação corporal a qualquer momento. O objetivo não é encontrar a sensação certa, mas escolher uma forma segura e adequada de se orientar agora."),
                H("Faça uma checagem breve"),
                P("Se for confortável, perceba um detalhe neutro: os pés no chão, as costas apoiadas ou a temperatura do ar. Não é preciso mudar a respiração nem tentar relaxar. Fique com a observação apenas enquanto ela for adequada."),
                H("Mude o foco se o desconforto aumentar"),
                P("Se focar no corpo aumentar a ansiedade, abra os olhos e nomeie alguns objetos, suas cores ou formas. Você não precisa voltar às sensações corporais. Não atribua automaticamente sintomas novos, intensos ou dolorosos à ansiedade; converse com um profissional de saúde. Um apoio externo não precisa ser visual: você pode nomear um som familiar, ver as horas no telemóvel ou notar um objeto ao alcance. Escolha apenas o que for acessível e confortável; se nenhuma opção ajudar, pode parar sem substituir o exercício.")
            ]),
        new(
            ArticleIds.PauseBeforeReact,
            "Faça uma pausa entre impulso e resposta",
            "Primeiro veja se é seguro esperar",
            "TipsAndUpdates",
            2,
            [
                P("Uma emoção intensa pode levar você a enviar uma mensagem, aceitar ou recusar imediatamente. Uma pausa curta ajuda a conferir se a resposta combina com seu objetivo. Mas esperar nem sempre ajuda: se o atraso criar risco ou afetar algo importante, responda agora de forma breve e clara."),
                H("Salve um rascunho"),
                P("Defina o que deseja fazer: comunicar um fato, perguntar, estabelecer um limite ou combinar um horário. Se for seguro esperar, escreva um rascunho e deixe-o por alguns minutos. Depois retire acusações e frases que não ajudam no objetivo. Soltar o ar devagar pode criar uma pausa, mas não precisa mudar o sentimento."),
                H("Escolha uma resposta adequada ao contexto"),
                P("Releia a mensagem e confira se o pedido ou a informação está claro. Você pode responder brevemente, pedir tempo ou retomar a conversa depois. Se houver uma questão de segurança, prazo ou ajuda urgente, não use a pausa para evitar o assunto: comunique o necessário ou procure apoio."),
                P("Por exemplo: «Li a sua mensagem. Preciso de algum tempo para pensar e respondo até amanhã à tarde». Ou: «Não posso concordar com isso, mas posso conversar sobre outra opção». Só indique um prazo se acreditar que conseguirá cumpri-lo; uma resposta breve e honesta basta.")
            ]),
        new(
            ArticleIds.EmotionalBoundary,
            "Os sentimentos dos outros não são seus para consertar",
            "Você pode se importar e manter limites",
            "TipsAndUpdates",
            2,
            [
                P("Quando alguém próximo sofre, é fácil sentir que você precisa encontrar uma solução ou eliminar todo o desconforto. Apoiar não significa assumir a responsabilidade pelos sentimentos e escolhas de outra pessoa. Seu cuidado pode ser acolhedor e ter limites ao mesmo tempo."),
                H("Pergunte que tipo de ajuda seria útil"),
                P("Pergunte: «Você quer que eu escute, ajude com algo específico ou pense com você nas opções?». Ofereça apenas o que pode fazer de verdade, como conversar por dez minutos ou ajudar em uma tarefa. Não prometa estar sempre disponível se não puder cumprir."),
                H("Explique seu limite com clareza"),
                P("Você pode dizer: «Eu me importo e posso conversar agora, mas não consigo resolver isso por você». Se não puder ajudar, indique outro recurso apenas se for adequado. Diante de perigo imediato, não dependa só do apoio pessoal: envolva alguém de confiança, um profissional ou o serviço de emergência.")
            ]),
        new(
            ArticleIds.SupportWithoutFixing,
            "Esteja presente sem resolver tudo",
            "Pergunte que apoio seria útil",
            "TipsAndUpdates",
            2,
            [
                P("Um amigo manda a mensagem: «Hoje tudo caiu em cima de mim». Talvez dê vontade de sugerir uma solução na hora. Comece mostrando que pode fazer companhia: «Parece que o dia foi pesado. Quer contar o que houve ou prefere só ficar em contato um pouco?». Se a pessoa quiser conversar, pergunte que tipo de apoio ajudaria agora."),
                H("Escute e confirme se entendeu"),
                P("Deixe a pessoa terminar. Você pode dizer: «Pelo que entendi, o mais difícil foi passar por isso sem companhia. Entendi direito?». Se ela corrigir algo, acolha a explicação. Se preferir não contar, respeite a escolha. Vocês podem ficar juntos, dar uma volta ou combinar de conversar depois."),
                H("Ofereça ajuda que você consiga dar"),
                P("Por exemplo: «Tenho quinze minutos para falar agora. Se quiser, posso levar algumas compras à noite». Espere uma resposta antes de agir em nome da pessoa. Se estiver com pouca energia, diga quando poderá retomar a conversa ou pergunte se há mais alguém a quem ela se sinta confortável em pedir ajuda. Prometa só o que pode cumprir."),
                H("Procure ajuda em caso de perigo imediato"),
                P("Se a pessoa ou alguém por perto estiver em perigo imediato, acione sem demora o serviço de emergência local. Se for seguro, você também pode chamar um adulto de confiança ou alguém que possa ajudar no local. Evite prometer manter uma ameaça imediata em segredo.")
            ]),
        new(
            ArticleIds.AfterCrying,
            "Depois de chorar, dê tempo a si mesmo",
            "Comece pelas necessidades simples, não por uma explicação",
            "TipsAndUpdates",
            2,
            [
                P("Depois de chorar muito, você pode sentir cansaço, tremor, vazio ou alívio; cada pessoa reage de um jeito. Não precisa explicar o choro nem se obrigar a se acalmar. Confira o que é mais imediato: você está em um lugar seguro? Precisa de água, de se aquecer, de uma posição confortável ou da presença de alguém? Escolha apenas o que fizer sentido para você."),
                H("Deixe o próximo passo bem pequeno"),
                P("Você pode lavar o rosto, beber água, se cobrir ou simplesmente sentar. Se essas ações não ajudarem ou forem desconfortáveis, não precisa fazê-las “do jeito certo”. Adie decisões importantes até ter mais disposição. Se quiser, escreva para alguém de confiança: “Está difícil agora. Você pode ficar disponível por um tempo?”"),
                H("Retome as atividades aos poucos"),
                P("Quando estiver pronto, escolha uma tarefa pequena ou descanse. Chorar não significa fraqueza nem que você voltou ao começo. Se isso atrapalha sua rotina com frequência, seu estado piora ou você não consegue se manter seguro, procure apoio profissional; diante de perigo imediato, busque ajuda urgente.")
            ]),

        new(
            ArticleIds.SpecificRequest,
            "Faça um pedido específico",
            "Contexto breve, uma ação e um momento adequado",
            "TipsAndUpdates",
            2,
            [
                P("Indiretas e explicações longas podem esconder o que você está pedindo. Experimente uma estrutura simples: contexto breve, ação concreta e momento. Por exemplo: “Quero conversar sobre a agenda. Você tem dez minutos hoje depois do jantar?” Isso não garante um sim, mas deixa claro o que a outra pessoa pode responder."),
                H("Deixe espaço para escolha"),
                P("Pergunte se agora é um bom momento e esteja aberto a um não ou a outra sugestão. Se não for urgente, ofereça duas opções. Não use ameaça ou culpa para conseguir concordância. Ao estabelecer um limite, diga também o que você fará."),
                H("Confira o que a resposta significa"),
                P("Se a resposta afirmativa for vaga, combine o horário ou o próximo passo. Se ainda não houver resposta, combinem quando retomar o assunto ou decida o que pode fazer por conta própria. Em uma situação insegura, uma conversa comum pode não bastar: escolha uma forma mais segura de conseguir apoio.")
            ]),
        new(
            ArticleIds.ListenReflect,
            "Entenda primeiro, responda depois",
            "Confira o sentido antes de oferecer um conselho",
            "TipsAndUpdates",
            2,
            [
                P("Em uma conversa tensa, é fácil preparar a resposta enquanto a outra pessoa ainda fala. Repetir brevemente o que você ouviu ajuda a conferir se entendeu e permite que a pessoa corrija. Não é uma técnica para vencer a discussão, mas uma forma de evitar responder a algo que não foi dito."),
                H("Resuma uma ideia principal"),
                P("Escolha uma ideia: “Se entendi bem, você ficou chateado porque os planos mudaram sem aviso?” Então pare e deixe a pessoa esclarecer. Não acrescente imediatamente uma defesa, um diagnóstico ou uma solução. Se estiver em dúvida, pergunte o que deixou passar."),
                H("Dê espaço para a pessoa corrigir o que você entendeu"),
                P("Uma pessoa da equipe diz: «Está difícil lidar com essa escala». Você pergunta: «Entendi certo que começar cedo está complicado?». Ela responde: «O horário de entrada está bom. Avisam dos turnos tarde demais». Você pode dizer: «Entendi. Você precisa saber antes em quais dias vai trabalhar». Agora fica mais claro o que discutir: a antecedência do aviso."),
                P("Se você monta a escala, pergunte de quantos dias de antecedência a pessoa precisa antes de prometer mudanças. Se a escala for feita por outra pessoa, ofereça ajuda para formular o pedido."),
                H("Pergunte do que a pessoa precisa agora"),
                P("Você pode perguntar: “Você quer que eu apenas escute ou pensamos juntos no que fazer?” Mostrar que ouviu não significa concordar com todas as avaliações nem abandonar seus limites. Se a conversa ficar insegura ou intensa demais, faça uma pausa e retome apenas em condições adequadas.")
            ]),
        new(
            ArticleIds.BoundarySentence,
            "Um limite fala do que você fará",
            "Diga o que funciona para você e como vai agir",
            "TipsAndUpdates",
            2,
            [
                P("Um limite não serve para obrigar outra pessoa a agir de certo modo. Ele deixa claro o que é aceitável para você e o que fará se a situação continuar. Escolha um episódio específico em vez de explicar toda a relação. Se uma conversa direta puder levar a ameaças ou violência, não ensaie sozinho: pense primeiro na segurança e em quem pode apoiar você."),
                H("Seja breve e fale em primeira pessoa"),
                P("Use uma estrutura simples: “Quando acontece X, Y fica difícil para mim. Peço Z; se continuar, farei W.” Por exemplo: “Posso conversar sem insultos. Se continuarem, vou encerrar a ligação.” Prometa apenas uma ação que dependa de você e que possa cumprir. Não precisa provar que seu limite é válido nem convencer a outra pessoa a concordar."),
                H("Repita uma vez e aja"),
                P("Se tentarem transformar o limite em uma discussão sobre você ter ou não esse direito, repita-o com calma, sem novas justificativas. Depois faça o que disse, se for seguro. A outra pessoa pode não gostar do limite, e ele ainda pode ser importante. Se as circunstâncias mudarem, você pode ajustá-lo ou pedir apoio para mantê-lo.")
            ]),
        new(
            ArticleIds.NoWithoutEssay,
            "Você pode dizer não sem se justificar longamente",
            "Seja claro sem provar que seus motivos são suficientes",
            "TipsAndUpdates",
            2,
            [
                P("Dizer não pode decepcionar alguém ou gerar perguntas, e talvez você tema prejudicar a relação. Se recusar for seguro, uma frase clara basta. Você pode se importar com a outra pessoa e ainda assim negar o pedido. Decida o que realmente consegue oferecer; não prometa, sob pressão, algo que não pode ou não quer fazer."),
                H("Escolha palavras que combinem com você"),
                P("Você pode dizer: “Obrigado por pensar em mim, mas desta vez não posso”, “Agora não tenho disponibilidade para isso” ou “Esse horário não funciona para mim”. Se quiser, ofereça outra opção, mas isso não é obrigatório. Também não precisa contar todos os motivos pessoais. Ser gentil não exige ser vago."),
                H("Lide com a insistência"),
                P("Você não precisa inventar uma nova justificativa a cada insistência. Pode repetir com calma: “Entendo que você esperava outra resposta, mas a minha continua sendo não”. Se precisar, encerre a conversa ou responda mais tarde. Se a recusa puder levar a ameaças, controle ou dano, não tente manter esse limite sozinho: escolha uma forma mais segura de se comunicar, envolva alguém de confiança e afaste-se, se puder. Se houver perigo imediato, acione os serviços de emergência da sua região.")
            ]),
        new(
            ArticleIds.DifficultTalkOpening,
            "Defina um objetivo pequeno para uma conversa difícil",
            "Comece com um episódio concreto e um pedido",
            "TipsAndUpdates",
            2,
            [
                P("Um assunto difícil pode virar rapidamente um julgamento sobre toda a relação. Antes de conversar, anote um objetivo: o que você quer esclarecer, resolver ou apenas comunicar? Depois escolha um episódio específico e um pedido. Se estiver com raiva, exausto ou com medo, você pode esperar; a conversa não precisa acontecer imediatamente."),
                H("Descreva o fato e o impacto"),
                P("Escolha um momento em que ambos estejam mais calmos e tenham tempo. Diga o que observou, como isso afetou você e que mudança gostaria de tentar. Por exemplo: “Quando os planos mudam em cima da hora, fica difícil organizar as caronas. Podemos avisar com antecedência?” Evite presumir intenções com frases como “Você sempre” ou “Você não se importa”."),
                H("Deixe espaço para a resposta"),
                P("Ouça como a outra pessoa entendeu, esclareça um mal-entendido ou combine um próximo passo viável. Se a tensão aumentar, combinem uma pausa e quando retomar. Se falar diretamente puder levar a violência ou retaliação, não trate técnicas de conversa como proteção: procure alguém de confiança ou um serviço profissional.")
            ]),
        new(
            ArticleIds.RepairAfterConflict,
            "Retome a conversa depois de uma discussão",
            "Verifique se a outra pessoa está disponível e escolha um ponto",
            "TipsAndUpdates",
            2,
            [
                P("Depois de uma discussão, você pode querer explicar tudo imediatamente ou nunca mais tocar no assunto. Antes de tentar esclarecer, pergunte se a outra pessoa está disposta a conversar e confira também se você está pronto. A primeira conversa pode ter um objetivo modesto: entender um episódio, não resolver toda a relação."),
                H("Fique em um momento específico"),
                P("Descreva o que aconteceu sem rótulos nem suposições sobre intenções. Nomeie sua parte, se houver, e pergunte como a outra pessoa viu a situação. Ouvir a versão dela não significa concordar automaticamente. Se as lembranças divergirem, esclareça um fato ou o sentido de uma frase, em vez de discutir tudo de uma vez."),
                H("Comece por um episódio e um acordo pequeno"),
                P("Durante uma caminhada, uma das pessoas viu mensagens de trabalho várias vezes e vocês acabaram discutindo. Quando se sentir pronto para retomar o assunto, pergunte: «Podemos conversar dez minutos hoje à noite sobre o que aconteceu na caminhada?». Se a outra pessoa ainda não estiver pronta, dê tempo. Você pode perguntar se ela prefere sugerir um horário."),
                P("Na conversa, diga o que fez: «Respondi a várias mensagens de trabalho enquanto você me contava como foi o dia. Como foi isso para você?». Escute e esclareça algum detalhe importante. Se funcionar para os dois, combinem avisar antes quando alguém precisa estar disponível e escolher um horário para caminhar sem mensagens de trabalho. Se ainda não houver acordo, vocês podem encerrar com o que já entenderam um sobre o outro."),
                H("Encerre com cuidado"),
                P("Diga o que ficou mais claro e qual pode ser o próximo passo: um pequeno acordo, outra conversa ou tempo para pensar. Se a tensão aumentar, combine uma pausa. Se houver ameaças, intimidação ou medo, não busque reconciliação a qualquer custo: encerre a conversa, vá para um lugar seguro e procure apoio.")
            ]),
        new(
            ArticleIds.ApologyResponsibility,
            "Peça desculpas com responsabilidade e limites",
            "Nomeie a ação concreta sem justificar o impacto",
            "TipsAndUpdates",
            2,
            [
                P("Numa reunião, você interrompeu alguém da equipe e a conversa mudou de assunto. Dá para dizer o que fez e o que aconteceu em seguida: «Eu interrompi você, e a gente não ouviu sua proposta até o fim. Sinto muito». Se não sabe qual foi o impacto, deixe a pessoa contar quando ela quiser."),
                H("Repare o que ainda estiver ao seu alcance"),
                P("Ofereça um passo que dependa de você: «Se você quiser retomar a proposta na próxima reunião, vou pedir um tempo na pauta». Se alguém interpretou a interrupção como falta de objeções, ofereça-se para esclarecer isso com quem estava na reunião, com a autorização da pessoa. Pergunte o que funciona para ela."),
                H("Deixe a pessoa escolher quando responder"),
                P("Se ela quiser dizer como foi afetada, escute até o fim. Se pedir uma pausa, respeite. Você pode dizer: «Entendi. Vou dar um tempo». As explicações e o pedido de perdão podem esperar. Cumpra o que se propôs a mudar. Na próxima reunião, por exemplo, deixe quem está falando concluir."),
                H("Respeite os limites dos dois lados"),
                P("Se a pessoa pediu que você não entre em contato, respeite isso, inclusive por meio de conhecidos em comum. Dá para reconhecer seu erro e encerrar a conversa diante de ameaças ou ofensas. Retome a reparação quando for seguro e o gesto respeitar a distância pedida.")
            ]),
        new(
            ArticleIds.FeedbackAsInformation,
            "Separe comentários sobre o trabalho do seu valor",
            "Procure informações concretas, não um veredito sobre você",
            "TipsAndUpdates",
            2,
            [
                P("Um comentário sobre um resultado pode parecer uma avaliação de quem você é por inteiro, sobretudo quando é inesperado ou dito com dureza. Faça uma pausa e separe três coisas: as palavras exatas, um fato verificável e a conclusão que você tirou sobre si. “Falta um exemplo no relatório” descreve o trabalho; “não faço nada direito” é uma generalização."),
                H("Esclareça o comentário"),
                P("Se ele for vago, peça um exemplo e pergunte que mudança seria observável. Escolha um ponto realista para testar no próximo trabalho. Nem todo modo de falar ajuda: insultos e humilhações não se tornam construtivos só por serem chamados de feedback."),
                H("Transforme um comentário vago numa alteração que dá para conferir"),
                P("Imagine que alguém diga: «O relatório parece inacabado». Você pode perguntar: «Qual parte? O que precisa aparecer na versão final?». Se o período não estiver indicado na tabela, acrescente essa informação e confira se quem lê consegue identificar o mês dos dados. Às vezes, uma pergunta basta para esclarecer a tarefa."),
                P("Se duas pessoas pedirem mudanças opostas, confirme com quem aprova o trabalho qual critério é prioritário. Se vier outra crítica pessoal no lugar de um exemplo, você pode encerrar a conversa e pedir observações sobre o trabalho por escrito. Você pode avaliar tanto a utilidade do comentário quanto a forma como falaram com você."),
                H("Decida o próximo passo"),
                P("Você não precisa responder imediatamente. Pode anotar a parte útil, pensar mais tarde ou conversar com alguém que conheça o contexto. Se o comentário contrariar fatos ou acordos, esclareça com calma. Um trabalho e uma avaliação não definem todas as suas capacidades.")
            ]),
        new(
            ArticleIds.ReceiveNo,
            "Quando alguém diz não",
            "Recusar um pedido nem sempre é rejeitar você",
            "TipsAndUpdates",
            2,
            [
                H("Entenda a que a resposta se refere"),
                P("Um “não” pode se referir a um pedido específico, ao horário ou a uma opção. Não conclua depressa algo sobre a relação ou sobre seu valor se a pessoa não disse isso. Se for adequado, pergunte com calma: “Você quer dizer que agora não é possível?”"),
                H("Respeite o limite"),
                P("Se a recusa estiver clara, não transforme o pedido de esclarecimento em pressão. A outra pessoa pode recusar ou não explicar o motivo. Você pode se decepcionar, fazer uma pausa e decidir o próximo passo. Aceitar a resposta não significa considerá-la justa em todos os aspectos; significa não tentar obter concordância por pressão."),
                H("Encontre outra possibilidade"),
                P("Se a necessidade continua, separe-a desta fonte específica de ajuda. Se a pessoa parecer aberta, você pode perguntar uma vez sobre outro horário ou alternativa. Caso contrário, pense em quem mais poderia ajudar, que parte você consegue fazer ou se a tarefa pode esperar."),
                H("Dê espaço à decepção"),
                P("Nomeie o sentimento de forma simples: “Fiquei decepcionado; eu contava com essa ajuda.” Você não precisa se convencer de que isso não importa nem ficar calmo imediatamente. Quando a primeira reação diminuir, reveja as opções e escolha um próximo passo. A recusa de um pedido não define seu valor."),
            ]),
        new(
            ArticleIds.CheckAssumption,
            "Confira uma suposição com uma pergunta",
            "Esclareça o sentido antes de criar uma história",
            "TipsAndUpdates",
            2,
            [
                P("Uma mensagem ambígua deixa espaço para suposições: uma resposta curta pode parecer fria, e uma pausa, intencional. Mas um único sinal raramente mostra todo o contexto. Antes de concluir, separe o que observou do que interpretou."),
                H("Faça uma pergunta neutra"),
                P("Se a resposta importa, pergunte: «Entendi corretamente que…?» ou «Você quis dizer…?». Evite acusações e várias mensagens seguidas. Se não for urgente, dê tempo para a pessoa responder; escolha quando conferir de novo em vez de atualizar a conversa sem parar."),
                H("Veja se precisa mesmo esclarecer"),
                P("Se a resposta não mudaria sua atitude, você pode deixar a dúvida em aberto. Se mudaria, espere ou diga o que precisa saber e até quando. Se a conversa não for segura, escolha outro meio ou procure apoio. O objetivo é obter clareza útil, não certeza absoluta."),
                H("Quando você não sabe se o encontro está de pé"),
                P("Você sugere se encontrar no sábado e recebe «Vamos ver». Se precisa organizar o dia, pergunte sobre o combinado: «A gente deixa sábado como opção ou cada um faz seus planos por enquanto?». Assim a pessoa pode esclarecer a resposta sem ter de explicar o humor ou por que escreveu uma mensagem tão curta."),
                P("Se quiser conversar sobre como a troca soou para você, trate disso em outro momento, quando houver tempo. Você pode dizer: «Fiquei sem saber como entender a resposta curta. O que você quis dizer?». Se a conversa sempre volta às mesmas suposições, combinem como vão confirmar os planos da próxima vez.")
            ]),
        new(
            ArticleIds.AskSupport,
            "Peça apoio dizendo o que ajudaria",
            "Um pedido concreto pode facilitar o começo",
            "TipsAndUpdates",
            2,
            [
                P("Pedir ajuda pode ser difícil quando você já está passando por um momento ruim. Talvez tema uma recusa, julgamento ou parecer um peso. Comece identificando o que ajudaria agora: ser ouvido, pensar nas opções junto com alguém, receber ajuda prática ou simplesmente não ficar sozinho. O pedido pode ser pequeno e ter um limite de tempo."),
                H("Diga que apoio precisa e por quanto tempo"),
                P("Seja específico: “Hoje foi difícil. Você pode me ouvir por dez minutos sem dar conselhos?” ou “Pode me ajudar a marcar uma consulta? Estou com dificuldade para começar.” Pergunte se agora é um bom momento. A pessoa pode aceitar, recusar ou sugerir outra opção. Você não precisa contar toda a história para justificar o pedido."),
                H("Se não der desta vez"),
                P("Uma recusa ou um horário ruim nem sempre significa que você não é importante. Considere procurar outra pessoa de confiança, escolher outro tipo de apoio ou fazer um pedido menor. Se houver perigo imediato ou você não conseguir se manter em segurança, não dependa apenas de uma pessoa próxima: procure apoio profissional ou de emergência.")
            ]),
        new(
            ArticleIds.ConflictNotFailure,
            "Um conflito nem sempre significa o fim da relação",
            "Observe como vocês se tratam",
            "TipsAndUpdates",
            2,
            [
                P("Diferenças podem existir mesmo em relações próximas. Importa não apenas o que é dito durante a discussão, mas também o que acontece depois: há escuta, responsabilidade e mudanças concretas? Um conflito isolado não responde a todas as perguntas sobre o futuro da relação."),
                H("Conversem sobre um assunto por vez"),
                P("Se ambos estiverem seguros e dispostos a conversar, escolham um episódio ou pedido específico. Descreva o que aconteceu, como isso afetou você e qual mudança concreta ajudaria. Pergunte como a outra pessoa viu a situação. Não é preciso concordar em tudo nem resolver tudo em uma conversa."),
                H("Não coloque reconciliação acima da segurança"),
                P("Respeito e responsabilidade precisam ser mútuos; não cabem só a você. Se houver ameaças, violência, controle ou medo pela sua segurança, procure proteção e apoio primeiro. Você não é obrigado a conversar para se reconciliar se isso não for seguro.")
            ]),
        new(
            ArticleIds.MakeExpectationsClear,
            "Fale das expectativas antes",
            "Não espere que a outra pessoa adivinhe",
            "TipsAndUpdates",
            2,
            [
                P("Você combinou com alguém próximo de arrumar a casa antes das visitas. No começo da noite, a pessoa tirou a louça da mesa, mas você também contava com a pia livre. «Arrumar» pode ter significado coisas diferentes para vocês. Quando o resultado importa, diga com antecedência o que precisa estar pronto e a que horas."),
                H("Combine o resultado, o horário e a sua parte"),
                P("Explique por que o horário importa: «As visitas chegam às sete. Você consegue tirar a louça da mesa e liberar a pia até as seis e meia? Eu limpo a mesa e trago as cadeiras». Pergunte se dá para assumir as duas coisas. Se a pessoa só tiver tempo de tirar a louça da mesa, vocês podem dividir o restante antes ou deixar parte da louça para depois."),
                H("Confirme o que cada pessoa assumiu"),
                P("Resuma com suas palavras: «Então você tira a louça da mesa e eu cuido da pia e das cadeiras. Dá para terminar às seis e meia?». Numa conversa do dia a dia, uma confirmação rápida costuma bastar. Se houver mais gente ou a tarefa levar vários dias, uma mensagem curta com a divisão ajuda todo mundo a lembrar do combinado."),
                H("Atualize o plano quando algo mudar"),
                P("Se a pessoa avisar que vai se atrasar, vejam o que ainda dá para fazer. Se ela concorda com frequência e sobra tudo para você, converse sobre a situação num momento mais tranquilo: «Desta vez também acabei fazendo as duas partes. Vamos dividir de um jeito que cada pessoa consiga cumprir?». Enquanto não houver outro acordo, planeje o que você aceita fazer e avise antes com o que pode se comprometer.")
            ]),
        new(
            ArticleIds.DigitalBoundaries,
            "Limites nas mensagens",
            "Notificações não precisam comandar seu dia",
            "TipsAndUpdates",
            2,
            [
                P("Você senta para jantar, o grupo da família fica movimentado e aparece também uma mensagem de trabalho. Antes de silenciar tudo, pense de onde pode vir um pedido que realmente precisa de resposta rápida. Talvez o grupo da família possa esperar, mas seja importante ouvir a ligação de alguém que está sob seus cuidados."),
                H("Combine como podem falar com você"),
                P("Comece por uma parte do dia e dê um aviso claro. Por exemplo: «Depois das sete, quase não olho o chat. Se precisar resolver algo hoje, me liga». No trabalho, confira as regras da equipe e a escala de plantão. Se esperam que você responda à noite, combinem quais pedidos precisam de resposta e quem pode assumir os demais. Informe um prazo que você consiga cumprir."),
                H("Ajuste um chat e confira o canal urgente"),
                P("Experimente silenciar por alguns dias um grupo movimentado cujas mensagens possam esperar. Mantenha aberto o canal combinado para assuntos importantes. Se usar o modo «Não Perturbe», peça a alguém de confiança para ligar num horário conveniente e confira se você ouve a chamada. Pense também em quando poderá ler as mensagens acumuladas e responder de uma vez."),
                H("Veja o que vale ajustar"),
                P("Se perdeu um pedido importante, identifique qual canal ou horário precisa mudar. Se o que importa chega, mas você continua abrindo o chat durante o jantar, tente deixar o celular com a tela para baixo e ler as mensagens depois da refeição. Se alguém ameaça você ou vigia seu celular, pense primeiro se é seguro mudar as configurações. Se puder, peça apoio pessoalmente ou use um aparelho ao qual essa pessoa não tenha acesso.")
            ]),
        new(
            ArticleIds.FamilyPressure,
            "Quando a família insiste com conselhos",
            "Agradeça e diga que você vai decidir",
            "TipsAndUpdates",
            2,
            [
                P("Num jantar de família, você fala do trabalho e volta a ouvir: «Já devia ter pedido demissão». Talvez só quisesse que alguém escutasse. Antes de responder, pense no que gostaria de receber da conversa: apoio, conselho sobre uma questão específica ou uma mudança de assunto."),
                H("Diga sobre o que aceita conversar"),
                P("Por exemplo: «Vejo que você está preocupado. Eu vou tomar a decisão sobre o trabalho. Por enquanto, você pode só me ouvir?». Se quiser um conselho específico, explique o limite: «Quero uma opinião sobre o meu currículo. Hoje não quero falar de pedir demissão». Escolha palavras que soem naturais para você."),
                H("Decida o que fazer se a pressão continuar"),
                P("Se a pessoa insistir, repita uma frase breve: «Já disse que não quero falar disso agora». Depois, proponha outro assunto ou faça uma pausa se puder sair da conversa com segurança. Escolha um passo que dependa de você: encerrar a ligação, deixar mensagens sobre esse assunto sem resposta ou retomar a conversa mais tarde."),
                H("Se responder diretamente puder colocar você em risco"),
                P("Se houver ameaças, violência ou risco de perder moradia ou apoio essencial, procure uma forma segura de agir. Você pode adiar a conversa e descrever a situação a uma pessoa de confiança ou a um serviço de apoio, num ambiente seguro. Comece pensando com quem pode falar e onde poderá conversar com liberdade.")
            ]),
        new(
            ArticleIds.FriendshipInvitation,
            "Convide alguém sem fazer um grande plano",
            "Um convite pequeno é mais fácil de aceitar ou recusar",
            "TipsAndUpdates",
            2,
            [
                P("Você quer ver um amigo há tempos, mas a conversa sempre termina em «A gente precisa se ver um dia». Experimente propor um encontro curto que também caiba no seu dia. Assim a outra pessoa consegue avaliar melhor se tem tempo, energia e vontade."),
                H("Ofereça uma opção clara"),
                P("Diga o dia, a atividade e mais ou menos quanto tempo levaria. Por exemplo: «Quer caminhar uns vinte minutos na quinta depois do trabalho? Posso te encontrar às seis perto do parque». Se o trajeto ou a caminhada for difícil para alguém, vocês podem falar dez minutos por telefone ou tomar um chá perto de casa. Uma opção viável basta. Se quiser, acrescente: «Se quinta não der, podemos escolher outro dia»."),
                H("Confirme os detalhes depois do sim"),
                P("Se a pessoa topar, confirme a hora e o lugar em poucas palavras. Se ela sugerir outro dia, veja se funciona para você antes de prometer. Se disser «Essa semana não consigo», você pode dizer: «Valeu por avisar. Me chama se quiser combinar outra hora». Dá para aceitar um não claro sem mandar novas propostas ou pedir explicação."),
                H("Reserve tempo para seus próprios planos"),
                P("Se o encontro ainda não foi confirmado, você pode seguir com seus planos. Se precisar de resposta até certa hora, diga no convite: «Me avisa até quarta à noite para eu planejar a quinta». Se o prazo passar, organize seu dia como preferir. O silêncio deixa em aberto se a pessoa gostaria de se encontrar depois. Se vários convites ficarem sem resposta, você pode deixar a próxima iniciativa com ela e passar tempo com quem está disponível agora.")
            ]),
        new(
            ArticleIds.SmallConnection,
            "Comece com um contato pequeno",
            "A conexão não precisa começar com uma conversa profunda",
            "TipsAndUpdates",
            2,
            [
                P("A solidão pode tornar o primeiro passo especialmente difícil. Você não precisa se tornar sociável de uma hora para outra nem encontrar logo uma amizade íntima. Escolha um contato com pouca pressão: mandar uma frase para alguém conhecido, cumprimentar um vizinho, ficar perto de pessoas em um lugar familiar ou conversar sobre um assunto neutro. Um passo pequeno é uma tentativa, não uma prova."),
                H("Ajuste o contato à sua disposição"),
                P("Pense no que costuma ser mais confortável: uma mensagem, uma ligação curta, uma atividade em grupo ou apenas um lugar público conhecido. Você pode limitar o tempo e planejar como sair se ficar cansado. Escolha uma pessoa e um ambiente com menos pressão. Se não houver resposta, não use um único momento para avaliar seu valor; tente em outra hora ou formato."),
                H("Perceba o que funciona para você"),
                P("Depois, observe o que foi confortável, o que consumiu energia e quanto tempo precisou para se recuperar. O objetivo não é contar conversas nem suportar um ambiente desagradável. Se a solidão interfere por muito tempo na sua vida ou seu bem-estar piora, considere buscar apoio de alguém de confiança ou de um profissional.")
            ]),

        new(
            ArticleIds.OrientNow,
            "Confira onde você está agora",
            "Uma forma gentil de se orientar no presente",
            "TipsAndUpdates",
            2,
            [
                H("Oriente-se sem pressa"),
                P("Quando a atenção é puxada para o passado ou para um futuro preocupante, às vezes ajuda perceber o que está ao redor. Isso não serve para obrigar você a se acalmar nem para testar sua concentração. O objetivo é simples: notar alguns fatos neutros do presente e depois escolher para onde direcionar a atenção."),
                H("Nomeie fatos simples"),
                P("Mantenha os olhos abertos se isso for mais confortável. Olhe ao redor e diga onde está, aproximadamente em que parte do dia e um objeto próximo. Você pode descrever a cor, o formato ou a função dele. Depois, note outro ponto neutro: um som do lado de fora, uma linha na parede ou a luz sobre uma superfície. Não é preciso encontrar um significado especial."),
                H("Adapte o exercício"),
                P("Escolha apenas observações que não sejam excessivas. Você não precisa listar muitos detalhes, se movimentar, tocar em algo ou prestar atenção à respiração. Uma frase pode bastar: “Estou aqui, é de manhã, há uma mesa à minha frente.” Se as palavras não vierem, apenas olhar para um objeto já basta."),
                H("Confira se funciona para você"),
                P("Depois de alguns segundos, pergunte a si mesmo se tudo parece um pouco mais claro, igual ou mais desconfortável. Qualquer resposta é válida. Se o desconforto aumentar, pare e escolha algo que pareça mais seguro; você pode pedir a alguém de confiança que fique com você. Não é preciso alcançar a calma nem continuar à força."),
            ]),
        new(
            ArticleIds.GroundingChoice,
            "Escolha um aterramento que combine com você",
            "Nem todos se sentem bem focando no corpo",
            "TipsAndUpdates",
            2,
            [
                H("Aterramento é uma escolha, não uma regra"),
                P("Aterramento costuma ser um exercício breve para perceber o presente, mas não existe uma forma única adequada para todos. Algumas pessoas preferem observar objetos ou ouvir um som; para outras, focar na respiração ou no corpo pode ser desconfortável. Você pode deixar qualquer método de lado e parar quando quiser."),
                H("Comece por algo externo"),
                P("Escolha um detalhe simples por perto: nomeie uma cor, encontre um objeto com linhas retas ou descreva para que ele serve. Outra opção é perceber um som constante ao fundo sem tentar descobrir de onde vem. Fique alguns segundos com um único ponto de apoio e depois confira como se sente."),
                H("Perceba o corpo apenas se quiser"),
                P("Se for confortável, note o apoio da cadeira, a posição dos pés ou o tecido da manga. Não é preciso percorrer o corpo todo, mudar de posição ou fechar os olhos. Se essa atenção trouxer dor, dormência, tensão intensa ou lembranças indesejadas, deixe-a de lado e escolha um objeto externo."),
                H("Mantenha a liberdade de mudar"),
                P("Pergunte a si mesmo: isso é tolerável, neutro ou está me deixando pior? Se for tolerável, você pode continuar por pouco tempo. Se nada mudar, isso é uma informação, não um fracasso. Se piorar, pare. A meta não é garantir alívio, mas encontrar um apoio adequado sem se pressionar."),
            ]),
        new(
            ArticleIds.AfterNightmare,
            "Depois de um pesadelo, volte com calma ao presente",
            "Não precisa interpretar nem reviver o sonho",
            "TipsAndUpdates",
            2,
            [
                P("Depois de um pesadelo, o corpo pode continuar reagindo como se o perigo ainda existisse. Não se exija dormir de novo imediatamente nem descobrir o significado do sonho. Se for confortável, acenda uma luz, olhe ao redor e lembre-se: “Foi um sonho; agora estou acordado.” Você pode dizer onde está, a data de hoje ou o nome de um objeto conhecido. Se prestar atenção ao ambiente ou ao corpo aumentar o mal-estar, pare e escolha outra coisa."),
                H("Escolha um próximo passo tranquilo"),
                P("Sente-se com conforto, beba água ou faça uma atividade calma e conhecida. Se ajudar, escreva para alguém de confiança; se não quiser acordar ninguém, deixe uma luz acesa. Não precisa anotar nem conversar sobre o sonho durante a noite. Volte para a cama quando estiver pronto, sem seguir um horário rígido."),
                H("Se os pesadelos se repetirem"),
                P("Observe apenas o que pode ajudar em uma conversa com um profissional, como a frequência e o efeito no sono e no dia. Não precisa buscar sozinho uma interpretação simbólica. Se os pesadelos atrapalharem o descanso com frequência ou estiverem ligados a uma experiência difícil, converse com um profissional de saúde. Em perigo imediato, priorize a segurança e a ajuda urgente.")
            ]),
        new(
            ArticleIds.AnniversaryReaction,
            "Uma data difícil pode pedir um plano mais leve",
            "A reação pode surgir antes, durante ou depois",
            "TipsAndUpdates",
            2,
            [
                P("Datas ligadas a uma perda, mudança ou acontecimento doloroso podem despertar reações diferentes. O desconforto pode surgir antes, no próprio dia ou depois; algumas pessoas quase não percebem uma reação. Nenhuma dessas respostas significa que você está lidando com isso “errado”. Você não precisa explicar a ninguém por que a data importa."),
                H("Decida como quer passar o dia"),
                P("Se for possível, reduza os compromissos e escolha com antecedência alguém para quem possa escrever ou ligar. Você pode lembrar da pessoa ou do acontecimento do seu jeito, manter a rotina ou não fazer nenhum ritual. Tenha uma alternativa caso fique difícil demais: sair mais cedo, fazer uma pausa ou pedir companhia."),
                H("Reserve tempo para se recuperar"),
                P("Pense no que ajudaria depois: uma refeição simples, dormir, uma noite livre ou conversar com alguém próximo. Não compare seus sentimentos com os de outras pessoas nem se obrigue a marcar a data. Se o sofrimento atrapalhar a vida diária por muito tempo, converse com um profissional; se houver perigo imediato, procure ajuda urgente.")
            ]),
        new(
            ArticleIds.PaceRecovery,
            "Recupere-se no seu ritmo",
            "Não transforme autocuidado em maratona",
            "TipsAndUpdates",
            2,
            [
                H("Descansar não é mais uma tarefa"),
                P("Quando tudo parece difícil, conselhos de autocuidado podem virar uma longa lista de obrigações. Com pouca energia, até uma prática útil pode parecer mais uma exigência. A recuperação não precisa ser rápida nem igual todos os dias. Você pode escolher um apoio pequeno ou não acrescentar nada hoje."),
                H("Escolha o mínimo possível"),
                P("Pergunte a si mesmo o que parece viável: beber água, comer, deixar o celular de lado por um momento, abrir a janela ou escrever para alguém de confiança. Escolha uma ação que caiba nas suas circunstâncias reais. Não precisa de cronômetro nem meta se isso trouxer pressão; um limite só ajuda quando facilita parar."),
                H("Observe o efeito sem se avaliar"),
                P("Depois, note o que mudou: ficou um pouco mais fácil, igual ou mais difícil? Isso não é uma nota para sua disciplina. Se uma prática não combinar com você, pare ou escolha outro tipo de apoio. Às vezes é útil perceber que você precisa de silêncio, comida, sono, ajuda prática ou companhia."),
                H("Peça apoio antes de se esgotar"),
                P("Se as tarefas do dia a dia continuarem difíceis por um tempo, não espere conseguir lidar com tudo sozinho. Conte a alguém próximo o que ficou complicado ou converse com um profissional sobre como você está. Pedir ajuda é um passo prático, como descansar; você não precisa provar que tentou tudo antes."),
            ]),
        MiniArticle(ArticleIds.SafetyFirst, "Segurança importa mais que o exercício", "A autoajuda não exige que você fique em perigo", "Primeiro, pergunte-se se existe perigo imediato e o que poderia torná-lo mais seguro agora. Se puder fazê-lo sem aumentar o risco, vá para um local público com funcionários, para a casa de um vizinho de confiança ou para outro lugar onde haja pessoas; depois contacte alguém que possa ajudar. Se sair puder aumentar o perigo, não se force a fazê-lo: peça ajuda por telefone ou peça a alguém próximo que contacte a emergência. Diga claramente o que está acontecendo, onde está e de que precisa. Respiração e aterramento não substituem proteção, atendimento médico ou serviços de emergência. Pare qualquer exercício que o distraia do perigo ou dificulte agir. Os seus pertences e terminar uma prática podem esperar."),
        new(
            ArticleIds.ChooseTrustedPerson,
            "Escolha alguém para pedir apoio",
            "Peça uma ajuda concreta e possível",
            "TipsAndUpdates",
            2,
            [
                P("Pode ser difícil falar sobre o que está acontecendo, especialmente se você ainda não sabe de que ajuda precisa. Pense na próxima hora. Quer que alguém escute, fique ao seu lado ou ajude a encontrar um profissional? Você pode contar só o necessário para a pessoa entender o pedido."),
                H("Lembre de como a pessoa já reagiu"),
                P("Quem deixou você terminar, aceitou quando você preferiu não responder e tratou assuntos pessoais com cuidado? Essa pessoa pode ser uma boa escolha mesmo que vocês falem pouco. Se precisar de companhia presencial, veja quem está perto e pode chegar agora. Uma amiga pode escutar bem pelo telefone e outra pessoa pode acompanhar você aonde precisa ir."),
                H("Faça um primeiro contato breve"),
                P("Por exemplo: «Minha noite está difícil. Você consegue conversar comigo por dez minutos hoje? Por enquanto, só quero desabafar». Se falar for difícil, mande uma mensagem sem detalhes ou sugira um lugar em que se sinta à vontade. Se a pessoa apressar você ou pedir detalhes que ainda não quer compartilhar, repita o pedido ou encerre a conversa."),
                H("Escolha antes a quem recorrer depois"),
                P("Se a pessoa não estiver disponível ou o apoio não servir para você, tente falar com outra pessoa, um profissional da sua região ou um serviço de apoio. Você pode escolher antes dois contatos para situações diferentes. Em caso de perigo imediato, acione logo o serviço de emergência local sem esperar resposta à mensagem.")
            ]),
        new(
            ArticleIds.AfterStressRecovery,
            "Depois de um evento estressante",
            "Dê tempo para voltar às tarefas comuns",
            "TipsAndUpdates",
            2,
            [
                P("Depois de um evento estressante, sua energia e concentração podem ficar limitadas. Você não precisa analisar tudo na hora nem voltar imediatamente ao ritmo habitual. Primeiro, veja do que precisa na próxima hora e qual tarefa realmente não pode esperar."),
                H("Comece com um apoio simples"),
                P("Escolha algo disponível: beber água, comer, trocar de roupa, ficar em silêncio ou escrever para alguém próximo. Se a lista de tarefas pesar, adie uma atividade não urgente para um horário específico. Não exija sentir melhora após cada passo."),
                H("Olhe só para a próxima hora"),
                P("Imagine voltar para casa depois de uma conversa difícil no trabalho. Algumas falas ainda passam pela sua cabeça e você tinha várias coisas planejadas para a noite. Pense no que precisa ser feito hoje, no que pode esperar e no que alguém poderia assumir. Por exemplo, confirme o turno de amanhã numa mensagem e adie as compras se não precisar de nada antes de manhã."),
                P("Deixe um tempo sem acrescentar tarefas. Você pode trocar de roupa e jantar ou pedir a alguém próximo que cuide de uma coisa. Se voltar a pensar na conversa, anote uma pergunta para amanhã e deixe a nota de lado. Se algo precisa de ação mais cedo, como avisar sobre um problema até a hora combinada para aquela noite, faça esse passo e decida o que fazer em seguida."),
                H("Veja se precisa de apoio adicional"),
                P("Se os efeitos continuarem atrapalhando o sono, o trabalho, os estudos ou o dia a dia, converse com um profissional de saúde. Não atribua automaticamente sintomas físicos novos ou intensos ao estresse. Você pode pedir ajuda antes de chegar ao limite.")
            ]),
        MiniArticle(ArticleIds.FlashbackGrounding, "Quando o passado parece estar perto de novo", "Oriente-se no presente e mantenha suas escolhas", "Primeiro, verifique se existe algum perigo à sua volta agora. Se houver uma ameaça atual, concentre-se em chegar a um local seguro e pedir ajuda, não em fazer um exercício. Se estiver fisicamente em segurança e isso lhe parecer útil, diga onde está e a data de hoje, ou escolha um objeto conhecido e descreva a cor ou a forma. Também pode pedir a alguém de confiança que o lembre calmamente de onde está e fique por perto. Não precisa fechar os olhos, mudar a respiração, tocar em nada ou explicar o que aconteceu. Pare se a orientação intensificar a experiência; escolha outra referência neutra ou contacte alguém de confiança. Se estas experiências se repetirem ou afetarem o quotidiano, pode conversar sobre elas ao seu ritmo com um profissional qualificado."),
        new(
            ArticleIds.RecoveryNotLinear,
            "A recuperação não é uma linha reta",
            "Um dia difícil não apaga o caminho percorrido",
            "TipsAndUpdates",
            2,
            [
                P("Sentimentos intensos podem voltar depois de um período mais tranquilo por cansaço, uma lembrança ou novas circunstâncias. Isso não prova que seus esforços desapareceram ou que você voltou ao começo. Em vez de julgar a si mesmo por inteiro, veja o que está acontecendo hoje e o que pode ajudar neste momento."),
                H("Torne o próximo passo possível"),
                P("Pergunte o que pode simplificar, adiar ou fazer com alguém hoje. Escolha uma necessidade básica e uma tarefa possível. Use algo que já ajudou apenas se ainda fizer sentido; você pode escolher outro caminho."),
                H("Veja o que mudou ao longo de alguns dias"),
                P("Imagine que já estava mais fácil encerrar o trabalho à noite. Depois de uma semana cheia de urgências, fica difícil se desligar de novo e surge o pensamento «Voltei ao ponto de partida». Olhe para dias específicos. Foi só uma noite difícil ou você já passa vários dias dormindo mal e com dificuldade nas tarefas da manhã? Uma pausa pode ajudar em ambos os casos. Se as dificuldades voltarem com frequência ou piorarem, pense em ajustar a carga e buscar apoio."),
                P("Escolha algo que já ajudou e ainda está ao seu alcance. Se antes você combinava com alguém da equipe quais tarefas podiam esperar até de manhã, tente conversar de novo sobre as prioridades. Se a estratégia antiga não encaixar mais, mude uma parte do plano. Para conversar com um profissional, anote quando ficou mais difícil, o que mudou no dia a dia e que tipo de apoio já ajudou."),
                H("Peça apoio novamente se precisar"),
                P("Se a dificuldade aumentar, atrapalhar o dia a dia ou ficar difícil de manejar sozinho, procure alguém de confiança ou um profissional. Pedir apoio de novo faz parte do cuidado e não apaga seus avanços. Se houver perigo imediato, busque ajuda urgente.")
            ]),

        new(
            ArticleIds.BreathIsOptional,
            "A prática de respiração é opcional",
            "Não se force a mudar a respiração",
            "TipsAndUpdates",
            2,
            [
                H("Você não precisa focar na respiração"),
                P("Exercícios de respiração não servem para todo mundo nem são necessários em todo momento difícil. Prestar atenção em cada respiração pode aumentar a tensão ou trazer sensações desagradáveis. Você pode pular a prática, deixar a respiração natural e escolher outro apoio. Isso não significa que esteja fazendo algo errado."),
                H("Se quiser experimentar"),
                P("Encontre uma posição confortável e apenas perceba a respiração habitual por alguns segundos, sem contar, prender o ar ou tentar inspirar mais fundo. Você pode notar o movimento da roupa sobre o peito, apenas se isso for confortável. Uma tentativa breve basta; não há ritmo nem duração obrigatórios."),
                H("Pare se houver desconforto"),
                P("Se sentir tontura, mais ansiedade, falta de ar ou desconforto ao focar na respiração, pare o exercício e volte a respirar normalmente. Mude para um ponto externo, como uma cor ou um objeto. Não tente “corrigir” a sensação respirando mais fundo ou prendendo o ar."),
                H("Quando é importante buscar avaliação médica"),
                P("Esta prática não identifica a causa da falta de ar nem substitui atendimento. Falta de ar nova, intensa ou que piora rapidamente precisa de avaliação médica; diante de piora grave e repentina ou perigo imediato, contate o serviço de emergência local. Se um profissional recomendou uma técnica por motivo médico, siga as orientações individuais dele."),
            ]),
        new(
            ArticleIds.GroundingCanChange,
            "Se o aterramento não ajudar",
            "Mude de método ou pare",
            "TipsAndUpdates",
            2,
            [
                H("Não sentir efeito não é culpa sua"),
                P("Um exercício de aterramento talvez não combine com você neste momento. Ele não precisa mudar seu humor rapidamente, e não sentir alívio não significa que você fez algo errado. Focar em sensações, respiração ou lembranças às vezes aumenta a ansiedade. Se isso acontecer, considere sua reação em vez de insistir."),
                H("Pause e escolha novamente"),
                P("Pare se você se sentir pior, tonto, desconectado ou simplesmente quiser parar. Abra os olhos se estavam fechados e olhe para um objeto neutro, apenas se isso for confortável. Você não precisa respirar fundo, contar sensações ou repetir etapas até obter um resultado “certo”."),
                H("Tente uma opção mais simples"),
                P("Se quiser continuar, escolha um ponto externo mais simples: leia uma placa, nomeie uma cor ou perceba onde fica a porta. Você também pode deixar os exercícios de lado e fazer uma atividade cotidiana tranquila. Evite experimentar várias técnicas seguidas se isso aumentar a pressão."),
                H("Quando outra pessoa pode ajudar"),
                P("Se for difícil manter-se em segurança por conta própria, fale com alguém de confiança e diga o que ajudaria: companhia, apoio em uma tarefa prática ou ajuda para procurar um profissional. Em perigo imediato, contate os serviços de emergência locais. Você pode recusar um exercício e ainda assim merece apoio."),
            ]),
        new(
            ArticleIds.MovementAnchor,
            "Use o movimento como apoio",
            "Um movimento pequeno pode devolver escolhas",
            "TipsAndUpdates",
            2,
            [
                H("Mover-se é apenas uma opção"),
                P("Um movimento pequeno pode servir de apoio se estiver confortável para seu corpo agora. Não precisa melhorar seu humor nem parecer exercício. Você pode escolher uma ação mínima, observar algo se movendo ou preferir um objeto parado; todas são opções válidas."),
                H("Escolha uma posição estável"),
                P("Primeiro, confira se está sentado ou em pé com segurança, sem risco de perder o equilíbrio. Se for confortável, abra e feche os dedos devagar, gire suavemente os punhos ou note o apoio sob os pés. Um movimento dentro de um limite confortável basta; não é preciso se alongar, levantar ou repetir um número definido."),
                H("Observe sua resposta"),
                P("Perceba o que acontece enquanto se move. Se for neutro ou agradável, você pode continuar por alguns segundos. Pare se surgir dor, tontura, fraqueza ou mais ansiedade. Não force um sintoma por causa da prática; você pode escolher um ponto visual ou pedir ajuda."),
                H("Termine sem avaliar o resultado"),
                P("Quando quiser, pare o movimento e escolha o que fazer depois: ficar sentado, voltar a uma atividade habitual ou falar com alguém. Não precisa comparar como se move agora com o passado. Se sintomas físicos novos ou importantes dificultarem o movimento, converse com um profissional de saúde."),
            ]),
        new(
            ArticleIds.SensesAnchor,
            "Um apoio pelos sentidos",
            "Escolha um sinal neutro ao seu redor",
            "TipsAndUpdates",
            2,
            [
                H("Um sinal já basta"),
                P("Quando o ambiente oferece muitos estímulos, você pode escolher apenas um sinal neutro em vez de seguir uma lista longa. Por exemplo, notar uma cor, o formato de um objeto, um som constante ou a temperatura do ar. Não precisa encontrar cinco coisas, fechar os olhos ou usar todos os sentidos."),
                H("Escolha algo tolerável"),
                P("O ponto de apoio deve ser neutro o bastante para você. Luz forte, ruído, cheiros e toques podem distrair ou incomodar. Se um sinal for desagradável, não se force a permanecer nele. Você pode ir para um lugar mais silencioso, olhar um objeto familiar ou deixar a prática de lado."),
                H("Adapte ao que é acessível"),
                P("Se olhar ao redor for difícil, você pode nomear mentalmente um objeto conhecido ou notar um som baixo. Se o som distrair, escolha uma forma ou cor. Com limitações de visão, audição ou mobilidade, use qualquer referência acessível; não é necessário depender de um sentido específico."),
                H("Confira se serve agora"),
                P("Fique alguns segundos com o sinal escolhido e pergunte se está mais confortável, igual ou mais difícil. Não é preciso alcançar um estado específico. Se o desconforto aumentar, troque ou pare. Escolher outro sinal não é um erro; é respeitar seus limites."),
            ]),
        MiniArticle(ArticleIds.EarlyStressSigns, "Perceba sinais iniciais de sobrecarga", "Notá-los cedo abre mais opções", "Escolha um sinal que você já percebeu mais de uma vez, como tensão, irritabilidade ou dificuldade de concentração. Durante alguns dias, anote brevemente o que acontecia antes, como o sinal se manifestou e o que ajudou, mesmo que um pouco. Procure padrões sem presumir uma causa única: sono, saúde, tarefas e acontecimentos externos podem influenciar ao mesmo tempo. Depois, escolha uma resposta que esteja realmente ao seu alcance: fazer uma pausa, esclarecer o que é esperado, adiar ou reduzir uma tarefa, ou pedir ajuda específica. Você não precisa registrar tudo; se as anotações virarem mais uma obrigação, pare. Essas observações podem ajudar a planejar uma conversa ou ajuste, mas não são diagnóstico nem medida de quanto você está conseguindo lidar com a situação."),
        MiniArticle(ArticleIds.RelaxWithoutForce, "Relaxe sem esforço", "Você não precisa ficar totalmente calmo", "Escolha um pequeno ajuste que pareça possível: apoiar as costas, soltar as mãos, diminuir o volume ou encontrar uma posição mais confortável. Deixe a respiração como está; não precisa respirar fundo nem se obrigar a ficar calmo. Faça uma pausa e observe se algo parece um pouco mais fácil, igual ou pior. Qualquer resposta traz informação útil, não é uma nota. Se prestar atenção ao corpo aumentar o desconforto, pare e olhe para um objeto neutro ou escolha uma ação prática. Relaxar é opcional e talvez não seja o que você precisa agora. Se a tensão persistir ou vier acompanhada de sintomas físicos preocupantes, converse com um profissional de saúde."),
        MiniArticle(ArticleIds.BasicCareWithoutRules, "Cuidados básicos sem regras rígidas", "Escolha o que você precisa agora", "Pare um instante e pergunte-se o que poderia ajudar mais na próxima hora: comer, beber água, aquecer-se, descansar, tomar a medicação conforme prescrita, receber ajuda prática ou ter companhia. Escolha apenas o que combina com a sua situação; são opções, não uma lista obrigatória. Torne a etapa pequena e específica, como deixar uma bebida ao alcance ou enviar uma mensagem: «Você poderia trazer algo para eu comer?». Se não for possível, identifique o obstáculo sem se culpar e pense em outro caminho ou em pedir ajuda. Depois, observe se algo mudou, mesmo um pouco. Você não precisa sentir-se melhor para que a etapa conte. O autocuidado não resolve tudo nem substitui atendimento médico, mas uma ação possível pode tornar o momento seguinte mais fácil."),
        new(
            ArticleIds.NewSymptomsCare,
            "Sintomas novos ou incomuns",
            "Não tente diagnosticar-se com um artigo",
            "TipsAndUpdates",
            2,
            [
                H("Avalie primeiro a urgência"),
                P("Um sintoma físico novo pode ter muitas causas, e um artigo não consegue identificar a sua com segurança. Se for intenso, estiver piorando rapidamente ou parecer perigoso, não adie o atendimento médico para fazer um exercício ou procurar explicações na internet. Em perigo imediato ou piora grave e repentina, contate o serviço de emergência local."),
                H("Anote o que percebeu, se for possível"),
                P("Uma nota breve pode ajudar na conversa com um profissional: quando começou, o que mudou, com que frequência acontece e o que mais você notou. Mencione medicamentos e mudanças recentes se forem relevantes. Você não precisa tentar chegar a um diagnóstico nem manter um registro detalhado se isso consumir energia demais."),
                H("Descreva o impacto no dia a dia"),
                P("Observe se o sintoma afeta o sono, os movimentos, a alimentação, o trabalho ou atividades habituais. Conte o que mais preocupa você e o que teme que possa significar. Você pode preparar perguntas ou pedir a alguém de confiança que acompanhe você."),
                H("Autoajuda não substitui avaliação médica"),
                P("Uma atividade tranquilizadora pode apoiar você enquanto organiza o atendimento, se for confortável, mas não identifica a causa do sintoma. Diante de piora repentina, dor intensa, dificuldade para respirar, perda de consciência ou outro sinal urgente, procure ajuda conforme as orientações locais. Se não souber o grau de urgência, contate um serviço de saúde e descreva o que está acontecendo."),
            ]),
        new(
            ArticleIds.FindTherapist,
            "Como escolher um profissional para a primeira conversa",
            "Busque um trabalho claro e seguro",
            "TipsAndUpdates",
            2,
            [
                P("Começar a busca pode ser difícil: os perfis parecem semelhantes e não dá para saber antes se haverá confiança. Você não precisa encontrar a pessoa perfeita na primeira tentativa. Confira primeiro o básico: formação e habilitação adequadas, experiência com sua questão, formato, custo e disponibilidade. Se a dúvida envolver saúde física ou medicamentos, pergunte qual profissional de saúde pode avaliá-la."),
                H("Faça perguntas práticas"),
                P("Antes de marcar ou na primeira conversa, pergunte como o trabalho costuma acontecer, como os objetivos são definidos e como pode dizer que o formato não está ajudando. Confirme custos, cancelamentos, contato entre consultas e como funciona a confidencialidade e seus limites. Você não precisa contar detalhes pessoais por telefone para saber as condições."),
                H("Avalie a relação de trabalho com o tempo"),
                P("Depois da conversa, pense se o processo ficou claro, se você conseguiu fazer perguntas e se seus limites foram respeitados. Sentir algum desconforto no primeiro encontro não prova, por si só, que o profissional não é adequado; clareza e segurança também importam. Se a relação não melhorar, você pode conversar sobre isso ou procurar outra pessoa. Em perigo imediato, não espere uma consulta marcada: busque ajuda urgente.")
            ]),
        new(
            ArticleIds.FirstAppointment,
            "Na primeira consulta, um exemplo já basta",
            "Você não precisa contar toda a história perfeitamente",
            "TipsAndUpdates",
            2,
            [
                P("Antes da primeira conversa, é fácil tentar preparar toda a história e encontrar as palavras certas. Isso não é necessário. Se ajudar, anote uma situação recente que mostre o que preocupa e o que você gostaria de mudar. Você pode levar a anotação, lê-la ou pedir ao profissional que faça uma pergunta de cada vez."),
                H("Leve as perguntas que importam"),
                P("Você pode perguntar como serão as sessões, o que é confidencial e em que situações informações podem ser compartilhadas, como os objetivos são combinados e o que fazer se seu estado piorar entre consultas. Também pode perguntar sobre custo, duração e cancelamentos. Não precisa perguntar tudo de uma vez; comece pelo mais importante."),
                H("Mantenha a opção de pausar"),
                P("Você pode dizer que ainda não está pronto para falar de um assunto, pedir que expliquem uma pergunta ou fazer uma pausa. A primeira consulta serve para conhecer o formato, não para testar se você conta bem sua história. Depois, pense se foi suficientemente segura e clara. Você pode decidir mais tarde se quer continuar.")
            ]),
        new(
            ArticleIds.DescribeSymptoms,
            "Descreva o que acontece com exemplos reais",
            "Quando começou, como se repete e como afeta o cotidiano",
            "TipsAndUpdates",
            2,
            [
                P("Você não precisa de termos técnicos nem de uma explicação pronta para falar de algo difícil. Comece com um exemplo recente: o que estava acontecendo, o que percebeu e o que ficou mais difícil. Pode dizer “não tenho certeza” ou “ainda não consigo explicar melhor”. O objetivo é compreender junto, não adivinhar um diagnóstico antes da conversa."),
                H("Reúna alguns pontos úteis"),
                P("Se lembrar, anote quando começou, com que frequência acontece, quanto dura e em quais situações muda. Conte como afeta o sono, os estudos, o trabalho, as relações ou o cuidado pessoal. Acrescente o que tentou e o que ajudou um pouco ou piorou. Não precisa manter um diário detalhado se isso for cansativo."),
                H("Prepare perguntas e informações relevantes"),
                P("Você pode anotar medicamentos, mudanças de saúde ou outros detalhes que pareçam relacionados; se não souber, pergunte ao profissional o que é útil. Não altere um tratamento com base em artigo ou questionário. Sintomas físicos novos ou intensos precisam de avaliação médica; em perigo imediato, procure ajuda urgente.")
            ]),
        new(
            ArticleIds.SelfHelpLimits,
            "Quando a autoajuda não é suficiente",
            "O apoio profissional é um próximo passo válido",
            "TipsAndUpdates",
            2,
            [
                H("Perceba quando a dificuldade persiste"),
                P("A autoajuda pode apoiar desafios do cotidiano, mas não precisa resolver tudo. O apoio profissional pode ser útil quando a situação afeta o sono, trabalho, estudo, relações ou autocuidado por bastante tempo; quando piora; ou quando você começa a abandonar atividades importantes. Não é preciso esperar até ficar insuportável."),
                H("Você não precisa ter um diagnóstico"),
                P("Basta descrever o que mudou e há quanto tempo isso acontece. Conforme as opções disponíveis, você pode começar com um profissional de atenção primária, psicólogo ou outro profissional qualificado. Se não souber a quem recorrer, pergunte a um serviço de saúde qual seria um primeiro passo."),
                H("Prepare um resumo curto"),
                P("Antes da conversa, anote alguns pontos: o que mais preocupa você, quando começou, como afeta o dia a dia e o que já tentou. Inclua perguntas sobre opções de apoio. Você não precisa contar tudo de uma vez; pode pedir explicações para termos desconhecidos e combinar um próximo passo."),
                H("Pedir ajuda já é uma ação"),
                P("Você não precisa provar que tentou o suficiente sozinho. Se marcar uma consulta ou iniciar a conversa parecer difícil, peça a alguém próximo que ajude a encontrar um contato ou fique com você. Se houver perigo imediato para você ou outra pessoa, contate o serviço de emergência local."),
            ]),

        new(
            ArticleIds.ScreeningNotDiagnosis,
            "Um questionário não é um diagnóstico",
            "O resultado pode iniciar uma conversa, não colocar um rótulo",
            "TipsAndUpdates",
            2,
            [
                H("O que um resultado pode mostrar"),
                P("Um questionário reúne respostas sobre experiências em um período definido e a perguntas específicas. A pontuação pode sugerir assuntos para conversar, mas não explica sozinha a causa do que você sente. Acontecimentos recentes, saúde, sono e a interpretação das perguntas podem influenciar as respostas."),
                H("O que a pontuação não determina"),
                P("O resultado não confirma nem descarta um diagnóstico e não substitui uma conversa com um profissional. Faixas ou cores pertencem àquela ferramenta e não são uma conclusão definitiva sobre você. Uma pontuação alta não define o que está “errado” com você; uma baixa não invalida dificuldades que afetam sua vida."),
                H("Use como anotação para conversar"),
                P("Se o resultado preocupar você, guarde-o com a data e pense no que estava acontecendo naquele período. Anote quais perguntas chamaram sua atenção e o que gostaria de perguntar a um profissional. Não é necessário repetir o questionário muitas vezes para obter um número específico."),
                H("Não mude o cuidado com base em uma pontuação"),
                P("Não comece, interrompa ou altere um tratamento somente por causa de uma pontuação no aplicativo. Converse com um profissional qualificado, que pode considerar as respostas no contexto. Se seu estado piorar de repente ou houver perigo imediato, não espere para refazer o questionário: procure ajuda urgente."),
            ]),
        MiniArticle(ArticleIds.SupportPlan, "Monte um plano breve de apoio", "Anote sinais, passos e contatos", "Escreva o plano quando tiver algum espaço para pensar. Anote alguns sinais iniciais de que as coisas estão ficando difíceis, o que já ajudou antes e um pequeno passo para a próxima hora. Inclua uma pessoa de confiança e uma forma concreta de contactá-la, além de profissionais relevantes e serviços locais de emergência. Confirme se os contactos estão atualizados e guarde o plano num lugar fácil de encontrar. Se quiser, partilhe-o com alguém de confiança e combinem que tipo de apoio seria útil. O plano é uma referência para momentos difíceis, não uma prova que precise seguir perfeitamente, e pode mudar conforme as suas necessidades."),
        MiniArticle(ArticleIds.CrisisSteps, "Se você não está seguro agora", "Conecte-se a ajuda em tempo real", "Se estiver em perigo imediato, pare de ler e tente chegar a um local mais seguro. Contacte o serviço de emergência local ou peça a uma pessoa específica que ligue por si. Pode dizer: «Não é seguro eu ficar sozinho. Estou em … Ligue para a emergência e fique comigo». Se for difícil falar, mostre esta mensagem a alguém por perto ou peça que fale por si. Informe a sua localização, se puder, e afaste-se da origem do perigo. Se não houver perigo imediato, mas recear que a situação piore, contacte hoje alguém de confiança ou um profissional de saúde."),
        MiniArticle(ArticleIds.MedicationWithClinician, "Converse com um profissional sobre medicamentos", "Não altere uma receita por conta própria", "Antes de contactar quem prescreveu ou um farmacêutico, anote o nome e a dosagem do medicamento, como o toma, quando a preocupação começou e o que observou. Inclua outros medicamentos ou suplementos, se for relevante, e escreva a pergunta mais importante. Pergunte o que fazer a seguir, que efeitos deve observar e quando procurar atendimento urgente. Não comece, interrompa, altere a dose nem tome o dobro de uma dose esquecida com base num artigo ou aplicativo; as orientações dependem do medicamento e da sua saúde. Se houver uma reação grave ou que piore rapidamente, contacte um serviço de saúde; se houver risco de vida, ligue para a emergência local. Leve a lista ou as embalagens à consulta."),
        new(
            ArticleIds.DeadlineConversation,
            "Se o prazo estiver ameaçado, avise cedo",
            "Compartilhe os fatos, uma estimativa realista e opções",
            "TipsAndUpdates",
            2,
            [
                P("Quando um prazo corre risco, a preocupação pode levar você a ficar em silêncio ou prometer mais do que consegue entregar. Avise assim que perceber o risco, mesmo que ainda não possa indicar uma nova data certa; um aviso antecipado dá tempo para ajustar o plano. Antes de falar, confira o que está pronto, o que falta, de quais pessoas ou materiais o trabalho depende e como o atraso afeta os outros. Separe fatos conhecidos de suposições. Se o prazo já passou, diga isso claramente e reconheça sua parte sem se diminuir nem escrever uma longa defesa."),
                H("Ofereça opções viáveis"),
                P("Diga brevemente o que está pronto, o que falta, sua estimativa realista e as opções possíveis. Por exemplo: “As partes 1 e 2 estão prontas; ainda preciso revisar a 3. Acredito que precisarei de mais dois dias úteis. Posso enviar hoje a parte concluída ou tudo na quinta-feira. Qual opção funciona melhor?”. Ofereça apenas opções que realmente possa cumprir e combinar com as pessoas envolvidas. Se ainda não conseguir estimar com segurança, diga isso e informe quando poderá dar uma previsão mais clara."),
                H("Confirme o combinado"),
                P("Confirme qual opção foi escolhida, o que exatamente será entregue, quem precisa saber e quando você dará a próxima atualização. Se a data depender de uma resposta ou entrega, combine um aviso intermediário em vez de tratar essa dependência como certa. Se surgir um novo risco, avise cedo e proponha um plano atualizado, sem esperar perder também a segunda data. Não recupere o atraso abrindo mão do sono ou de outras necessidades básicas. Se isso acontecer com frequência, avalie separadamente o volume da tarefa, os recursos disponíveis e as prioridades. Assim você melhora o processo sem transformar a situação em culpa pessoal.")
            ]),
        new(
            ArticleIds.DifficultMessageReply,
            "Faça uma pausa antes de responder a uma mensagem difícil",
            "Decida primeiro o que quer alcançar com a resposta",
            "TipsAndUpdates",
            2,
            [
                P("Uma mensagem ríspida ou ambígua pode dar vontade de responder na hora. Se não houver urgência prática, dê um tempo a si mesmo. Separe as palavras exatas da intenção que você imaginou: o texto pode parecer frio, mas sozinho nem sempre explica o motivo. Espere até saber o que quer que sua resposta faça."),
                H("Escolha o objetivo e o formato"),
                P("Você pode querer esclarecer um fato, estabelecer um limite, comunicar uma decisão ou adiar a conversa. Escreva um rascunho e retire o que só aumentaria a discussão. Por exemplo: “Vi sua mensagem. Respondo à pergunta amanhã” ou “Posso conversar sobre isso sem insultos”. Para um assunto complexo, uma ligação ou conversa presencial pode ser melhor que mensagens, se for seguro."),
                H("Proteja-se e guarde o que for importante"),
                P("Se a mensagem tiver ameaças, assédio ou coerção, você não precisa responder nem manter contato. Guarde informações necessárias, use opções de bloqueio ou denúncia e procure apoio. Se houver ameaça imediata, vá para um lugar seguro e contate os serviços de emergência ou alguém de confiança.")
            ]),
        new(
            ArticleIds.CancelPlans,
            "Cancele os planos com clareza e cuidado",
            "Avise cedo e compartilhe só o que quiser",
            "TipsAndUpdates",
            2,
            [
                P("Às vezes é preciso mudar os planos por saúde, circunstâncias ou falta de energia. Avise a outra pessoa assim que puder, especialmente se ela já estiver contando com o encontro. Diga claramente qual plano está cancelando e quando; um “talvez eu não consiga ir” deixa a outra pessoa sem saber o que esperar. Por exemplo: “Desculpe avisar tão tarde, mas não vou conseguir ir hoje”. Você pode guardar o motivo para si; uma mensagem clara e curta não precisa de uma longa explicação."),
                H("Sugira outra data se realmente quiser"),
                P("Sugira uma nova data se realmente quiser se encontrar e puder se planejar. Se ainda não tiver certeza, diga isso com clareza: “Quero ver você, mas ainda não posso prometer um dia. Vou conferir minha agenda e escrevo amanhã”. Reconheça um transtorno concreto, como a outra pessoa ter reservado a noite ou comprado ingressos. Se houver despesas ou uma reserva compartilhada, conversem com calma sobre uma solução prática. Não prometa uma nova data nem uma compensação só por culpa; a outra pessoa pode ficar decepcionada ou não querer remarcar."),
                H("Priorize segurança e bem-estar"),
                P("Se está cancelando porque a situação não parece segura, você não precisa comparecer para facilitar a vida de outra pessoa nem explicar sua decisão em detalhes. Escolha uma forma de avisar que não aumente o risco; alguém de confiança pode transmitir a mensagem. Se teme pressão ou ameaças, não se encontre a sós e procure apoio. Se os cancelamentos forem frequentes e isso preocupar você, pense no que está dificultando sem se culpar: encontros mais curtos, um local mais conveniente ou combinar com antecedência que é possível remarcar podem ajudar.")
            ]),
    ];
}
