using System.IO;
using Reclaim.Flow;
using UnityEditor;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Atalhos para testar cada mapa direto na cena de jogo, sem passar pelo Novo Jogo: escolhem o
    /// mapa (o mesmo PlayerPrefs que o Novo Jogo grava) e entram em Play. Também atende
    /// Temp/MapPlay.request com o índice do mapa dentro, para automação.
    /// </summary>
    public static class MapPlaytest
    {
        private const string RequestFile = "Temp/MapPlay.request";

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                return;
            }

            string text = File.ReadAllText(RequestFile).Trim();
            File.Delete(RequestFile);
            if (int.TryParse(text, out int index))
            {
                Play(index);
            }
        }

        [MenuItem("Reclaim/Mapas/Testar Vale das Ruínas")]
        private static void PlayVale() => Play(0);

        [MenuItem("Reclaim/Mapas/Testar Lago Rubro")]
        private static void PlayLago() => Play(1);

        [MenuItem("Reclaim/Mapas/Testar Terras Fendidas")]
        private static void PlayFendidas() => Play(2);

        private static void Play(int index)
        {
            NewGameSettings.SetMapIndex(index);
            UnityEngine.PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
        }
    }
}
