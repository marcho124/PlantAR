using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Menampilkan pop-up konfirmasi sebelum menjalankan aksi keluar/pindah scene
// agar tidak langsung keluar saat tombol tidak sengaja tertekan.
public class ConfirmPopupPanel : MonoBehaviour
{
    [Header("Referensi UI Pop-Up Konfirmasi")]
    [SerializeField] private GameObject modalRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text confirmButtonLabel;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text cancelButtonLabel;

    [Header("Konfigurasi Default (Inspector)")]
    [SerializeField] private string defaultTitle = "Konfirmasi";
    [TextArea(2, 4)]
    [SerializeField] private string defaultMessage = "Apakah Anda yakin ingin melanjutkan?";
    [SerializeField] private string defaultConfirmLabel = "Ya";
    [SerializeField] private string defaultCancelLabel = "Batal";
    [SerializeField] private UnityEvent onConfirmed;

    private Action pendingAction;
    private bool listenersBound;

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    private void Awake()
    {
        BindListeners();
        Close();
    }

    public void OpenDefault()
    {
        Open(defaultTitle, defaultMessage, defaultConfirmLabel, defaultCancelLabel, null);
    }

    public void Open(string title, string message, string confirmLabel, string cancelLabel, Action confirmAction)
    {
        BindListeners();
        pendingAction = confirmAction;

        if (titleText != null)
            titleText.text = string.IsNullOrEmpty(title) ? defaultTitle : title;

        if (messageText != null)
            messageText.text = string.IsNullOrEmpty(message) ? defaultMessage : message;

        if (confirmButtonLabel != null)
            confirmButtonLabel.text = string.IsNullOrEmpty(confirmLabel) ? defaultConfirmLabel : confirmLabel;

        if (cancelButtonLabel != null)
            cancelButtonLabel.text = string.IsNullOrEmpty(cancelLabel) ? defaultCancelLabel : cancelLabel;

        if (modalRoot != null)
            modalRoot.SetActive(true);
    }

    public void Close()
    {
        pendingAction = null;
        if (modalRoot != null)
            modalRoot.SetActive(false);
    }

    private void BindListeners()
    {
        if (listenersBound) return;
        listenersBound = true;

        if (confirmButton != null)
            confirmButton.onClick.AddListener(HandleConfirmClicked);

        if (cancelButton != null)
            cancelButton.onClick.AddListener(Close);
    }

    private void HandleConfirmClicked()
    {
        Action action = pendingAction;
        Close();

        if (action != null)
            action.Invoke();
        else
            onConfirmed?.Invoke();
    }
}
