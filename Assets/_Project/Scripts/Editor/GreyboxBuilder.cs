using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace VascoRunner.EditorTools
{
    /// <summary>
    /// Ferramenta de editor: monta a cena de greybox em um clique.
    /// Menu: Vasco > Construir Greybox.
    /// Fica numa pasta "Editor", então NÃO entra na build do jogo.
    /// </summary>
    public static class GreyboxBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/Greybox_Lanes.unity";
        private const string MenuScenePath = Root + "/Scenes/MainMenu.unity";

        // Valores do rascunho do grupo: 4 pistas.
        private const int LaneCount = 4;
        private const float LaneWidth = 2.5f;
        private const int StartLane = 1;

        // Câmera: projeção, inclinação (Pitch, eixo X) e giro (Yaw, eixo Y).
        //   SINAL DO YAW: negativo = pistas sobem para a DIREITA; positivo = sobem para a ESQUERDA.
        //   ATUAL: perspectiva, Pitch 42 / Yaw -40 = pistas "deitadas" do canto inferior esquerdo
        //          para o canto superior direito, convergindo ao longe.
        //   Outras opções já testadas:
        //     Ortográfica, Pitch 35 / Yaw 45, Size 8 = isométrica diagonal (subia para a esquerda).
        //     Ortográfica, Pitch 50 / Yaw 0,  Size 7 = pistas na vertical.
        private const bool CamOrthographic = false;
        private const float CamPitch = 42f;      // maior = mais de cima; menor = mais "deitado"
        private const float CamYaw = -40f;       // 0 = vertical; -30 = mais em pé; -50 = mais deitado (quase de canto a canto)
        private const float CamFieldOfView = 40f; // só perspectiva: menor = menos distorção nas bordas
        private const float CamOrthoSize = 8f;    // só ortográfica
        private const float CamDistance = 16f;   // menor = câmera mais perto (objetos maiores). Era 22.
        private const float CamLookAhead = 3f;   // mira à frente do navio: maior = navio mais para BAIXO na tela. Era 4.5
                                                 // (a popa saía da tela na última pista).
        private const float CamFocusX = 1.5f;    // desloca a mira para as pistas da direita, que ficam mais embaixo na tela.

        // Neblina: esconde as pedras e inimigos nascendo no horizonte (a perspectiva enxerga longe).
        // A cor também é o fundo da câmera, para o horizonte "sumir" na neblina.
        private static readonly Color SeaHaze = new Color(0.62f, 0.78f, 0.9f);
        // A neblina é medida a partir da CÂMERA: se a câmera chega mais perto, diminua os dois valores
        // na mesma proporção, senão as pedras e os inimigos aparecem "do nada" no horizonte.
        private const float FogStart = 34f;      // distância da câmera onde a neblina começa (era 40)
        private const float FogEnd = 69f;        // distância onde tudo some (era 75)

        // Sprites do grupo no mundo 3D (Assets/_Project/Art/World).
        //   PixelsPerUnit: quantos pixels da arte cabem em 1 unidade (a pista tem 2.5).
        //   Menor = tudo maior. O mesmo valor para todos mantém os pixels do mesmo tamanho.
        //   Pivot: ponto da imagem (0 a 1) que fica no centro da pista = MEIO do casco (entre a quilha
        //          e a amurada), para o barco parecer centralizado na pista e não "apoiado" na linha do meio.
        //          X anda pela quilha, Y sobe a partir da base da imagem. Y maior = barco mais para BAIXO na tela.
        //          Dá para testar ao vivo: no Play, mude o Pivot do componente SpriteBillboard (objeto "Sprite").
        //   ArtKeelAngle: ângulo da quilha desenhada (linha de pixel art 2:1 = 26.57°). O SpriteBillboard
        //          gira a imagem para essa linha seguir a pista na tela.
        private const float WorldPixelsPerUnit = 48f;
        private const float ArtKeelAngle = 26.57f;
        private const string ShipArtFile = "Ship_Vasco.png";
        private const string EnemyArtFile = "Enemy_Pirate.png";
        private const string RockArtFile = "Rock_01.png";
        private static readonly Vector2 ShipPivot = new Vector2(0.535f, 0.26f);  // quilha em ~0.14, amurada em ~0.37
        private static readonly Vector2 EnemyPivot = new Vector2(0.62f, 0.23f);  // quilha em ~0.09, amurada em ~0.37
        private static readonly Vector2 RockPivot = new Vector2(0.5f, 0.15f);

        // Boss (fase 2). Enquanto a equipe de arte não entrega Art/World/Boss_Galleon.png,
        // o boss usa a arte do pirata, maior e mais escura.
        private const string BossArtFile = "Boss_Galleon.png";
        // Medido na arte (155x154): quilha de x=36 a x=132 na linha 2:1, centro do casco ~40 px acima da base.
        private static readonly Vector2 BossPivot = new Vector2(0.54f, 0.26f);
        private const float BossPlaceholderScale = 1.9f;
        private static readonly Color BossPlaceholderColor = new Color(0.62f, 0.5f, 0.55f);
        private const float BossHoldDistance = 12f; // quão à frente do Vasco ele luta (era 14: saía da tela)
        // Altura máxima do boss no mundo: se a arte final vier grande, ela é reduzida até caber
        // na tela (com a câmera afastada da luta). O provisório tem ~2.7.
        // 3.3 deixa a arte de 154 px na mesma escala dos outros sprites (48 px por unidade = 3.2 de altura):
        // pixels do mesmo tamanho do Vasco e do pirata, e ainda cabe na tela com a câmera da luta.
        private const float BossMaxHeight = 3.3f;

        // Clima do pôr do sol (fase 2). Ajustes finos: no arquivo Data/Level_2 (seção Clima).
        private static readonly Color SunsetSky = new Color(0.95f, 0.56f, 0.42f);
        private static readonly Color SunsetTint = new Color(1f, 0.8f, 0.7f);
        private static readonly Color SunsetSun = new Color(1f, 0.62f, 0.4f);

        [MenuItem("Vasco/Construir Greybox")]
        public static void Build()
        {
            // Pergunta se quer salvar a cena aberta antes de trocar.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Greybox",
                    "A cena Greybox_Lanes já existe. Recriar do zero?", "Recriar", "Cancelar"))
                return;

            CreateFolders();

            // Oceano: tiles isométricos da arte (Art/World/Ocean) ou, se faltarem, azul liso.
            Material oceanMat = CreateOceanTilesMaterial()
                                ?? GetOrCreateMaterial("M_Ocean", new Color(0.13f, 0.45f, 0.75f));
            Material shipMat = GetOrCreateMaterial("M_Ship", new Color(0.55f, 0.27f, 0.12f));
            Material laneMat = GetOrCreateLaneLineMaterial(); // transparente: pisca e depois fica em 10%
            Material rockMat = GetOrCreateMaterial("M_Rock", new Color(0.4f, 0.4f, 0.42f));
            Material enemyMat = GetOrCreateMaterial("M_Enemy", new Color(0.25f, 0.25f, 0.3f));
            Material warningMat = GetOrCreateMaterial("M_Warning", new Color(1f, 0.1f, 0.1f));
            Material cannonballMat = GetOrCreateMaterial("M_Cannonball", new Color(0.08f, 0.08f, 0.08f));
            Material flashWhiteMat = GetOrCreateMaterial("M_HitFlash_White", Color.white, unlit: true);

            // Cena nova já com Main Camera e Directional Light.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // --- Oceano e linhas das pistas, agrupados em "Environment" (que segue o navio em Z) ---
            Transform environment = new GameObject("Environment").transform;
            CreatePrimitive(PrimitiveType.Plane, "Ocean", environment,
                new Vector3(0f, 0f, 225f), new Vector3(8f, 1f, 55f), oceanMat); // 80 de largura: sem "chão" aparecendo nos cantos

            // Uma linha em cada borda de pista: com 4 pistas são 5 linhas (2 bordas + 3 divisórias).
            float halfWidth = LaneCount * LaneWidth * 0.5f;
            var laneLines = new Renderer[LaneCount + 1];
            for (int i = 0; i <= LaneCount; i++)
            {
                float x = -halfWidth + i * LaneWidth;
                laneLines[i] = CreatePrimitive(PrimitiveType.Cube, $"LaneLine_{i}", environment,
                    new Vector3(x, 0.02f, 225f), new Vector3(0.1f, 0.02f, 550f), laneMat).GetComponent<Renderer>();
                laneLines[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Piscam 3 s com opacidade total no começo da fase e depois ficam em 10%.
            var flasher = environment.gameObject.AddComponent<LaneLinesFlasher>();
            var flasherSo = new SerializedObject(flasher);
            SerializedProperty lineList = flasherSo.FindProperty("lines");
            lineList.arraySize = laneLines.Length;
            for (int i = 0; i < laneLines.Length; i++)
                lineList.GetArrayElementAtIndex(i).objectReferenceValue = laneLines[i];
            flasherSo.ApplyModifiedPropertiesWithoutUndo();

            // --- Navio: Vasco (lógica) > Model (visual) > Hull + Bow ---
            var vasco = new GameObject("Vasco");
            float startX = (StartLane - (LaneCount - 1) * 0.5f) * LaneWidth;
            vasco.transform.position = new Vector3(startX, 0f, 0f);
            var model = new GameObject("Model");
            model.transform.SetParent(vasco.transform, false);

            // Visual: sprite do grupo (Art/World/Ship_Vasco.png) ou, se não existir, cubos provisórios.
            // O HitFeedback "achata" o sprite (squashTarget); nos cubos, o Model inteiro.
            Transform squashTarget = model.transform;
            Sprite shipArt = LoadWorldArt(ShipArtFile);
            if (shipArt != null)
            {
                squashTarget = CreateWorldSprite(model.transform, shipArt, ShipPivot, alignToLane: true);
            }
            else
            {
                CreatePrimitive(PrimitiveType.Cube, "Hull", model.transform,
                    new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 2f), shipMat);
                CreatePrimitive(PrimitiveType.Cube, "Bow", model.transform,
                    new Vector3(0f, 0.3f, 1.2f), new Vector3(0.6f, 0.4f, 0.5f), shipMat);
            }

            var controller = vasco.AddComponent<ShipController>();
            var controllerSo = new SerializedObject(controller);
            controllerSo.FindProperty("model").objectReferenceValue = model.transform;
            controllerSo.FindProperty("laneCount").intValue = LaneCount;
            controllerSo.FindProperty("laneWidth").floatValue = LaneWidth;
            controllerSo.FindProperty("startLane").intValue = StartLane;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            // Física: collider no objeto de LÓGICA (não inclina) + Rigidbody kinematic.
            // Kinematic = a física detecta toques (triggers), mas não empurra o navio.
            var shipCollider = vasco.AddComponent<BoxCollider>();
            shipCollider.center = new Vector3(0f, 0.4f, 0.1f);
            shipCollider.size = new Vector3(1f, 0.8f, 2.2f);
            var body = vasco.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var health = vasco.AddComponent<PlayerHealth>();
            SetReference(health, "model", model.transform);

            // Efeito de dano do jogador: corpo todo BRANCO (igual ao inimigo, como no vídeo de referência),
            // com mais hit-stop e tremor que o inimigo (perder vida tem que ser sentido).
            var playerFeedback = vasco.AddComponent<HitFeedback>();
            var feedbackSo = new SerializedObject(playerFeedback);
            feedbackSo.FindProperty("model").objectReferenceValue = squashTarget;
            feedbackSo.FindProperty("flashMaterial").objectReferenceValue = flashWhiteMat;
            feedbackSo.FindProperty("flashDuration").floatValue = 0.12f;
            feedbackSo.FindProperty("hitStop").floatValue = 0.1f;
            feedbackSo.FindProperty("shakeStrength").floatValue = 0.3f;
            feedbackSo.FindProperty("shakeDuration").floatValue = 0.25f;
            feedbackSo.ApplyModifiedPropertiesWithoutUndo();
            if (health.onDamaged == null) health.onDamaged = new UnityEngine.Events.UnityEvent();
            if (health.onDeath == null) health.onDeath = new UnityEngine.Events.UnityEvent();
            UnityEventTools.AddPersistentListener(health.onDamaged, playerFeedback.Play);
            UnityEventTools.AddPersistentListener(health.onDeath, playerFeedback.PlayHeavy);

            // Canhão de proa: o "Muzzle" fica no objeto de lógica, então a mira não inclina.
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(vasco.transform, false);
            muzzle.localPosition = new Vector3(0f, 0.4f, 1.6f);

            var shooter = vasco.AddComponent<PlayerShooter>();
            SetReference(shooter, "projectilePrefab", CreateCannonballPrefab(cannonballMat));
            SetReference(shooter, "muzzle", muzzle);

            // Sons do Vasco: canhão a cada tiro; madeira quebrando ao levar dano; explosão ao afundar.
            SoundEffect shotSound = AddSound(vasco.transform, "Sfx_Cannon", CannonSfx, 0.5f, new Vector2(0.95f, 1.08f), false, out _);
            if (shotSound != null) UnityEventTools.AddPersistentListener(shooter.onShoot, shotSound.Play);
            SoundEffect hurtSound = AddSound(vasco.transform, "Sfx_Damage", WoodBreakSfx, 0.9f, new Vector2(0.95f, 1.05f), false, out _);
            if (hurtSound != null) UnityEventTools.AddPersistentListener(health.onDamaged, hurtSound.Play);
            SoundEffect deathSound = AddSound(vasco.transform, "Sfx_Explosion", ExplosionSfx, 1f, new Vector2(0.85f, 0.9f), false, out _);
            if (deathSound != null) UnityEventTools.AddPersistentListener(health.onDeath, deathSound.Play);

            SetReference(environment.gameObject.AddComponent<FollowZ>(), "target", vasco.transform);

            // --- Pedregulhos: prefab + spawner ---
            Obstacle rockPrefab = CreateRockPrefab(rockMat);
            EnsurePrefabSprite(rockPrefab, RockArtFile, RockPivot, alignToLane: false);
            var spawner = new GameObject("ObstacleSpawner").AddComponent<ObstacleSpawner>();
            SetReference(spawner, "ship", controller);
            SetReference(spawner, "rockPrefab", rockPrefab);

            // --- Barcos inimigos: prefab + spawner ---
            var enemySpawner = new GameObject("EnemySpawner").AddComponent<EnemySpawner>();
            SetReference(enemySpawner, "ship", controller);
            EnemyShip enemyPrefab = CreateEnemyPrefab(enemyMat, warningMat);
            EnsureEnemyHitFeedback(enemyPrefab, flashWhiteMat);
            EnsurePrefabSprite(enemyPrefab, EnemyArtFile, EnemyPivot, alignToLane: true);
            EnsureEnemySounds(enemyPrefab);
            SetReference(enemySpawner, "enemyPrefab", enemyPrefab);
            SetReference(enemySpawner, "obstacles", spawner);

            // --- Boss da fase 2 (o LevelManager cria na hora certa) + as duas fases ---
            BossShip bossPrefab = CreateBossPrefab(enemyMat, warningMat, CreateBossCannonballPrefab(warningMat));
            EnsureBossLayout(bossPrefab);
            EnsureBossHitFeedback(bossPrefab, flashWhiteMat);
            Sprite bossArt = LoadWorldArt(BossArtFile);
            if (bossArt != null)
                EnsurePrefabSprite(bossPrefab, BossArtFile, BossPivot, alignToLane: true,
                    Mathf.Max(WorldPixelsPerUnit, bossArt.rect.height / BossMaxHeight));
            else
                EnsurePrefabSprite(bossPrefab, EnemyArtFile, EnemyPivot, alignToLane: true,
                    WorldPixelsPerUnit / BossPlaceholderScale, "M_Sprite_Boss_Placeholder", BossPlaceholderColor);
            EnsureBossSounds(bossPrefab);
            LevelDefinition[] levels = EnsureLevelDefinitions(); // [0] fase 1, [1] fase 2

            // --- Câmera ---
            // Posiciona a câmera "CamDistance" unidades atrás do ponto que ela deve olhar
            // (o centro das pistas, um pouco à frente do navio).
            Camera cam = Object.FindAnyObjectByType<Camera>(); // a cena nova só tem uma câmera
            cam.orthographic = CamOrthographic;
            cam.orthographicSize = CamOrthoSize;
            cam.fieldOfView = CamFieldOfView;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = FogEnd + 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SeaHaze;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = SeaHaze;
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;

            Quaternion camRotation = Quaternion.Euler(CamPitch, CamYaw, 0f);
            Vector3 focus = new Vector3(CamFocusX, 0f, CamLookAhead);
            cam.transform.SetPositionAndRotation(focus - camRotation * Vector3.forward * CamDistance, camRotation);

            var follow = cam.gameObject.AddComponent<CameraFollow>();
            SetReference(follow, "target", vasco.transform);

            // --- Fase: progresso, vitória, derrota ---
            var level = new GameObject("LevelManager").AddComponent<LevelManager>();
            var levelSo = new SerializedObject(level);
            levelSo.FindProperty("ship").objectReferenceValue = controller;
            levelSo.FindProperty("health").objectReferenceValue = health;
            levelSo.FindProperty("obstacles").objectReferenceValue = spawner;
            levelSo.FindProperty("enemies").objectReferenceValue = enemySpawner;
            levelSo.FindProperty("cam").objectReferenceValue = cam;
            levelSo.FindProperty("sun").objectReferenceValue = Object.FindAnyObjectByType<Light>();
            levelSo.FindProperty("defaultLevel").objectReferenceValue = levels[0];
            levelSo.FindProperty("bossPrefab").objectReferenceValue = bossPrefab;
            levelSo.FindProperty("bossSpawnAhead").floatValue = 42f;
            levelSo.FindProperty("cameraFollow").objectReferenceValue = follow;
            Behaviour[] stopOnEnd = { controller, shooter, spawner, enemySpawner };
            SerializedProperty stopList = levelSo.FindProperty("disableOnEnd");
            stopList.arraySize = stopOnEnd.Length;
            for (int i = 0; i < stopOnEnd.Length; i++)
                stopList.GetArrayElementAtIndex(i).objectReferenceValue = stopOnEnd[i];
            levelSo.ApplyModifiedPropertiesWithoutUndo();

            // --- Dificuldade: 3 perfis em Assets/_Project/Data + o diretor usando o Normal ---
            DifficultyProfile[] profiles = EnsureDifficultyProfiles(); // [0] fácil, [1] normal, [2] difícil
            DifficultyProfile normal = profiles[1];

            var director = new GameObject("DifficultyDirector").AddComponent<DifficultyDirector>();
            SetReference(director, "profile", normal);
            SetReference(director, "level", level);
            SetReference(director, "ship", controller);
            SetReference(director, "obstacles", spawner);
            SetReference(director, "enemies", enemySpawner);

            // --- HUD (corações, munição, alerta, progresso, tela final) ---
            BuildHud(health, shooter, enemySpawner, cam, level);

            // O HUD de corações substitui o texto de debug "Vidas: X".
            var healthSo = new SerializedObject(health);
            healthSo.FindProperty("showDebugLives").boolValue = false;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            CreateEventSystem(); // necessário para clicar/navegar nos botões (pausa e tela final)

            // Trilha da fase + som do mar baixinho por baixo (os dois em loop, com fade-in).
            CreateMusic("GameMusic", GameMusicFile, 0.45f);
            CreateMusic("OceanAmbience", OceanAmbienceFile, 0.25f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            UpdateBuildSettings(); // necessário para o "jogar de novo" e o "menu principal" (LoadScene)
            Selection.activeGameObject = vasco;
            Debug.Log("[Vasco] Greybox criado em " + ScenePath + ". Aperte Play e use A/D ou as setas.");
        }

        // Mesmo padrão do navio: "Rock" (lógica + collider) > "Model" (visual trocável pela arte).
        private static Obstacle CreateRockPrefab(Material material)
        {
            string path = $"{Root}/Prefabs/Rock.prefab";

            // Se o prefab já existe, reaproveita: não apaga a arte que alguém já colocou nele.
            var existing = AssetDatabase.LoadAssetAtPath<Obstacle>(path);
            if (existing != null) return existing;

            var rock = new GameObject("Rock");
            var model = new GameObject("Model");
            model.transform.SetParent(rock.transform, false);
            CreatePrimitive(PrimitiveType.Sphere, "Boulder", model.transform,
                new Vector3(0f, 0.3f, 0f), new Vector3(1.6f, 1f, 1.6f), material);

            var trigger = rock.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.3f, 0f);
            trigger.radius = 0.8f;
            rock.AddComponent<Obstacle>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rock, path);
            Object.DestroyImmediate(rock); // remove a cópia temporária da cena
            return prefab.GetComponent<Obstacle>();
        }

        private static Projectile CreateCannonballPrefab(Material material)
        {
            string path = $"{Root}/Prefabs/Cannonball.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<Projectile>(path);
            if (existing != null) return existing;

            var ball = new GameObject("Cannonball");
            var model = new GameObject("Model");
            model.transform.SetParent(ball.transform, false);
            CreatePrimitive(PrimitiveType.Sphere, "Ball", model.transform,
                Vector3.zero, Vector3.one * 0.35f, material);

            var trigger = ball.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.25f;
            var body = ball.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            ball.AddComponent<Projectile>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(ball, path);
            Object.DestroyImmediate(ball);
            return prefab.GetComponent<Projectile>();
        }

        // "Enemy" (lógica, collider, faixas de aviso) > "Model" (visual virado para o jogador).
        private static EnemyShip CreateEnemyPrefab(Material hullMaterial, Material warningMaterial)
        {
            string path = $"{Root}/Prefabs/Enemy.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyShip>(path);
            if (existing != null) return existing;

            var enemy = new GameObject("Enemy");
            var model = new GameObject("Model");
            model.transform.SetParent(enemy.transform, false);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // proa para -Z, na direção do Vasco
            CreatePrimitive(PrimitiveType.Cube, "Hull", model.transform,
                new Vector3(0f, 0.3f, 0f), new Vector3(1.1f, 0.7f, 2.2f), hullMaterial);
            CreatePrimitive(PrimitiveType.Cube, "Bow", model.transform,
                new Vector3(0f, 0.3f, 1.3f), new Vector3(0.6f, 0.5f, 0.5f), hullMaterial);
            CreatePrimitive(PrimitiveType.Cube, "Mast", model.transform,
                new Vector3(0f, 1.1f, 0f), new Vector3(0.12f, 1.2f, 0.12f), hullMaterial);

            // Faixas de aviso: X é ajustado em EnemyShip.Init() conforme a largura da pista.
            GameObject left = CreatePrimitive(PrimitiveType.Cube, "Warning_L", enemy.transform,
                new Vector3(-LaneWidth, 0.03f, 0f), new Vector3(LaneWidth * 0.9f, 0.02f, 3f), warningMaterial);
            GameObject right = CreatePrimitive(PrimitiveType.Cube, "Warning_R", enemy.transform,
                new Vector3(LaneWidth, 0.03f, 0f), new Vector3(LaneWidth * 0.9f, 0.02f, 3f), warningMaterial);
            left.SetActive(false);
            right.SetActive(false);

            var trigger = enemy.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.4f, 0f);
            trigger.size = new Vector3(1.1f, 0.8f, 2.4f);
            var body = enemy.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var ship = enemy.AddComponent<EnemyShip>();
            SetReference(ship, "model", model.transform);
            SetReference(ship, "warningLeft", left);
            SetReference(ship, "warningRight", right);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, path);
            Object.DestroyImmediate(enemy);
            return prefab.GetComponent<EnemyShip>();
        }

        // Bala do boss: maior, vermelha (visível no mar escuro) e LENTA, para dar tempo de desviar.
        private static Projectile CreateBossCannonballPrefab(Material material)
        {
            string path = $"{Root}/Prefabs/BossCannonball.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<Projectile>(path);
            if (existing != null) return existing;

            var ball = new GameObject("BossCannonball");
            var model = new GameObject("Model");
            model.transform.SetParent(ball.transform, false);
            CreatePrimitive(PrimitiveType.Sphere, "Ball", model.transform, new Vector3(0f, 0.4f, 0f), Vector3.one * 0.6f, material);

            var trigger = ball.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.4f, 0f);
            trigger.radius = 0.35f;
            var body = ball.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var projectile = ball.AddComponent<Projectile>();
            var so = new SerializedObject(projectile);
            so.FindProperty("speed").floatValue = 14f;   // jogador: 35
            so.FindProperty("lifetime").floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(ball, path);
            Object.DestroyImmediate(ball);
            return prefab.GetComponent<Projectile>();
        }

        // "Boss" (lógica, collider, faixa de aviso, canhão) > "Model" (visual: sprite trocável pela arte).
        private static BossShip CreateBossPrefab(Material hullMaterial, Material warningMaterial, Projectile ballPrefab)
        {
            string path = $"{Root}/Prefabs/Boss.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<BossShip>(path);
            if (existing != null) return existing;

            var boss = new GameObject("Boss");
            var model = new GameObject("Model");
            model.transform.SetParent(boss.transform, false);
            CreatePrimitive(PrimitiveType.Cube, "Hull", model.transform,
                new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 4f), hullMaterial); // provisório (o sprite substitui)

            // Faixa de aviso do tiro: da proa do boss até perto do Vasco, na pista dele.
            // (Tamanho e posição são acertados em EnsureBossLayout, conforme BossHoldDistance.)
            GameObject telegraph = CreatePrimitive(PrimitiveType.Cube, "Telegraph", boss.transform,
                Vector3.zero, Vector3.one, warningMaterial);
            telegraph.SetActive(false);

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(boss.transform, false);
            muzzle.localPosition = new Vector3(0f, 0f, -2.2f);

            var trigger = boss.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.6f, 0f);
            trigger.size = new Vector3(2f, 1.2f, 4f);
            var body = boss.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var ship = boss.AddComponent<BossShip>();
            var so = new SerializedObject(ship);
            so.FindProperty("model").objectReferenceValue = model.transform;
            so.FindProperty("telegraph").objectReferenceValue = telegraph;
            so.FindProperty("muzzle").objectReferenceValue = muzzle;
            so.FindProperty("projectilePrefab").objectReferenceValue = ballPrefab;
            so.FindProperty("holdDistance").floatValue = BossHoldDistance;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(boss, path);
            Object.DestroyImmediate(boss);
            return prefab.GetComponent<BossShip>();
        }

        /// <summary>
        /// Acerta no prefab do boss (mesmo se ele já existir) a distância de luta e a faixa de aviso,
        /// para valerem sempre as constantes acima.
        /// </summary>
        private static void EnsureBossLayout(BossShip prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var boss = root.GetComponent<BossShip>();
                var so = new SerializedObject(boss);
                so.FindProperty("holdDistance").floatValue = BossHoldDistance;
                so.ApplyModifiedPropertiesWithoutUndo();

                Transform telegraph = root.transform.Find("Telegraph");
                if (telegraph != null)
                {
                    float stripLength = BossHoldDistance - 2f;
                    telegraph.localPosition = new Vector3(0f, 0.03f, -2f - stripLength * 0.5f);
                    telegraph.localScale = new Vector3(LaneWidth * 0.45f, 0.02f, stripLength);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Mesmo efeito de impacto dos inimigos: On Hit → Play, On Sunk → PlayHeavy.
        private static void EnsureBossHitFeedback(BossShip prefab, Material flashMaterial)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<HitFeedback>() != null) return; // já configurado

                var boss = root.GetComponent<BossShip>();
                var feedback = root.AddComponent<HitFeedback>();
                SetReference(feedback, "model", root.transform.Find("Model"));
                SetReference(feedback, "flashMaterial", flashMaterial);
                UnityEventTools.AddPersistentListener(boss.onHit, feedback.Play);
                UnityEventTools.AddPersistentListener(boss.onSunk, feedback.PlayHeavy);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// As duas fases (arquivos em Data). Só cria o que não existe: ajustes feitos à mão ficam.
        /// </summary>
        private static LevelDefinition[] EnsureLevelDefinitions()
        {
            DifficultyProfile[] profiles = EnsureDifficultyProfiles(); // [0] fácil, [1] normal, [2] difícil

            LevelDefinition level2 = GetOrCreateLevel("Level_2", l =>
            {
                l.displayName = "Fase 2 - Pôr do sol";
                l.duration = 90f;
                l.hasBoss = true;
                l.winMessage = "Rota das Especiarias concluída!";
                l.maxLives = 5;
                l.startLives = 3;
                l.extraLivesOnEnter = 2;
                l.fogColor = SunsetSky;
                l.worldTint = SunsetTint;
                l.sunColor = SunsetSun;
                l.sunIntensity = 0.9f;
            });

            LevelDefinition level1 = GetOrCreateLevel("Level_1", l =>
            {
                l.displayName = "Fase 1";
                l.duration = 120f;
                l.hasBoss = false;
                l.winMessage = "Próxima parada: o pôr do sol...";
                l.maxLives = 3;
                l.startLives = 3;
                l.extraLivesOnEnter = 0;
                l.fogColor = SeaHaze;
                l.worldTint = Color.white;
            });

            // Preenche só o que estiver vazio (arquivos antigos não tinham esses campos;
            // um perfil trocado à mão no Inspector é mantido).
            bool changed = false;
            if (level1.nextLevel == null) { level1.nextLevel = level2; changed = true; }
            changed |= FillDifficulty(level1, profiles[0], profiles[1]); // Fase 1: Fácil → Normal
            changed |= FillDifficulty(level2, profiles[1], profiles[2]); // Fase 2: Normal → Difícil
            if (changed) AssetDatabase.SaveAssets();
            return new[] { level1, level2 };
        }

        private static bool FillDifficulty(LevelDefinition level, DifficultyProfile start, DifficultyProfile end)
        {
            if (level.startDifficulty != null && level.endDifficulty != null) return false;
            if (level.startDifficulty == null) level.startDifficulty = start;
            if (level.endDifficulty == null) level.endDifficulty = end;
            EditorUtility.SetDirty(level);
            return true;
        }

        private static LevelDefinition GetOrCreateLevel(string name, System.Action<LevelDefinition> setup)
        {
            string path = $"{Root}/Data/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (existing != null) return existing;

            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            setup(level);
            AssetDatabase.CreateAsset(level, path);
            return level;
        }

        // ------------------------------------------------------------------ HUD

        private static void BuildHud(PlayerHealth health, PlayerShooter shooter, EnemySpawner enemySpawner,
            Camera cam, LevelManager level)
        {
            Sprite boatSprite = GetOrCreateSprite("BoatIcon", 128, BoatShape);
            Sprite flagSprite = GetOrCreateSprite("FlagIcon", 128, FlagShape);
            Sprite heartSprite = GetOrCreateSprite("Heart", 128, HeartShape);
            Sprite circleSprite = GetOrCreateSprite("Circle", 64, CircleShape);
            Sprite alertSprite = GetOrCreateSprite("Alert", 128, AlertShape);
            Sprite squareSprite = GetOrCreateSprite("Square", 8, (u, v) => Color.white);

            // Canvas que se adapta ao tamanho da tela (referência 1920x1080).
            GameObject canvasGo = CreateCanvas("HUD");

            // Vida: canto superior esquerdo. Arte do grupo (escudos, uma imagem por quantidade
            // de vidas) se existir; senão, os corações provisórios.
            RectTransform heartsLayer = CreateLayer("Hearts", canvasGo.transform);
            Sprite shieldFull = LoadArt("HUD/Shield_Full.png");
            Sprite shieldEmpty = LoadArt("HUD/Shield_Empty.png");
            Sprite[] hpSprites =
            {
                LoadArt("HUD/HP_0.png"), LoadArt("HUD/HP_1.png"), LoadArt("HUD/HP_2.png"), LoadArt("HUD/HP_3.png")
            };
            if (shieldFull != null && shieldEmpty != null)
            {
                // Um escudo por vida máxima da fase (3 na fase 1, até 5 na fase 2).
                const int shieldScale = 3;
                Image firstShield = CreatePixelImage("Shield_1", heartsLayer, shieldFull,
                    new Vector2(0f, 1f), new Vector2(30f, -30f), shieldScale);
                var shields = heartsLayer.gameObject.AddComponent<ShieldsHUD>();
                var shieldsSo = new SerializedObject(shields);
                shieldsSo.FindProperty("health").objectReferenceValue = health;
                shieldsSo.FindProperty("shieldTemplate").objectReferenceValue = firstShield;
                shieldsSo.FindProperty("fullSprite").objectReferenceValue = shieldFull;
                shieldsSo.FindProperty("emptySprite").objectReferenceValue = shieldEmpty;
                shieldsSo.FindProperty("spacing").floatValue = 28f * shieldScale; // mesmo espaço da arte HP_3
                shieldsSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (System.Array.TrueForAll(hpSprites, s => s != null))
            {
                Image livesImage = CreatePixelImage("Lives", heartsLayer, hpSprites[3],
                    new Vector2(0f, 1f), new Vector2(30f, -30f), 3);
                var livesHud = heartsLayer.gameObject.AddComponent<LivesSpriteHUD>();
                var livesSo = new SerializedObject(livesHud);
                livesSo.FindProperty("health").objectReferenceValue = health;
                livesSo.FindProperty("image").objectReferenceValue = livesImage;
                SerializedProperty spriteList = livesSo.FindProperty("spritesByLives");
                spriteList.arraySize = hpSprites.Length;
                for (int i = 0; i < hpSprites.Length; i++)
                    spriteList.GetArrayElementAtIndex(i).objectReferenceValue = hpSprites[i];
                livesSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Image heartTemplate = CreateImage("HeartTemplate", heartsLayer, heartSprite,
                    new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(64f, 64f), Color.white);
                var hearts = heartsLayer.gameObject.AddComponent<HeartsHUD>();
                SetReference(hearts, "health", health);
                SetReference(hearts, "heartTemplate", heartTemplate);
            }

            // Munição: canto inferior esquerdo. Com a arte do grupo: ícone de recarga
            // (escuro embaixo, aceso por cima enchendo em círculo) e as balas ao lado.
            RectTransform ammoLayer = CreateLayer("Ammo", canvasGo.transform);
            Sprite cooldownReady = LoadArt("HUD/Cooldown_Ready.png");
            Sprite cooldownReloading = LoadArt("HUD/Cooldown_Reloading.png");
            bool hasCooldownArt = cooldownReady != null && cooldownReloading != null;

            Vector2 pipsPosition = new Vector2(40f, 40f);
            Image cooldownFill = null;
            if (hasCooldownArt)
            {
                Image cooldownBack = CreatePixelImage("Cooldown", ammoLayer, cooldownReloading,
                    Vector2.zero, new Vector2(30f, 30f), 3);
                cooldownFill = CreatePixelImage("Ready", cooldownBack.transform, cooldownReady,
                    Vector2.zero, Vector2.zero, 3);
                StretchToParent(cooldownFill.rectTransform);
                cooldownFill.type = Image.Type.Filled;
                cooldownFill.fillMethod = Image.FillMethod.Radial360;
                cooldownFill.fillOrigin = (int)Image.Origin360.Top;
                cooldownFill.fillClockwise = true;

                Vector2 iconSize = cooldownBack.rectTransform.sizeDelta;
                pipsPosition = new Vector2(30f + iconSize.x + 20f, 30f + (iconSize.y - 32f) * 0.5f);
            }

            Image pipTemplate = CreateImage("AmmoTemplate", ammoLayer, circleSprite,
                new Vector2(0f, 0f), pipsPosition, new Vector2(32f, 32f), Color.white);

            var ammo = ammoLayer.gameObject.AddComponent<AmmoHUD>();
            SetReference(ammo, "shooter", shooter);
            SetReference(ammo, "pipTemplate", pipTemplate);
            if (hasCooldownArt) SetReference(ammo, "cooldownFill", cooldownFill);
            else BuildReloadBar(ammo, ammoLayer, squareSprite);

            // Alertas "!": camada da tela inteira; a posição é calculada pelo script.
            RectTransform alertLayer = CreateLayer("Alerts", canvasGo.transform);
            Image alertTemplate = CreateImage("AlertTemplate", alertLayer, alertSprite,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f), Color.white);
            var alerts = alertLayer.gameObject.AddComponent<EnemyAlertUI>();
            SetReference(alerts, "spawner", enemySpawner);
            SetReference(alerts, "cam", cam);
            SetReference(alerts, "alertTemplate", alertTemplate.rectTransform);

            BuildProgressBar(canvasGo.transform, level, boatSprite, flagSprite, squareSprite);
            BuildBossBar(canvasGo.transform, level, squareSprite);
            BuildPauseMenu(canvasGo.transform, level, squareSprite);
            BuildEndScreen(canvasGo.transform, level, squareSprite);
        }

        // Barra amarela de recarga: usada só quando não há a arte do ícone de recarga.
        private static void BuildReloadBar(AmmoHUD ammo, Transform ammoLayer, Sprite squareSprite)
        {
            Image reloadBack = CreateImage("ReloadBar", ammoLayer, squareSprite,
                new Vector2(0f, 0f), new Vector2(40f, 88f), new Vector2(232f, 14f), new Color(0f, 0f, 0f, 0.6f));
            Image reloadFill = CreateImage("Fill", reloadBack.transform, squareSprite,
                new Vector2(0f, 0f), Vector2.zero, Vector2.zero, new Color(1f, 0.75f, 0.1f));
            RectTransform fillRect = reloadFill.rectTransform;
            fillRect.anchorMin = Vector2.zero; // estica para ocupar a barra inteira
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            reloadFill.type = Image.Type.Filled;
            reloadFill.fillMethod = Image.FillMethod.Horizontal;
            reloadFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            reloadBack.gameObject.SetActive(false);

            SetReference(ammo, "reloadBar", reloadBack.gameObject);
            SetReference(ammo, "reloadFill", reloadFill);
        }

        // Progresso: canto inferior direito. Navio (esquerda) → bandeira (direita).
        private static void BuildProgressBar(Transform canvas, LevelManager level,
            Sprite boatSprite, Sprite flagSprite, Sprite squareSprite)
        {
            RectTransform progressLayer = CreateLayer("Progress", canvas);
            var progress = progressLayer.gameObject.AddComponent<ProgressBarHUD>();
            SetReference(progress, "level", level);

            Sprite roadArt = LoadArt("HUD/Progress_Road.png");
            Sprite boatArt = LoadArt("HUD/Progress_Boat.png");
            if (roadArt != null && boatArt != null)
            {
                // Arte do grupo: "estrada" de água com uma ilha no começo e a bandeira no fim.
                const int roadScale = 5;
                Image road = CreatePixelImage("Road", progressLayer, roadArt,
                    new Vector2(1f, 0f), new Vector2(-30f, 30f), roadScale);
                Image boatIcon = CreatePixelImage("ShipIcon", road.transform, boatArt,
                    new Vector2(0f, 0.5f), Vector2.zero, 2);
                boatIcon.rectTransform.pivot = new Vector2(0.5f, 0.25f); // casco em cima da água

                var progressSo = new SerializedObject(progress);
                progressSo.FindProperty("bar").objectReferenceValue = road.rectTransform;
                progressSo.FindProperty("shipIcon").objectReferenceValue = boatIcon.rectTransform;
                // A ilha e a bandeira ocupam ~15 px de cada ponta da arte: o navio anda entre elas.
                progressSo.FindProperty("startMargin").floatValue = 15f * roadScale;
                progressSo.FindProperty("endMargin").floatValue = 15f * roadScale;
                progressSo.ApplyModifiedPropertiesWithoutUndo();
                return;
            }

            Image barBack = CreateImage("ProgressBar", progressLayer, squareSprite,
                new Vector2(1f, 0f), new Vector2(-60f, 40f), new Vector2(420f, 14f), new Color(0f, 0f, 0f, 0.5f));
            Image barFill = CreateImage("Fill", barBack.transform, squareSprite,
                Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.85f, 0.95f, 1f));
            StretchToParent(barFill.rectTransform);
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            barFill.fillAmount = 0f;

            // Ícones "em pé" sobre a barra: âncora na barra, pivô na base do ícone.
            Image flag = CreateImage("FlagIcon", barBack.transform, flagSprite,
                new Vector2(1f, 0.5f), new Vector2(0f, 4f), new Vector2(52f, 52f), Color.white);
            flag.rectTransform.pivot = new Vector2(0.3f, 0f);
            Image boat = CreateImage("ShipIcon", barBack.transform, boatSprite,
                new Vector2(0f, 0.5f), new Vector2(0f, 4f), new Vector2(52f, 52f), new Color(0.45f, 0.22f, 0.1f));
            boat.rectTransform.pivot = new Vector2(0.5f, 0f);

            SetReference(progress, "bar", barBack.rectTransform);
            SetReference(progress, "fill", barFill);
            SetReference(progress, "shipIcon", boat.rectTransform);
        }

        // Barra de vida do boss: topo da tela, escondida até o boss aparecer.
        private static void BuildBossBar(Transform canvas, LevelManager level, Sprite squareSprite)
        {
            RectTransform bossLayer = CreateLayer("BossHealth", canvas);
            RectTransform panel = CreateLayer("Panel", bossLayer);

            // Nome e barra presos ao TOPO da tela (não ao centro): assim não se sobrepõem
            // em telas com outra proporção (a Game view do editor, por exemplo).
            Text bossName = CreateText("Name", panel, "GALEÃO PIRATA", 40, Vector2.zero);
            bossName.fontStyle = FontStyle.Bold;
            bossName.color = new Color(1f, 0.85f, 0.3f);
            RectTransform nameRect = bossName.rectTransform;
            nameRect.anchorMin = nameRect.anchorMax = nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.anchoredPosition = new Vector2(0f, -10f);
            nameRect.sizeDelta = new Vector2(800f, 56f);

            Image back = CreateImage("Bar", panel, squareSprite,
                new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(640f, 22f), new Color(0f, 0f, 0f, 0.7f));
            Image fill = CreateImage("Fill", back.transform, squareSprite,
                Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.85f, 0.12f, 0.1f));
            StretchToParent(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;

            var hud = bossLayer.gameObject.AddComponent<BossHealthHUD>();
            SetReference(hud, "level", level);
            SetReference(hud, "panel", panel.gameObject);
            SetReference(hud, "fill", fill);
        }

        // Menu de pausa (Esc / P / Start). Os botões chamam funções do LevelManager.
        // Botões com a arte do grupo (sem arte, cada um cai no botão provisório com texto).
        private static void BuildPauseMenu(Transform canvas, LevelManager level, Sprite squareSprite)
        {
            const int scale = 4;
            RectTransform pauseLayer = CreateLayer("PauseMenu", canvas);
            Image pausePanel = CreateImage("Panel", pauseLayer, squareSprite,
                Vector2.zero, Vector2.zero, Vector2.zero, new Color(0f, 0.05f, 0.12f, 0.75f));
            StretchToParent(pausePanel.rectTransform);
            Text pauseTitle = CreateText("Title", pausePanel.transform, "PAUSADO", 100, new Vector2(0f, 290f));
            pauseTitle.fontStyle = FontStyle.Bold;

            Transform p = pausePanel.transform;
            Button resume = CreateArtButton("Continuar", p, "Buttons/Btn_Continuar.png", "Continuar", new Vector2(0f, 130f), squareSprite, scale);
            Button restart = CreateArtButton("Reiniciar", p, "Buttons/Btn_Reiniciar.png", "Reiniciar", new Vector2(0f, -5f), squareSprite, scale);
            Button menu = CreateArtButton("MenuPrincipal", p, "Buttons/Btn_Menu.png", "Menu", new Vector2(0f, -140f), squareSprite, scale);
            Button quit = CreateArtButton("Sair", p, "Buttons/Btn_Sair.png", "Sair", new Vector2(0f, -275f), squareSprite, scale);
            UnityEventTools.AddPersistentListener(resume.onClick, level.Resume);
            UnityEventTools.AddPersistentListener(restart.onClick, level.Restart);
            UnityEventTools.AddPersistentListener(menu.onClick, level.GoToMainMenu);
            UnityEventTools.AddPersistentListener(quit.onClick, level.QuitGame);
            CreateText("Hint", p, "Esc ou P: continuar", 30, new Vector2(0f, -400f));

            var pauseUi = pauseLayer.gameObject.AddComponent<PauseMenuUI>();
            SetReference(pauseUi, "level", level);
            SetReference(pauseUi, "panel", pausePanel.gameObject);
            SetReference(pauseUi, "firstSelected", resume.gameObject);
        }

        // Tela final: fica por último para desenhar por cima de todo o HUD.
        //   Vitória: "CHEGOU!" + frase da fase + AVANÇAR (próxima fase; na última, volta ao menu).
        //   Derrota: "NAUFRÁGIO" + Tentar de novo (arte do Reiniciar) + MENU.
        private static void BuildEndScreen(Transform canvas, LevelManager level, Sprite squareSprite)
        {
            const int buttonScale = 5;
            RectTransform endLayer = CreateLayer("EndScreen", canvas);
            Image panel = CreateImage("Panel", endLayer, squareSprite,
                Vector2.zero, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.65f));
            StretchToParent(panel.rectTransform);

            Transform win = CreateLayer("Win", panel.transform);
            CreateTitle(win, "Titles/Title_Win.png", "CHEGOU!", new Color(1f, 0.85f, 0.2f), new Vector2(0f, 170f));
            Text winMessage = CreateText("Message", win, "", 38, new Vector2(0f, 78f));
            winMessage.color = new Color(1f, 0.92f, 0.7f);
            Button advance = CreateArtButton("Avancar", win, "Buttons/Btn_Avancar.png", "Avançar", new Vector2(0f, -20f), squareSprite, buttonScale);
            UnityEventTools.AddPersistentListener(advance.onClick, level.AdvanceToNextLevel);
            CreateText("Hint", win, "R: jogar de novo", 30, new Vector2(0f, -170f));

            Transform lose = CreateLayer("Lose", panel.transform);
            CreateTitle(lose, "Titles/Title_Lose.png", "NAUFRÁGIO", new Color(0.95f, 0.3f, 0.25f), new Vector2(0f, 170f));
            // "Tentar de novo" reinicia a fase: usa a mesma arte do botão Reiniciar (72x35, um pouco mais alta).
            Button retry = CreateArtButton("TentarDeNovo", lose, "Buttons/Btn_Reiniciar.png", "Tentar de novo", new Vector2(0f, -20f), squareSprite, buttonScale);
            Button loseMenu = CreateArtButton("MenuPrincipal", lose, "Buttons/Btn_Menu.png", "Menu", new Vector2(0f, -195f), squareSprite, buttonScale);
            UnityEventTools.AddPersistentListener(retry.onClick, level.Restart);
            UnityEventTools.AddPersistentListener(loseMenu.onClick, level.GoToMainMenu);

            var endScreen = endLayer.gameObject.AddComponent<EndScreenUI>();
            SetReference(endScreen, "level", level);
            SetReference(endScreen, "panel", panel.gameObject);
            SetReference(endScreen, "winGroup", win.gameObject);
            SetReference(endScreen, "winFirstSelected", advance.gameObject);
            SetReference(endScreen, "winMessage", winMessage);
            SetReference(endScreen, "loseGroup", lose.gameObject);
            SetReference(endScreen, "loseFirstSelected", retry.gameObject);
        }

        // Título em pixel art (escala 8) ou, sem arte, em texto.
        private static void CreateTitle(Transform parent, string artPath, string fallbackText, Color fallbackColor, Vector2 position)
        {
            Sprite art = LoadArt(artPath);
            if (art != null)
            {
                CreatePixelImage("Title", parent, art, new Vector2(0.5f, 0.5f), position, 8);
                return;
            }
            Text title = CreateText("Title", parent, fallbackText, 110, position);
            title.fontStyle = FontStyle.Bold;
            title.color = fallbackColor;
        }

        // ------------------------------------------------------------------ Menu inicial

        [MenuItem("Vasco/Construir Menu Inicial")]
        public static void BuildMainMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) != null &&
                !EditorUtility.DisplayDialog("Menu Inicial",
                    "A cena MainMenu já existe. Recriar do zero?", "Recriar", "Cancelar"))
                return;

            CreateFolders();
            Sprite squareSprite = GetOrCreateSprite("Square", 8, (u, v) => Color.white);
            LevelDefinition[] levels = EnsureLevelDefinitions();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Fundo: só uma cor de mar. A arte pode trocar por uma imagem depois.
            Camera cam = Object.FindAnyObjectByType<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.2f, 0.36f);

            GameObject canvasGo = CreateCanvas("MainMenu");
            var menu = canvasGo.AddComponent<MainMenuUI>();
            const int scale = 5;

            // Tela 1: principal (JOGAR e SAIR com a arte do grupo).
            Transform mainPanel = CreateLayer("MainPanel", canvasGo.transform);
            PlayerSettings.productName = BuildTools.GameTitle;
            Text gameTitle = CreateText("Title", mainPanel, BuildTools.GameTitle, 150, new Vector2(0f, 300f));
            gameTitle.fontStyle = FontStyle.Bold;
            gameTitle.color = new Color(1f, 0.85f, 0.25f);

            // JOGAR vai direto para a fase 1: a dificuldade segue as fases (não há mais escolha).
            Button play = CreateArtButton("Jogar", mainPanel, "Buttons/Btn_Jogar.png", "Jogar", new Vector2(0f, 40f), squareSprite, scale);
            Button quit = CreateArtButton("Sair", mainPanel, "Buttons/Btn_Sair.png", "Sair", new Vector2(0f, -120f), squareSprite, scale);
            UnityEventTools.AddPersistentListener(play.onClick, menu.Play);
            UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);

            CreateText("Controls", mainPanel,
                "A/D ou setas: trocar de pista     Espaço ou clique: atirar     R: recarregar     Esc: pausa",
                30, new Vector2(0f, -440f));

            SetReference(menu, "firstSelected", play.gameObject);
            SetReference(menu, "debugLevel", levels[1]); // F2 no menu (só no editor): direto para a fase 2

            // Trilha sonora do menu (Audio/Music/Music_Menu.mp3), em loop com fade-in.
            CreateMusic("MenuMusic", MenuMusicFile);

            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, MenuScenePath);
            UpdateBuildSettings();
            Debug.Log("[Vasco] Menu inicial criado em " + MenuScenePath + ". Aperte Play para testar.");
        }

        // ------------------------------------------------------------------ Música

        // Sons do grupo (Caleb) em Assets/_Project/Audio. Arquivo faltando = a cena fica sem aquele som.
        private const string MenuMusicFile = "Music/Music_Menu.mp3";
        private const string GameMusicFile = "Music/Music_Gameplay.mp3";
        private const string OceanAmbienceFile = "Music/Ambience_Ocean.mp3";
        private const string CannonSfx = "SFX/Sfx_Cannon.mp3";
        private const string WoodBreakSfx = "SFX/Sfx_WoodBreak.mp3";   // "madeira quebrando (quando leva dano)"
        private const string ExplosionSfx = "SFX/Sfx_Explosion.mp3";

        private static AudioClip LoadAudio(string fileInAudioFolder)
        {
            string path = AudioImporterRules.AudioFolder + fileInAudioFolder;
            if (AssetImporter.GetAtPath(path) is AudioImporter)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); // aplica as regras de áudio
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning($"[Vasco] Áudio não encontrado em {path}.");
            return clip;
        }

        /// <summary>
        /// Objeto com AudioSource + MusicPlayer tocando a trilha em loop (com fade-in).
        /// Se o arquivo ainda não existir, não cria nada (a cena fica sem música).
        /// </summary>
        private static void CreateMusic(string name, string fileInAudioFolder, float volume = 0.6f)
        {
            AudioClip clip = LoadAudio(fileInAudioFolder);
            if (clip == null) return;

            var go = new GameObject(name, typeof(AudioSource), typeof(MusicPlayer));
            var source = go.GetComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false; // quem dá o Play (com fade-in) é o MusicPlayer
            source.spatialBlend = 0f;   // 2D: mesmo volume em qualquer lugar da cena

            var so = new SerializedObject(go.GetComponent<MusicPlayer>());
            so.FindProperty("volume").floatValue = volume;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Cria (ou atualiza) um filho "name" com AudioSource + SoundEffect tocando o arquivo.
        /// isNew = false quando ele já existia (aí a ligação com o evento também já existe).
        /// Retorna null se o arquivo de som não existir.
        /// </summary>
        private static SoundEffect AddSound(Transform parent, string name, string fileInAudioFolder,
            float volume, Vector2 pitch, bool detached, out bool isNew)
        {
            isNew = false;
            AudioClip clip = LoadAudio(fileInAudioFolder);
            if (clip == null) return null;

            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name, typeof(AudioSource), typeof(SoundEffect));
                go.transform.SetParent(parent, false);
                isNew = true;
            }

            var source = go.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            var sfx = go.GetComponent<SoundEffect>();
            var so = new SerializedObject(sfx);
            so.FindProperty("clip").objectReferenceValue = clip;
            so.FindProperty("volume").floatValue = volume;
            so.FindProperty("pitchRange").vector2Value = pitch;
            so.FindProperty("playDetached").boolValue = detached;
            so.ApplyModifiedPropertiesWithoutUndo();
            return sfx;
        }

        // Pirata: canhão na bordada, madeira quebrando ao levar tiro, explosão ao afundar.
        private static void EnsureEnemySounds(EnemyShip prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var enemy = root.GetComponent<EnemyShip>();
                SoundEffect s = AddSound(root.transform, "Sfx_Cannon", CannonSfx, 0.7f, new Vector2(0.85f, 0.95f), false, out bool n1);
                if (s != null && n1) UnityEventTools.AddPersistentListener(enemy.onBroadside, s.Play);
                s = AddSound(root.transform, "Sfx_Hit", WoodBreakSfx, 0.5f, new Vector2(1.05f, 1.2f), false, out bool n2);
                if (s != null && n2) UnityEventTools.AddPersistentListener(enemy.onHit, s.Play);
                s = AddSound(root.transform, "Sfx_Explosion", ExplosionSfx, 0.8f, new Vector2(0.95f, 1.05f), true, out bool n3);
                if (s != null && n3) UnityEventTools.AddPersistentListener(enemy.onSunk, s.Play);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Boss: canhão mais grave, madeira ao levar tiro, explosão maior ao afundar.
        private static void EnsureBossSounds(BossShip prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var boss = root.GetComponent<BossShip>();
                SoundEffect s = AddSound(root.transform, "Sfx_Cannon", CannonSfx, 0.9f, new Vector2(0.7f, 0.78f), false, out bool n1);
                if (s != null && n1) UnityEventTools.AddPersistentListener(boss.onFire, s.Play);
                s = AddSound(root.transform, "Sfx_Hit", WoodBreakSfx, 0.6f, new Vector2(0.85f, 1f), false, out bool n2);
                if (s != null && n2) UnityEventTools.AddPersistentListener(boss.onHit, s.Play);
                s = AddSound(root.transform, "Sfx_Explosion", ExplosionSfx, 1f, new Vector2(0.7f, 0.8f), true, out bool n3);
                if (s != null && n3) UnityEventTools.AddPersistentListener(boss.onSunk, s.Play);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------------ Peças de UI

        // Canvas que se adapta ao tamanho da tela (referência 1920x1080) e aceita cliques.
        private static GameObject CreateCanvas(string name)
        {
            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasGo;
        }

        // EventSystem: quem entrega mouse, teclado e controle para os botões.
        // InputSystemUIInputModule = versão para o Input System novo (o projeto só usa ele).
        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // ------------------------------------------------------------------ Arte do grupo

        private const string ArtRoot = PixelArtImporter.ArtFolder + "UI/";

        /// <summary>
        /// Carrega um sprite de Assets/_Project/Art/UI. Retorna null se a arte ainda não existir
        /// (aí o builder usa o provisório). Garante as configurações de pixel art.
        /// </summary>
        private static Sprite LoadArt(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;

            string path = ArtRoot + relativePath;
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return null;
            if (PixelArtImporter.Apply(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Imagem de pixel art no tamanho "nativo × escala" (escala inteira = pixels sempre iguais).
        private static Image CreatePixelImage(string name, Transform parent, Sprite sprite,
            Vector2 anchor, Vector2 position, int scale)
        {
            Image image = CreateImage(name, parent, sprite, anchor, position, sprite.rect.size * scale, Color.white);
            image.preserveAspect = true;
            return image;
        }

        /// <summary>
        /// Botão com a arte do grupo. Se a arte não existir (artPath null ou arquivo ausente),
        /// cria um botão provisório com texto no mesmo estilo e tamanho.
        /// </summary>
        private static Button CreateArtButton(string name, Transform parent, string artPath, string fallbackLabel,
            Vector2 position, Sprite squareSprite, int scale)
        {
            Sprite art = LoadArt(artPath);
            Image image;
            if (art != null)
            {
                image = CreatePixelImage(name, parent, art, new Vector2(0.5f, 0.5f), position, scale);
            }
            else
            {
                // Mesmo tamanho dos botões da arte (72 x 27 pixels de arte).
                Vector2 size = new Vector2(72f, 27f) * scale;
                image = CreateImage(name, parent, squareSprite, new Vector2(0.5f, 0.5f), position, size,
                    new Color(0.91f, 0.47f, 0.22f)); // laranja "madeira", como os botões da arte
                Text text = CreateText("Label", image.transform, fallbackLabel, Mathf.RoundToInt(size.y * 0.45f), Vector2.zero);
                text.rectTransform.sizeDelta = size;
                text.fontStyle = FontStyle.Bold;
                text.color = new Color(0.15f, 0.22f, 0.8f); // azul, como o texto dos botões da arte
            }

            image.raycastTarget = true; // precisa receber o clique
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            // Normal levemente escurecido; selecionado/mouse por cima = cor cheia (+ aumenta, abaixo).
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.82f, 0.82f, 0.82f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            image.gameObject.AddComponent<SelectableScale>();
            return button;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // Texto centralizado com a fonte que já vem na Unity (não precisa importar nada).
        private static Text CreateText(string name, Transform parent, string content, int fontSize, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1400f, fontSize * 1.6f);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        // Lista de cenas da build: Menu primeiro (é a que abre), depois o jogo, depois o resto.
        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in new[] { MenuScenePath, ScenePath })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (existing.path != MenuScenePath && existing.path != ScenePath) scenes.Add(existing);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static DifficultyProfile[] EnsureDifficultyProfiles()
        {
            // Inimigos em ONDAS (wavesStart/End = inimigos por onda), escalonados em distância.
            return new[]
            {
                GetOrCreateProfile("Difficulty_Easy",
                    rockStart: new Vector2(5f, 7f), rockEnd: new Vector2(3.5f, 5f), rocksStart: 1, rocksEnd: 2,
                    enemyStart: new Vector2(9f, 11f), enemyEnd: new Vector2(7f, 9f), enemiesStart: 1, enemiesEnd: 2,
                    wavesStart: 1, wavesEnd: 2),
                GetOrCreateProfile("Difficulty_Normal",
                    rockStart: new Vector2(4f, 6f), rockEnd: new Vector2(2.5f, 3.5f), rocksStart: 1, rocksEnd: 2,
                    enemyStart: new Vector2(7f, 9f), enemyEnd: new Vector2(5f, 6.5f), enemiesStart: 2, enemiesEnd: 3,
                    wavesStart: 1, wavesEnd: 2),
                GetOrCreateProfile("Difficulty_Hard",
                    rockStart: new Vector2(3f, 4f), rockEnd: new Vector2(2f, 2.5f), rocksStart: 2, rocksEnd: 2,
                    enemyStart: new Vector2(5.5f, 7f), enemyEnd: new Vector2(4f, 5f), enemiesStart: 2, enemiesEnd: 3,
                    wavesStart: 2, wavesEnd: 3),
            };
        }

        // Camada que ocupa a tela inteira: os filhos se ancoram nos cantos da tela.
        private static RectTransform CreateLayer(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        // anchor = canto de referência (0,1 = superior esquerdo). O pivô fica no mesmo canto.
        private static Image CreateImage(string name, Transform parent, Sprite sprite,
            Vector2 anchor, Vector2 anchoredPosition, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false; // HUD não recebe clique
            return image;
        }

        // ------------------------------------------------------------------ Sprites provisórios
        // Desenhados por código para o greybox não depender de nenhum arquivo de arte.
        // A arte pode substituir os PNGs em Assets/_Project/UI mantendo o mesmo nome.

        private static Sprite GetOrCreateSprite(string name, int size, System.Func<float, float, Color> shape)
        {
            string path = $"{Root}/UI/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 4 amostras por pixel (2x2) suavizam as bordas.
                    Color sum = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float u = (x + (sx + 0.5f) / 2f) / size * 2f - 1f; // -1..1
                        float v = (y + (sy + 0.5f) / 2f) / size * 2f - 1f;
                        sum += shape(u, v);
                    }
                    texture.SetPixel(x, y, sum / 4f);
                }
            }

            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Curva clássica do coração: (x² + y² - 1)³ - x²y³ <= 0.
        private static Color HeartShape(float u, float v)
        {
            float x = u * 1.3f;
            float y = v * 1.3f + 0.2f;
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f ? Color.white : Color.clear;
        }

        private static Color CircleShape(float u, float v)
        {
            return u * u + v * v <= 0.9f * 0.9f ? Color.white : Color.clear;
        }

        // Barquinho: casco em trapézio + mastro + vela triangular.
        private static Color BoatShape(float u, float v)
        {
            bool hull = v > -0.6f && v < -0.2f && Mathf.Abs(u) < 0.5f + (v + 0.6f) * 0.9f;
            bool mast = Mathf.Abs(u) < 0.05f && v >= -0.2f && v < 0.8f;
            bool sail = u > 0.1f && v > -0.1f && v < 0.75f && (u - 0.1f) < (0.75f - v) * 0.8f;
            return hull || mast || sail ? Color.white : Color.clear;
        }

        // Bandeira quadriculada de chegada num mastro.
        private static Color FlagShape(float u, float v)
        {
            if (Mathf.Abs(u + 0.55f) < 0.06f && v > -0.95f && v < 0.9f) return new Color(0.25f, 0.25f, 0.25f);

            if (u > -0.49f && u < 0.75f && v > 0.2f && v < 0.85f)
            {
                int cx = Mathf.FloorToInt((u + 0.49f) / 0.31f);
                int cy = Mathf.FloorToInt((v - 0.2f) / 0.325f);
                return (cx + cy) % 2 == 0 ? Color.black : Color.white;
            }
            return Color.clear;
        }

        // Círculo vermelho com borda escura e um "!" branco.
        private static Color AlertShape(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r > 0.95f) return Color.clear;
            if (r > 0.82f) return new Color(0.45f, 0f, 0f);

            bool bar = Mathf.Abs(u) < 0.11f && v > -0.15f && v < 0.6f;
            bool dot = u * u + (v + 0.42f) * (v + 0.42f) < 0.13f * 0.13f;
            return bar || dot ? Color.white : new Color(0.9f, 0.1f, 0.1f);
        }

        private static void CreateFolders()
        {
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "_Project");
            foreach (string sub in new[] { "Scenes", "Scripts", "Prefabs", "Materials", "Data", "UI" })
            {
                if (!AssetDatabase.IsValidFolder($"{Root}/{sub}")) AssetDatabase.CreateFolder(Root, sub);
            }
        }

        /// <summary>
        /// Garante que o prefab do inimigo tem o HitFeedback ligado aos eventos dele.
        /// Edita o prefab que já existe (sem recriar), para não apagar arte colocada nele.
        /// </summary>
        private static void EnsureEnemyHitFeedback(EnemyShip prefab, Material flashMaterial)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<HitFeedback>() != null) return; // já configurado

                var enemy = root.GetComponent<EnemyShip>();
                var feedback = root.AddComponent<HitFeedback>();
                SetReference(feedback, "model", root.transform.Find("Model"));
                SetReference(feedback, "flashMaterial", flashMaterial);

                // Ligações visíveis no Inspector do prefab: On Hit → Play, On Sunk → PlayHeavy.
                UnityEventTools.AddPersistentListener(enemy.onHit, feedback.Play);
                UnityEventTools.AddPersistentListener(enemy.onSunk, feedback.PlayHeavy);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------------ Oceano com tiles

        // Arquivos em Art/World/Ocean. Cada um é uma faixa de losangos 96x48 (quadros da animação).
        private const string OceanLaneFile = "Ocean/Ocean_Lane.png";
        private const string OceanUpperFile = "Ocean/Ocean_BorderUpper.png";
        private const string OceanLowerFile = "Ocean/Ocean_BorderLower.png";
        private const float OceanFramesPerSecond = 8f;      // 24 quadros a 8 por segundo = ciclo de 3 s
        private static readonly Color OceanDark = new Color32(0x22, 0x20, 0x34, 0xFF); // cor do Ocean_Dark.png

        /// <summary>
        /// Material do oceano em tiles: 1 tile por pista, 1 tile de borda de cada lado, escuro no resto.
        /// Retorna null se algum dos 3 PNGs de água ainda não existir (aí o builder usa o azul liso).
        /// </summary>
        private static Material CreateOceanTilesMaterial()
        {
            Texture2D lane = LoadWorldTexture(OceanLaneFile);
            Texture2D upper = LoadWorldTexture(OceanUpperFile);
            Texture2D lower = LoadWorldTexture(OceanLowerFile);
            if (lane == null || upper == null || lower == null) return null;

            Shader shader = Shader.Find("VascoRunner/IsoOceanTiles");
            if (shader == null)
            {
                Debug.LogError("[Vasco] Shader VascoRunner/IsoOceanTiles não encontrado (Assets/_Project/Shaders).");
                return null;
            }

            string path = $"{Root}/Materials/M_Ocean_Tiles.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_LaneTex", lane);
            mat.SetTexture("_UpperTex", upper);
            mat.SetTexture("_LowerTex", lower);
            mat.SetColor("_DarkColor", OceanDark);
            mat.SetFloat("_MinX", -LaneCount * LaneWidth * 0.5f);
            mat.SetFloat("_LaneCount", LaneCount);
            mat.SetFloat("_TileSize", LaneWidth);
            mat.SetVector("_DiamondSize", new Vector4(96f, 48f, 0f, 0f));
            mat.SetFloat("_FramesPerSecond", OceanFramesPerSecond);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D LoadWorldTexture(string fileName)
        {
            string path = WorldArtRoot + fileName;
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return null;
            if (PixelArtImporter.Apply(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ Sprites no mundo 3D

        private const string WorldArtRoot = PixelArtImporter.ArtFolder + "World/";

        // Igual ao LoadArt, mas para a pasta Art/World. Null = arte ainda não existe.
        private static Sprite LoadWorldArt(string fileName)
        {
            string path = WorldArtRoot + fileName;
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return null;
            if (PixelArtImporter.Apply(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Cria dentro do Model: "Sprite" (SpriteBillboard, sempre de frente para a câmera) > "Quad" (a imagem).
        /// O pivô (centro do casco na água) fica na origem do "Sprite": é ali que ele gira e achata.
        /// Retorna o "Sprite" (alvo do HitFeedback).
        /// </summary>
        private static Transform CreateWorldSprite(Transform model, Sprite art, Vector2 pivot, bool alignToLane,
            float pixelsPerUnit = WorldPixelsPerUnit, string materialName = null, Color? color = null)
        {
            Material material = GetOrCreateSpriteMaterial(art.texture, materialName, color);
            float width = art.rect.width / pixelsPerUnit;
            float height = art.rect.height / pixelsPerUnit;

            var spriteRoot = new GameObject("Sprite").transform;
            spriteRoot.SetParent(model, false);
            spriteRoot.rotation = Quaternion.Euler(CamPitch, CamYaw, 0f); // já de frente para a câmera no editor

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Quad";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(spriteRoot, false);
            quad.transform.localPosition = new Vector3((0.5f - pivot.x) * width, (0.5f - pivot.y) * height, 0f);
            quad.transform.localScale = new Vector3(width, height, 1f); // X negativo = espelhar a arte

            var billboard = spriteRoot.gameObject.AddComponent<SpriteBillboard>();
            var so = new SerializedObject(billboard);
            so.FindProperty("quad").objectReferenceValue = quad.transform;
            so.FindProperty("spriteSize").vector2Value = new Vector2(width, height);
            so.FindProperty("pivot").vector2Value = pivot;
            so.FindProperty("alignToLane").boolValue = alignToLane;
            so.FindProperty("artKeelAngle").floatValue = ArtKeelAngle;
            so.ApplyModifiedPropertiesWithoutUndo();

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return spriteRoot;
        }

        // materialName: material próprio (ex.: boss provisório usando a arte do pirata, mas mais escuro).
        private static Material GetOrCreateSpriteMaterial(Texture2D texture, string materialName = null, Color? color = null)
        {
            string path = $"{Root}/Materials/{materialName ?? "M_Sprite_" + texture.name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("VascoRunner/PixelSprite");
                if (shader == null)
                {
                    Debug.LogError("[Vasco] Shader VascoRunner/PixelSprite não encontrado (Assets/_Project/Shaders).");
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = texture;
            mat.SetColor("_Color", color ?? Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Troca o visual do prefab (cubos/esfera ou um sprite antigo) pela arte do grupo,
        /// com os valores das constantes acima. Refaz a cada "Recriar": para ajustar tamanho,
        /// pivô ou ângulo de vez, mude as constantes (ajustes à mão no "Sprite" do prefab são refeitos).
        /// </summary>
        private static void EnsurePrefabSprite(Component prefab, string artFile, Vector2 pivot, bool alignToLane,
            float pixelsPerUnit = WorldPixelsPerUnit, string materialName = null, Color? color = null)
        {
            Sprite art = LoadWorldArt(artFile);
            if (art == null) return; // arte ainda não chegou: continua o provisório

            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform model = root.transform.Find("Model");
                if (model == null) return;

                for (int i = model.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(model.GetChild(i).gameObject); // remove cubos/esfera/sprite antigo

                Transform spriteRoot = CreateWorldSprite(model, art, pivot, alignToLane, pixelsPerUnit, materialName, color);

                var feedback = root.GetComponent<HitFeedback>();
                if (feedback != null) SetReference(feedback, "model", spriteRoot);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Cria o perfil só se ainda não existir: ajustes feitos à mão no arquivo são preservados.
        private static DifficultyProfile GetOrCreateProfile(string name,
            Vector2 rockStart, Vector2 rockEnd, int rocksStart, int rocksEnd,
            Vector2 enemyStart, Vector2 enemyEnd, int enemiesStart, int enemiesEnd, int wavesStart, int wavesEnd)
        {
            string path = $"{Root}/Data/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DifficultyProfile>(path);
            if (existing != null) return existing;

            var profile = ScriptableObject.CreateInstance<DifficultyProfile>();
            profile.rockRowGapStart = rockStart;
            profile.rockRowGapEnd = rockEnd;
            profile.maxRocksPerRowStart = rocksStart;
            profile.maxRocksPerRowEnd = rocksEnd;
            profile.enemyIntervalStart = enemyStart;
            profile.enemyIntervalEnd = enemyEnd;
            profile.maxEnemiesStart = enemiesStart;
            profile.maxEnemiesEnd = enemiesEnd;
            profile.enemiesPerWaveStart = wavesStart;
            profile.enemiesPerWaveEnd = wavesEnd;
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        // Material das linhas das pistas (shader próprio, transparente). A opacidade é do LaneLinesFlasher.
        private static Material GetOrCreateLaneLineMaterial()
        {
            Shader shader = Shader.Find("VascoRunner/LaneLine");
            if (shader == null)
            {
                Debug.LogError("[Vasco] Shader VascoRunner/LaneLine não encontrado (Assets/_Project/Shaders).");
                return GetOrCreateMaterial("M_Lane", Color.white);
            }

            string path = $"{Root}/Materials/M_LaneLine.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { color = Color.white };
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        // unlit = true: cor sólida, sem luz nem sombra (ideal para o flash de dano).
        private static Material GetOrCreateMaterial(string name, Color color, bool unlit = false)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat; // mantém a cor se alguém já ajustou

            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find(unlit ? "Unlit/Color" : "Standard");

            mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent,
            Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;

            // Peças do greybox são só visuais. Colliders de jogo entram na Etapa 2.
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // Preenche um campo [SerializeField] privado, como se fosse arrastado no Inspector.
        private static void SetReference(Object component, string fieldName, Object value)
        {
            var so = new SerializedObject(component);
            so.FindProperty(fieldName).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
