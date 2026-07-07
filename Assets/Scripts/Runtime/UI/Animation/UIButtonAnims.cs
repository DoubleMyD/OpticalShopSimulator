using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;
using UnityEngine.UI;

[RequireComponent(typeof(UnityEngine.UI.Button))]
public class UIButtonAnims : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Animations Settings")]
    [SerializeField] private Ease enterEaseType = Ease.OutBounce;
    [SerializeField] private Ease exitEaseType = Ease.InExpo;

    [SerializeField] private float hoverScale = 1.25f;

    [SerializeField] private float enterDuration = 0.5f;
    [SerializeField] private float exitDuration = 0.42f;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    private Button button;
    private bool isHovered = false;

    private void OnEnable()
    {
        if (button == null) button = GetComponent<Button>();

        // Safety: Remove first to prevent double-subscription
        button.onClick.RemoveListener(OnButtonClicked);
        button.onClick.AddListener(OnButtonClicked);
    }

    private void OnButtonClicked()
    {
        if (clickSound != null && SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(clickSound);
    }


    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverSound != null && SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(hoverSound);
        if (!button.interactable || isHovered) return;
        isHovered = true;

        transform.DOKill();
        transform.DOScale(hoverScale, enterDuration).SetEase(enterEaseType).SetUpdate(true);

    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHovered) return; // Se non eravamo in hover, non resettiamo

        isHovered = false; // Segniamo che siamo usciti

        transform.DOKill();
        transform.DOScale(1f, exitDuration).SetEase(exitEaseType).SetUpdate(true);
    }

    private void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(OnButtonClicked);

        isHovered = false;
        transform.DOKill();
        transform.localScale = Vector3.one;
    }
}