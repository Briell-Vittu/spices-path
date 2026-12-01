using UnityEngine;
using UnityEngine.EventSystems;

namespace VascoRunner
{
    /// <summary>
    /// Destaque de botão: aumenta um pouco quando o mouse passa por cima
    /// ou quando ele é selecionado pelo teclado/controle. Volta ao normal ao sair.
    /// Funciona com o jogo pausado (não depende do tempo).
    /// </summary>
    public class SelectableScale : MonoBehaviour,
        ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private float highlightScale = 1.1f;

        private Vector3 baseScale;

        private void Awake() => baseScale = transform.localScale;
        private void OnDisable() => transform.localScale = baseScale;

        public void OnSelect(BaseEventData eventData) => transform.localScale = baseScale * highlightScale;
        public void OnDeselect(BaseEventData eventData) => transform.localScale = baseScale;

        // Mouse por cima: seleciona o botão (assim mouse e teclado ficam sincronizados).
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData) { }
    }
}
