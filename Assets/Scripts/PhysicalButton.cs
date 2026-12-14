using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// A 3D (non-UI) button. It is pressed when an XR interactor selects it:
/// poke it with a hand/controller tip, or point the ray at it and press grip.
/// The cap sinks in while pressed and changes colour on hover.
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class PhysicalButton : MonoBehaviour
{
    [SerializeField] private Transform buttonCap;
    [SerializeField] private Renderer capRenderer;
    [SerializeField] private float pressDepth = 0.02f;
    [SerializeField] private Color idleColor = new Color(0.15f, 0.55f, 0.95f);
    [SerializeField] private Color hoverColor = new Color(0.35f, 0.75f, 1f);
    [SerializeField] private Color pressedColor = new Color(0.1f, 0.35f, 0.7f);
    [SerializeField] private AudioSource clickSound;

    public UnityEvent onPressed = new UnityEvent();

    private XRSimpleInteractable interactable;
    private Vector3 capRestPosition;
    private MaterialPropertyBlock propertyBlock;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        propertyBlock = new MaterialPropertyBlock();
        if (buttonCap != null)
            capRestPosition = buttonCap.localPosition;
        SetColor(idleColor);
    }

    private void OnEnable()
    {
        interactable.hoverEntered.AddListener(OnHoverEntered);
        interactable.hoverExited.AddListener(OnHoverExited);
        interactable.selectEntered.AddListener(OnSelectEntered);
        interactable.selectExited.AddListener(OnSelectExited);
    }

    private void OnDisable()
    {
        interactable.hoverEntered.RemoveListener(OnHoverEntered);
        interactable.hoverExited.RemoveListener(OnHoverExited);
        interactable.selectEntered.RemoveListener(OnSelectEntered);
        interactable.selectExited.RemoveListener(OnSelectExited);
    }

    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (!interactable.isSelected)
            SetColor(hoverColor);
    }

    private void OnHoverExited(HoverExitEventArgs args)
    {
        if (!interactable.isSelected)
            SetColor(interactable.isHovered ? hoverColor : idleColor);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (buttonCap != null)
            buttonCap.localPosition = capRestPosition + Vector3.forward * pressDepth;
        SetColor(pressedColor);
        if (clickSound != null)
            clickSound.Play();
        onPressed.Invoke();
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (buttonCap != null)
            buttonCap.localPosition = capRestPosition;
        SetColor(interactable.isHovered ? hoverColor : idleColor);
    }

    private void SetColor(Color color)
    {
        if (capRenderer == null)
            return;
        capRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(BaseColorId, color);
        propertyBlock.SetColor(ColorId, color);
        capRenderer.SetPropertyBlock(propertyBlock);
    }
}
