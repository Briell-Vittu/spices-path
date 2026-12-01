using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Informações que precisam "sobreviver" à troca de cena (menu → jogo).
    /// Campos static não são apagados quando uma cena é descarregada,
    /// então o menu guarda aqui a dificuldade escolhida e a cena do jogo lê.
    /// </summary>
    public static class GameSession
    {
        // Nomes das cenas (precisam estar em File > Build Profiles; o GreyboxBuilder cuida disso).
        public const string MenuScene = "MainMenu";
        public const string GameScene = "Greybox_Lanes";

        /// <summary>Dificuldade escolhida no menu. Null = usar a que está no DifficultyDirector da cena.</summary>
        public static DifficultyProfile SelectedDifficulty { get; set; }

        // O projeto entra no Play SEM recarregar o domínio (configuração da Unity 6),
        // então statics sobreviveriam de um Play para o outro. Isto zera ao iniciar cada Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SelectedDifficulty = null;
        }
    }
}
