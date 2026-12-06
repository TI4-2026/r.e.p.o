using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class InfoManager : MonoBehaviour
{
    // -------------- Singleton --------------
    public static InfoManager Instance { get; private set; }
    private void Awake()
    {
        if (Instance != null) Destroy(gameObject);
        else Instance = this;
    }
    
    /*
     * Script para controlar o Canvas_Info (parte da hud para mostrar informações na tela).
     * Na teoria já vai estar configurado no prefab do canvas. Senão, apenas coloque o script e preencha as variaveis.
     * As funções contêm os seus nomes autoexplicativos.
     */
    
    // -------------- Variables --------------

    [SerializeField] private float maxActivesCards;
    [SerializeField] private GameObject cardList;
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private AudioClip glitchSoundSfx;
    private Canvas canvas;

    private List<GameObject> cardsActive;

    // -------------- Default Methods --------------

    private void Start()
    {
        cardsActive = new List<GameObject>();
        canvas = GetComponent<Canvas>();
        
        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);
    }

    // -------------- Public Methods --------------
    
    public void CreateCard(CardData data)
    {
        if (cardsActive.Count >= maxActivesCards)
        {
            cardsActive[0].GetComponent<CardBehavior>().ForceRemoveCard();
        }
        
        GameObject card = Instantiate(cardPrefab, cardList.transform);
        UIGlitch glitch = card.GetComponent<UIGlitch>();
        glitch.PlayGlitch();
        MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
        card.GetComponent<CardBehavior>().InitializeCard(data);
        
        cardsActive.Add(card);
    }
    
    // Chamado exclusivamente pelo CardBehavior.cs.
    public void RemoveCard(GameObject card)
    {
        cardsActive.Remove(card);
    }

    public void SetGameOver(bool enabled)
    {
        gameOverPanel.SetActive(enabled);
        if (enabled)
        {
            canvas.sortingOrder = 2;
            UIGlitch glitch = gameOverPanel.GetComponent<UIGlitch>();
            glitch.PlayGlitch();
        }
        else
        {
            canvas.sortingOrder = 0;
        }
    }
    
    public void SetVictory(bool enabled)
    {
        if (enabled)
        {
            canvas.sortingOrder = 2;
        }
        else
        {
            canvas.sortingOrder = 0;
        }
        victoryPanel.SetActive(enabled);
    }

    public void Retry()
    {
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
        SceneManager.LoadSceneAsync(scene.name);
    }

    // -------------- Private Methods --------------
}
