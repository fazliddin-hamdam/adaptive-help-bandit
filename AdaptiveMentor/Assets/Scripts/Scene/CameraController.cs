using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Kamera: sağ/orta tık sürükle = kaydır, tekerlek = yakınlaştır, F = başlangıç görünümü.</summary>
public class CameraController : MonoBehaviour
{
    public float minSize = 3f, maxSize = 10f;

    Camera cam;
    Vector3 homePos;
    float homeSize;
    Vector3 lastMouse;

    void Start()
    {
        cam = GetComponent<Camera>();
        homePos = transform.position;
        homeSize = cam.orthographicSize;
    }

    void Update()
    {
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // sürükleyerek kaydır
        if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) lastMouse = Input.mousePosition;
        if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
        {
            Vector3 delta = Input.mousePosition - lastMouse;
            float unitsPerPixel = 2f * cam.orthographicSize / Screen.height;
            transform.position -= delta * unitsPerPixel;
            lastMouse = Input.mousePosition;
        }

        // tekerlekle yakınlaştır
        if (!overUI && Input.mouseScrollDelta.y != 0)
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - Input.mouseScrollDelta.y * 0.5f, minSize, maxSize);

        if (Input.GetKeyDown(KeyCode.F)) ResetView();
    }

    public void ResetView()
    {
        transform.position = homePos;
        cam.orthographicSize = homeSize;
    }
}
