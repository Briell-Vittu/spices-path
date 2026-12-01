using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Perfil de dificuldade: um ARQUIVO de dados (ScriptableObject), não um objeto da cena.
    /// Cada perfil diz como a fase começa e como termina; o DifficultyDirector
    /// faz a transição entre os dois conforme o jogador avança.
    ///
    /// Vantagem: dá para ter Fácil/Normal/Difícil como arquivos separados em Assets/_Project/Data,
    /// e trocar a dificuldade só arrastando outro arquivo, sem mexer em código.
    /// Criar um novo: botão direito no Project > Create > Vasco > Difficulty Profile.
    /// </summary>
    [CreateAssetMenu(fileName = "Difficulty_New", menuName = "Vasco/Difficulty Profile")]
    public class DifficultyProfile : ScriptableObject
    {
        [Header("Curva de dificuldade")]
        [Tooltip("Eixo X = progresso da fase (0 a 1). Eixo Y = intensidade (0 = valores de INÍCIO, 1 = valores de FIM).")]
        public AnimationCurve ramp = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Pedras (segundos entre fileiras: mínimo e máximo)")]
        [Tooltip("No começo da fase. Mais tempo = pedras mais espaçadas = mais fácil.")]
        public Vector2 rockRowGapStart = new Vector2(4f, 6f);
        [Tooltip("No fim da fase. Cuidado: abaixo de ~2s, pode não dar tempo de trocar de pista.")]
        public Vector2 rockRowGapEnd = new Vector2(2.5f, 3.5f);

        [Tooltip("Máximo de pedras por fileira no começo / no fim (sempre sobra uma pista livre).")]
        [Range(1, 3)] public int maxRocksPerRowStart = 1;
        [Range(1, 3)] public int maxRocksPerRowEnd = 2;

        [Header("Inimigos (segundos entre inimigos: mínimo e máximo)")]
        public Vector2 enemyIntervalStart = new Vector2(10f, 13f);
        public Vector2 enemyIntervalEnd = new Vector2(6f, 8f);

        [Tooltip("Máximo de inimigos ao mesmo tempo no começo / no fim.")]
        [Range(1, 3)] public int maxEnemiesStart = 1;
        [Range(1, 3)] public int maxEnemiesEnd = 2;
    }
}
