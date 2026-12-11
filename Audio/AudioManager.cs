using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Уся музика й одноразові звуки гри. Живе між сценами (DontDestroyOnLoad), тож тема з меню не обривається при завантаженні сцени.
/// Створюється сам з префаба Assets/Resources/AudioManager.prefab при першому зверненні до Instance,
/// тож працює з будь-якої сцени, зокрема коли Game запускають напряму.
/// Музика рівня береться з файлу .ogg, назва якого записана в даних рівня: спершу з StreamingAssets/Music (папка гри),
/// потім з Music у папці даних гравця (GameFolders.Music). Гучність музики й звуків береться з GameSettings.
/// Звуки гравця, що повторюються (ходьба, лазіння), грає PlayerAudio.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public enum Sfx { DoorOpen, PickUp, Death, EnemyKill, Win }

    private const string ResourceName = "AudioManager";
    private const string MusicFolder = "Music";
    private const string MenuKey = "<menu>";       // не може бути назвою файлу, тож не збігається з жодним рівнем
    private const float PausedMusicFactor = 0.3f;  // у меню паузи музика стає стільки від звичайної гучності

    [Header("Music")]
    [SerializeField] private AudioClip menuTheme;

    [Header("Sound effects")]
    [SerializeField] private AudioClip doorOpen;
    [SerializeField] private AudioClip pickUp;
    [SerializeField] private AudioClip death;
    [SerializeField] private AudioClip enemyKill;
    [SerializeField] private AudioClip win;
    [SerializeField] private AudioClip buttonClick; // один звук на будь-яку кнопку інтерфейсу

    private static AudioManager instance;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource uiSource;   // окреме джерело, щоб клік у меню паузи не глушився паузою
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private AudioClip loadedMusic;  // клип, завантажений з файлу (його треба знищити, коли музика змінюється)
    private string musicKey;        // що грає або завантажується зараз ("<menu>" або назва файлу); null = тиша
    private int musicRequest;       // номер останнього запиту музики, щоб застаріле завантаження нічого не псувало
    private bool paused;

    public static AudioManager Instance
    {
        get
        {
            if (instance != null) return instance;

            AudioManager prefab = Resources.Load<AudioManager>(ResourceName);
            if (prefab != null)
            {
                Instantiate(prefab); // Awake сам заповнить instance
            }
            else
            {
                Debug.LogError("Assets/Resources/AudioManager.prefab not found: the game will be silent.");
                new GameObject(ResourceName).AddComponent<AudioManager>();
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.ignoreListenerPause = true; // пауза гри зупиняє звуки, а музика лишається (лише тихіше)

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.playOnAwake = false;
        uiSource.ignoreListenerPause = true;

        ApplyVolume();
        GameSettings.Changed += ApplyVolume;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance != this) return;

        GameSettings.Changed -= ApplyVolume;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    // Нова сцена завжди починається не на паузі (вихід у меню з меню паузи)
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (paused) SetPaused(false);
    }

    private void ApplyVolume()
    {
        musicSource.volume = GameSettings.MusicGain * (paused ? PausedMusicFactor : 1f);
        sfxSource.volume = GameSettings.SfxGain;
        uiSource.volume = GameSettings.SfxGain;
    }

    // ---------- Кнопки ----------

    // Один звук на будь-яку кнопку на екрані: клік мишею або Enter на вибраній кнопці.
    // Працює і в меню паузи (Time.timeScale = 0), бо Update не зупиняється. Вимкнена кнопка мовчить.
    private void Update()
    {
        if (buttonClick == null || EventSystem.current == null) return;

        GameObject target = null;
        if (Input.GetMouseButtonDown(0)) target = ObjectUnderPointer();
        else if (Input.GetButtonDown("Submit")) target = EventSystem.current.currentSelectedGameObject;

        if (target == null) return;

        Button button = target.GetComponentInParent<Button>();
        if (button != null && button.interactable)
            uiSource.PlayOneShot(buttonClick);
    }

    // Верхній елемент інтерфейсу під курсором (той самий, що отримав би клік)
    private GameObject ObjectUnderPointer()
    {
        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        raycastResults.Clear();
        EventSystem.current.RaycastAll(pointer, raycastResults);
        return raycastResults.Count > 0 ? raycastResults[0].gameObject : null;
    }

    // ---------- Пауза ----------

    // Пауза: усі звуки (крім музики) зупиняються, музика стає тихішою
    public void SetPaused(bool value)
    {
        paused = value;
        AudioListener.pause = value;
        ApplyVolume();
    }

    // ---------- Звуки ----------

    public void PlaySfx(Sfx sfx)
    {
        AudioClip clip = sfx switch
        {
            Sfx.DoorOpen => doorOpen,
            Sfx.PickUp => pickUp,
            Sfx.Death => death,
            Sfx.EnemyKill => enemyKill,
            Sfx.Win => win,
            _ => null
        };

        if (clip != null) sfxSource.PlayOneShot(clip);
    }

    // ---------- Музика ----------

    public void PlayMenuTheme()
    {
        if (musicKey == MenuKey) return; // уже грає (наприклад, повернулися з редактора)

        StopMusic();
        musicKey = MenuKey;
        if (menuTheme == null) return;

        musicSource.clip = menuTheme;
        musicSource.Play();
    }

    // fileName — назва з даних рівня, з ".ogg" або без. Порожня назва або відсутній файл = тиша.
    public void PlayLevelMusic(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            StopMusic();
            return;
        }

        // Лише назва файлу, без шляху: рівень гравця не має виходити за межі папок з музикою
        string name = Path.GetFileName(fileName.Trim());
        if (!name.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)) name += ".ogg";

        if (musicKey == name) return; // цей трек уже грає (або завантажується): не перезапускаємо

        StopMusic();
        musicKey = name;
        StartCoroutine(LoadMusic(name, musicRequest));
    }

    public void StopMusic()
    {
        musicRequest++;
        musicKey = null;
        musicSource.Stop();
        musicSource.clip = null;

        if (loadedMusic != null)
        {
            Destroy(loadedMusic);
            loadedMusic = null;
        }
    }

    private IEnumerator LoadMusic(string fileName, int request)
    {
        // Спершу папка гри, потім папка в AppData
        string[] folders = { Path.Combine(Application.streamingAssetsPath, MusicFolder), GameFolders.Music };

        foreach (string folder in folders)
        {
            string path = Path.Combine(folder, fileName);
            if (!File.Exists(path)) continue;

            using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.OGGVORBIS))
            {
                yield return www.SendWebRequest();

                if (request != musicRequest) yield break; // поки вантажилось, музику вже змінили

                if (www.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"Could not load the music {path}: {www.error}");
                    continue;
                }

                loadedMusic = DownloadHandlerAudioClip.GetContent(www);
                musicSource.clip = loadedMusic;
                musicSource.Play();
                yield break;
            }
        }

        Debug.LogWarning($"Music file '{fileName}' not found in {folders[0]} or {folders[1]}.");
        if (request == musicRequest) musicKey = null;
    }
}
