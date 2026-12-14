# Progresso do sistema de músicas e do editor

| Nº | Etapa | Estado |
|---:|---|---|
| 0 | Análise e preparação | Implementado |
| 1 | Estrutura de dados e JSON | Aguardando teste manual |
| 2 | Carregamento de músicas externas | Aguardando teste manual |
| 3 | Gerenciador de sessão e catálogo | Pendente |
| 4 | Menu principal | Pendente |
| 5 | Integração com gameplay | Pendente |
| 6 | Interface do editor | Pendente |
| 7 | Reprodução de áudio duplo | Pendente |
| 8 | Tap Tempo, metrônomo e offset | Pendente |
| 9 | Timeline e edição de notas | Pendente |
| 10 | Waveform e zoom | Pendente |
| 11 | Gravação ao vivo | Pendente |
| 12 | Salvamento e playtest | Pendente |

**Estados:** Pendente = etapa ainda não entregue, mesmo que haja código anterior aproveitável. Implementado = entregáveis produzidos. Aguardando teste manual = implementação disponível, mas seu comportamento ainda precisa ser conferido na Unity. Validado pelo usuário = aceite explícito do usuário.

## Registro da etapa 0

Foram registradas as [regras do projeto](../AGENTS.md) e a [arquitetura encontrada](ARQUITETURA.md). Verificações estáticas: leitura dos onze scripts solicitados, inspeção das cenas, prefabs, música de exemplo, dependências e configurações de build; consulta ao Git. Não foram executados a Unity, build, Play Mode ou testes automatizados. Nenhuma etapa de implementação foi iniciada.

## Registro da etapa 1

Modelo e JSON validados; números das peças fixados. O conversor de MapaMusica e o importador TXT geram cópias e reutilizam os aliases legados. O [formato e o roteiro de teste](FORMATO_JSON.md) acompanham a [partitura de exemplo](partitura_teste.json).

Os scripts da etapa foram compilados fora do Editor com as bibliotecas da Unity 6000.5.7f1. A suíte de lógica executada com Mono passou: leitura do JSON existente e do exemplo, conversões de tempo, TXT, ordenação, simultaneidade e rejeição de entradas inválidas. Não foram executados o Editor, Play Mode ou um build do jogo. A exportação pelo menu, a leitura do asset pela Unity e a ida e volta com JsonUtility aguardam o teste indicado no roteiro. Etapa 2 não iniciada.

**Reteste da etapa 1:** o teste manual informou ArgumentException no caso de JSON inválido. A leitura voltou a usar o leitor de partitura, que sinaliza FormatException sem enfraquecer o teste. Após o ajuste, a suíte de lógica passou no Mono e o mesmo leitor aceitou as 409 notas do JSON convertido. Falta repetir o comando de testes no Unity Editor.

## Registro da etapa 2 — músicas externas

Ao criar o [carregador de runtime](../Assets/Scripts/SIstemaMusicas/CarregadorMusicasExternas.cs), ele cria a pasta Musicas em Application.persistentDataPath e descobre as subpastas imediatas. A descoberta valida as partituras com as regras da etapa 1. Não decodifica áudio nem capa. O ID diferencia maiúsculas de minúsculas; entre duas pastas com o mesmo ID, prevalece a primeira na ordenação por caminho. Cada busca tem sua própria lista; para atualizar após editar os arquivos, encerre a instância e crie outra.

CarregarAsync recebe uma entrada dessa lista e retorna MusicaCarregada. Pedidos simultâneos ou repetidos para a mesma entrada compartilham uma tarefa até Liberar. O chamador usa o serviço na thread principal, mantém a instância enquanto usar as mídias e chama Liberar ao terminar a música ou Dispose ao encerrar. Falhas no áudio principal permitem nova tentativa; falhas na capa ou na faixa sem bateria geram avisos e não invalidam a faixa completa. Nenhuma cena, entrada do catálogo, lógica de gameplay ou interface foi conectada ao serviço.

### Como testar com arquivos próprios

1. Aguarde a Unity recompilar e clique no menu superior **Batera → Abrir Pasta de Musicas**. A pasta de dados será criada se necessário, aberta no sistema e seu caminho absoluto aparecerá no Console. Não é a pasta de músicas dentro de Assets.
2. Dentro dela, crie uma subpasta por música; por exemplo, **Minha Canção**. Copie para essa subpasta sua partitura com o nome **chart.json**. Para testar a conversão da etapa 1, use uma cópia do JSON convertido, não o arquivo .asset. Para um teste simples, também serve uma cópia da [partitura de exemplo](partitura_teste.json).
3. Copie a faixa obrigatória como **audio_completo.mp3**, **audio_completo.wav** ou **audio_completo.ogg**, conforme o formato real. Opcionalmente, acrescente uma segunda faixa com o nome **audio_sem_bateria** e uma dessas extensões, e uma imagem **capa.png**, **capa.jpg** ou **capa.jpeg**. Renomear a extensão não converte o conteúdo. Não é necessário copiar arquivos .meta.
4. Abra **Window → General → Console** e execute **Batera → Testes → Verificar músicas externas** (não exige Play Mode). O comando faz uma busca nova, carrega uma música por vez, mostra título, artista, ID, BPM, notas, offset, duração do áudio completo, presença da faixa opcional e da capa, e libera as mídias. A última linha compara partituras encontradas com músicas carregadas. Este teste não reproduz som.
5. Confira também o isolamento: crie uma segunda subpasta de teste sem áudio completo e rode o comando novamente. Deve aparecer um aviso para essa pasta, sem impedir o resultado da primeira. Para testar sem opcionais, use apenas chart e áudio completo. Ao adicionar uma segunda música válida, dê a ela um idUnico próprio.

**Verificações executadas:** compilação dos scripts de runtime e Editor com as bibliotecas da Unity 6000.5.7f1; teste em diretório temporário com Mono para criação da raiz, busca, chart convertido de 409 notas, opcionais, extensão com maiúsculas, JSON inválido, arquivos obrigatórios ausentes, IDs repetidos, mapeamento de AudioType e URI com espaços, acentos, # e % literal. Não foram executados o Editor da Unity, os decodificadores nativos de mídia, Play Mode nem build. A abertura da pasta e o carregamento real de clipes e sprite aguardam o teste acima. Etapa 3 não iniciada.
