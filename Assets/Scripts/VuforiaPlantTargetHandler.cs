using System;
using System.Collections.Generic;
using UnityEngine;
using Vuforia;

// Menangani pelacakan satu ImageTarget Vuforia, menyalakan/mematikan model tanaman,
// dan mengirim event ke PlantInfoPanel saat marker muncul atau hilang.
[RequireComponent(typeof(ObserverBehaviour))]
public class VuforiaPlantTargetHandler : MonoBehaviour
{
    [Header("Data & Model Tanaman")]
    [SerializeField] private PlantData plantData;
    [SerializeField] private GameObject plantVisualRoot;

    [Header("Pengaturan Pelacakan")]
    [SerializeField] private bool includeExtendedTracking = false;

    public static event Action<PlantData, GrowthStageController> OnPlantShown;
    public static event Action OnPlantHidden;

    private static readonly HashSet<VuforiaPlantTargetHandler> ActiveHandlers = new HashSet<VuforiaPlantTargetHandler>();
    private static VuforiaPlantTargetHandler currentShown;

    private ObserverBehaviour observerBehaviour;
    private bool isCurrentlyVisible;

    private void Awake()
    {
        observerBehaviour = GetComponent<ObserverBehaviour>();

        if (plantVisualRoot == null && transform.childCount > 0)
            plantVisualRoot = transform.GetChild(0).gameObject;

        SetVisualActive(false);
    }

    private void OnEnable()
    {
        if (observerBehaviour != null)
        {
            observerBehaviour.OnTargetStatusChanged += HandleTargetStatusChanged;
            HandleTargetStatusChanged(observerBehaviour, observerBehaviour.TargetStatus);
        }
    }

    private void OnDisable()
    {
        if (observerBehaviour != null)
            observerBehaviour.OnTargetStatusChanged -= HandleTargetStatusChanged;

        SetVisible(false);
    }

    public void Setup(PlantData data, GameObject visualRoot)
    {
        plantData = data;
        plantVisualRoot = visualRoot;
    }

    private void HandleTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus targetStatus)
    {
        bool shouldShow = targetStatus.Status == Status.TRACKED ||
                          (includeExtendedTracking && targetStatus.Status == Status.EXTENDED_TRACKED);
        SetVisible(shouldShow);
    }

    private void SetVisible(bool visible)
    {
        if (isCurrentlyVisible == visible)
        {
            if (!visible)
                SetVisualActive(false);
            return;
        }

        isCurrentlyVisible = visible;
        SetVisualActive(visible);

        if (visible)
        {
            ActiveHandlers.Add(this);
            currentShown = this;
            NotifyShown(this);
        }
        else
        {
            ActiveHandlers.Remove(this);
            if (currentShown == this)
                NotifyNextOrHide();
        }
    }

    private void SetVisualActive(bool active)
    {
        if (plantVisualRoot != null && plantVisualRoot.activeSelf != active)
            plantVisualRoot.SetActive(active);
    }

    private static void NotifyShown(VuforiaPlantTargetHandler handler)
    {
        if (handler == null || handler.plantData == null) return;
        var controller = handler.plantVisualRoot != null
            ? handler.plantVisualRoot.GetComponentInChildren<GrowthStageController>(true)
            : handler.GetComponentInChildren<GrowthStageController>(true);
        OnPlantShown?.Invoke(handler.plantData, controller);
    }

    private static void NotifyNextOrHide()
    {
        foreach (var next in ActiveHandlers)
        {
            if (next != null && next.isCurrentlyVisible && next.plantData != null)
            {
                currentShown = next;
                NotifyShown(next);
                return;
            }
        }

        currentShown = null;
        OnPlantHidden?.Invoke();
    }
}
