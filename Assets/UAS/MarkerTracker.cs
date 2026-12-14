using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public class MarkerTracker : MonoBehaviour
{
    public ARTrackedImageManager imageManager;
    public GameObject prefab;
    public ARObjectController controller;
    public GameObject[] panels;
    public string markerName = "Marker_Motherboard";

    private GameObject holder;   // hanya dibuat sekali, jadi tidak dobel
    private bool visible;
    private bool simulating;

    void Awake() => ShowPanels(false);
    void OnEnable() => imageManager.trackablesChanged.AddListener(OnChanged);
    void OnDisable() => imageManager.trackablesChanged.RemoveListener(OnChanged);

    void OnChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        if (simulating) return;
        foreach (var image in args.added) Handle(image);
        foreach (var image in args.updated) Handle(image);
        foreach (var pair in args.removed)
            if (pair.Value != null && pair.Value.referenceImage.name == markerName) Hide();
    }

    void Handle(ARTrackedImage image)
    {
        if (image.referenceImage.name != markerName) return;

        // Limited / None dianggap Lost
        if (image.trackingState == TrackingState.Tracking)
            Show(image.transform.position, image.transform.rotation, image.size.x);
        else
            Hide();
    }

    void Show(Vector3 position, Quaternion rotation, float markerWidth)
    {
        if (holder == null)
        {
            holder = new GameObject("Motherboard_Tracked");
            // pivot di tengah marker, supaya rotate/scale berputar di tempat
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(holder.transform, false);
            var model = Instantiate(prefab, pivot);
            model.transform.localPosition = Vector3.zero;
            model.SetActive(true);
            FitToMarker(model.transform, markerWidth > 0f ? markerWidth : 0.15f);
            controller.SetTarget(pivot);
        }
        holder.transform.SetPositionAndRotation(position, rotation);
        holder.SetActive(true);
        ShowPanels(true);
        if (!visible) Debug.Log("Marker Found / Tracked");
        visible = true;
    }

    // Samakan ukuran model dengan 80% lebar marker, berapa pun skala aslinya
    void FitToMarker(Transform model, float markerWidth)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError("Prefab Motherboard tidak punya mesh 3D");
            return;
        }
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largest > 0f) model.localScale *= markerWidth * 0.8f / largest;
        // geser supaya model pas di tengah dan alasnya menempel di marker
        bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        model.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        Debug.Log("Ukuran asli model: " + largest + " m, jumlah mesh: " + renderers.Length);
    }

    void Hide()
    {
        if (!visible) return;
        holder.SetActive(false);
        ShowPanels(false);
        visible = false;
        Debug.Log("Marker Lost");
    }

    void ShowPanels(bool show)
    {
        foreach (var panel in panels)
            if (panel != null) panel.SetActive(show);
    }

#if UNITY_EDITOR
    // Simulasi di Editor: F = Found/Recover, L = Lost
    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.fKey.wasPressedThisFrame)
        {
            simulating = true;
            var cam = Camera.main.transform;
            Show(cam.position + cam.forward * 0.4f, cam.rotation * Quaternion.Euler(-55f, 0f, 0f), 0.15f);
        }
        if (keyboard.lKey.wasPressedThisFrame) Hide();
    }
#endif
}
