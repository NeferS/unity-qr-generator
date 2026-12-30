using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Enlarges the desktop layout when the window is tall and narrow, like the web version on a phone.
/// </summary>
[RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
public class PortraitLayout : MonoBehaviour
{
    [Serializable]
    struct ScaledElement
    {
        public Transform Target;
        public float Scale;
    }

    // Below this the enlarged elements would run into the corner buttons
    const float MinHeightToWidth = 1.5f;

    [SerializeField]
    [Tooltip("Reference width of the canvas in portrait, a smaller one makes everything bigger")]
    float _referenceWidth = 960f;
    [SerializeField]
    [Tooltip("Their layout groups must use the child scale")]
    ScaledElement[] _elements;
    [SerializeField]
    HorizontalOrVerticalLayoutGroup _column;
    [SerializeField]
    float _columnSpacing = 80f;

    Canvas _canvas;
    CanvasScaler _scaler;
    Vector2 _landscapeReference;
    float _landscapeSpacing;
    bool _portrait;

    void Awake()
    {
        _canvas = GetComponent<Canvas>();
        _scaler = GetComponent<CanvasScaler>();
        _landscapeReference = _scaler.referenceResolution;
        _landscapeSpacing = _column.spacing;
    }

    void Update()
    {
        Vector2 window = _canvas.pixelRect.size;
        bool portrait = window.y >= window.x * MinHeightToWidth;
        if (portrait == _portrait)
            return;

        _portrait = portrait;
        _scaler.referenceResolution =
            portrait ? new Vector2(_referenceWidth, _landscapeReference.y) : _landscapeReference;
        _column.spacing = portrait ? _columnSpacing : _landscapeSpacing;
        foreach (var element in _elements)
        {
            element.Target.localScale = Vector3.one * (portrait ? element.Scale : 1f);
            // Layout groups don't notice a new scale by themselves
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)element.Target.parent);
        }
    }
}
