using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Informações que precisam "sobreviver" à troca de cena (menu → fase 1 → fase 2).
    /// (A dificuldade não é mais escolhida no menu: ela segue as fases, ver LevelDefinition.)
    /// Campos static não são apagados quando uma cena é descarregada,
    /// então quem troca de cena guarda aqui e a próxima cena lê.
    /// </summary>
    public static class GameSession
    {
        // Nomes das cenas (precisam estar em File > Build Profiles; o GreyboxBuilder cuida disso).
        public const string MenuScene = "MainMenu";
        public const string GameScene = "Greybox_Lanes";

        /// <summary>Fase a jogar. Null = a fase padrão da cena (LevelManager.defaultLevel, a fase 1).</summary>
        public static LevelDefinition CurrentLevel { get; set; }

        /// <summary>
        /// Vidas ao começar a fase atual (trazidas da fase anterior + bônus).
        /// -1 = começar com as vidas padrão da fase. "Tentar de novo" reusa este valor.
        /// </summary>
        public static int LevelStartLives { get; set; } = -1;

        /// <summary>
        /// Só para testes no editor (menu Vasco > Teste > Ir direto para o boss):
        /// a próxima fase carregada chama o boss logo no começo. É consumido uma vez.
        /// </summary>
        public static bool DebugStartAtBoss { get; set; }

        /// <summary>Começa uma partida nova (da fase 1, vidas padrão). Chamado pelo menu.</summary>
        public static void ResetRun()
        {
            CurrentLevel = null;
            LevelStartLives = -1;
            DebugStartAtBoss = false;
        }

        // O projeto entra no Play SEM recarregar o domínio (configuração da Unity 6),
        // então statics sobreviveriam de um Play para o outro. Isto zera ao iniciar cada Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetRun();
    }
}
