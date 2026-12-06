using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class MusicManager : MonoBehaviour//singleton
{

    public AudioSource[] musics;
    public static MusicManager instance;
    public int currentMusic;
    private float fadeDuration = 1f;
    public AudioMixerGroup sfxMixer;
    public static AudioMixerGroup sfxMixerGroup;
    public static float soundCooldown;

    private void Awake()
    {
        sfxMixerGroup = sfxMixer;
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        for (int i = 0; i < musics.Length; i++)
        {
            musics[i].Play();
            if (i != 0)
                musics[i].volume = 0;
        }
    }

    public void PlayMusic(int music)
    {
        if (currentMusic == music)
        {
            musics[music].Play();
            return;
        }
        for (int i = 0; i < musics.Length; i++)
        {
            if (i != music)
            {
                musics[i].Play();
                musics[i].volume = 0;
            }
            else
            {
                musics[i].Play();
                musics[i].volume = 1f;
                currentMusic = i;
            }
        }
    }

    public void ChangeMusic(int music)
    {
        if (currentMusic == music)
        {
            return;
        }

        AudioSource oldMusic = musics[currentMusic];
        AudioSource newMusic = musics[music];

        LeanTween.cancel(oldMusic.gameObject);
        LeanTween.cancel(newMusic.gameObject);

        LeanTween.value(oldMusic.gameObject, oldMusic.volume, 0f, fadeDuration)
            .setOnUpdate(value => oldMusic.volume = value);

        LeanTween.value(newMusic.gameObject, newMusic.volume, 1f, fadeDuration)
            .setOnUpdate(value => newMusic.volume = value);

        currentMusic = music;
    }

    public static void PlaySound(AudioClip clip, Vector3 position)
    {
        if (Time.unscaledTime - soundCooldown < 0.1f) return;
        soundCooldown = Time.unscaledTime;

        GameObject tempGO = new GameObject("TempAudio");
        tempGO.transform.position = position;
        AudioSource aSource = tempGO.AddComponent<AudioSource>();
        aSource.clip = clip;
        aSource.outputAudioMixerGroup = sfxMixerGroup;
        aSource.spatialBlend = 1f;
        aSource.minDistance = 7f;
        aSource.maxDistance = 50f;
        aSource.PlayOneShot(clip);
        GameObject.Destroy(tempGO, clip.length);
    }

    public static void PlayFixedSound(AudioClip clip, Vector3 position)
    {
        if (Time.unscaledTime - soundCooldown < 0.1f) return;
        soundCooldown = Time.unscaledTime;

        GameObject tempGO = new GameObject("TempAudio");
        tempGO.transform.position = position;
        AudioSource aSource = tempGO.AddComponent<AudioSource>();
        aSource.clip = clip;
        aSource.outputAudioMixerGroup = sfxMixerGroup;
        aSource.PlayOneShot(clip);
        GameObject.Destroy(tempGO, clip.length);
    }
}