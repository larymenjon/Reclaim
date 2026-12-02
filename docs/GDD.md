# RECLAIM · Game Design Document

Versão 2.0 · outubro de 2026 · documento vivo, atualizado a cada marco concluído.

Autora: Laryssa Aguiar Menjon (design, programação, UI/UX). Projeto solo.

> "O peso de liderar não está no concreto das calçadas, mas nas vidas de quem caminha sobre elas."

## 1. Identidade

| Campo | Valor |
|---|---|
| Título | RECLAIM |
| Frase | Reconstrua o mundo. Pague o preço. |
| Gênero | City builder de sobrevivência com dilemas morais |
| Câmera | 3D isométrica livre (referências: Manor Lords, Farthest Frontier, Frostpunk) |
| Engine | Unity 6.6 (6000.6), URP, Input System novo |
| Plataforma | PC (Windows) na Steam |
| Público | Quem gosta de construir e administrar e quer que as decisões tenham peso humano |
| Fase | Alpha em produção |

### 1.1 Conceito

O jogador lidera um grupo de famílias sobreviventes num mundo que colapsou. O objetivo é transformar um acampamento frágil numa colônia que atravessa o inverno. A proposta central é que nenhuma escolha seja puramente matemática: racionar água salva o estoque, mas quebra a moral de uma família; aceitar migrantes traz braços e mais bocas.

Fantasia do jogador: "quero sentir que estou reconstruindo o mundo do zero e que cada decisão pode salvar ou condenar minha cidade".

### 1.2 Pilares

1. **Peso emocional.** Toda decisão tem custo humano visível nas famílias.
2. **Escassez administrada.** Recurso nunca sobra por acaso; o estoque é medido em dias de reserva.
3. **O clima é o inimigo.** No alpha a pressão vem do frio, da seca e da falta de suprimentos, não de combate.
4. **Crescimento orgânico.** A colônia cresce como uma comunidade, não como uma árvore de upgrades.
5. **Narrativa emergente.** As histórias nascem da simulação e dos dilemas, não de roteiro fixo.

### 1.3 O que mudou desde a v1

- Hordas de zumbis, defesa, munição e milícia saem do alpha. A tensão crescente vem das estações e da escassez.
- A equipe agora é só a autora. O escopo foi cortado para caber em uma pessoa usando assets prontos.
- O ano tem 80 dias, divididos em quatro estações de 20 dias, para casar com o redesign da HUD.
- A arquitetura de código foi unificada (seção 11). Dados que antes estavam escondidos no código viraram assets editáveis.
- A UI segue o design system "RECLAIM · Design System e Telas" no Figma.

## 2. Loop principal

```mermaid
graph LR
    A[Coletar e construir] --> B[Famílias consomem e crescem]
    B --> C[Estação aperta: frio, seca, escassez]
    C --> D[Evento com dilema]
    D --> E[Escolha com custo]
    E --> F[Colônia resiste ou entra em colapso]
    F --> A
```

**Minuto a minuto:** posicionar construções, abrir estradas, acompanhar a reserva de comida e água, responder a eventos.

**Dia a dia:** o relógio avança em ticks (96 por dia). A cada tick as famílias consomem, a moral reage e o diretor de eventos avalia se algo acontece. No início de cada dia é verificada a condição de derrota por moral.

**Estação a estação:** a temperatura média muda. O inverno é o teste de cada ano; primavera e verão são as janelas para estocar.

## 3. Escopo do alpha

| Entra no alpha | Fica para depois |
|---|---|
| Construção em grid com 3 estágios de obra e desfazer | Hordas, muros, torres, munição, milícia |
| Estradas com curva, ocupando o grid | Moeda, comércio e cidades rivais (seção 21) |
| Floresta com corte automático e regeneração | Expedições com equipe e mapa |
| Famílias com fome, saúde, moral, doença, nascimento e morte | Rede elétrica e efeitos de hospital, mercado e posto |
| Clima por estação e frio afetando saúde e moral | Comércio com caravanas |
| Esperança coletiva da colônia | Save e load em arquivo |
| Eventos com dilema e escolhas com custo | Minimapa |
| Produção básica: poço e horta (próximo marco) | Diplomacia entre colônias |
| HUD do redesign do Figma | Modo sandbox |
| Novo Jogo: líder, mapa, dificuldade, cidade e bandeira | Território e guerra (seção 21.3) |
| Moradores com IA, obra feita por construtores, imigração por casa livre | |
| Árvore de conhecimento com escola, laboratório e cientistas | |

## 4. Tempo, estações e clima

| Item | Valor | Onde ajustar |
|---|---|---|
| Ticks por dia | 96 | `SimulationClock` |
| Segundos reais por tick em 1x | 0,5 (um dia dura 48 s) | `SimulationClock` |
| Velocidades | Pausa, 1x, 2x, 4x | `SimulationClock`, botões da HUD |
| Hora inicial da partida | 07:00 | `SimulationClock` |
| Ano | 80 dias: inverno, primavera, verão, outono, 20 dias cada | `SimulationClock` |
| Fases do dia | madrugada até 05:00, amanhecer 05:00, dia 07:00, entardecer 18:00, noite 20:00 | `DayNightCycle` |

A velocidade é aplicada em `Time.timeScale`. Assim obras, corte de árvores e animações param junto com a pausa, enquanto câmera e UI usam tempo não escalado e continuam respondendo.

A partida começa no inverno. É proposital: o primeiro inverno ensina o jogo sob pressão e a primavera vem como alívio.

### 4.1 Temperatura

Cada mapa tem um `ClimateProfile` com a média de cada estação. A transição entre estações é suave e a variação diária segue um cosseno, com a hora mais fria às 05:00.

| Estação | Média do perfil padrão |
|---|---|
| Inverno | -10 °C |
| Primavera | 4 °C |
| Verão | 18 °C |
| Outono | 3 °C |

Variação diária padrão: 8 °C entre a hora mais fria e a mais quente.

## 5. Recursos

| Recurso | Tipo | Exibição na HUD | Início | Capacidade | Fonte no alpha | Consumo |
|---|---|---|---|---|---|---|
| Comida | Consumível | dias de reserva | 400 | 600 | Horta (próximo marco), eventos | 1 por morador por dia |
| Água | Consumível | dias de reserva | 450 | 700 | Poço (próximo marco), eventos | 1,2 por morador por dia |
| Madeira | Material | unidades | 120 | 500 | Floresta | Construções |
| Sucata | Material | unidades | 120 | 500 | Ruínas e eventos | Construções |
| Combustível | Material | unidades | 60 | 200 | Eventos (carvoaria depois) | Aquecimento (próximo marco) |
| Remédios | Material | unidades | 10 | 50 | Eventos | Tratamento de doença (próximo marco) |

Dias de reserva = estoque / consumo diário da população atual. Abaixo de 3 dias o contador entra no estado Baixo (vermelho).

Todos os valores estão nos assets de `Assets/Data/Config/Recursos`. O `ResourceStock` é a única fonte de verdade: construção, floresta, famílias e eventos passam por ele.

> Sem horta e poço, as reservas iniciais duram cerca de 15 dias para 7 famílias. Isso é esperado até o marco de produção.

## 6. Construção

- Grid quadrado sincronizado com o terreno; rotação em 4 direções com R.
- Custo em madeira e sucata cobrado no clique. Sem recursos, o fantasma fica vermelho e a construção é recusada.
- Três estágios visuais: fundação (início), estrutura (a partir de 50% do progresso) e concluída. Sem modelos de estágio, a obra sobe do chão até a altura final. Barra de progresso no mundo, com tamanho fixo na tela, os segundos que faltam e quantos construtores estão na obra.
- A obra só avança com construtores (`SettlementSettings > Construction Needs Workers`). Cada obra tem vagas em volta da pegada (casa 2x2: 3 construtores). Constroem os Construtores designados na Oficina e, no expediente, os adultos sem ofício. Desligando a opção, a obra sobe sozinha com o tempo.
- O tamanho no mundo vem do `Size` do BuildingData: o modelo (preview e todos os estágios) é ajustado à pegada, com `Footprint Fill` controlando a folga. Desligue `Fit To Footprint` para usar a escala original do modelo.
- Árvores dentro da área são cortadas e a madeira entra no estoque.
- Z desfaz a última construção e devolve o custo.
- Botão direito cancela a ferramenta.

### 6.1 Catálogo do alpha

| Construção | Tamanho | Madeira | Sucata | Função | Status |
|---|---|---|---|---|---|
| Casa pequena | 2x2 | 10 | 25 | Abriga 1 família | Asset existe |
| Casa grande | 2x2 | 40 | 25 | Abriga 4 famílias (`Family Capacity`) | Asset existe |
| Armazém | 2x2 | 10 | 5 | Aumenta a capacidade de estoque | Asset existe, efeito no próximo marco |
| Indústria | 2x2 | 20 | 15 | Reservado para produção | Asset existe, sem função ainda |
| Poço | 1x1 | 0 | 8 | Produz água com trabalhador | Próximo marco |
| Horta | 3x3 | 8 | 0 | Produz comida com trabalhador | Próximo marco |
| Barraca | 1x1 | 5 | 0 | Abrigo de emergência, 1 família | Próximo marco |

### 6.2 Estradas

Estilo Manor Lords. O jogador clica para colocar pontos e a estrada é uma curva suave (Hermite) entre eles. **Clicar e arrastar** ao colocar um ponto fixa a direção em que a estrada passa por ele (uma alça mostra a direção); sem arrastar, a curva se ajusta sozinha. Confirma no botão do martelo ou com Enter. Botão direito remove o último ponto; sem pontos, sai da ferramenta. A preview fica vermelha quando a estrada atravessa uma construção. A estrada pronta ocupa as células cobertas pela largura e não pode atravessar construções.

### 6.3 Começo do jogo, moradores e trabalho

- A colônia começa com as famílias em **barracas dispostas em círculo no meio do mapa**, sem casa. Pendências: uma casa por família, armazém e oficina, mais um lenhador e um catador designados. Elas aparecem na lista do canto da tela e não travam a simulação.
- Cada família vira moradores visíveis: homem, mulher e crianças. Cachorros circulam pelo acampamento sem função (figurativos).
- Moradores têm **autonomia** guiada por prioridades (seção 6.4): trabalham no expediente (padrão 7h às 17h), comem às 12h e 19h, se aquecem na fogueira, conversam à noite, dormem, ficam de cama quando a família adoece, fazem luto e entram em greve com moral muito baixa.
- O jogador **designa** o trabalho: com nenhuma ferramenta ativa, clica numa construção de trabalho pronta e aumenta ou diminui cada ofício. A oficina oferece Lenhador (2), Catador de sucata (2), Plantador (1) e Construtor (3), definidos em `BuildingData.Job Slots`.
- Ofícios: o lenhador derruba a árvore mais próxima e leva a madeira à oficina; o catador recolhe montes de sucata e escombros do mapa e leva à oficina; o plantador replanta tocos; o construtor trabalha nas obras abertas.
- Clicar num morador (sem ferramenta ativa) abre o painel dele: nome, família, o que está fazendo, ofício, moradia, calor, energia e as necessidades da família.
- Quando uma casa fica pronta, famílias sem casa se mudam até lotar a capacidade e as barracas somem. A pendência inicial passa a ser "famílias com casa".
- Prefabs: `Assets/Resources/SettlementSettings` tem os espaços de homem, mulher, criança, cachorro, barraca, fogueira, túmulo e carga nas costas (e árvore, toco, muda, monte de sucata). Campo vazio usa um modelo simples gerado por código.

### 6.4 IA dos moradores

Cada morador escolhe a cada 0,75 s o comportamento de maior prioridade: chegar, partir, abrigar, se aquecer, dormir, ficar de cama, luto, comer, trabalhar, greve, ajudar na obra, conversar, brincar e andar por perto. Tem calor corporal e energia próprios, anda pelo grid preferindo estradas e trabalha mais devagar quando a família está com fome, doente ou desmotivada. A IA só mostra e reage ao estado da simulação; quem decide fome, saúde, moral e frio continua sendo o `NeedsSystem`.

A fogueira no centro do acampamento aquece e reúne os moradores. Mortes viram túmulos no cemitério e a família faz luto. Migrantes chegam caminhando pela borda do mapa. Construções podem virar ponto de calor ou de encontro pelo `BuildingData`.

Números em `Assets/Resources/CitizenAISettings`. F3 mostra o que cada morador está fazendo. Detalhes, cenários e testes em [IA_NPCS.md](IA_NPCS.md).

### 6.5 Progressão e requisitos

A colônia cresce em degraus. Cada construção pode exigir outras construções prontas, um número mínimo de casas e pesquisas (`BuildingData > Requisitos`). Sem cumprir, o cartão fica apagado na doca e, ao clicar, o aviso rápido diz o que falta.

| Degrau | Construções | Requisito |
|---|---|---|
| 1. Sobreviver | Oficina (sucata e lenha), Armazém, Fogueira | Nenhum |
| 2. Abrigar | Casa simples, Casa grande | Oficina e Armazém prontos (casa grande: mais 1 casa) |
| 3. Organizar | Escola, Laboratório | 1 casa pronta |
| 4. Civilizar | Casa de tijolo, Hospital, Supermercado, Posto de combustível, Painel solar, Praça | Pesquisa correspondente (seção 20) e, em alguns, número de casas |
| 5. Cidade | Shopping, estádio, prédios públicos, decoração | Engenharia civil e pesquisas futuras |

### 6.6 Obra com logística

Toda construção passa por fundação, estrutura e conclusão, e só avança com gente trabalhando. O custo sai do estoque no clique (é o que permite desfazer com devolução), mas o material precisa chegar à obra: os construtores buscam no Armazém mais próximo (ou na pilha de suprimentos do acampamento, antes do primeiro armazém), levam até 10 unidades por viagem nas costas e entregam no canteiro. A obra só avança até a fração de material entregue. Uma casa simples (35 unidades) leva 4 viagens; com o tempo de obra de 10 s, a casa fica pronta em algo entre 30 s e um minuto, conforme a distância do armazém e quantos ajudam.

Constroem os Construtores designados na Oficina e, no expediente, qualquer adulto sem ofício. Sem gente livre, a obra para e o painel da construção avisa.

### 6.7 Imigração

Sobreviventes na estrada procuram uma cidade com casa disponível. A cada 6 horas de jogo, se alguma casa pronta tem vaga (`Family Capacity`) e a esperança da colônia está acima de 25, há 50% de chance de uma família chegar. Ela entra pela borda do mapa, caminha até a casa com vaga e se muda. Sem casa livre, ninguém vem. Números em `SettlementSettings > Imigração`.

## 7. Floresta

| Estado | Descrição |
|---|---|
| De pé | Pode ser cortada |
| Cortada | Toco; fica assim até um plantador replantar |
| Crescendo | Muda que cresce sozinha até ficar de pé de novo |

As árvores são espalhadas ao iniciar a partida, em clareiras e esparsas, longe do acampamento. O corte é feito pelos lenhadores designados (a contagem automática por população foi desligada) e mostra "+N madeira" no mundo. Sucata e escombros também nascem espalhados e são recolhidos pelos catadores. Em volta do mapa há um anel de montanhas procedurais e névoa: o limite existe, mas o fim do mundo não aparece.

## 8. Famílias e necessidades

A população é organizada em famílias, com atributos de 0 a 100.

| Atributo | Efeito quando piora |
|---|---|
| Fome | Acima de 60 a saúde começa a cair |
| Saúde | Abaixo de 12 há chance de morte de membros |
| Moral | Média abaixo de 5 por 3 dias seguidos leva à derrota |
| Doença | Tira saúde e moral todos os dias até curar |

Regras atuais (`NeedsSystem`):

- A comida e a água disponíveis no tick são divididas igualmente entre as famílias. Se faltar, todas sentem o mesmo déficit.
- Frio abaixo da tolerância da família (padrão -8 °C) tira saúde e moral e aumenta a chance de doença.
- Uma família bem alimentada, saudável e com moral alta pode ganhar um membro.
- A partida começa com 7 famílias de 2 a 5 membros (`Familia_Colonos`).

Próximo marco: famílias sem casa ficam desabrigadas e sofrem mais com o frio; casas aquecidas consomem combustível.

## 9. Esperança

A esperança é a moral coletiva da colônia. Ela segue a moral média das famílias e cai com reservas abaixo de 20%, fome e doença. Escolhas de eventos podem mudar a esperança na hora ou criar um efeito que dura alguns dias.

## 10. Eventos e dilemas

Um evento por vez. Cada evento tem condições (dia mínimo, população, comida baixa, moral baixa, esperança baixa, frio) e de duas a três escolhas. Cada escolha pode mexer em recursos, famílias (fome, saúde, moral, membros, doença), esperança e trazer novas famílias. Escolhas cujo custo não cabe no estoque ficam indisponíveis.

Eventos críticos pausam o jogo até a resposta e têm prioridade sobre os sorteados.

### 10.1 Eventos do alpha (conteúdo a criar como assets)

| Evento | Gatilho | Escolha A | Escolha B |
|---|---|---|---|
| Nevasca | Inverno, frio extremo | Queimar móveis: -20 madeira, famílias aquecidas | Aguentar: chance de doença em metade das famílias |
| Poço contaminado | Água abaixo de 20% | Ferver: -10 combustível | Racionar: -moral por 3 dias |
| Migrantes no portão | População abaixo de 60, dia 10+ | Acolher: +2 famílias, -comida | Recusar: -esperança |
| Surto de febre | Moral baixa | Quarentena: -4 remédios | Ignorar: doença se espalha |
| Saque nas ruínas | Sucata abaixo de 30 | Mandar voluntários: +40 sucata, risco de baixa | Não arriscar |
| Geada fora de época | Primavera | Cobrir a horta: -15 madeira | Perder parte da colheita |
| Racionamento | Comida abaixo de 3 dias, crítico | Meia ração: -moral, comida dura o dobro | Ração cheia: risco de fome depois |

Os líderes têm um dilema exclusivo cada (seção 12), que entra como evento único.

## 11. Arquitetura do código

Pastas em `Assets/Scripts`, um namespace por pasta.

| Namespace | Responsabilidade |
|---|---|
| `Reclaim.Calendar` | `SimulationClock`, `CalendarDate`, `DayNightCycle`, estações e velocidades |
| `Reclaim.Climate` | `ClimateSystem` e `ClimateProfile` |
| `Reclaim.Economy` | `ResourceStock`, `ResourceDefinition`, `ResourceAmount`; `Forestry` com árvores |
| `Reclaim.Population` | `FamilyManager`, `Family`, `FamilyPresetData`, `NeedsSystem` |
| `Reclaim.Morale` | `MoraleSystem` (esperança) |
| `Reclaim.Events` | `EventManager`, `EventData`, `EventChoice` |
| `Reclaim.Simulation` | `ColonySimulation`, raiz de composição e ordem do tick; `ColonySnapshot` |
| `Reclaim.Construction` | `BuildingSystem`, `Building`, `BuildingData`, pré-visualização e desfazer |
| `Reclaim.Settlement` | Acampamento inicial, moradores (`Citizen`), cachorros, mundo espalhado, pendências |
| `Reclaim.Settlement.AI` | Cérebro e comportamentos dos moradores, fogueira, cemitério, painel do morador |
| `Reclaim.Work` | Ofícios, locais de trabalho, canteiros de obra com material |
| `Reclaim.Research` | `ResearchData`, `ResearchCatalog`, `ResearchSystem` |
| `Reclaim.UI.World` | Painéis criados por código: construção, pesquisa (`RuntimeUiKit` com as cores do design system) |
| `Reclaim.Road` | Ferramenta de estrada e malha procedural |
| `Reclaim.Grid` | `GridManager`, coordenadas, ocupação e `GridPathfinder` |
| `Reclaim.Gameplay` | `ToolModeController` (qual ferramenta está ativa) e ponte com a doca de construção |
| `Reclaim.Input` | `PointerInput` (única leitura de mouse e teclado), `InputHandler`, `CameraController` |
| `Reclaim.Leaders` | `LeaderData` e especializações |
| `Reclaim.Flow` | Intro, Loading, transição de lente, `NewGameSettings` |
| `Reclaim.Audio` | `AudioManager`, `MusicLayer` |
| `Reclaim.UI.*` | HUD, menus, Novo Jogo, tooltips, doca de construção |
| `Reclaim.EditorTools` | Ferramentas de editor (menu Reclaim) |

### 11.1 Ordem de um tick (`ColonySimulation`)

1. `ClimateSystem` calcula a temperatura da data.
2. `NeedsSystem` consome comida e água e aplica fome, frio, doença, morte e nascimento.
3. `FamilyManager` remove famílias extintas e recalcula a população.
4. `MoraleSystem` atualiza a esperança.
5. Snapshot publicado para a HUD.
6. `EventManager` avalia se dispara um evento.
7. Verificação de derrota.

### 11.2 Regras do projeto

- Sistemas de simulação não conhecem UI. A UI lê da simulação e reage a eventos C#.
- Referências entre componentes são configuradas no Inspector. O menu **Reclaim > Configurar cena de jogo** cria a simulação e liga as referências automaticamente.
- Todo dado ajustável vive em ScriptableObject (`Assets/Data/Config`), nunca como número escondido no código.
- Nenhum script usa `UnityEngine.Input`; o projeto aceita só o Input System novo.
- `STYLE_GUIDE.md` define nomenclatura e organização.

## 12. Líderes

Sete líderes, escolhidos no Novo Jogo. Cada um tem passiva, ativa (com recarga) e um dilema exclusivo, como no componente "Habilidade" do Figma. No alpha os textos estão nos assets; os efeitos numéricos ainda não são aplicados na simulação.

| Líder | Título | Especialização | Passiva | Ativa | Dilema |
|---|---|---|---|---|---|
| Helena Kravik | A Engenheira Pragmática | Construção | Eficiência Brutal | Improvisação Estrutural | Cortar Custos |
| Dra. Maya Thorne | A Botânica Idealista | Comida | Cultivo Sustentável | Solo Regenerativo | Fertilizante Proibido |
| Dr. Silas Vane | O Cirurgião de Campo | Saúde | Triagem Rigorosa | Decisão Clínica | Quem Vive? |
| Nara Sun | A Exploradora Nômade | Exploração | Caminhos Ocultos | Expedição Rápida | Zona Mortal |
| Jax | O Negociante Scavenger | Recursos | Barganha Suja | Estoque Oculto | Negócio Suspeito |
| Aris | A Líder Comunitária | Moral | União Popular | Festival da Esperança | Última Celebração |
| Capitão Kaelen Reed | O Veterano Tático | Defesa | Doutrina de Combate | Lei Marcial | Toque de Recolher |

Observação: a especialização de Kaelen Reed é Defesa, que perde força sem hordas no alpha. Vale revisar a ativa dele para algo ligado a ordem e racionamento.

## 13. Novo Jogo

Passos, conforme o Figma (página "Cartões e seleção"):

1. Líder: fileira de retratos e painel com habilidades.
2. Mapa: Vale das Ruínas, Lago Rubro, Terras Fendidas. Cada mapa terá seu `ClimateProfile`.
3. Dificuldade: três níveis, de uma a três caveiras.
4. Cidade e bandeira: nome, cinco cores (Ferrugem, Musgo, Osso, Aço, Carvão) e símbolo.
5. Resumo da partida e medidor de risco (dificuldade + mapa, de 1 a 5).

As escolhas ficam em `NewGameSettings` (PlayerPrefs, poucos valores simples). O botão Carregar do menu fica desabilitado enquanto o save em arquivo não existir.

## 14. Interface

Design system no Figma: fundo de painel `#191A17`, borda `#44453E`, texto primário `#ECE7DA`, secundário `#B3AE9F`, terciário `#8D8A7E`, estado bom `#67A852`, crítico `#CF4A3C`. Tipografia Barlow Condensed (números da HUD em Bold 24, nome da colônia em ExtraBold 34 com espaçamento 6, rótulos em SemiBold 12). Ícones de traço único de 2 px em grade de 24.

Componentes da tela de jogo (1920x1080):

| Componente | Posição | Conteúdo |
|---|---|---|
| Barra superior | Topo | Pessoas à esquerda, placa com o nome da cidade no centro, materiais à direita |
| Contador de recurso | Na barra | Ícone, valor e unidade; estados Normal, Baixo e Positivo |
| Painel do líder | Canto superior esquerdo | Retrato clicável (ativa e recarga), defesa, moedas, saúde, fome, esperança |
| Notificações | Lateral esquerda | Até 4; somem em 8 s, exceto Crítica; gravidades Crítica, Alerta, Sucesso, Rádio |
| Cartão de evento | Abaixo das abas | Ícone, título, texto e escolhas com custo |
| Dia e noite | Canto inferior esquerdo | Orbe da fase atual acesa |
| Estação | Junto ao dia e noite | Ícone da estação atual maior e barra do ano |
| Calendário e velocidade | Canto inferior direito | Pausa, 1x, 2x, 4x; ano, dia, fase, hora e temperatura |
| Aviso rápido | Acima da doca | Mensagem de 2,2 s; "Pausado" em amarelo |
| Cartão de construção | Doca | Estados Disponível, Selecionado, Insuficiente, Bloqueado |

### 14.1 Implementação no Unity

A HUD é montada pelo menu **Reclaim > Criar HUD do redesign**, que cria o Canvas "HUD Redesign" (1920x1080, Scale With Screen Size, match 0,5), liga as referências e desliga a barra e a doca antigas sem apagá-las. Ícones e formas exportados do Figma ficam em `Assets/UI/Redesign`; as cores ficam no asset `Assets/Data/Config/HudTema.asset` (`HudTheme`). As fontes da HUD são dinâmicas, criadas dos TTFs da Barlow Condensed, porque os SDF antigos só têm ASCII e não desenham acentos.

| Componente | Script |
|---|---|
| Barra superior e placa do nome | `TopBarView`, `ResourceCounterView` |
| Cartão de evento | `EventCardView`, `EventChoiceButtonView` |
| Notificações | `NotificationFeedView`, `NotificationItemView` |
| Dia e noite | `DayNightView` |
| Estação | `SeasonView` |
| Calendário e velocidade | `CalendarView` |
| Aviso rápido | `ToastView` |
| Doca e cartão de construção | `BuildDockView`, `BuildCardView` |
| Painel da construção | `BuildingInfoPanel` |
| Painel de pesquisa | `ResearchPanel` |
| Textos de aviso e notificação | `HudFeedbackRouter`, `HudFormat` |

As views só exibem dados da `ColonySimulation`, do `BuildingSystem` e do `ToolModeController`. O `HudFeedbackRouter` é o único que decide quando aparece um aviso: seleção de construção e estrada (aviso rápido), falta de recurso ao construir, construção concluída, resultado de evento, perda de moradores, reserva de comida ou água abaixo de 3 dias (Alerta) e de 1 dia (Crítica).

Fora desta entrega: Painel do líder (as habilidades ainda não têm efeito na simulação, então o painel seria um botão sem função), estado Bloqueado do cartão de construção (não existe pesquisa no alpha) e o clique da notificação levando a câmera ao local (as notificações ainda não carregam posição; hoje o clique só fecha).

O menu principal e o Novo jogo seguem o mesmo esquema, cada um com uma ferramenta que monta o Canvas na cena aberta e desliga o Canvas antigo sem apagá-lo:

| Tela do Figma | Menu da ferramenta | Cena | Scripts |
|---|---|---|---|
| 01 · Menu | Reclaim > Criar menu principal do redesign | Menu | `MainMenuView`, `MenuItemView` (ações no `MenuManager`) |
| 02a a 02d · Novo jogo | Reclaim > Criar Novo jogo do redesign | NewGameSetup | `NewGameWizard`, `NewGameViews`, `NewGameOptions` (navegação no `NewGameSetupManager`) |

No menu, Continuar e Carregar ficam desabilitados enquanto o save em arquivo não existir; Opções e Créditos ficam desabilitados até as telas 05 entrarem. No Novo jogo, os textos e números dos mapas e das dificuldades ficam no componente `NewGameWizard` e podem ser ajustados no Inspector. O risco de cada mapa (Vale 0, Lago 1, Terras 2), os nomes dos níveis de risco e os bônus e penalidades dos líderes (campo novo em `LeaderData`, preenchido só para a Aris, conforme o Figma) são pontos de partida, ainda não aplicados na simulação.

### 14.2 Doca de construção com abas

Inspirada no Cities: Skylines 2: na base da tela, uma barra de abas (Vias, Produção, Moradia, Armazenagem, Educação, Saúde, Comércio, Energia, Decoração e Pesquisa). Clicar numa aba abre os cartões daquela categoria acima da barra; clicar de novo fecha. Categoria sem nada liberado aparece apagada. A categoria de cada construção vem do `BuildingData`, e a lista e a ordem vêm do `BuildingCatalog`.

Cartões têm os estados Disponível, Selecionado, Insuficiente e Bloqueado. Bloqueado fica apagado e, ao clicar, o aviso rápido mostra o requisito que falta.

### 14.3 Painel da construção

Com nenhuma ferramenta ativa, clicar numa construção abre o painel dela à direita: nome, categoria, tamanho e para que serve. Em obra: etapa, porcentagem, material entregue e a caminho, construtores. Pronta: famílias que moram (casas), estoque (armazém), pesquisa atual (laboratório), formados (escola) e um cartão por ofício com explicação, "+" e "-", contagem e nome de quem trabalha. O "+" chama primeiro gente de uma família que já trabalha no posto e depois da família com mais adultos livres, então as famílias trabalham juntas.

## 15. Controles

| Ação | Entrada |
|---|---|
| Mover câmera | WASD ou mouse na borda da tela |
| Girar câmera | Q e E, ou botão do meio arrastando |
| Zoom | Roda do mouse (inclinação automática) |
| Colocar construção | Clique esquerdo |
| Girar construção | R |
| Desfazer | Z |
| Cancelar ferramenta | Clique direito |
| Abrir pesquisa | Aba Pesquisa na doca, ou botão no painel do Laboratório |
| Ver morador ou designar trabalho | Clique esquerdo sem ferramenta ativa |
| Depuração da IA dos moradores | F3 |
| Pausa e velocidades | Botões da HUD; atalhos de teclado (Espaço, 1, 2, 3) no próximo marco |

## 16. Vitória e derrota

Derrota:

- Nenhum morador vivo.
- Moral média igual ou abaixo de 5 por 3 dias seguidos.

Vitória do alpha (proposta): sobreviver ao segundo inverno com pelo menos 30 moradores.

## 17. Direção de arte e áudio

Low poly com textura pintada à mão, tons terrosos com acentos de musgo e ferrugem. Luz dourada ao amanhecer e azul frio à noite. Todos os modelos vêm de pacotes prontos; para manter coerência, usar uma família de estilo só e evitar misturar pacotes de estilos diferentes.

Música melancólica com esperança, uma camada para o dia e outra para a noite (`MusicLayer`). Efeitos de martelo, serrote, machado e cliques secos de UI.

## 18. Roadmap

| Marco | Objetivo | Critério de conclusão | Status |
|---|---|---|---|
| A0 · Fundação | Grid, câmera, entrada, construção, estradas, floresta | Construir casa, abrir estrada, cortar árvore | Pronto |
| A1 · Arquitetura | Uma simulação, uma economia, dados em assets, migração para 6.6 | Cena configurada pelo menu, HUD lendo a simulação | Pronto nesta revisão |
| A2 · HUD do redesign | Barra superior, calendário, velocidade, dia e noite, estação, cartão de evento, avisos | Telas do Figma funcionando no jogo | Em validação no Editor (ver 14.1) |
| A3 · Clima e escassez | Moradia, desabrigados, aquecimento com combustível, poço e horta com trabalhadores | Primeiro inverno vencível só com planejamento | Depois do A2 |
| A2.1 · Menu e Novo Jogo do redesign | Menu principal e telas de líder, colônia, mapa e dificuldade conforme o Figma | Fluxo do menu ao jogo com o visual novo | Em validação no Editor (ver 14.1) |
| A4 · Eventos | Os 7 eventos da seção 10.1 e os dilemas dos líderes | Partida de 2 anos com eventos variados | Depois do A3 |
| A5 · Líderes e Novo Jogo | Efeitos das habilidades, mapas com clima próprio, dificuldade | Escolhas do Novo Jogo mudam a partida | Depois do A4 |
| A6 · Save | Save e load em arquivo JSON com versão | Fechar e voltar sem perder estado | Depois do A5 |
| A3.1 · Progressão | Requisitos, obra com logística, imigração, pesquisa, escola, doca com abas | Sair do acampamento até a casa de tijolo só com planejamento | Implementado, em teste no Editor |
| Beta 1 | Moeda, comércio, uma cidade rival pacífica, efeitos de hospital, mercado e posto | Trocar recurso com outra cidade | Futuro |
| Beta 2 | Território, disputa por evento, expedições, polimento, som | Build jogável para testes fechados | Futuro |

## 19. Riscos

| Risco | Mitigação |
|---|---|
| Escopo grande demais para uma pessoa | Combate fora do alpha; cada marco termina jogável |
| Assets de pacotes diferentes sem coerência | Uma família de estilo; o design system do Figma guia a UI |
| Simulação difícil de balancear | Todos os números em ScriptableObjects; testes de lógica no editor |
| Unity 6.6 não é LTS | Atualizar para a 6.7 LTS quando sair, antes do beta |

## 20. Pesquisa e educação

Refazer o mundo exige reaprender. A pesquisa é a forma de a colônia sair do acampamento e virar cidade: cada item da árvore de conhecimento libera construções e, mais tarde, efeitos.

### 20.1 Como funciona

1. O jogador constrói um **Laboratório** e designa até 3 **Cientistas** nele (painel da construção, botão "+").
2. Na aba **Pesquisa** da doca, escolhe um item disponível (pré-requisitos prontos). Uma pesquisa por vez; trocar perde o progresso.
3. Os cientistas entram no laboratório no expediente e geram pontos. Um cientista **formado** gera 1 ponto por hora de expediente; um leigo gera 40% disso. Fome, doença, frio e cansaço reduzem o ritmo pela eficiência do morador.
4. Concluída a pesquisa, as construções que dependem dela são liberadas na doca.

A **Escola** forma gente. Adultos designados como Estudantes ganham conhecimento até 100 e se formam (cerca de um dia e meio de aula). Crianças vão à aula sozinhas quando há escola e também se formam, mais devagar. O painel do morador mostra o conhecimento de cada um.

Na prática: dá para pesquisar só com leigos, mas uma colônia que investe na escola pesquisa duas vezes e meia mais rápido. É uma troca de braços hoje por conhecimento amanhã.

### 20.2 Árvore inicial

| Ramo | Pesquisa | Pontos | Requer | Libera |
|---|---|---|---|---|
| Matéria-prima | Madeira, Sucata | conhecidas | | Oficina, casas |
| Matéria-prima | Tijolo | 40 | Madeira | Casa de tijolo (2 famílias) |
| Matéria-prima | Ferro | 60 | Sucata | Base de energia e combustível |
| Matéria-prima | Aço | 90 | Ferro | Engenharia civil |
| Energia | Energia renovável | 120 | Ferro | Painel solar |
| Saúde | Medicina básica | 70 | | Hospital |
| Comércio | Comércio | 60 | | Supermercado; futura moeda |
| Comércio | Combustível | 80 | Ferro | Posto de combustível |
| Urbanismo | Urbanismo | 50 | Tijolo | Praça |
| Construção | Engenharia civil | 140 | Aço, Urbanismo | Futuro: shopping, estádio, prédios públicos |

Os itens ficam em `Assets/Data/Pesquisa` e o catálogo em `Assets/Resources/ResearchCatalog`. Hospital, supermercado, posto e painel solar já podem ser construídos depois da pesquisa, mas ainda não têm efeito na simulação; os efeitos entram nos marcos A3 a A5.

## 21. Economia entre cidades (feature futura)

A visão: a colônia não está sozinha. Outras cidades, controladas por IA, crescem no mesmo mapa, e os recursos passam a ter dono.

### 21.1 Moeda e comércio

Uma moeda do jogo (nome a definir, por exemplo "fichas"), liberada pela pesquisa Comércio. Ela serve para trocar com outras cidades: vender excedente de madeira, comprar remédio, pagar por acesso a uma floresta. O mercado (supermercado e um posto de troca) é onde a troca acontece. Os preços variam com a escassez de cada lado, o que dá peso a guardar estoque.

### 21.2 Cidades rivais

No Novo Jogo, o jogador escolhe 0, 1 ou 2 cidades rivais. Cada uma é uma IA com as mesmas regras do jogador: famílias, construções, pesquisa e expansão. Elas reivindicam área à medida que crescem. Quando o lenhador do jogador quer uma floresta que já está no território de outra cidade, há três caminhos: comprar o direito de corte, trocar por outro recurso ou disputar.

### 21.3 Território e guerra

Território é a área em volta das construções de cada cidade. Recurso dentro do território alheio não pode ser coletado sem acordo.

Ponto de atenção: a v2 deste documento tirou combate do alpha (seção 1.3) para caber no escopo de uma pessoa e porque o pilar é peso emocional, não tática militar. Guerra como sistema completo (unidades, defesa, munição) contradiz isso. A proposta é tratar a disputa como dilema e não como batalha: ocupar uma área à força é uma escolha de evento, com custo humano (feridos, mortos, moral, esperança) e consequência diplomática (a rival para de negociar, reage com sabotagem ou saque). Isso usa sistemas que já existem (eventos, famílias, esperança) e mantém o tom.

Ordem sugerida: moeda e comércio com uma rival pacífica primeiro (Beta 1), território e disputa por evento depois (Beta 2), guerra com unidades só se o jogo pedir depois de testado.

### 21.4 Cidade habitável

O objetivo de longo prazo é a colônia deixar de ser acampamento: supermercados, postos, shopping, estádio, praças e decoração. Tudo isso entra pela doca, nas abas de Comércio e Decoração, e só depois da pesquisa correspondente. Decoração passa a dar esperança e atrair imigrantes.
