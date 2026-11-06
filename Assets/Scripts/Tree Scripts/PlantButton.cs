using UnityEngine;

public class PlantButton : MonoBehaviour
{
    [Tooltip("Where new trees spawn. If null, spawns at world origin.")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Optional: fixed spawn position, ignored if spawnPoint is set.")]
    [SerializeField] private Vector3 spawnPosition = Vector3.zero;

    public void Plant()
    {
        if (TreeManager.Instance == null)
        {
            Debug.LogWarning("PlantButton: TreeManager not found in scene.");
            return;
        }

        Vector3 pos = spawnPoint != null ? spawnPoint.position : spawnPosition;
        TreeEntity tree = TreeManager.Instance.TryPlant(pos);

        if (tree == null)
        {
            Debug.Log("PlantButton: couldn't plant (max trees reached or no prefab).");
        }
    }
}