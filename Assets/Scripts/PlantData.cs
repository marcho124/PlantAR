using System;
using UnityEngine;

// Menyimpan data edukasi (umum dan per tahap), pemetaan SDGs, nama tahap pertumbuhan, dan referensi prefab tanaman.
[CreateAssetMenu(fileName = "PlantData", menuName = "Plant AR/Plant Data")]
public class PlantData : ScriptableObject
{
    [Serializable]
    public struct StageQuiz
    {
        [TextArea(2, 4)] public string pertanyaan;
        public string[] pilihan;
        [Range(0, 3)] public int indeksJawabanBenar;
        [TextArea(1, 3)] public string penjelasanSingkat;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(pertanyaan) &&
            pilihan != null &&
            pilihan.Length >= 2 &&
            indeksJawabanBenar >= 0 &&
            indeksJawabanBenar < pilihan.Length;
    }

    [Serializable]
    public struct StageContent
    {
        [TextArea(2, 5)] public string ringkasan;
        [TextArea(2, 5)] public string kebutuhanTumbuh;
        [TextArea(2, 5)] public string faktaSDGs;
        public StageQuiz kuis;
    }

    [Header("Identitas Tanaman")]
    [Tooltip("ID internal tanaman (cocok dengan nama file model/prefab).")]
    public string id;
    [Tooltip("Nama ImageTarget di database Vuforia (kosongkan jika sama dengan id).")]
    public string vuforiaTargetName;
    public string namaLokal;
    public string namaIlmiah;

    [Header("Konten Edukasi Umum (Fallback)")]
    [TextArea(2, 5)]
    public string ringkasan;

    [TextArea(2, 5)]
    public string kebutuhanTumbuh;

    [TextArea(2, 5)]
    public string faktaSDGs;

    [Header("Pemetaan SDGs")]
    public int[] daftarSDG;

    [Header("Tahap Pertumbuhan (4 Tahap)")]
    public string[] namaTahap = new string[] { "Bibit", "Tumbuh", "Dewasa", "Berbuah" };
    public StageContent[] detailTahap = new StageContent[4];

    [Header("Prefab Model 3D")]
    public GameObject prefab;

    // Mengambil nama ImageTarget Vuforia; fallback ke id jika vuforiaTargetName kosong.
    public string GetVuforiaTargetName()
    {
        return !string.IsNullOrWhiteSpace(vuforiaTargetName) ? vuforiaTargetName.Trim() : id;
    }

    // Mengambil nama tahap dengan aman jika indeks di luar batas atau array belum lengkap.
    public string GetStageName(int index)
    {
        string[] defaultStages = { "Bibit", "Tumbuh", "Dewasa", "Berbuah" };
        if (namaTahap != null && index >= 0 && index < namaTahap.Length && !string.IsNullOrEmpty(namaTahap[index]))
            return namaTahap[index];
        if (index >= 0 && index < defaultStages.Length)
            return defaultStages[index];
        return $"Tahap {index + 1}";
    }

    public string GetRingkasan(int stageIndex)
    {
        if (HasStageContent(stageIndex) && !string.IsNullOrWhiteSpace(detailTahap[stageIndex].ringkasan))
            return detailTahap[stageIndex].ringkasan;
        return ringkasan;
    }

    public string GetKebutuhanTumbuh(int stageIndex)
    {
        if (HasStageContent(stageIndex) && !string.IsNullOrWhiteSpace(detailTahap[stageIndex].kebutuhanTumbuh))
            return detailTahap[stageIndex].kebutuhanTumbuh;
        return kebutuhanTumbuh;
    }

    public string GetFaktaSDGs(int stageIndex)
    {
        if (HasStageContent(stageIndex) && !string.IsNullOrWhiteSpace(detailTahap[stageIndex].faktaSDGs))
            return detailTahap[stageIndex].faktaSDGs;
        return faktaSDGs;
    }

    public bool TryGetQuiz(int stageIndex, out StageQuiz quiz)
    {
        if (HasStageContent(stageIndex) && detailTahap[stageIndex].kuis.IsValid)
        {
            quiz = detailTahap[stageIndex].kuis;
            return true;
        }
        quiz = default;
        return false;
    }

    public static string GetQuizDifficultyLabel(int stageIndex)
    {
        switch (stageIndex)
        {
            case 0: return "Level 1 • Mudah";
            case 1: return "Level 2 • Sedang";
            case 2: return "Level 3 • Sulit";
            default: return "Level 4 • Sangat Sulit";
        }
    }

    private bool HasStageContent(int stageIndex)
    {
        return detailTahap != null && stageIndex >= 0 && stageIndex < detailTahap.Length;
    }
}
