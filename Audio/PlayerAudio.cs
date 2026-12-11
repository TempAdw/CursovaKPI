using UnityEngine;

/// <summary>
/// Звуки гравця. Висить на об'єкті гравця поруч із PlayerController.
/// Ходьба, лазіння мотузкою та драбиною й сповзання жердиною повторюються, поки триває відповідна дія:
/// мотузка й драбина звучать лише коли гравець справді рухається, а не коли просто висить.
/// Стрибок і приземлення звучать по одному разу. Гучність береться з налаштувань звуків.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAudio : MonoBehaviour
{
    [Header("Looping")]
    [SerializeField] private AudioClip walk;
    [SerializeField] private AudioClip ladder;
    [SerializeField] private AudioClip rope;
    [SerializeField] private AudioClip pole;

    [Header("One shot")]
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip land;

    private const float MovingThreshold = 0.01f;

    private PlayerController player;
    private AudioSource loopSource;  // окремі джерела, бо Stop() на джерелі обірвав би й одноразові звуки
    private AudioSource shotSource;
    private AudioClip currentLoop;

    private void Awake()
    {
        player = GetComponent<PlayerController>();

        loopSource = gameObject.AddComponent<AudioSource>();
        loopSource.loop = true;
        loopSource.playOnAwake = false;

        shotSource = gameObject.AddComponent<AudioSource>();
        shotSource.playOnAwake = false;
    }

    private void OnEnable()
    {
        player.Jumped += OnJumped;
        player.Landed += OnLanded;
        GameSettings.Changed += ApplyVolume;
        ApplyVolume();
    }

    private void OnDisable()
    {
        player.Jumped -= OnJumped;
        player.Landed -= OnLanded;
        GameSettings.Changed -= ApplyVolume;
    }

    private void Update()
    {
        SetLoop(DesiredLoop());
    }

    // Який звук має повторюватися просто зараз (null = жодного)
    private AudioClip DesiredLoop()
    {
        // Під час смерті, паузи й після фінішу керування заблоковано: тиша
        if (player.ControlLocked) return null;

        bool moving = Mathf.Abs(player.CurrentVelocity.y) > MovingThreshold;

        switch (player.CurrentState)
        {
            case PlayerController.State.Walking: return walk;
            case PlayerController.State.OnPole: return pole;                 // по жердині гравець завжди сповзає
            case PlayerController.State.OnRope: return moving ? rope : null;
            case PlayerController.State.OnLadder: return moving ? ladder : null;
            default: return null;
        }
    }

    private void SetLoop(AudioClip clip)
    {
        if (clip == currentLoop) return;
        currentLoop = clip;

        if (clip == null)
        {
            loopSource.Stop();
            return;
        }

        loopSource.clip = clip;
        loopSource.Play();
    }

    private void OnJumped()
    {
        if (jump != null) shotSource.PlayOneShot(jump);
    }

    private void OnLanded()
    {
        if (land != null) shotSource.PlayOneShot(land);
    }

    private void ApplyVolume()
    {
        loopSource.volume = GameSettings.SfxGain;
        shotSource.volume = GameSettings.SfxGain;
    }
}
