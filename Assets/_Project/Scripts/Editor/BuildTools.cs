using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VascoRunner.EditorTools
{
    /// <summary>
    /// Build em um clique: menu Vasco > Build.
    /// Gera o jogo na pasta "Builds" (fora de Assets) e já abre para testar.
    ///   - Windows: cria Builds/Windows/SpicesPath.exe e executa.
    ///   - WebGL:   cria Builds/WebGL (pronto para subir no itch.io) e abre no navegador
    ///              através de um servidor local da própria Unity.
    /// </summary>
    public static class BuildTools
    {
        /// <summary>Nome oficial do jogo: título da janela, aba do navegador e título do menu.</summary>
        public const string GameTitle = "Spices Path";

        private const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameScene = "Assets/_Project/Scenes/Greybox_Lanes.unity";

        [MenuItem("Vasco/Build/Windows (gerar e jogar)")]
        private static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/SpicesPath.exe");
        }

        [MenuItem("Vasco/Build/WebGL - itch.io (gerar e abrir no navegador)")]
        private static void BuildWebGL()
        {
            // Configuração que funciona no itch.io: compressão Gzip + "decompression fallback"
            // (o navegador descompacta sozinho, sem depender da configuração do servidor).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            Build(BuildTarget.WebGL, "Builds/WebGL");
        }

        private static void Build(BuildTarget target, string outputPath)
        {
            // A build usa a cena salva no disco: pergunta se quer salvar mudanças pendentes.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Nome que aparece na janela do Windows e na aba do navegador (antes era "My project").
            PlayerSettings.productName = GameTitle;

            // Menu primeiro (é a cena que abre o jogo), depois a fase. A SampleScene fica de fora.
            bool hasMenu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene) != null;
            if (!hasMenu) Debug.LogWarning("[Vasco] Sem menu inicial: rode Vasco > Construir Menu Inicial.");

            var options = new BuildPlayerOptions
            {
                scenes = hasMenu ? new[] { MenuScene, GameScene } : new[] { GameScene },
                locationPathName = outputPath,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.AutoRunPlayer // abre o jogo quando terminar
            };

            Debug.Log($"[Vasco] Gerando build {target}... (a primeira vez pode demorar alguns minutos)");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                float sizeMb = summary.totalSize / (1024f * 1024f);
                Debug.Log($"[Vasco] Build OK: {outputPath} ({sizeMb:0.0} MB, {summary.totalTime.TotalSeconds:0}s).");
            }
            else
            {
                Debug.LogError($"[Vasco] Build FALHOU ({summary.result}): {summary.totalErrors} erro(s). " +
                               "Veja as mensagens vermelhas acima no Console.");
            }
        }
    }
}
