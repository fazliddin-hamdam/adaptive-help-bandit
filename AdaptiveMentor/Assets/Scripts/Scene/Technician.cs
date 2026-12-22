using UnityEngine;

/// <summary>Oyuncuyu temsil eden teknisyen: zemin üzerinde seçilen parçanın önüne yürür.
/// Yürürken yürüme karelerini, parçaya müdahalede "interact", başarıda "cheer" pozunu gösterir.</summary>
public class Technician : MonoBehaviour
{
    public float walkSpeed = 5f;           // birim/saniye (1x hızda)
    public float speedMultiplier = 1f;     // GameManager oyun hızını (1x/2x/4x) buraya yazar

    [Header("Görsel")]
    public SpriteRenderer sprite;
    public Sprite idle, interact, cheer;
    public Sprite[] walk;                  // yürüme kareleri (walk0..walk7)
    public float frameTime = 0.08f;        // bir yürüme karesinin süresi (sn)

    Vector3 target;
    float poseTimer;                       // interact/cheer pozunun kalan süresi
    Sprite pose;

    public static event System.Action Clicked;   // teknisyene tıklanınca (inceleme paneli için)

    public bool IsMoving => Vector3.Distance(transform.position, target) > 0.01f;

    public void Click() { Clicked?.Invoke(); }

    void Awake() { target = transform.position; }

    /// <summary>Teknisyeni verilen x konumuna yürüt (y sabit: zemin).</summary>
    public void WalkTo(float x) { target = new Vector3(x, transform.position.y, 0); }

    /// <summary>Beklemeden hedefe ışınla (Adım butonu için).</summary>
    public void Snap() { transform.position = target; }

    /// <summary>Kısa bir süre poz göster: parçaya müdahale (Act) ya da sevinme (Cheer).</summary>
    public void Act(float seconds = 0.8f) { pose = interact; poseTimer = seconds; }
    public void Cheer(float seconds = 1.5f) { pose = cheer; poseTimer = seconds; }

    void Update()
    {
        Vector3 before = transform.position;
        transform.position = Vector3.MoveTowards(before, target, walkSpeed * speedMultiplier * Time.deltaTime);
        poseTimer -= Time.deltaTime * speedMultiplier;

        if (sprite == null) return;
        if (IsMoving && walk != null && walk.Length > 0)
        {
            int frame = (int)(Time.time * speedMultiplier / frameTime) % walk.Length;
            sprite.sprite = walk[frame];
            sprite.flipX = target.x < before.x;            // sola yürürken aynala
        }
        else if (poseTimer > 0 && pose != null) sprite.sprite = pose;
        else sprite.sprite = idle;
    }
}
