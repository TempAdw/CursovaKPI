using UnityEngine;

public static class EditorFreezer
{
    // Робить створений префаб інертним, щоб його можна було показувати й клікати в редакторі: жоден його скрипт не працює
    // (нічого не рухається, не блимає, не вбиває і не повертається на початкову позицію), і нічого не падає.
    public static void Freeze(GameObject instance)
    {
        foreach (MonoBehaviour script in instance.GetComponentsInChildren<MonoBehaviour>(true))
            script.enabled = false;

        foreach (Rigidbody2D body in instance.GetComponentsInChildren<Rigidbody2D>(true))
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero;
        }
    }
}
