using UnityEngine;
using UnityEngine.SceneManagement;

public class WorldMusic : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        TimeTravel.OnTimeChange.AddListener(TimeMusic);
    }

    void TimeMusic()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (TimeTravel.isFuture)
        {
            if (scene == "Lobby")
                MusicManager.instance.ChangeMusic(1);
            else if (scene == "Level_Armazem")
                MusicManager.instance.ChangeMusic(5);
            else if (scene == "museu")
                MusicManager.instance.ChangeMusic(1);
        }
        else
        {
            if (scene == "Lobby")
                MusicManager.instance.ChangeMusic(2);
            else if (scene == "Level_Armazem")
                MusicManager.instance.ChangeMusic(6);
            else if (scene == "museu")
                MusicManager.instance.ChangeMusic(2);
        }
    }
}
