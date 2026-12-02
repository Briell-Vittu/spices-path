using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Perfil de dificuldade: um ARQUIVO de dados (ScriptableObject), não um objeto da cena.
    /// Cada perfil tem valores de INÍCIO e de FIM. As fases misturam dois perfis:
    ///   Fase 1: começa nos valores de início do Fácil e chega nos de fim do Normal.
    ///   Fase 2: começa nos valores de início do Normal e chega nos de fim do Difícil.
    /// (Quem escolhe os dois perfis de cada fase é a LevelDefinition.)
    ///
    /// Criar um novo: botão direito no Project > Create > Vasco > Difficulty Profile.
    /// </summary>
    [CreateAssetMenu(fileName = "Difficulty_New", menuName = "Vasco/Difficulty Profile")]
    public class DifficultyProfile : ScriptableObject
    {
        [Header("Curva (usada só quando a fase não define a dela)")]
        [Tooltip("Eixo X = progresso da fase (0 a 1). Eixo Y = intensidade (0 = valores de INÍCIO, 1 = valores de FIM).")]
        public AnimationCurve ramp = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Pedras (segundos entre fileiras: mínimo e máximo)")]
        [Tooltip("No começo. Mais tempo = pedras mais espaçadas = mais fácil.")]
        public Vector2 rockRowGapStart = new Vector2(4f, 6f);
        [Tooltip("No fim. Cuidado: abaixo de ~2s, pode não dar tempo de trocar de pista.")]
        public Vector2 rockRowGapEnd = new Vector2(2.5f, 3.5f);

        [Tooltip("Máximo de pedras por fileira no começo / no fim (sempre sobra uma pista livre).")]
        [Range(1, 3)] public int maxRocksPerRowStart = 1;
        [Range(1, 3)] public int maxRocksPerRowEnd = 2;

        [Header("Inimigos (segundos entre ONDAS: mínimo e máximo)")]
        public Vector2 enemyIntervalStart = new Vector2(7f, 9f);
        public Vector2 enemyIntervalEnd = new Vector2(5f, 6.5f);

        [Tooltip("Máximo de inimigos vivos ao mesmo tempo no começo / no fim.")]
        [Range(1, 4)] public int maxEnemiesStart = 2;
        [Range(1, 4)] public int maxEnemiesEnd = 3;

        [Tooltip("Inimigos por onda no começo / no fim. Vêm em pistas diferentes e em distâncias " +
                 "diferentes: com 2 ou mais, não dá para fugir de todos só trocando de pista.")]
        [Range(1, 3)] public int enemiesPerWaveStart = 1;
        [Range(1, 3)] public int enemiesPerWaveEnd = 2;
    }
}
