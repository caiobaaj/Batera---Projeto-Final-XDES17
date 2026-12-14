# Batera — arquitetura na etapa 0

Diagnóstico por leitura do workspace. Há dois fluxos: o jogo de ritmo usa um mapa configurado no Inspector; o catálogo prepara uma seleção entre cenas, mas essa seleção ainda não chega ao reprodutor.

## Cenas e ambiente

Unity **6000.5.7f1** (revisão 017862109af0), conforme [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). O [manifesto](../Packages/manifest.json) inclui Input System 1.20.0, uGUI 2.5.0 e Minis 1.3.2; os scripts de UI usam TextMeshPro. Nenhuma dependência foi instalada.

| Cena | O que está salvo |
|---|---|
| [Menu principal](../Assets/Scenes/Scene_MenuPrincipal.unity) | Primeira cena habilitada no [build](../ProjectSettings/EditorBuildSettings.asset). Contém apenas Main Camera: nem a sessão nem a UI do menu estão montadas. |
| [Gameplay](../Assets/Scenes/Scene_Gameplay.unity) | Segunda no build. Usa mapa legado e botões locais para jogar com música ou em modo livre. |
| [Editor](../Assets/Scenes/Scene_Editor.unity) | Terceira no build. Apenas Main Camera; não há editor de partituras montado. |
| [Apresentação](../Assets/Scenes/Scene_Apresentacao.unity) | Fora da lista de build. Tem sequência de demonstração, vídeos e botões que chamam os métodos públicos do jogo legado. Não depende de iniciar pelo catálogo. |

## Fluxo de catálogo já escrito

1. [BeatmapData](../Assets/Scripts/SIstemaMusicas/BeatmapData.cs) representa ID, título, artista, BPM, offset em segundos, subdivisão e notas em beats. Ordena notas, lê e escreve JSON com JsonUtility e converte beat em segundos por `offset + beat × 60 / BPM`. A nota identifica uma das nove peças e, para hi-hat, o estado exigido do pedal.
2. [MusicaCatalogoSO](../Assets/Scripts/SIstemaMusicas/MusicaCatalogoSO.cs) monta uma música em memória com mapa, capa e dois clipes possíveis. Sem JSON usa metadados de fallback e notas vazias. Em [TheChain](../Assets/Musicas/TheChain/) existem dois MP3, imagem e JSON; isso não os vincula ao catálogo: no [asset embutido](../Assets/Musicas/TheChain/SO_TheChain.asset) as quatro referências estão vazias.
3. [GerenciadorSessao](../Assets/Scripts/SIstemaMusicas/GerenciadorSessao.cs) mantém biblioteca e seleção entre cenas com DontDestroyOnLoad. Inicializa a partir de uma lista de assets, atualiza músicas por ID e transporta modo, beat inicial e intenção de voltar ao editor. Atualizar a lista em memória não importa nem salva arquivos no disco. Selecionar um clipe por modo também não equivale a reproduzir duas faixas sincronizadas.
4. [MenuPrincipalController](../Assets/Scripts/MenuPrincipalController.cs) constrói a lista, mostra capa, artista, BPM e contagem de notas; habilita cada modo conforme a faixa disponível. [ItemListaMusicaUI](../Assets/Scripts/ItemListaMusicaUI.cs) liga clique e destaque à seleção. O [prefab do item](../Assets/Prefabs/ItemMusica.prefab) já referencia botão, textos e fundo; pode ser reutilizado ao montar o menu.

## Fluxo de ritmo que deve continuar funcionando

- [MapaMusica](../Assets/Scripts/MapaMusica.cs) é o ScriptableObject legado: guarda um AudioClip, BPM, offset, antecedência visual e notas; importa texto no formato batida|peça pelo Inspector.
- [MusicaController](../Assets/Scripts/MusicaController.cs) ordena o mapa, agenda o áudio com PlayScheduled e distribui notas antecipadamente às nove peças. Durante a música, o tempo é relativo ao início agendado; fora dela, a referência é o relógio DSP absoluto.
- [PecaBateria](../Assets/Scripts/PecaBateria.cs) assina as ações por peça, toca samples, verifica pedal e julga a nota mais antiga pelas janelas de precisão. Mantém filas de auréolas ativas e inativas: pré-aloca, cresce quando necessário e devolve a instância após acerto, expiração ou limpeza. [AureolaController](../Assets/Scripts/AureolaController.cs) usa a mesma referência temporal para animar e notificar a expiração. Os [prefabs](../Assets/Prefabs/) guardam peças, auréola e aviso do pedal.
- [ControlesBateria](../Assets/Scripts/ControlesBateria.cs) é outro caminho de entrada: usa o wrapper gerado, procura filhos PLAY e dispara som e feedback. Ativá-lo junto aos callbacks por peça pode duplicar toques; não alterar o wrapper para integrar a gravação.
- [ApresentacaoController](../Assets/Scripts/ApresentacaoController.cs) organiza painéis, peças e vídeos, gera auréolas de demonstração com DSP absoluto e libera o menu local na etapa final. O controlador musical evita iniciar automaticamente quando detecta a apresentação.

## Conflitos concretos e pontos de alteração futura

| Etapas | Onde atuar e por quê |
|---|---|
| 1–2: formato e importação | Evoluir BeatmapData e introduzir leitura externa separada do asset embutido. O [mapa legado](<../Assets/Prefabs/The Chain - Fleetwood Mac.asset>) usado por gameplay e apresentação tem **409 notas, 75,6 BPM, offset de 2,6 s e antecedência de 1,5 s**. O [JSON](../Assets/Musicas/TheChain/the_chain.json) tem **zero notas, 151,5 BPM e offset zero**. Não substituir um pelo outro: preservar os instantes audíveis e distinguir offset musical de antecedência visual. |
| 1 e 5: identidade das peças | Não converter os enums por número: HiHatClosed e HiHatOpen viram HiHat com pedal exigido ou não; HiHatPedal continua uma nota própria. Os índices de Crash e Ride também diferem. |
| 3–4: catálogo e menu | Completar referências do asset de The Chain e montar sessão, lista e botões na cena de menu. Tratar colisões de ID: a substituição atual por ID também pode atingir música embutida. |
| 5: gameplay | Adaptar MusicaController para consumir música, modo e posição inicial da sessão, sem retirar a entrada local da apresentação. Hoje Backspace recarrega a cena por índice em vez de respeitar o retorno de playtest; apresentação nem consta na lista de build. Preservar os callbacks do Inspector, o relógio comum e o pool. |
| 6–12: editor em jogo | Montar Scene_Editor com componentes de runtime para transporte das duas faixas, tempo/offset, timeline, waveform, captura e persistência. Reutilizar as conversões de BeatmapData e o retorno previsto pela sessão. Ferramentas de montagem via UnityEditor, se úteis, devem ficar separadas do código que vai para o jogo. |

## Limites da verificação

Análise estática, não teste de reprodução. Sincronia audível, resposta do pedal, apresentação, navegação e playtest não foram validados na Unity. No início da etapa, o Git indicava a branch feature/sistema-musicas-editor com [ProjectAuditorSettings.asset](../ProjectSettings/ProjectAuditorSettings.asset) já modificado; a alteração foi preservada.
