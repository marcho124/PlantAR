using UnityEngine;

// Penghubung tombol UI (Canvas) ke panel edukasi/kuis dan GrowthStageController tanaman aktif.
public class PlantUIBridge : MonoBehaviour
{
    [SerializeField] private PlantInfoPanel infoPanel;

    public void Next()
    {
        if (infoPanel == null)
            infoPanel = GetComponent<PlantInfoPanel>();

        if (infoPanel != null)
            infoPanel.RequestNextStage();
        else if (GrowthStageController.Active != null)
            GrowthStageController.Active.Next();
    }

    public void Previous()
    {
        if (infoPanel == null)
            infoPanel = GetComponent<PlantInfoPanel>();

        if (infoPanel != null)
            infoPanel.RequestPreviousStage();
        else if (GrowthStageController.Active != null)
            GrowthStageController.Active.Previous();
    }

    public void ShowStage(int index)
    {
        if (GrowthStageController.Active != null)
            GrowthStageController.Active.ShowStage(index);
    }
}
