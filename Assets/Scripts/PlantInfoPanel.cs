using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menampilkan informasi edukasi tanaman aktif, tahap pertumbuhan saat ini, dan lencana SDGs.
// Panel otomatis tersembunyi saat tidak ada marker yang terlacak.
public class PlantInfoPanel : MonoBehaviour
{
    [Header("Visibilitas Panel & Petunjuk")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private GameObject scanHintRoot;
    [SerializeField] private GameObject backButtonRoot;
    [SerializeField] private Image toggleUiButtonImage;
    [SerializeField] private TMP_Text toggleUiButtonLabel;

    [Header("Elemen Teks Edukasi (TextMeshPro)")]
    [SerializeField] private TMP_Text namaLokalText;
    [SerializeField] private TMP_Text namaIlmiahText;
    [SerializeField] private TMP_Text tahapText;
    [SerializeField] private TMP_Text ringkasanText;
    [SerializeField] private TMP_Text kebutuhanTumbuhText;
    [SerializeField] private TMP_Text faktaSDGsText;
    [SerializeField] private ScrollRect infoScrollRect;

    [Header("Lencana SDGs")]
    [SerializeField] private Transform sdgBadgeContainer;
    [SerializeField] private GameObject sdgBadgePrefab;
    [SerializeField] private TMP_Text sdgFallbackText;

    [Header("Kuis & Navigasi Tahap")]
    [SerializeField] private StageQuizPanel quizPanel;
    [SerializeField] private Button prevStageButton;
    [SerializeField] private Button nextStageButton;
    [SerializeField] private TMP_Text nextStageButtonLabel;

    private PlantData currentPlant;
    private GrowthStageController currentController;
    private readonly List<GameObject> spawnedBadges = new List<GameObject>();
    private bool isUiHidden;

    public bool IsUiHidden => isUiHidden;

    private void OnEnable()
    {
        VuforiaPlantTargetHandler.OnPlantShown += HandlePlantShown;
        VuforiaPlantTargetHandler.OnPlantHidden += HandlePlantHidden;
        HidePanel();
    }

    private void OnDisable()
    {
        VuforiaPlantTargetHandler.OnPlantShown -= HandlePlantShown;
        VuforiaPlantTargetHandler.OnPlantHidden -= HandlePlantHidden;
        UnsubscribeController();
    }

    private void HandlePlantShown(PlantData data, GrowthStageController controller)
    {
        if (data == null)
        {
            HidePanel();
            return;
        }

        UnsubscribeController();
        currentPlant = data;
        currentController = controller;

        if (currentController != null)
            currentController.OnStageChanged += HandleStageChanged;

        if (namaLokalText != null) namaLokalText.text = data.namaLokal;
        if (namaIlmiahText != null) namaIlmiahText.text = data.namaIlmiah;

        UpdateSdgBadges(data.daftarSDG);

        int stageIdx = currentController != null ? currentController.CurrentStage : 0;
        int totalStages = currentController != null ? currentController.TotalStages : GrowthStageController.DefaultStageCount;

        ApplyUiVisibility();
        UpdateStageInfo(stageIdx, totalStages);
    }

    private void HandlePlantHidden()
    {
        UnsubscribeController();
        currentPlant = null;
        HidePanel();
    }

    private void HandleStageChanged(int stageIndex, int totalStages)
    {
        UpdateStageInfo(stageIndex, totalStages);
    }

    private void UpdateStageInfo(int stageIndex, int totalStages)
    {
        if (tahapText != null)
        {
            string stageName = currentPlant != null ? currentPlant.GetStageName(stageIndex) : $"Tahap {stageIndex + 1}";
            tahapText.text = $"Tahap {stageIndex + 1}/{totalStages}: {stageName}";
        }

        if (currentPlant != null)
        {
            if (ringkasanText != null)
                ringkasanText.text = $"<b>Ringkasan Tanaman:</b>\n{currentPlant.GetRingkasan(stageIndex)}";
            if (kebutuhanTumbuhText != null)
                kebutuhanTumbuhText.text = $"<b>Kebutuhan Tumbuh:</b>\n{currentPlant.GetKebutuhanTumbuh(stageIndex)}";
            if (faktaSDGsText != null)
                faktaSDGsText.text = $"<b>Keterkaitan SDG:</b>\n{currentPlant.GetFaktaSDGs(stageIndex)}";
        }

        if (infoScrollRect != null)
        {
            if (infoScrollRect.content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(infoScrollRect.content);
            Canvas.ForceUpdateCanvases();
            infoScrollRect.verticalNormalizedPosition = 1f;
        }

        UpdateNavigationButtons(stageIndex, totalStages);
    }

    public void RequestNextStage()
    {
        if (currentController == null || currentPlant == null) return;
        if (quizPanel != null && quizPanel.IsOpen) return;

        int stageIdx = currentController.CurrentStage;
        int totalStages = currentController.TotalStages;

        if (quizPanel != null && quizPanel.TryOpenQuiz(currentPlant, stageIdx, () => AdvanceAfterQuiz(stageIdx, totalStages)))
            return;

        if (stageIdx < totalStages - 1)
            currentController.Next();
        else
            UpdateNavigationButtons(stageIdx, totalStages);
    }

    public void RequestPreviousStage()
    {
        if (currentController == null) return;
        if (quizPanel != null && quizPanel.IsOpen) return;
        currentController.Previous();
    }

    private void AdvanceAfterQuiz(int completedStage, int totalStages)
    {
        if (currentController == null) return;

        if (completedStage < totalStages - 1)
            currentController.ShowStage(completedStage + 1);
        else
            UpdateStageInfo(completedStage, totalStages);
    }

    private void UpdateNavigationButtons(int stageIndex, int totalStages)
    {
        if (prevStageButton != null)
            prevStageButton.interactable = stageIndex > 0;

        if (nextStageButton == null || nextStageButtonLabel == null) return;

        if (stageIndex < totalStages - 1)
        {
            nextStageButton.interactable = true;
            nextStageButtonLabel.text = "Tahap Berikutnya";
        }
        else
        {
            bool hasPendingFinalQuiz = quizPanel != null &&
                                       currentPlant != null &&
                                       currentPlant.TryGetQuiz(stageIndex, out _) &&
                                       !quizPanel.HasPassedStage(currentPlant, stageIndex);

            nextStageButton.interactable = hasPendingFinalQuiz;
            nextStageButtonLabel.text = hasPendingFinalQuiz ? "Kuis Tahap Akhir" : "Kuis Selesai";
        }
    }

    private void UpdateSdgBadges(int[] sdgNumbers)
    {
        for (int i = 0; i < spawnedBadges.Count; i++)
        {
            if (spawnedBadges[i] != null)
                Destroy(spawnedBadges[i]);
        }
        spawnedBadges.Clear();

        if (sdgNumbers == null || sdgNumbers.Length == 0)
        {
            if (sdgFallbackText != null) sdgFallbackText.text = "-";
            return;
        }

        if (sdgFallbackText != null)
        {
            string[] labels = new string[sdgNumbers.Length];
            for (int i = 0; i < sdgNumbers.Length; i++)
                labels[i] = $"SDG {sdgNumbers[i]}";
            sdgFallbackText.text = string.Join("  •  ", labels);
        }

        if (sdgBadgeContainer != null && sdgBadgePrefab != null)
        {
            foreach (int sdg in sdgNumbers)
            {
                GameObject badge = Instantiate(sdgBadgePrefab, sdgBadgeContainer);
                badge.SetActive(true);
                spawnedBadges.Add(badge);

                var label = badge.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = $"SDG {sdg}";

                var bg = badge.GetComponent<Image>();
                if (bg != null) bg.color = GetSdgColor(sdg);
            }
        }
    }

    private static Color GetSdgColor(int sdg)
    {
        switch (sdg)
        {
            case 2:  return new Color(0.87f, 0.65f, 0.21f, 1f); // SDG 2 Tanpa Kelaparan
            case 12: return new Color(0.75f, 0.55f, 0.18f, 1f); // SDG 12 Konsumsi & Produksi Bertanggung Jawab
            case 13: return new Color(0.25f, 0.49f, 0.27f, 1f); // SDG 13 Penanganan Perubahan Iklim
            case 15: return new Color(0.34f, 0.70f, 0.28f, 1f); // SDG 15 Ekosistem Daratan
            default: return new Color(0.22f, 0.45f, 0.32f, 1f);
        }
    }

    public void ToggleUiVisibility()
    {
        isUiHidden = !isUiHidden;
        ApplyUiVisibility();
    }

    private void ApplyUiVisibility()
    {
        bool hasPlant = currentPlant != null;
        if (backButtonRoot != null) backButtonRoot.SetActive(!isUiHidden);
        if (panelRoot != null) panelRoot.SetActive(!isUiHidden && hasPlant);
        if (scanHintRoot != null) scanHintRoot.SetActive(!isUiHidden && !hasPlant);
        if (isUiHidden && quizPanel != null) quizPanel.Close();

        if (toggleUiButtonLabel != null)
            toggleUiButtonLabel.text = isUiHidden ? "Tampilkan UI" : "Sembunyikan UI";

        if (toggleUiButtonImage != null)
        {
            toggleUiButtonImage.color = isUiHidden
                ? new Color(0.118f, 0.314f, 0.196f, 0.78f)
                : new Color(0.286f, 0.569f, 0.365f, 1f);
        }
    }

    private void HidePanel()
    {
        currentPlant = null;
        if (quizPanel != null) quizPanel.Close();
        ApplyUiVisibility();
    }

    private void UnsubscribeController()
    {
        if (currentController != null)
        {
            currentController.OnStageChanged -= HandleStageChanged;
            currentController = null;
        }
    }
}
