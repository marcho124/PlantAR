using System;
using UnityEngine;

// Mengontrol 4 tahap pertumbuhan tanaman (Bibit, Tumbuh, Dewasa, Berbuah).
// Mendukung pergantian child tahap, pemicu Animator opsional, dan mode fallback skala.
public class GrowthStageController : MonoBehaviour
{
    public const int DefaultStageCount = 4;

    [Header("Objek Tahap Pertumbuhan (Urut 0..3)")]
    [SerializeField] private GameObject[] stages;

    [Header("Mode Fallback Skala (Jika Tahap < 4)")]
    [SerializeField] private bool useScaleFallbackIfIncomplete = true;
    [SerializeField] private Transform scaleTarget;
    [SerializeField] private float[] fallbackScales = new float[] { 0.25f, 0.5f, 0.8f, 1.0f };

    [Header("Animasi Opsional")]
    [SerializeField] private Animator animator;
    [SerializeField] private string stageIntParameter = "Stage";
    [SerializeField] private string stageTriggerParameter = "StageChanged";

    public static GrowthStageController Active { get; private set; }
    public event Action<int, int> OnStageChanged; // (indeksSaatIni, totalTahap)

    private int current;
    private Vector3 baseScale = Vector3.one;
    private bool initializedBaseScale;

    public int CurrentStage => current;
    public int TotalStages => HasFullStages() ? stages.Length : DefaultStageCount;

    private void Awake()
    {
        if (scaleTarget == null)
            scaleTarget = transform;

        baseScale = scaleTarget.localScale;
        initializedBaseScale = true;

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);
    }

    private void OnEnable()
    {
        Active = this;
        ShowStage(current);
    }

    private void OnDisable()
    {
        if (Active == this)
            Active = null;
    }

    // Mengatur array tahap dari Editor generator prefab.
    public void SetStages(GameObject[] newStages, Transform customScaleTarget = null)
    {
        stages = newStages;
        if (customScaleTarget != null)
            scaleTarget = customScaleTarget;
    }

    public void Next()
    {
        ShowStage(Mathf.Min(current + 1, TotalStages - 1));
    }

    public void Previous()
    {
        ShowStage(Mathf.Max(current - 1, 0));
    }

    public void ShowStage(int index)
    {
        int total = TotalStages;
        current = Mathf.Clamp(index, 0, total - 1);

        if (!initializedBaseScale)
        {
            if (scaleTarget == null) scaleTarget = transform;
            baseScale = scaleTarget.localScale;
            initializedBaseScale = true;
        }

        if (HasFullStages())
        {
            // Model memiliki 4 objek tahap terpisah: aktifkan tahap yang dipilih saja.
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i] != null)
                    stages[i].SetActive(i == current);
            }
            scaleTarget.localScale = baseScale;
        }
        else
        {
            // Fallback jika model tidak punya 4 tahap: tampilkan tahap terdekat dan ubah skala.
            if (stages != null && stages.Length > 0)
            {
                int mappedIndex = Mathf.Clamp(
                    Mathf.FloorToInt((float)current / total * stages.Length),
                    0,
                    stages.Length - 1);

                for (int i = 0; i < stages.Length; i++)
                {
                    if (stages[i] != null)
                        stages[i].SetActive(i == mappedIndex);
                }
            }

            if (useScaleFallbackIfIncomplete && fallbackScales != null && fallbackScales.Length > 0)
            {
                int scaleIdx = Mathf.Clamp(current, 0, fallbackScales.Length - 1);
                scaleTarget.localScale = baseScale * fallbackScales[scaleIdx];
            }
        }

        TriggerOptionalAnimator(current);
        OnStageChanged?.Invoke(current, total);
    }

    private bool HasFullStages()
    {
        if (stages == null || stages.Length < DefaultStageCount)
            return false;

        for (int i = 0; i < DefaultStageCount; i++)
        {
            if (stages[i] == null)
                return false;
        }
        return true;
    }

    private void TriggerOptionalAnimator(int stageIndex)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return;

        if (!string.IsNullOrEmpty(stageIntParameter) && HasAnimatorParam(stageIntParameter, AnimatorControllerParameterType.Int))
            animator.SetInteger(stageIntParameter, stageIndex);

        if (!string.IsNullOrEmpty(stageTriggerParameter) && HasAnimatorParam(stageTriggerParameter, AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(stageTriggerParameter);
    }

    private bool HasAnimatorParam(string paramName, AnimatorControllerParameterType paramType)
    {
        foreach (var p in animator.parameters)
        {
            if (p.name == paramName && p.type == paramType)
                return true;
        }
        return false;
    }
}
