# IA dos moradores

Guia da inteligência dos NPCs do RECLAIM: como cada morador decide o que fazer, quais cenários existem, como testar cada um e onde entram os modelos 3D.

O código fica em `Assets/Scripts/Settlement/AI` (namespace `Reclaim.Settlement.AI`). Os números ficam em dois assets de `Assets/Resources`:

| Asset | O que tem |
|---|---|
| `SettlementSettings` | O que existe no mundo: prefabs de homem, mulher, criança, cachorro, barraca, fogueira, túmulo e carga; horários de trabalho e sono; regras de obra |
| `CitizenAISettings` | Como os moradores se comportam: prioridades, rotina, calor, energia, luto, greve, eficiência, movimento, obras, animação, nomes e depuração |

Os dois são criados sozinhos quando a Unity abre o projeto. Se sumirem, use **Reclaim > Criar configuração do assentamento** e **Reclaim > Criar configuração da IA dos moradores**.

## Como o morador decide

Cada morador tem um cérebro por prioridade (`CitizenBrain`). A cada 0,75 s de jogo ele pergunta a cada comportamento "o quanto você quer rodar agora", de 0 a 1, e roda o maior. O comportamento atual só é trocado quando outro supera por uma margem (`Switch Margin`), quando o atual deixa de valer (prioridade zero, por exemplo o expediente acabou) ou quando a rotina termina.

Algumas tarefas são protegidas: carregar madeira ou sucata até a oficina e chegar ao acampamento. Elas só cedem para algo urgente (acima de `Urgent Priority`, como o abrigo do frio extremo).

A rotina de cada comportamento roda no `CitizenTaskRunner`, que é uma corrotina própria. Quando o cérebro troca de comportamento, a rotina é cortada na hora e os blocos `finally` liberam o que estava reservado (árvore, monte de sucata, vaga na obra, lugar na fogueira). Por isso não sobra árvore "presa" nem construtor fantasma.

## Comportamentos

Em empate de prioridade vale a ordem da tabela.

| Comportamento | Quando | Prioridade padrão | O que faz |
|---|---|---|---|
| Chegar | Família nova vinda de evento | 1,00 | Entra pela borda do mapa e caminha até a barraca |
| Partir | Família saiu da colônia com gente viva | 1,00 | Caminha até a borda do mapa e some |
| Abrigar | Temperatura abaixo de -24 °C ou alerta pedido por evento | 0,97 | Corre para casa ou barraca e fica dentro |
| Se aquecer | Calor corporal abaixo de 35 | 0,65 a 0,96 | Vai à fogueira (ou casa, se for mais perto) até passar de 85 |
| Dormir | Noite (crianças a partir das 20h) | 0,90 | Dorme dentro de casa ou da barraca |
| Cochilar | Energia abaixo de 12 fora da noite | 0,72 | Dorme até recuperar 45 de energia |
| Ficar de cama | Família doente e o morador sorteado para ficar de cama | 0,80 | Fica em casa e não trabalha até a família curar |
| Luto | Morte na família | 0,70 | Visita o túmulo de tempos em tempos durante um dia |
| Comer | 12h e 19h, se houver comida no estoque | 0,65 | Come em casa ou na fogueira; longe de tudo, come onde está |
| Trabalhar | Adulto com ofício, no expediente, sem greve e sem exaustão | 0,60 | Ciclo do ofício: lenhador, catador, plantador, construtor, cientista ou estudante |
| Greve | Trabalhador com moral da família abaixo de 20, sorteado na manhã | 0,55 | Passa o expediente parado na fogueira |
| Ajudar na obra | Adulto sem ofício, do início do expediente até uma hora antes de dormir, com obra aberta | 0,62 | Busca material no armazém, leva à obra e constrói |
| Ir à escola | Criança, no expediente, com escola pronta | 0,45 | Entra na escola e ganha conhecimento até se formar |
| Conversar | Adulto, do fim do expediente até a hora de dormir | 0,40 | Fica em roda na fogueira |
| Brincar | Criança, de dia | 0,40 | Corre atrás de outra criança ou brinca perto da fogueira |
| Andar por perto | Sempre | 0,15 | Anda perto de casa e para um pouco |

O calor obedece a uma curva: quanto mais frio, maior a prioridade. Perto de zero ela passa do sono. Na prática, quem dorme em barraca num inverno muito forte acorda de madrugada e vai para a fogueira, e quem já tem casa não passa por isso.

## Estado de cada morador

| Estado | Faixa | Sobe com | Cai com |
|---|---|---|---|
| Calor corporal | 0 a 100, por minuto de jogo | Fogueira, casa, barraca (pouco), tempo ameno | Frio abaixo da tolerância da família, ao ar livre |
| Energia | 0 a 100, por hora do relógio | Sono, ficar de cama, abrigo | Trabalho (mais), estar acordado (menos) |

Além disso: de cama, em greve, de luto, chegando, partindo e a carga nas costas.

A eficiência no trabalho junta fome, saúde e moral da família com o calor e a energia do morador, e cai mais com doença. Ela divide o tempo de corte, coleta, plantio e obra. Uma família faminta e doente trabalha visivelmente mais devagar. A velocidade de andar também muda: doente e exausto andam mais devagar, com frio andam mais rápido, e na estrada todos andam 25% mais rápido.

A IA não mexe na simulação. Fome, saúde, moral e frio continuam sendo do `NeedsSystem`; os moradores mostram esse estado e trabalham pior ou melhor por causa dele. Assim nada é contado duas vezes.

## Construção em três etapas

Com `Construction Needs Workers` ligado no `SettlementSettings`, a obra só avança com construtores. Os três estágios continuam os mesmos (fundação, estrutura a partir de 50% e concluída), só que o progresso vem do trabalho.

Antes de construir, o material precisa chegar. O custo sai do estoque no clique, mas os construtores buscam a carga no Armazém mais próximo (ou na pilha de suprimentos do acampamento, que fica a 15 m do centro, antes do primeiro armazém), até 10 unidades por viagem (`Carry Capacity`), e entregam no canteiro. A obra só avança até a fração entregue. Se um construtor é interrompido no caminho, a carga volta a ficar disponível para outro buscar. Desligue `Builders Carry Materials` no `SettlementSettings` para pular essa etapa.

Cada obra abre um canteiro com vagas em volta da pegada. Cada célula do grid tem 3 m (`GridManager > Cell Size`), então uma casa 2x2 fica com cerca de 5,4 m de lado, na escala de moradores de 1,75 m. Uma casa 2x2 aceita 3 construtores (`Builders Per Cell` e `Min Builders Per Site`). Um construtor com eficiência total constrói no tempo do `BuildingData`; dois constroem no dobro da velocidade. A barra sobre a obra mostra os segundos que faltam no ritmo atual e quantos construtores estão nela, ou "sem construtores" quando ninguém está trabalhando.

Quem constrói: os construtores designados na Oficina (novo ofício, até 3) e, com `Idle Adults Help Build` ligado, qualquer adulto sem ofício, do início do expediente até uma hora antes de dormir (`IsBuildDaylight`). Como o expediente inteiro dura só 20 s reais, os voluntários aproveitam também o fim da tarde, e a prioridade deles (0,62) fica acima da conversa na fogueira. Quem está em trabalho físico (obra, carregar material, corte, coleta, plantio) perde calor pela metade do ritmo normal ao ar livre. No começo da partida todo mundo está sem ofício, então as primeiras casas sobem com os voluntários.

Desligando `Construction Needs Workers`, a obra volta a subir sozinha com o tempo, como antes.

## Lugares

A fogueira nasce no centro do acampamento. Ela aquece, serve a refeição de quem não tem casa e é onde todos conversam à noite e onde os grevistas ficam. Ocupa as células do grid embaixo dela.

O cemitério fica a 26 m do centro, na diagonal. Cada morte vira um túmulo em fileiras, e o túmulo ocupa a célula para ninguém construir em cima.

Qualquer construção pode virar ponto de calor ou de encontro pelo `BuildingData`, na seção Moradores: `Provides Warmth` (fogueira, braseiro) e `Is Gathering Place` (praça, refeitório). Quando a obra termina, os moradores passam a usar o lugar. Dá para criar uma "Fogueira" construível só com um BuildingData novo e o modelo 3D.

As casas agora têm `Family Capacity`. A casa simples abriga 1 família e a casa grande abriga 4, como no GDD. Se o jogador desfaz uma casa (Z) depois da mudança, as famílias voltam para barracas.

## Caminho

O `GridPathfinder` calcula o caminho no grid: construções bloqueiam, estrada custa menos (então os moradores preferem a estrada) e diagonais não cortam quina de construção. Quando a linha reta está livre, nem roda a busca; como a floresta e a sucata ficam em campo aberto, isso é a maioria das viagens. Se o morador fica parado mais de 2,5 s, recalcula o caminho; depois de 3 tentativas, desiste e o cérebro escolhe outra coisa.

## Cenários e como testar

Durante o Play, selecione o objeto **Assentamento > IA dos moradores** na Hierarchy. No Inspector, o menu de três pontinhos do componente `CitizenDirector` tem atalhos de teste. Aperte **F3** para ver, acima de cada morador, o que ele está fazendo, o calor e a energia, e um resumo por atividade no canto da tela. Clique num morador (sem ferramenta ativa) para abrir o painel dele.

| Cenário | Como provocar | O que deve acontecer |
|---|---|---|
| Primeiro dia | Iniciar a partida | Famílias nas barracas em volta da fogueira, crianças brincando, adultos andando por perto, cachorros seguindo um dono |
| Mutirão | Colocar a Oficina | Adultos sem ofício vão à pilha de suprimentos, levam a carga nas costas até a obra e constroem; a Oficina passa pelos três estágios |
| Casa bloqueada | Clicar em Casa simples antes de Oficina e Armazém | Cartão apagado e aviso "Requer Oficina, Armazém" |
| Imigração | Casa grande pronta com vaga | Em algumas horas de jogo, uma família chega pela borda do mapa e se muda para a vaga |
| Pesquisa | Laboratório pronto, Cientistas designados, aba Pesquisa | Cientistas entram no laboratório, a barra de pesquisa sobe, ao concluir a Casa de tijolo é liberada |
| Escola | Escola pronta | Crianças vão à aula no expediente; Estudantes designados se formam e o aviso aparece |
| Obra parada | Designar todos os adultos em ofícios e colocar uma obra | A barra mostra "sem construtores" até alguém ser designado como Construtor |
| Mudança | Terminar uma casa | Uma família (quatro, na casa grande) sai da barraca, aviso de moradia, a barraca some |
| Expediente | Designar lenhador e catador na Oficina | Saem às 7h, cortam, levam a carga nas costas e voltam às 17h |
| Refeição | Esperar 12h ou 19h | Quem está perto vai à fogueira ou para casa; quem está longe come onde está |
| Noite | Esperar 21h | Todos entram em casa ou na barraca e somem de vista; crianças entram às 20h |
| Frio | Perfil de clima mais frio ou inverno avançado | Calor caindo no F3, moradores indo à fogueira, trabalho mais lento |
| Nevasca | Atalho "Testar: nevasca" | Todos correm para dentro e ficam até o alerta passar |
| Doença | Atalho "Testar: doença numa família" | Parte da família fica de cama em casa, o resto anda mais devagar |
| Morte | Atalho "Testar: morte de um morador" | Túmulo no cemitério, aviso com o nome, a família larga o trabalho para visitar o túmulo |
| Família extinta | Deixar uma família morrer de fome | Um túmulo por membro e alguns vizinhos vão ao enterro |
| Greve | Atalho "Testar: greve geral", ou moral abaixo de 20 | Trabalhadores ficam parados na fogueira no expediente, aviso de moral baixa |
| Migrantes | Arrastar um FamilyPreset em `Test Migrant Preset` e usar o atalho | A família aparece na borda do mapa e caminha até uma barraca nova |
| Nascimento | Família saudável e com moral alta | Uma criança nova aparece em casa, aviso com o nome |
| Desfazer casa | Z logo depois da mudança | A família volta para uma barraca |

## Onde entram os modelos 3D

Tudo funciona com modelos simples gerados por código. Quando você tiver os modelos, é só arrastar:

| Onde | Campo | Observação |
|---|---|---|
| `SettlementSettings` | Man, Woman, Child, Dog Prefab | O modelo vira filho do objeto do morador. Pivô nos pés, frente no +Z |
| `SettlementSettings` | Tent Prefab | Frente da barraca no +Z (ela é girada para a fogueira) |
| `SettlementSettings` | Campfire Prefab | Centro no meio da fogueira. Pode ter luz própria |
| `SettlementSettings` | Grave Prefab | Frente no +Z |
| `SettlementSettings` | Wood Bundle, Scrap Bundle Prefab | Carga nas costas, posicionada a 1,25 m de altura |
| `BuildingData` | Foundation, Mid, Completed Stage Prefab | Os três estágios da obra |

Para as animações, o Animator do modelo recebe os parâmetros pelos nomes do `CitizenAISettings` (seção Animação). Os padrões batem com o "Crafter Animation Controller FREE" que já está no projeto: `Velocity` (float), `Moving` (bool) e os gatilhos de corte, coleta e plantio. Parâmetro que o controller não tem é ignorado. A versão FREE desse pacote só traz as animações de parado, andar e carregar, então os gatilhos de corte e plantio só vão ter efeito com um pacote que tenha esses clipes. Sem Animator, o morador balança ao andar para não parecer que desliza.

### Moradores do Blender

Os quatro adultos (dois homens e duas mulheres) e as duas crianças (menino e menina, por volta de 1,2 m) foram feitos no Blender com o MPFB e ficam em `Art/Blender/NPCs_Moradores.blend`, fora de `Assets`. O FBX de cada um vai para `Assets/Art/Characters/NPCs`, com rig Mixamo (Humanoid no Unity) e texturas em `Textures`. Só os adultos levam machado e martelo presos ao osso da mão direita.

As crianças usam as mesmas animações dos adultos pelo Humanoid, num controlador próprio (`NPC_Crianca.controller`) em que o passo acelera mais cedo, porque a perna menor cobre menos chão por ciclo.

O cachorro (`NPC_Cachorro.fbx`) está no mesmo `.blend`, com rig próprio (Generic no Unity) e três animações: `Dog_Idle`, `Dog_Trot` (casa com 1,5 m/s e acelera com a velocidade) e `Dog_Lie`. O `DogWanderer` mede a velocidade e manda `Speed` e `Resting` para o `NPC_Cachorro.controller`, e o cachorro deita quando chega à fogueira à noite ou no abrigo.

Animações (iguais nos quatro, em 30 fps e sem deslocamento da raiz): `Idle`, `IdleCarry`, `Walk`, `WalkCarry`, `Chop` (lenhador), `Hammer` (construtor), `Pickup` (catador e carga) e `Plant` (plantador). O ciclo de caminhada casa com 2,2 m/s. O estado de andar usa `Velocity` como multiplicador de velocidade, então o passo acompanha o morador.

Depois de exportar do Blender, rode **Reclaim > NPCs > Montar moradores do Blender**. O menu configura os FBX, cria os materiais URP pelo `npc_materials.json`, gera `NPC_Morador.controller`, salva os prefabs em `Prefabs` e preenche `Man Variants`, `Woman Variants`, `Child Variants` e `Dog Prefab` no `SettlementSettings`. Cada morador sorteia uma das variações. Também preenche `Carrying Parameter` com `Carrying` no `CitizenAISettings`, para a pose de carga entrar. O `CitizenTools` mostra o machado só no estado `Chop` e o martelo só no `Hammer`.

## Ponto de atenção: escala de tempo

Um dia de jogo dura 48 s na velocidade 1x, então o expediente inteiro são 20 s reais. Um morador anda 2,2 m/s: ir a uma árvore a 60 m e voltar leva quase um expediente. Por isso o calor corporal e as permanências (refeição, visita ao túmulo) usam segundos de jogo, e não horas do relógio. Só a agenda (trabalho, sono, refeição) segue o relógio.

Se na prática os ciclos de trabalho parecerem curtos demais, os ajustes ficam em `SimulationClock > Seconds Per Tick` (mais tempo por dia) ou na velocidade dos moradores no `SettlementSettings`. Vale decidir isso jogando, antes de balancear produção de madeira e sucata.

## Arquivos

| Arquivo | Papel |
|---|---|
| `Settlement/Citizen.cs` | Estado do morador, movimento, calor, energia e execução da rotina |
| `AI/CitizenBrain.cs` | Escolha do comportamento e lista dos comportamentos |
| `AI/CitizenTaskRunner.cs` | Corrotina própria, interrompível |
| `AI/*Behaviour.cs` | Um arquivo por comportamento |
| `AI/WorkRoutines.cs` | Ciclos de lenhador, catador, plantador e construtor |
| `AI/CitizenDirector.cs` | Greve, enterro, luto, avisos, sobrenomes, F3 e atalhos de teste |
| `AI/CitizenInspectorPanel.cs` | Painel do morador |
| `AI/CitizenAnimator.cs` | Ponte com o Animator |
| `AI/GatheringPoint.cs`, `SettlementPlaces.cs`, `Cemetery.cs` | Fogueira, pontos de encontro e cemitério |
| `Grid/GridPathfinder.cs` | Caminho no grid |
| `Work/ConstructionSite.cs` | Vagas de construtor e material de cada obra |
| `Settlement/HousingRegistry.cs` | Quem mora em cada casa e vagas livres |
| `Settlement/ImmigrationSystem.cs` | Chegada de famílias atraídas por casa livre |
| `Research/*` | Árvore de conhecimento e progresso da pesquisa |
| `UI/World/*` | Painel da construção, painel de pesquisa e kit de UI |
| `Settlement/SettlementNotices.cs` | Avisos para a HUD |

Para criar um comportamento novo: uma classe que herda de `CitizenBehaviour`, com `Score` e `Run`, acrescentada na lista do `CitizenBrain`, e a prioridade dela no `CitizenAISettings`. Estado do morador fica no `Citizen`, nunca no comportamento, porque as instâncias são compartilhadas.
