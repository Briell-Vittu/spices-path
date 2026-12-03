using UnityEditor;
using UnityEngine.SceneManagement;

namespace VascoRunner.EditorTools
{
    /// <summary>
    /// Atalhos de teste no menu da Unity (Vasco > Teste). Ficam numa pasta "Editor":
    /// não existem na build, então nenhum jogador consegue usar.
    /// Funcionam com o jogo rodando (Play), em qualquer cena, sem depender de tecla
    /// (teclas F de notebook muitas vezes precisam de Fn, e o Game view precisa estar com foco).
    /// </summary>
    public static class DevShortcuts
    {
        private const string Level2Path = "Assets/_Project/Data/Level_2.asset";

        [MenuItem("Vasco/Teste/Ir direto para o boss")]
        private static void GoToBoss() => LoadLevel2(startAtBoss: true);

        [MenuItem("Vasco/Teste/Ir para o início da fase 2")]
        private static void GoToLevel2() => LoadLevel2(startAtBoss: false);

        private static void LoadLevel2(bool startAtBoss)
        {
            if (!EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Atalho de teste",
                    "Aperte Play primeiro (em qualquer cena) e use este menu de novo.", "Ok");
                return;
            }

            var level2 = AssetDatabase.LoadAssetAtPath<LevelDefinition>(Level2Path);
            if (level2 == null)
            {
                EditorUtility.DisplayDialog("Atalho de teste",
                    "Não encontrei " + Level2Path + ". Rode Vasco > Construir Greybox.", "Ok");
                return;
            }

            GameSession.ResetRun();
            GameSession.CurrentLevel = level2;
            GameSession.DebugStartAtBoss = startAtBoss;
            SceneManager.LoadScene(GameSession.GameScene);
        }

        // Os itens só ficam clicáveis durante o Play.
        [MenuItem("Vasco/Teste/Ir direto para o boss", true)]
        [MenuItem("Vasco/Teste/Ir para o início da fase 2", true)]
        private static bool IsPlaying() => EditorApplication.isPlaying;
    }
}
