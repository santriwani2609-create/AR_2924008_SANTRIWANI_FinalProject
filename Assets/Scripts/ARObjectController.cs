using UnityEngine;

public class ARObjectController : MonoBehaviour
{
    [Header("Target AR (diisi otomatis oleh MarkerTracker)")]
    public Transform targetObject;

    [Header("Interaksi")]
    public float rotateStep = 15f;
    public float scaleFactor = 1.15f;
    public float minMultiplier = 0.5f;   // relatif terhadap ukuran awal
    public float maxMultiplier = 2.5f;

    [Header("Feedback")]
    public AudioSource audioSource;

    private Vector3 initialScale = Vector3.one;
    private float multiplier = 1f;

    public void SetTarget(Transform target)
    {
        targetObject = target;
        initialScale = target.localScale;
        multiplier = 1f;
    }

    public void RotateLeft() => Rotate(-rotateStep);
    public void RotateRight() => Rotate(rotateStep);
    public void ScaleUp() => Scale(scaleFactor);
    public void ScaleDown() => Scale(1f / scaleFactor);

    private bool TargetReady() =>
        targetObject != null && targetObject.gameObject.activeInHierarchy;

    private void Rotate(float angle)
    {
        if (!TargetReady()) return;
        targetObject.Rotate(0f, angle, 0f, Space.Self);
        Feedback("Rotate " + angle);
    }

    private void Scale(float factor)
    {
        if (!TargetReady()) return;
        multiplier = Mathf.Clamp(multiplier * factor, minMultiplier, maxMultiplier);
        targetObject.localScale = initialScale * multiplier;
        Feedback("Scale x" + multiplier.ToString("0.00"));
    }

    private void Feedback(string message)
    {
        if (audioSource != null)
        {
            audioSource.Stop();   // supaya suara tidak bertumpuk
            audioSource.Play();
        }
        Debug.Log("Interaksi berhasil: " + message);
    }
}
