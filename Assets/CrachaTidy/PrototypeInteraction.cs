using UnityEngine;

public sealed class PrototypeInteraction : MonoBehaviour
{
    [SerializeField] private string label;
    public string Label => label;
}
