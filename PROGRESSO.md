# Etapa 3 — catálogo e sessão
Implementação entregue para validação na Unity 6000.5.7f1. AGENTS.md, PROGRESSO.md anterior e ferramenta da etapa 1 não estavam no ZIP. Conversão feita diretamente das 409 notas serializadas do mapa legado, mantendo BPM 75,6 e offset 2,6; não altera o JSON original. A precisão musical não foi verificada.

## Teste
1. Abra o projeto e aguarde a importação. Execute Batera > Configurar Catalogo de Musicas.
2. Execute Batera > Diagnosticar biblioteca. Esperado: The Chain, 409 notas, ambos os áudios presentes.
3. Entre em Play e repita o diagnóstico. O gerenciador é criado automaticamente e persiste entre cenas.
4. Para músicas externas, crie uma subpasta por música em Application.persistentDataPath/Musicas (o caminho pode ser consultado no debugger). Use chart.json, audio.ogg/wav/mp3, drumless.ogg/wav/mp3 opcional e cover.png/jpg opcional. IDs internos têm prioridade. AtualizarBiblioteca pode ser executado como coroutine; atualiza/adiciona, não remove entradas antigas.
5. Menu e gameplay não foram alterados; o gameplay ainda usa MapaMusica legado. Integração e duas faixas adicionais ficam pendentes. Não houve compilação ou teste Unity neste ambiente.
