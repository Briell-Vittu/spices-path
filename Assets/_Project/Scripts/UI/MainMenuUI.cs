using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace VascoRunner
{
    /// <summary>
    /// Menu inicial: JOGAR e SAIR (arte do grupo).
    /// Não existe mais escolha de dificuldade: ela segue as fases
    /// (fase 1: Fácil → Normal; fase 2: Normal → Difícil), definidas nas LevelDefinition.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Tooltip("Botão já selecionado ao abrir o menu (para jogar só com teclado ou controle).")]
        [SerializeField] private GameObject firstSelected;

        [Header("Teste (só no editor)")]
        [Tooltip("F2 no menu abre direto esta fase. Não existe na build.")]
        [SerializeField] private LevelDefinition debugLevel;

        private void Start()
        {
            Time.timeScale = 1f; // caso tenha voltado de uma pausa ou da tela final
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstSelected);
        }

        /// <summary>Botão JOGAR: partida nova, da fase 1.</summary>
        public void Play()
        {
            GameSession.ResetRun();
            SceneManager.LoadScene(GameSession.GameScene);
        }

        public void Quit()
        {
            Application.Quit(); // fecha a build de Windows (ignorado no WebGL)
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

#if UNITY_EDITOR
        // Atalho de teste: F2 pula direto para a fase de teste (normalmente a fase 2).
        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (debugLevel == null || keyboard == null || !keyboard.f2Key.wasPressedThisFrame) return;

            GameSession.ResetRun();
            GameSession.CurrentLevel = debugLevel;
            SceneManager.LoadScene(GameSession.GameScene);
        }
#endif
    }
}
