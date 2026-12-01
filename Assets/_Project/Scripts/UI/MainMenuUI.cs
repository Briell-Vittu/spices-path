using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace VascoRunner
{
    /// <summary>
    /// Menu inicial em duas telas:
    ///   1) Principal: JOGAR e SAIR (arte do grupo).
    ///   2) Dificuldade: Fácil / Normal / Difícil e Voltar.
    /// Cada botão de dificuldade chama PlayEasy / PlayNormal / PlayHard (ligação no On Click
    /// do botão), que usam os perfis arrastados nos campos abaixo.
    /// (O On Click da Unity não aceitou ligar direto Play(perfil), por isso as 3 funções simples.)
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Dificuldades (arquivos em Assets/_Project/Data)")]
        [SerializeField] private DifficultyProfile easy;
        [SerializeField] private DifficultyProfile normal;
        [SerializeField] private DifficultyProfile hard;

        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject difficultyPanel;

        [Tooltip("Botões já selecionados ao abrir cada tela (para jogar só com teclado ou controle).")]
        [SerializeField] private GameObject mainFirstSelected;
        [SerializeField] private GameObject difficultyFirstSelected;

        private void Start()
        {
            Time.timeScale = 1f; // caso tenha voltado de uma pausa ou da tela final
            ShowMain();
        }

        public void ShowMain() => Show(mainPanel, mainFirstSelected);
        public void ShowDifficulty() => Show(difficultyPanel, difficultyFirstSelected);

        public void PlayEasy() => Play(easy);
        public void PlayNormal() => Play(normal);
        public void PlayHard() => Play(hard);

        public void Play(DifficultyProfile difficulty)
        {
            GameSession.SelectedDifficulty = difficulty;
            SceneManager.LoadScene(GameSession.GameScene);
        }

        public void Quit()
        {
            Application.Quit(); // fecha a build de Windows (ignorado no WebGL)
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void Show(GameObject panel, GameObject firstSelected)
        {
            mainPanel.SetActive(panel == mainPanel);
            difficultyPanel.SetActive(panel == difficultyPanel);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstSelected);
        }
    }
}
