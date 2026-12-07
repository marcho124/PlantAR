using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Membuat URL atau tag <link="..."> di dalam TextMeshPro dapat diklik/ketuk
// untuk langsung membuka alamat web melalui Application.OpenURL.
[RequireComponent(typeof(TMP_Text))]
public class TmpLinkOpener : MonoBehaviour, IPointerClickHandler
{
    [Header("Pengaturan Tautan Otomatis")]
    [SerializeField] private bool autoFormatPlainUrls = true;
    [SerializeField] private Color linkColor = new Color(0.082f, 0.396f, 0.753f, 1f); // #1565C0

    private static readonly Regex PlainUrlRegex = new Regex(
        @"(?<![""'>=])(https?://[^\s<>""']+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private TMP_Text tmpText;
    private Canvas parentCanvas;

    private void Awake()
    {
        tmpText = GetComponent<TMP_Text>();
        parentCanvas = GetComponentInParent<Canvas>();

        if (tmpText != null)
        {
            tmpText.richText = true;
            tmpText.raycastTarget = true;
            if (autoFormatPlainUrls)
                FormatPlainUrls();
        }
    }

    public void FormatPlainUrls()
    {
        if (tmpText == null)
            tmpText = GetComponent<TMP_Text>();
        if (tmpText == null || string.IsNullOrEmpty(tmpText.text))
            return;

        string current = tmpText.text;
        // Lewati jika teks sudah memiliki tag <link=...> agar tidak dobel.
        if (current.IndexOf("<link=", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            tmpText.ForceMeshUpdate();
            return;
        }

        string hex = ColorUtility.ToHtmlStringRGB(linkColor);
        string formatted = PlainUrlRegex.Replace(
            current,
            m => $"<link=\"{m.Value}\"><u><color=#{hex}>{m.Value}</color></u></link>");

        if (!string.Equals(formatted, current, StringComparison.Ordinal))
            tmpText.text = formatted;

        tmpText.ForceMeshUpdate();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (tmpText == null)
            tmpText = GetComponent<TMP_Text>();
        if (tmpText == null || eventData == null)
            return;

        if (parentCanvas == null)
            parentCanvas = GetComponentInParent<Canvas>();

        Camera raycastCam = null;
        if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            raycastCam = eventData.pressEventCamera != null ? eventData.pressEventCamera : parentCanvas.worldCamera;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(tmpText, eventData.position, raycastCam);
        if (linkIndex < 0 || linkIndex >= tmpText.textInfo.linkCount)
            return;

        string linkId = tmpText.textInfo.linkInfo[linkIndex].GetLinkID();
        OpenUrlSafe(linkId);
    }

    public static bool OpenUrlSafe(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;

        string trimmed = url.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri uri))
            return false;

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return false;

        Debug.Log($"[Plant AR] Membuka tautan web: {trimmed}");
        Application.OpenURL(trimmed);
        return true;
    }
}
