using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public static class CarregadorMusicasExternas
{
    public static string Pasta => Path.Combine(Application.persistentDataPath, "Musicas");
    public static IEnumerator Carregar(Action<MusicaCarregada> receber)
    {
        string[] pastas = null;
        try { Directory.CreateDirectory(Pasta); pastas = Directory.GetDirectories(Pasta); Array.Sort(pastas, StringComparer.Ordinal); }
        catch (Exception e) { Debug.LogWarning(e.Message); }
        if (pastas == null) yield break;
        foreach (string pasta in pastas)
        {
            BeatmapData mapa = null;
            try { mapa = BeatmapData.DeJson(File.ReadAllText(Path.Combine(pasta, "chart.json"))); }
            catch (Exception e) { Debug.LogWarning(pasta + ": " + e.Message); }
            if (mapa == null || string.IsNullOrWhiteSpace(mapa.idUnico) || mapa.bpm <= 0) continue;
            var musica = new MusicaCarregada { beatmap = mapa, pastaOrigem = pasta };
            yield return Audio(pasta, "audio", a => musica.audioCompleto = a);
            yield return Audio(pasta, "drumless", a => musica.audioSemBateria = a);
            string capa = Path.Combine(pasta, "cover.png");
            if (!File.Exists(capa)) capa = Path.Combine(pasta, "cover.jpg");
            try { if (File.Exists(capa)) { var t = new Texture2D(2,2); if (t.LoadImage(File.ReadAllBytes(capa))) musica.capa = Sprite.Create(t, new Rect(0,0,t.width,t.height), new Vector2(.5f,.5f)); else UnityEngine.Object.Destroy(t); } }
            catch (Exception e) { Debug.LogWarning(e.Message); }
            receber(musica);
        }
    }
    private static IEnumerator Audio(string pasta, string nome, Action<AudioClip> receber)
    {
        foreach (string ext in new[]{".ogg", ".wav", ".mp3"})
        {
            string arquivo = Path.Combine(pasta, nome + ext);
            if (!File.Exists(arquivo)) continue;
            AudioType tipo = ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".wav" ? AudioType.WAV : AudioType.MPEG;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(arquivo).AbsoluteUri, tipo))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) { receber(DownloadHandlerAudioClip.GetContent(req)); yield break; }
                Debug.LogWarning(arquivo + ": " + req.error);
            }
        }
    }
}
