using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Definição de uma FASE: um arquivo de dados (ScriptableObject), como os perfis de dificuldade.
    /// As duas fases usam a mesma cena; o LevelManager lê este arquivo e ajusta:
    /// duração, dificuldade, vidas, clima (cores do pôr do sol) e se tem boss no fim.
    ///
    /// Arquivos em Assets/_Project/Data (Level_1, Level_2). Criar outro:
    /// botão direito no Project > Create > Vasco > Level Definition.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_New", menuName = "Vasco/Level Definition")]
    public class LevelDefinition : ScriptableObject
    {
        [Header("Fase")]
        public string displayName = "Fase 1";

        [Tooltip("Segundos de navegação até a bandeira (onde aparece o boss, se houver).")]
        [Min(5f)] public float duration = 120f;

        [Header("Dificuldade")]
        [Tooltip("Perfil de ONDE a fase começa (usa os valores de início dele). Fase 1: Fácil.")]
        public DifficultyProfile startDifficulty;

        [Tooltip("Perfil para ONDE a fase vai (chega nos valores de fim dele na bandeira). Fase 1: Normal.")]
        public DifficultyProfile endDifficulty;

        [Tooltip("Como a dificuldade sobe ao longo da fase. X = progresso (0 a 1), Y = 0 (início) a 1 (fim).")]
        public AnimationCurve difficultyRamp = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Tooltip("Ao chegar na bandeira, os spawns param e o boss aparece. Vitória = afundar o boss.")]
        public bool hasBoss;

        [Tooltip("Próxima fase (botão AVANÇAR). Vazio = esta é a última: AVANÇAR volta ao menu.")]
        public LevelDefinition nextLevel;

        [Tooltip("Frase da tela de vitória desta fase.")]
        [TextArea] public string winMessage = "";

        [Header("Vidas")]
        [Tooltip("Máximo de escudos nesta fase.")]
        [Min(1)] public int maxLives = 3;

        [Tooltip("Vidas ao começar esta fase direto (vindo do menu).")]
        [Min(1)] public int startLives = 3;

        [Tooltip("Escudos somados às vidas trazidas da fase anterior (sem passar do máximo).")]
        [Min(0)] public int extraLivesOnEnter;

        [Header("Clima")]
        [Tooltip("Cor da neblina e do céu (fundo da câmera).")]
        public Color fogColor = new Color(0.62f, 0.78f, 0.9f);

        [Tooltip("Cor multiplicada no oceano e nos sprites. Branco = cores originais da arte.")]
        public Color worldTint = Color.white;

        [Tooltip("Cor e força do sol (afeta as linhas das pistas, balas e faixas de aviso).")]
        public Color sunColor = new Color(1f, 0.957f, 0.839f);
        [Min(0f)] public float sunIntensity = 1f;
    }
}
