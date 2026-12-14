# Formato JSON da partitura

O JSON descreve a partitura, não os arquivos de áudio. Veja o [exemplo completo](partitura_teste.json) e o [JSON embutido existente](../Assets/Musicas/TheChain/the_chain.json). A etapa 1 não registra automaticamente arquivos na biblioteca.

| Campo | Significado e validação |
|---|---|
| idUnico | Texto que identifica a música. Não pode ser vazio, ter espaços nas extremidades, caracteres de controle, separadores de caminho ou os caracteres `< > : " \| ? *`. Os nomes `.` e `..` também são inválidos. Não é um caminho de arquivo. |
| titulo, artista | Textos. Se omitidos, valem “Nova Música” e “Desconhecido”. |
| bpm | Batidas por minuto, finito e maior que zero. Padrão: 120. |
| offsetSegundos | Instante do beat zero em segundos. Pode ser negativo; deve ser finito. Padrão: 0. |
| subdivisaoPadrao | Quantas divisões há em um beat. Inteiro positivo; 4 significa passos de 0,25 beat e 3 permite tercinas. É uma grade sugerida: os beats não são arredondados. Padrão: 4. |
| notas | Lista de objetos. Pode estar vazia; se omitida, começa vazia. A lista e seus elementos não aceitam null. |

Cada nota tem **beat** (número finito não negativo), **peca** (inteiro da tabela abaixo) e **exigePedalSegurado** (booleano, falso quando omitido). O pedal segurado só se aplica à peça 5. Peça 6 é **uma pisada** no pedal, não uma indicação de que ele deve permanecer pressionado.

| Número no JSON | Peça | Nome ou alias antigo (exemplos) |
|---:|---|---|
| 0 | Kick | BD, Bumbo |
| 1 | Snare | SD, Caixa |
| 2 | HighTom | HT, Tom1 |
| 3 | LowTom | LT, Tom2 |
| 4 | FloorTom | FT, Surdo |
| 5 | HiHat | HHC/CHH: fechado (true); HHO/OHH: aberto (false) |
| 6 | HiHatPedal | HHP, PHH |
| 7 | Crash | CR |
| 8 | Ride | RD |

**Tempo e simultaneidade.** Segundos = offset + beat × 60 / BPM; a conversão inversa subtrai o offset antes de dividir pela duração do beat. As conversões de posição admitem pré-rolagem negativa; uma nota armazenada não admite beat negativo. Em 120 BPM e offset de 0,25 s, o beat 1,5 cai em 1,0 s. Duas peças diferentes podem tocar no mesmo beat. Na mesma peça, a posição é comparada pelo valor numérico do beat, sem quantização: 1 e 1.0 são a mesma posição. Um HiHat aberto e outro fechado nesse mesmo beat são um conflito.

**Leitura e escrita.** O leitor exige um objeto JSON, nomes de campos com a grafia indicada e valores do tipo correto. Campos desconhecidos/repetidos, notas sem beat ou peça, vírgulas finais e conteúdo extra são erros. Erros de formato ou de dados geram `FormatException`, não um mapa vazio. O catálogo embutido conserva sua exceção de compatibilidade: quando o ID falta ou está em branco, usa o nome do asset. A escrita valida antes de serializar e ordena por beat, depois por peça; não remove notas para “corrigir” o arquivo.

## Converter sem alterar a origem

1. Na janela **Project** da Unity, selecione o asset do tipo MapaMusica ou um arquivo **.txt** importado como TextAsset. Para o exemplo do projeto, selecione [o mapa legado](<../Assets/Prefabs/The Chain - Fleetwood Mac.asset>), não o asset do catálogo.
2. Use **Assets → Batera → Converter partitura antiga para JSON**. Escolha um **nome novo** terminado em .json. O nome sem extensão será o ID. Um destino existente é recusado, mesmo após o diálogo de confirmação do sistema.
3. Para MapaMusica, a fonte é a lista de notas já importada no asset. O conversor mantém título, batidas, BPM e offset. Não exporta o AudioClip nem a antecedência das auréolas: são configurações de reprodução. Os tipos antigos são mapeados pelo significado, não pelos índices.
4. No TXT use ponto decimal e separe entradas por linha, vírgula ou ponto e vírgula. Entradas começando por # ou // são ignoradas. Uma entrada inválida interrompe a conversão inteira. Exemplo:

```text
0|Kick
0|HHC
0.5|HHC
1|Snare
```

O TXT não fornece BPM, offset ou artista. O comando usa 120 BPM, offset 0, artista “Desconhecido” e título igual ao nome do TXT. Ajuste os metadados na cópia; também é possível fornecê-los diretamente a [ImportarTxt](../Assets/Scripts/SIstemaMusicas/ConversorPartituraAntiga.cs).

## Conferência na Unity

- Depois da compilação dos scripts, execute **Batera → Testes → Verificar estrutura e conversões**. O comando verifica o exemplo, o JSON existente, entradas inválidas, aliases, conversões de tempo, conversão do asset legado e ida e volta pelo serializador real da Unity. O Console só informa aprovação se todas as verificações passarem.
- Converta o mapa legado para um nome novo e confira **409 notas, BPM 75,6 e offset aproximadamente 2,6 s** (o offset original é float). Confira que o JSON embutido e o asset original não mudaram.
- Converta o TXT acima: devem sair quatro notas; as duas do beat 0 são válidas. Acrescente `0|HHO` e exporte para outro nome: deve aparecer um erro de conflito e nenhum novo arquivo. Não é necessário abrir uma cena nem entrar em Play Mode.
