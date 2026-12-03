using UnityEngine;

public class KeyInventory : MonoBehaviour
{
    public bool HasKey { get; private set; }

    public void GiveKey()
    {
        HasKey = true;
    }

    public void ResetInventory()
    {
        HasKey = false;
    }
}