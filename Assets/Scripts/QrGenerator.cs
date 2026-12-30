using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using ZXing.Common;
using ZXing;
using ZXing.QrCode;
using TMPro;
using System.IO;
using System.Runtime.InteropServices;

public class QrGenerator : MonoBehaviour
{
    [Header("UI")]
    [SerializeField]
    TMP_InputField _textToEncode;
    [SerializeField]
    QrCodeView _qrCodeView;
    [SerializeField]
    Button _generateButton;
    [SerializeField]
    Button _resetButton;
    [SerializeField]
    Button _downloadButton;
    [SerializeField]
    [Tooltip("Optional, confirms downloads on platforms without a system notification")]
    DownloadToast _downloadToast;

    [Header("Downloaded image")]
    [SerializeField]
    int _qrCodeWidth = 512;
    [SerializeField]
    int _qrCodeHeight = 512;

    // Encoded when there is no text, so there is always a code to show
    const string DefaultText = "https://github.com/NeferS/unity-qr-generator";

    string _encodedText;

    void Start()
    {
        _generateButton.onClick.AddListener(() => GenerateQrCode());

        // Reset and download buttons are optional, a layout may leave them out
        if (_resetButton != null)
        {
            _resetButton.onClick.AddListener(() =>
            {
                _textToEncode.text = "";
                GenerateQrCode();
            });
        }

        if (_downloadButton != null)
            _downloadButton.onClick.AddListener(DownloadQrCode);

#if UNITY_WEBGL && !UNITY_EDITOR
        // The loading screen has already filled in this code (WebGLTemplates/QrGenerator)
        GenerateQrCode(animated: false);
#else
        GenerateQrCode();
#endif
    }

    void GenerateQrCode(bool animated = true)
    {
        string text = string.IsNullOrWhiteSpace(_textToEncode.text) ? DefaultText : _textToEncode.text;

        // Without a size or a margin, the matrix has one cell per module
        var hints = CreateOptions(text, 0, 0, 0).Hints;
        _qrCodeView.Show(new QRCodeWriter().encode(text, BarcodeFormat.QR_CODE, 0, 0, hints), animated);
        _encodedText = text;
    }

    static EncodingOptions CreateOptions(string text, int width, int height, int margin)
    {
        var options = new QrCodeEncodingOptions { Width = width, Height = height, Margin = margin };
        // The default character set (ISO-8859-1) has no euro sign or emoji, and not all scanners read its accents
        if (text.Any(c => c > 0x7F))
            options.CharacterSet = "UTF-8";
        return options;
    }

    Texture2D CreateImage(string text)
    {
        var writer = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.QR_CODE,
            Options = CreateOptions(text, _qrCodeWidth, _qrCodeHeight, 1)
        };

        var pixelData = writer.Write(text);

        Texture2D texture = new Texture2D(pixelData.Width, pixelData.Height, TextureFormat.RGBA32, false);
        // The writer starts from the top row, textures from the bottom one. As is, the code would be mirrored
        int stride = pixelData.Width * 4;
        var flipped = new byte[pixelData.Pixels.Length];
        for (int row = 0; row < pixelData.Height; row++)
            Buffer.BlockCopy(pixelData.Pixels, row * stride, flipped, (pixelData.Height - 1 - row) * stride, stride);
        texture.LoadRawTextureData(flipped);
        texture.Apply();
        return texture;
    }

    void DownloadQrCode()
    {
        // Convert texture to PNG bytes
        Texture2D texture = CreateImage(_encodedText);
        byte[] pngData = texture.EncodeToPNG();
        Destroy(texture);
        
        // Generate filename with timestamp
        string fileName = $"QRCode_{DateTime.Now:yyyyMMdd_HHmmss}.png";
        
#if UNITY_ANDROID && !UNITY_EDITOR
        SaveToGalleryAndroid(pngData, fileName);
#elif UNITY_WEBGL && !UNITY_EDITOR
        // Browsers can't write files, so the page starts a download instead (Plugins/WebGL/DownloadFile.jslib)
        DownloadFile(fileName, pngData, pngData.Length);
        if (_downloadToast != null)
            _downloadToast.Show("QR code downloaded");
#else
        // Desktop and editor: save to the user's Downloads folder
        string downloadsPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        Directory.CreateDirectory(downloadsPath);
        string filePath = Path.Combine(downloadsPath, fileName);
        File.WriteAllBytes(filePath, pngData);
        Debug.Log($"QR Code saved to: {filePath}");
        if (_downloadToast != null)
            _downloadToast.Show("QR code saved to Downloads\nClick to open the folder", filePath);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern void DownloadFile(string fileName, byte[] data, int length);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
    void SaveToGalleryAndroid(byte[] pngData, string fileName)
    {
        try
        {
            using AndroidJavaClass environment = new AndroidJavaClass("android.os.Environment");
            string downloadsPath = GetDownloadFolder(environment);
            string filePath = Path.Combine(downloadsPath, fileName);

            File.WriteAllBytes(filePath, pngData);
            Debug.Log("QR code saved to: " + filePath);

            // Notify the media scanner so the file appears in the Downloads app.
            // The scan returns a content:// URI, used by the notification to open the file
            using AndroidJavaClass mediaScanner =
                new AndroidJavaClass("android.media.MediaScannerConnection");
            using AndroidJavaObject context =
                GetUnityActivity().Call<AndroidJavaObject>("getApplicationContext");
            long byteCount = pngData.LongLength;
            mediaScanner.CallStatic("scanFile", context, new[] { filePath }, new[] { "image/png" },
                new MediaScanListener(uri =>
                    NotificationService.Instance.SendDownloadNotification(fileName, byteCount, uri)));
        }
        catch (Exception e)
        {
            Debug.LogError("Error saving QR code: " + e.Message);
        }
    }

    class MediaScanListener : AndroidJavaProxy
    {
        readonly Action<AndroidJavaObject> _onScanCompleted;

        public MediaScanListener(Action<AndroidJavaObject> onScanCompleted)
            : base("android.media.MediaScannerConnection$OnScanCompletedListener")
        {
            _onScanCompleted = onScanCompleted;
        }

        // Called by Java on a background thread; uri is null if the scan failed
        void onScanCompleted(string path, AndroidJavaObject uri) => _onScanCompleted(uri);
    }
        
    static AndroidJavaObject GetUnityActivity()
    {
        using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        return unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
    }

    static string GetDownloadFolder(AndroidJavaClass environment)
    {
        return environment.CallStatic<AndroidJavaObject>(
            "getExternalStoragePublicDirectory",
            environment.GetStatic<string>("DIRECTORY_DOWNLOADS")).Call<string>("getAbsolutePath");
    }
#endif
}