using UnityEngine;

/// <summary>
/// Таймер проходження рівня. Рахує кроки фізики (FixedUpdate), а не реальний час, тому не залежить від частоти кадрів,
/// а на паузі (Time.timeScale = 0) зупиняється сам. Починається в GameController, зупиняється на фініші.
/// </summary>
public class LevelTimer : MonoBehaviour
{
    private bool running;

    public float Elapsed { get; private set; } // секунд

    public void Begin()
    {
        Elapsed = 0f;
        running = true;
    }

    public void Stop()
    {
        running = false;
    }

    private void FixedUpdate()
    {
        if (running) Elapsed += Time.fixedDeltaTime;
    }
    
}
