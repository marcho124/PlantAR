using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menampilkan kuis pilihan ganda per tahap pertumbuhan saat tombol "Tahap Berikutnya" ditekan.
// Setiap tanaman menyimpan progres kelulusan kuis per tahap pada sesi AR aktif.
public class StageQuizPanel : MonoBehaviour
{
    [Header("Referensi UI Kuis")]
    [SerializeField] private GameObject modalRoot;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private Image difficultyBadgeImage;
    [SerializeField] private TMP_Text contextTitleText;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private TMP_Text[] optionLabels;
    [SerializeField] private Image[] optionBackgrounds;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueButtonLabel;

    private static readonly Color OptionNormalColor = new Color(0.91f, 0.94f, 0.88f, 1f);
    private static readonly Color OptionWrongColor = new Color(0.86f, 0.31f, 0.28f, 1f);
    private static readonly Color OptionCorrectColor = new Color(0.18f, 0.52f, 0.29f, 1f);

    private readonly Dictionary<string, bool[]> passedByPlantId = new Dictionary<string, bool[]>(StringComparer.OrdinalIgnoreCase);

    private PlantData activePlant;
    private int activeStageIndex;
    private PlantData.StageQuiz activeQuiz;
    private Action onPassedCallback;
    private bool answeredCorrectly;
    private bool listenersBound;

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    private void Awake()
    {
        BindListeners();
        Close();
    }

    private void BindListeners()
    {
        if (listenersBound) return;
        listenersBound = true;

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (continueButton != null)
            continueButton.onClick.AddListener(HandleContinueClicked);

        if (optionButtons != null)
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int capturedIndex = i;
                if (optionButtons[i] != null)
                    optionButtons[i].onClick.AddListener(() => HandleOptionClicked(capturedIndex));
            }
        }
    }

    public bool HasPassedStage(PlantData plant, int stageIndex)
    {
        if (plant == null || string.IsNullOrEmpty(plant.id)) return false;
        if (stageIndex < 0 || stageIndex >= GrowthStageController.DefaultStageCount) return false;
        return passedByPlantId.TryGetValue(plant.id, out var flags) && flags[stageIndex];
    }

    public bool AreAllStagesPassed(PlantData plant, int totalStages)
    {
        if (plant == null || totalStages <= 0) return false;
        for (int i = 0; i < totalStages; i++)
        {
            if (plant.TryGetQuiz(i, out _) && !HasPassedStage(plant, i))
                return false;
        }
        return true;
    }

    // Membuka modal kuis untuk tahap aktif. Mengembalikan true jika modal dibuka,
    // atau false jika tahap sudah lulus / belum memiliki soal.
    public bool TryOpenQuiz(PlantData plant, int stageIndex, Action onPassed)
    {
        if (plant == null || !plant.TryGetQuiz(stageIndex, out var quiz))
            return false;

        if (HasPassedStage(plant, stageIndex))
            return false;

        activePlant = plant;
        activeStageIndex = stageIndex;
        activeQuiz = quiz;
        onPassedCallback = onPassed;
        answeredCorrectly = false;

        if (difficultyText != null)
            difficultyText.text = PlantData.GetQuizDifficultyLabel(stageIndex);

        if (difficultyBadgeImage != null)
            difficultyBadgeImage.color = GetDifficultyColor(stageIndex);

        if (contextTitleText != null)
            contextTitleText.text = $"{plant.namaLokal}  •  Tahap {stageIndex + 1}: {plant.GetStageName(stageIndex)}";

        if (questionText != null)
            questionText.text = quiz.pertanyaan;

        if (feedbackText != null)
        {
            feedbackText.text = "Pilih satu jawaban yang paling tepat berdasarkan penjelasan tahap ini.";
            feedbackText.color = new Color(0.24f, 0.33f, 0.26f, 1f);
        }

        int optionCount = optionButtons != null ? optionButtons.Length : 0;
        for (int i = 0; i < optionCount; i++)
        {
            bool hasChoice = quiz.pilihan != null && i < quiz.pilihan.Length && !string.IsNullOrWhiteSpace(quiz.pilihan[i]);
            if (optionButtons[i] != null)
            {
                optionButtons[i].gameObject.SetActive(hasChoice);
                optionButtons[i].interactable = hasChoice;
            }

            if (hasChoice && optionLabels != null && i < optionLabels.Length && optionLabels[i] != null)
            {
                char letter = (char)('A' + i);
                optionLabels[i].text = $"{letter}. {quiz.pilihan[i]}";
                optionLabels[i].color = new Color(0.11f, 0.17f, 0.13f, 1f);
            }

            if (optionBackgrounds != null && i < optionBackgrounds.Length && optionBackgrounds[i] != null)
                optionBackgrounds[i].color = OptionNormalColor;
        }

        if (continueButton != null)
            continueButton.gameObject.SetActive(false);

        if (modalRoot != null)
            modalRoot.SetActive(true);

        return true;
    }

    public void Close()
    {
        if (modalRoot != null)
            modalRoot.SetActive(false);
    }

    private void HandleOptionClicked(int chosenIndex)
    {
        if (answeredCorrectly || activePlant == null) return;

        bool isCorrect = chosenIndex == activeQuiz.indeksJawabanBenar;
        if (isCorrect)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayQuizRight();

            answeredCorrectly = true;
            MarkStagePassed(activePlant.id, activeStageIndex);

            if (optionButtons != null)
            {
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    if (optionButtons[i] != null)
                        optionButtons[i].interactable = false;
                }
            }

            if (optionBackgrounds != null && chosenIndex >= 0 && chosenIndex < optionBackgrounds.Length && optionBackgrounds[chosenIndex] != null)
                optionBackgrounds[chosenIndex].color = OptionCorrectColor;

            if (optionLabels != null && chosenIndex >= 0 && chosenIndex < optionLabels.Length && optionLabels[chosenIndex] != null)
                optionLabels[chosenIndex].color = Color.white;

            if (feedbackText != null)
            {
                string extra = !string.IsNullOrWhiteSpace(activeQuiz.penjelasanSingkat)
                    ? " " + activeQuiz.penjelasanSingkat
                    : string.Empty;
                feedbackText.text = $"Benar!{extra}";
                feedbackText.color = new Color(0.12f, 0.44f, 0.22f, 1f);
            }

            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(true);
                if (continueButtonLabel != null)
                {
                    bool isLastStage = activeStageIndex >= GrowthStageController.DefaultStageCount - 1;
                    continueButtonLabel.text = isLastStage ? "Selesai" : $"Lanjut ke Tahap {activeStageIndex + 2}";
                }
            }
        }
        else
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayQuizWrong();

            if (optionButtons != null && chosenIndex >= 0 && chosenIndex < optionButtons.Length && optionButtons[chosenIndex] != null)
                optionButtons[chosenIndex].interactable = false;

            if (optionBackgrounds != null && chosenIndex >= 0 && chosenIndex < optionBackgrounds.Length && optionBackgrounds[chosenIndex] != null)
                optionBackgrounds[chosenIndex].color = OptionWrongColor;

            if (optionLabels != null && chosenIndex >= 0 && chosenIndex < optionLabels.Length && optionLabels[chosenIndex] != null)
                optionLabels[chosenIndex].color = Color.white;

            if (feedbackText != null)
            {
                feedbackText.text = "Kurang tepat. Coba pilih jawaban lain atau klik Kembali untuk membaca ulang materi.";
                feedbackText.color = new Color(0.72f, 0.18f, 0.16f, 1f);
            }
        }
    }

    private void HandleContinueClicked()
    {
        var callback = onPassedCallback;
        onPassedCallback = null;
        Close();
        callback?.Invoke();
    }

    private void MarkStagePassed(string plantId, int stageIndex)
    {
        if (string.IsNullOrEmpty(plantId)) return;
        if (!passedByPlantId.TryGetValue(plantId, out var flags))
        {
            flags = new bool[GrowthStageController.DefaultStageCount];
            passedByPlantId[plantId] = flags;
        }

        if (stageIndex >= 0 && stageIndex < flags.Length)
            flags[stageIndex] = true;
    }

    private static Color GetDifficultyColor(int stageIndex)
    {
        switch (stageIndex)
        {
            case 0: return new Color(0.24f, 0.58f, 0.34f, 1f); // Mudah (Hijau)
            case 1: return new Color(0.76f, 0.56f, 0.16f, 1f); // Sedang (Amber)
            case 2: return new Color(0.80f, 0.40f, 0.16f, 1f); // Menengah (Oranye)
            default: return new Color(0.68f, 0.22f, 0.22f, 1f); // Sulit (Merah tua)
        }
    }
}
