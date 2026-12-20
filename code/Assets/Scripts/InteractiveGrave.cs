using UnityEngine;

[DisallowMultipleComponent]
public class InteractiveGrave : MonoBehaviour
{
    [SerializeField, TextArea] private string inscription = "Here lies a forgotten soul.";

    public string Inscription => inscription;
    public bool IsOpen { get; private set; }
    private MapGenerator map;
    private Vector3Int cell;

    public void Initialize(MapGenerator generator, Vector3Int graveCell)
    {
        map = generator;
        cell = graveCell;
    }

    public bool Open()
    {
        if (IsOpen)
            return true;
        if (map != null && !map.TrySpawnGraveEnemy(cell))
            return false;

        IsOpen = true;
        return true;
    }
}
