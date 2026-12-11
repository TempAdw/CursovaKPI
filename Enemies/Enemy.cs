using UnityEngine;

public class Enemy : MonoBehaviour, IEntityParams
{
    [Range(1, 3)] public int level = 1;

    [Tooltip("Матеріал для рівня 1, 2 і 3 (по порядку). Порожній елемент залишає матеріал префаба.")]
    [SerializeField] private Material[] levelMaterials;

    // Має точно збігатися з Item.itemName предметів (з урахуванням регістру).
    private const string Knife = "knife";

    // Очки за вбивство ворога залежно від рівня (ворога 3-го рівня вбити не можна).
    private const int ScoreLevel1 = 100;
    private const int ScoreLevel2 = 250;

    private int lastHitFrame = -1;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        UpdateLook();
    }

    // Параметр з редактора: level (у списку це індекс 0..2). Без нього лишається рівень з префаба.
    public void ApplyParams(ParamSet p)
    {
        if (p.Has("level")) level = Mathf.Clamp(p.Get("level") + 1, 1, 3);
        UpdateLook();
    }

    // Матеріал спрайта залежить від рівня ворога
    private void UpdateLook()
    {
        int index = level - 1;
        if (spriteRenderer == null || levelMaterials == null) return;
        if (index >= levelMaterials.Length || levelMaterials[index] == null) return;

        spriteRenderer.sharedMaterial = levelMaterials[index];
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Inventory inventory = other.GetComponentInParent<Inventory>();
        if (inventory == null) return; // це не гравець

        // Кілька колайдерів гравця можуть торкнутися ворога за один кадр; обробляємо лише перший.
        if (lastHitFrame == Time.frameCount) return;
        lastHitFrame = Time.frameCount;

        string weapon = level == 3 ? null : Knife; // рівень 3: жодна зброя не діє

        // Remove() забирає з інвентарю рівно один відповідний предмет, тож запасна зброя залишається.
        if (weapon != null && inventory.Remove(weapon))
        {
            inventory.AddScore(level == 1 ? ScoreLevel1 : ScoreLevel2); // гравець вижив, тож отримує очки
            AudioManager.Instance.PlaySfx(AudioManager.Sfx.EnemyKill);
            Death();
            return;
        }

        inventory.GetComponent<PlayerController>().Death();
        if (level == 1) Death(); // рівень 1: ворог помирає разом із гравцем
    }

    public void Death()
    {
        Destroy(gameObject);
    }
}