using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuRapidoCatalogo : MonoBehaviour
{
    private Vector2 scroll;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Instalar()
    {
        SceneManager.sceneLoaded -= AoCarregar;
        SceneManager.sceneLoaded += AoCarregar;
        AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    private static void AoCarregar(Scene cena, LoadSceneMode modo)
    {
        if (cena.name == "Scene_MenuPrincipal" && FindAnyObjectByType<MenuRapidoCatalogo>() == null)
            new GameObject("MenuRapidoCatalogo").AddComponent<MenuRapidoCatalogo>();
    }
    private void OnGUI()
    {
        var s = GerenciadorSessao.Instancia;
        if (s == null) return;
        GUI.depth = -100;
        var antiga = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1000f, Screen.height / 650f, 1));
        GUI.DrawTexture(new Rect(0,0,1000,650), Texture2D.blackTexture);
        GUILayout.BeginArea(new Rect(40,30,920,590));
        GUILayout.Label("BATERA - Biblioteca de musicas");
        if (s.Carregando) GUILayout.Label("Carregando musicas...");
        if (GUILayout.Button("Atualizar biblioteca", GUILayout.Height(35)) && !s.Carregando) s.StartCoroutine(s.AtualizarBiblioteca());
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(330));
        foreach (var m in s.Biblioteca)
        {
            if (m == null || m.beatmap == null) continue;
            if (GUILayout.Button((s.MusicaAtual == m ? "> " : "") + m.beatmap.titulo + " - " + m.beatmap.artista + " | " + m.beatmap.bpm + " BPM | " + m.beatmap.notas.Count + " notas", GUILayout.Height(42))) s.SelecionarMusica(m);
        }
        GUILayout.EndScrollView();
        var atual = s.MusicaAtual;
        GUI.enabled = !s.Carregando && atual != null && atual.beatmap.notas.Count > 0 && atual.audioCompleto != null;
        if (GUILayout.Button("Jogar com bateria", GUILayout.Height(45))) s.IniciarGameplay(atual, ModoExecucaoGameplay.JogoComBateria);
        GUI.enabled = !s.Carregando && atual != null && atual.beatmap.notas.Count > 0 && atual.TemAudioSemBateria;
        if (GUILayout.Button("Jogar sem bateria", GUILayout.Height(45))) s.IniciarGameplay(atual, ModoExecucaoGameplay.JogoSemBateria);
        GUI.enabled = true;
        if (GUILayout.Button("Modo livre", GUILayout.Height(45))) s.IniciarModoLivre();
        GUILayout.EndArea();
        GUI.matrix = antiga;
    }
}
