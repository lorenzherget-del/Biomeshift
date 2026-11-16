using UnityEngine;

public class IceSurface : MonoBehaviour
{
    [Header("Ice Speed (No Jumping)")]
    [Tooltip("Maximum speed gained while sliding on ice")]
    public float maxIceSpeed = 8.0f;

    [Header("Slide Physics")]
    [Tooltip("How quickly momentum builds and direction changes on ice")]
    public float iceAcceleration = 9f;

    [Tooltip("How slowly the player slides when no input is pressed")]
    public float iceFriction = 2.5f;
}