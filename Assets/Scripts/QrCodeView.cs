using UnityEngine;
using UnityEngine.UI;
using ZXing.Common;

/// <summary>
/// Shows a QR code with the UI/QrModules shader. When the code changes, its modules grow and shrink from the
/// center outwards.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class QrCodeView : MonoBehaviour
{
    static readonly int Elapsed = Shader.PropertyToID("_Elapsed");
    static readonly int Growing = Shader.PropertyToID("_Growing");
    static readonly int Spreading = Shader.PropertyToID("_Spreading");

    RawImage _image;
    Material _material;
    Texture2D _modules;
    float _growing;
    float _spreading;
    float _elapsed;

    void Awake()
    {
        _image = GetComponent<RawImage>();
        // A copy, so that the animation doesn't change the material asset
        _material = new Material(_image.material);
        _image.material = _material;
        _growing = _material.GetFloat(Growing);
        _spreading = _material.GetFloat(Spreading);
    }

    void OnDestroy()
    {
        Destroy(_material);
        Destroy(_modules);
    }

    void Update()
    {
        if (_elapsed >= _growing + _spreading)
            return;

        // Long frames, like the first one of the app, would skip the animation
        _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        _material.SetFloat(Elapsed, _elapsed);
    }

    /// <summary>
    /// Shows a code with one cell per module and no margin.
    /// </summary>
    public void Show(BitMatrix code, bool animated = true)
    {
        int size = code.Width;
        var pixels = new Color32[size * size];
        // A change can interrupt another one, so modules start from the scale they have on screen
        Color32[] shown = _modules != null && _modules.width == size ? _modules.GetPixels32() : null;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float from = shown == null ? 0f : CurrentScale(shown[i], x, y, size);
                // Textures start from the bottom row, codes from the top one
                bool dark = code[x, size - 1 - y];
                pixels[i] = new Color32((byte)Mathf.RoundToInt(from * 255f), dark ? (byte)255 : (byte)0, 0, 255);
            }
        }

        if (shown == null)
        {
            Destroy(_modules);
            // Linear, the pixels are numbers and not colors
            _modules = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _image.texture = _modules;
        }
        _modules.SetPixels32(pixels);
        _modules.Apply();

        _elapsed = animated ? 0f : _growing + _spreading;
        _material.SetFloat(Elapsed, _elapsed);
        _image.enabled = true;
    }

    // Same steps as the shader
    float CurrentScale(Color32 module, int x, int y, int size)
    {
        float middle = (size - 1) * 0.5f;
        float distance = new Vector2(x - middle, y - middle).magnitude / (middle * Mathf.Sqrt(2f));
        float t = Mathf.Clamp01((_elapsed - distance * _spreading) / _growing);
        return Mathf.Lerp(module.r, module.g, 1f - Mathf.Pow(1f - t, 3f)) / 255f;
    }
}
