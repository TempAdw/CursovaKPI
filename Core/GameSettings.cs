using UnityEngine;

/// <summary>
/// Налаштування гри, що зберігаються між запусками (PlayerPrefs): гучність ефектів і музики.
/// Звідси її беруть AudioManager і PlayerAudio.
/// </summary>
public static class GameSettings
{
    private const string SfxKey = "sfxVolume";
    private const string MusicKey = "musicVolume";

    // Спрацьовує, коли змінюється будь-яка гучність (на це підписуються звуки, щоб гучність мінялася одразу)
    public static event System.Action Changed;

    // Гучність ефектів від 0 до 1
    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
            Changed?.Invoke();
        }
    }

    // Гучність музики від 0 до 1
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
            Changed?.Invoke();
        }
    }

    // Що ставити в AudioSource.volume: значення повзунка в квадраті, бо на слух гучність змінюється нелінійно,
    // і з лінійним повзунком уся зміна відчувалася б у його першій третині
    public static float SfxGain => SfxVolume * SfxVolume;
    public static float MusicGain => MusicVolume * MusicVolume;

    // PlayerPrefs сам записується на диск лише при виході з гри, тому після змін зберігаємо вручну
    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
