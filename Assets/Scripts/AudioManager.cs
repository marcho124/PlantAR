using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mengelola musik latar dan efek suara tombol lintas scene.
// Slot AudioClip dibiarkan kosong agar tim dapat mengisi dengan audio buatan sendiri.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Slot Audio Buatan Tim (Kosongkan Jika Belum Ada)")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip buttonClickSfx;
    [SerializeField] private AudioClip quizRightSfx;
    [SerializeField] private AudioClip quizWrongSfx;

    [Header("Pengaturan Volume")]
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.8f;

    private AudioSource musicSource;
    private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetupAudioSources();
        PlayBackgroundMusicIfAssigned();
        AttachToSceneButtons();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToSceneButtons();
    }

    private void SetupAudioSources()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = musicVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;
    }

    public void PlayBackgroundMusicIfAssigned()
    {
        if (musicSource == null || backgroundMusic == null) return;
        if (musicSource.clip == backgroundMusic && musicSource.isPlaying) return;

        musicSource.clip = backgroundMusic;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    public void PlayButtonClick()
    {
        PlaySfx(buttonClickSfx);
    }

    public void PlayQuizRight()
    {
        PlaySfx(quizRightSfx);
    }

    public void PlayQuizWrong()
    {
        PlaySfx(quizWrongSfx);
    }

    private void PlaySfx(AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    // Menghubungkan efek klik secara otomatis ke seluruh tombol UI di scene aktif.
    private void AttachToSceneButtons()
    {
        Button[] buttons = FindObjectsOfType<Button>(true);
        foreach (var btn in buttons)
        {
            btn.onClick.RemoveListener(PlayButtonClick);
            btn.onClick.AddListener(PlayButtonClick);
        }
    }
}
