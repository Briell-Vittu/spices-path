using UnityEngine;
using UnityEngine.EventSystems;

namespace VascoRunner
{
    /// <summary>
    /// Menu de pausa. Só MOSTRA o painel: quem pausa de verdade é o LevelManager
    /// (Esc, P ou Start). Os botões chamam Resume, Restart, GoToMainMenu e QuitGame
    /// do LevelManager (ligações no On Click de cada botão).
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private LevelManager level;
        [SerializeField] private GameObject panel;
        [Tooltip("Botão selecionado ao abrir a pausa (normalmente 'Continuar').")]
        [SerializeField] private GameObject firstSelected;

        private void Awake() => panel.SetActive(false);

        private void OnEnable() => level.onPauseChanged.AddListener(OnPauseChanged);
        private void OnDisable() => level.onPauseChanged.RemoveListener(OnPauseChanged);

        private void OnPauseChanged(bool paused)
        {
            panel.SetActive(paused);
            if (paused && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstSelected);
        }
    }
}
