using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Kameraya eklenir. Her karede farenin altındaki makine parçasını bulur:
/// parçaya "fare üstünde" bilgisini verir; sol tıklanınca parçanın (ya da teknisyenin) Click() metodunu çağırır.</summary>
public class PartPicker : MonoBehaviour
{
    Camera cam;
    MachinePart current;                   // şu an farenin altındaki parça

    void Start() { cam = GetComponent<Camera>(); }

    void Update()
    {
        MachinePart found = null;
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        Vector3 mouse = Input.mousePosition;

        // fare kameranın gördüğü alanda ve bir arayüz panelinin üstünde değilse
        if (!overUI && cam.pixelRect.Contains(mouse))
        {
            Vector2 world = cam.ScreenToWorldPoint(mouse);              // ekran pikseli -> dünya koordinatı
            Collider2D hit = Physics2D.OverlapPoint(world);             // o noktadaki tıklama alanı
            if (hit != null) found = hit.GetComponent<MachinePart>();
        }

        if (current != found)                                           // fare başka parçaya geçti
        {
            if (current != null) current.hover = false;
            if (found != null) found.hover = true;
            current = found;
        }

        if (Input.GetMouseButtonDown(0) && !overUI && cam.pixelRect.Contains(mouse))
        {
            if (current != null) current.Click();
            else
            {
                // parça değilse teknisyene mi tıklandı?
                Collider2D hit = Physics2D.OverlapPoint(cam.ScreenToWorldPoint(mouse));
                if (hit != null && hit.GetComponentInParent<Technician>() is Technician t) t.Click();
            }
        }
    }
}
