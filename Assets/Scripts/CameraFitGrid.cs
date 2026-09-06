using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFitGrid : MonoBehaviour
{
    [Header("Grid Bounds")]
    [SerializeField] private int gridWidth = 9;
    [SerializeField] private int gridHeight = 9;
    [SerializeField] private float padding = 1.5f;

    private Camera _cam;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
        _cam.orthographic = true;
        AdjustCamera();
    }

    [ContextMenu("Auto Fit Now")]
    public void AdjustCamera()
    {
        if (_cam == null) _cam = GetComponent<Camera>();

        float centerX = (gridWidth - 1) * 0.5f;
        float centerY = (gridHeight - 1) * 0.5f;
        transform.position = new Vector3(centerX, centerY, -10f);

        float screenAspect = (float)Screen.width / Screen.height;
        float targetAspect = (float)(gridWidth + padding) / (gridHeight + padding);

        if (screenAspect >= targetAspect)
        {
            _cam.orthographicSize = (gridHeight + padding) * 0.5f;
        }
        else
        {
            float differenceInSize = targetAspect / screenAspect;
            _cam.orthographicSize = ((gridHeight + padding) * 0.5f) * differenceInSize;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        AdjustCamera();
    }
#endif
}
