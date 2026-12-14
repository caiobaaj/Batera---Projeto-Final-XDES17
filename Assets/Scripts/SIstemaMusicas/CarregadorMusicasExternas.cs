using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// Usar na thread principal da Unity. As mídias são emprestadas até Liberar ou Dispose.
public sealed class CarregadorMusicasExternas : IDisposable
{
    public static string PastaMusicas => Path.Combine(Application.persistentDataPath, "Musicas");
    public IReadOnlyList<PartituraExterna> Encontradas { get; }
    private readonly Dictionary<PartituraExterna, Carga> cargas = new Dictionary<PartituraExterna, Carga>();
    private bool encerrado;

    public CarregadorMusicasExternas()
    {
        Encontradas = PartituraExterna.Descobrir(PastaMusicas, aviso => Debug.LogWarning(aviso)).AsReadOnly();
    }

    public Task<MusicaCarregada> CarregarAsync(PartituraExterna entrada)
    {
        if (encerrado) throw new ObjectDisposedException(nameof(CarregadorMusicasExternas));
        if (entrada == null || !System.Linq.Enumerable.Contains(Encontradas, entrada))
            throw new ArgumentException("A partitura não pertence a esta busca.", nameof(entrada));
        if (cargas.TryGetValue(entrada, out Carga anterior)) return anterior.Tarefa;

        var carga = new Carga();
        cargas.Add(entrada, carga);
        carga.Tarefa = CarregarEntradaAsync(entrada, carga);
        return carga.Tarefa;
    }

    private async Task<MusicaCarregada> CarregarEntradaAsync(PartituraExterna entrada, Carga carga)
    {
        try
        {
            AudioClip completo = await carga.AudioAsync(entrada.AudioCompleto);
            AudioClip semBateria = null;
            Sprite capa = null;
            if (entrada.AudioSemBateria != null)
            {
                try { semBateria = await carga.AudioAsync(entrada.AudioSemBateria); }
                catch (Exception erro) when (!(erro is OperationCanceledException))
                { Debug.LogWarning($"Faixa opcional ignorada: {entrada.AudioSemBateria} — {erro.Message}"); }
            }
            if (entrada.Capa != null)
            {
                try { capa = await carga.CapaAsync(entrada.Capa); }
                catch (Exception erro) when (!(erro is OperationCanceledException))
                { Debug.LogWarning($"Capa ignorada: {entrada.Capa} — {erro.Message}"); }
            }
            carga.VerificarAtiva();
            return new MusicaCarregada { beatmap = entrada.Mapa, audioCompleto = completo,
                audioSemBateria = semBateria, capa = capa, ehMusicaEmbutida = false };
        }
        catch
        {
            // Uma tentativa antiga cancelada não deve remover uma nova carga da mesma música.
            if (cargas.TryGetValue(entrada, out Carga atual) && atual == carga) Liberar(entrada);
            throw;
        }
    }

    public void Liberar(PartituraExterna entrada)
    {
        if (!cargas.TryGetValue(entrada, out Carga carga)) return;
        cargas.Remove(entrada);
        carga.Dispose();
    }

    public void Dispose()
    {
        encerrado = true;
        foreach (Carga carga in cargas.Values) carga.Dispose();
        cargas.Clear();
    }

    private sealed class Carga : IDisposable
    {
        internal Task<MusicaCarregada> Tarefa;
        private readonly List<UnityEngine.Object> recursos = new List<UnityEngine.Object>();
        private UnityWebRequest requisicao;
        private bool liberada;

        internal void VerificarAtiva()
        {
            if (liberada) throw new OperationCanceledException("Carga liberada.");
        }

        private async Task<T> ObterAsync<T>(UnityWebRequest pedido, Func<UnityWebRequest, T> extrair)
            where T : UnityEngine.Object
        {
            requisicao = pedido;
            try
            {
                var operacao = pedido.SendWebRequest();
                while (!operacao.isDone)
                {
                    await Task.Yield();
                    VerificarAtiva();
                }
                if (pedido.result != UnityWebRequest.Result.Success)
                    throw new IOException($"{pedido.uri.LocalPath}: {pedido.error}");
                T recurso = extrair(pedido);
                if (recurso == null) throw new IOException($"Mídia inválida: {pedido.uri.LocalPath}");
                recursos.Add(recurso);
                return recurso;
            }
            finally
            {
                if (requisicao != null)
                {
                    requisicao.Dispose();
                    requisicao = null;
                }
            }
        }

        internal async Task<AudioClip> AudioAsync(string arquivo)
        {
            VerificarAtiva();
            var pedido = UnityWebRequestMultimedia.GetAudioClip(PartituraExterna.UriLocal(arquivo), PartituraExterna.TipoAudio(arquivo));
            AudioClip clip = await ObterAsync(pedido, DownloadHandlerAudioClip.GetContent);
            VerificarAtiva();
            while (clip.loadState == AudioDataLoadState.Loading)
            {
                await Task.Yield();
                VerificarAtiva();
            }
            if (clip.loadState != AudioDataLoadState.Loaded || clip.samples <= 0)
            {
                recursos.Remove(clip);
                Destruir(clip);
                throw new IOException($"Áudio sem amostras decodificadas: {arquivo}");
            }
            return clip;
        }

        internal async Task<Sprite> CapaAsync(string arquivo)
        {
            VerificarAtiva();
            var pedido = UnityWebRequestTexture.GetTexture(PartituraExterna.UriLocal(arquivo), true);
            Texture2D textura = await ObterAsync(pedido, DownloadHandlerTexture.GetContent);
            VerificarAtiva();
            Sprite sprite = Sprite.Create(textura, new Rect(0, 0, textura.width, textura.height), new Vector2(0.5f, 0.5f));
            if (sprite == null) throw new IOException("Não foi possível criar o sprite da capa.");
            recursos.Add(sprite);
            return sprite;
        }

        public void Dispose()
        {
            liberada = true;
            if (requisicao != null)
            {
                requisicao.Abort();
                requisicao.Dispose();
                requisicao = null;
            }
            // O sprite deve ser destruído antes da textura que o sustenta.
            for (int i = recursos.Count - 1; i >= 0; i--) Destruir(recursos[i]);
            recursos.Clear();
        }

        private static void Destruir(UnityEngine.Object recurso)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(recurso);
            else UnityEngine.Object.DestroyImmediate(recurso);
        }
    }
}
