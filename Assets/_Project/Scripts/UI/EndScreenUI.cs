using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VascoRunner
{
    /// <summary>
    /// Tela de vitória/derrota. Escuta o LevelManager e mostra o grupo certo:
    ///   - Vitória: título "CHEGOU!" + botões da vitória;
    ///   - Derrota: título "NAUFRÁGIO" + botões da derrota.
    /// Fica num objeto SEMPRE ativo; o painel (filho) começa escondido.
    /// </summary>
    public class EndScreenUI : MonoBehaviour
    {
        [SerializeField] private LevelManager level;
        [SerializeField] private GameObject panel;

        [Header("Vitória")]
        [SerializeField] private GameObject winGroup;
        [Tooltip("Botão selecionado ao abrir a tela de vitória.")]
        [SerializeField] private GameObject winFirstSelected;
        [Tooltip("Opcional: texto com a frase de vitória da fase (LevelDefinition.winMessage).")]
        [SerializeField] private Text winMessage;

        [Header("Derrota")]
        [SerializeField] private GameObject loseGroup;
        [Tooltip("Botão selecionado ao abrir a tela de derrota.")]
        [SerializeField] private GameObject loseFirstSelected;

        private void Awake() => panel.SetActive(false);

        private void OnEnable() => level.onShowEndScreen.AddListener(Show);
        private void OnDisable() => level.onShowEndScreen.RemoveListener(Show);

        private void Show(bool won)
        {
            winGroup.SetActive(won);
            loseGroup.SetActive(!won);
            if (winMessage != null) winMessage.text = level.Level != null ? level.Level.winMessage : "";
            panel.SetActive(true);

            GameObject first = won ? winFirstSelected : loseFirstSelected;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first);
        }
    }
}
