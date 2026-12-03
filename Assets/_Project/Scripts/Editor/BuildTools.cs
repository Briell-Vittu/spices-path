using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VascoRunner.EditorTools
{
    /// <summary>
    /// Build em um clique: menu Vasco > Build.
    /// Gera o jogo na pasta "Builds" (fora de Assets) e já abre para testar.
    ///   - Windows: cria uma pasta LIMPA em Builds/Entrega/SpicesPath, executa o jogo e gera o zip
    ///              da entrega já com o nome exigido pela Week Jam (ver Delivery abaixo).
    ///   - WebGL:   cria Builds/WebGL (pronto para subir no itch.io) e abre no navegador
    ///              através de um servidor local da própria Unity.
    /// </summary>
    public static class BuildTools
    {
        /// <summary>Nome oficial do jogo: título da janela, aba do navegador e título do menu.</summary>
        public const string GameTitle = "Spices Path";

        // Regra de nomenclatura da Week Jam IPCA: grupo#N_nome1_nome2_..._<produto>.
        // Nomes sem espaços e sem acentos (mais seguros em zip, Drive e e-mail).
        // Faltou alguém do grupo? Acrescente aqui: o nome do zip muda sozinho.
        private const string GroupTag = "grupo#7";
        // Todos os alunos do grupo (DJD e MDM), primeiro e último nome. Duas "Lara": o sobrenome diferencia.
        private static readonly string[] Members =
        {
            // DJD
            "VictorFerreira", "AndreyMartins", "CalebBraganca", "JoaoFarias",
            // MDM
            "RomanBezuglyy", "LaraOliveira", "LuanaMourao", "LaraFerreira"
        };

        /// <summary>Ex.: Delivery("prototipo") = grupo#7_VictorFerreira_AndreyMartins_..._LaraFerreira_prototipo</summary>
        public static string Delivery(string product) => $"{GroupTag}_{string.Join("_", Members)}_{product}";

        private const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameScene = "Assets/_Project/Scenes/Greybox_Lanes.unity";

        private const string DeliveryFolder = "Builds/Entrega";
        private const string WindowsFolder = DeliveryFolder + "/SpicesPath";

        // Pasta que a Unity gera junto da build com arquivos de depuração. NÃO vai para a entrega.
        private const string DoNotShipMarker = "_BackUpThisFolder_ButDontShipItWithYourGame";

        [MenuItem("Vasco/Build/Windows (gerar, jogar e criar o zip da entrega)")]
        private static void BuildWindows()
        {
            // Pasta limpa a cada build: nada de arquivos velhos de builds anteriores no zip.
            FileUtil.DeleteFileOrDirectory(WindowsFolder);

            if (Build(BuildTarget.StandaloneWindows64, WindowsFolder + "/SpicesPath.exe"))
                CreateDeliveryZip(WindowsFolder, Delivery("prototipo"));
        }

        [MenuItem("Vasco/Build/Abrir pasta da entrega")]
        private static void OpenDeliveryFolder()
        {
            Directory.CreateDirectory(DeliveryFolder);
            EditorUtility.RevealInFinder(DeliveryFolder);
        }

        /// <summary>
        /// Compacta a build em Builds/Entrega/&lt;nome&gt;.zip. Dentro do zip fica uma pasta "Spices Path"
        /// com o .exe, sem a pasta de depuração da Unity.
        /// </summary>
        private static void CreateDeliveryZip(string buildFolder, string zipName)
        {
            string zipPath = Path.Combine(DeliveryFolder, zipName + ".zip");
            if (File.Exists(zipPath)) File.Delete(zipPath);

            string root = Path.GetFullPath(buildFolder);
            using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                {
                    string relative = file.Substring(root.Length + 1).Replace('\\', '/');
                    if (relative.Contains(DoNotShipMarker)) continue;
                    zip.CreateEntryFromFile(file, $"{GameTitle}/{relative}", System.IO.Compression.CompressionLevel.Optimal);
                }
            }

            float sizeMb = new FileInfo(zipPath).Length / (1024f * 1024f);
            Debug.Log($"[Vasco] Zip da entrega pronto: {zipPath} ({sizeMb:0.0} MB). Menu Vasco > Build > Abrir pasta da entrega.");
            EditorUtility.RevealInFinder(zipPath);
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

        /// <summary>Gera a build. Retorna true se deu certo.</summary>
        private static bool Build(BuildTarget target, string outputPath)
        {
            // A build usa a cena salva no disco: pergunta se quer salvar mudanças pendentes.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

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
                return true;
            }

            Debug.LogError($"[Vasco] Build FALHOU ({summary.result}): {summary.totalErrors} erro(s). " +
                           "Veja as mensagens vermelhas acima no Console.");
            return false;
        }
    }
}
