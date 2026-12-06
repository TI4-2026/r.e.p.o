using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using UnityEngine.Rendering;

public class TimeTravel : MonoBehaviour
{
    // ------------- Singleton -------------

    public static TimeTravel Instance { get; private set; }
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            isFuture = true;
        }
        else Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            OnTimeChange.RemoveAllListeners();
        }
    }

    // ---------------------------------------
    
    public static bool isFuture = true;
    public static UnityEvent OnTimeChange = new UnityEvent();
    
    [Header("References")]
    
    [Tooltip("Script que contem informacoes do futuro")]
    [SerializeField] TimeTravel_ManagerInfo futureSO;
    
    [Tooltip("Script que contem informacoes do passado")]
    [SerializeField] TimeTravel_ManagerInfo pastSO;
    
    [Tooltip("Dialogo da primeira vez que o player morrer por colisao ao mudar de tempo")]
    [SerializeField] private DialogData deathDialogInitial;
    
    [Tooltip("Dialogos aleatorios que aparecerao quando o player morrer por colisao ao mudar de tempo")]
    [SerializeField] private DialogData[] deathDialogs;
    
    [Header("Others")]
    
    [SerializeField, Min(0.1f)] private float transitionFadeDuration = 0.6f;
    [SerializeField] private Animator PlayerAnim;
    
    private float cooldown;
    private const float CooldownDuration = 2f;
    private bool isChangingTime; // Sera verdadeiro enquanto o player estiver na animacao de mudar o tempo
    public bool IsChangingTime => isChangingTime;
    private int playersCollisionDeath; // Quant. vezes o player morreu por colisao dentro de objeto
    
    private bool onBlockedArea; // Sera verdadeiro enquanto o player estiver em uma area que nao se pode mudar o tempo
    private List<GameObject> blockedArea; // Todos os objetos que estao bloqueando o time travel
    private DialogData blockedAreaDialog;
    
    private PlayerCollisionSelf _playerCollisionSelf;
    private PlayerDash _playerDash;
    private GameManager gameManager;

    public Volume globalVolume; // Volume global para mudar o profile 
    
    // ----------------- Default Methods -----------------
    
    void Start()
    {
        cooldown = 2f;
        blockedArea = new List<GameObject>();
        blockedAreaDialog = null;
    
        _playerCollisionSelf = GameManager.Instance.player.GetComponent<PlayerCollisionSelf>();
        _playerDash = GameManager.Instance.player.GetComponent<PlayerDash>();
        gameManager = GameManager.Instance;
        
        UpdateCooldownDisplay();
        ApplyTimeChange();
    }

    void Update()
    {
        cooldown += Time.deltaTime;
        UpdateCooldownDisplay();
    }
    
    // ----------------- Public Methods -----------------

    public void BlockTimeTravel(GameObject area, DialogData dialog)
    {
        blockedArea.Add(area);
        onBlockedArea = true;
        blockedAreaDialog = dialog;
        
        GameManager.Instance.Hud.DisableTimeTravelSlider();
    }

    public void UnblockTimeTravel(GameObject area)
    {
        blockedArea.RemoveAll(go => go == area);

        if (blockedArea.Count == 0)
        {
            blockedAreaDialog = null;
            onBlockedArea = false;
            
            GameManager.Instance.Hud.EnableTimeTravelSlider();
        }
    }

    public void OnChangeTime()
    {
        if (Time.timeScale == 0f) return;

        if (onBlockedArea)
        {
            DialogManager.Instance.IniciarDialogo(blockedAreaDialog);
            return;
        }
        
        if (gameManager.IsRespawning) return;
        if (gameManager.Hud.IsFading) return;
        if (isChangingTime) return;

        if (cooldown >= CooldownDuration && !isChangingTime)
        {
            ChangeTime();
            cooldown = 0f;
        }
    }
    
    // ----------------- Private Methods -----------------
    
    private void ChangeTime()
    {
        isChangingTime = true;
        isFuture = !isFuture;

        Time.timeScale = 0;
        GameManager.Instance.Hud.TimeChangeEffect();
        GameManager.Instance.Hud.BlackFade(
        ApplyTimeChange, 
        FinishTimeChange,
        transitionFadeDuration);
    }

    private void ApplyTimeChange()
    {
        OnTimeChange.Invoke();
        if (isFuture)
        {
            ApplyTimeChangeAux(futureSO, true, true);
            ApplyTimeChangeAux(pastSO, false, false);
        }
        else
        {
            ApplyTimeChangeAux(pastSO, true, true);
            ApplyTimeChangeAux(futureSO, false, false);
        }

        _playerDash.HandleTimeChanged();
    }
    
    private void ApplyTimeChangeAux(TimeTravel_ManagerInfo timeManagerInfo, bool toEnable, bool checkCollisions)
    {
        timeManagerInfo.mapCollection.SetActive(toEnable);
        timeManagerInfo.playerModel.SetActive(toEnable);

        if (toEnable)
        {
            RenderSettings.skybox = timeManagerInfo.skybox;
            try
            {
                globalVolume.sharedProfile = timeManagerInfo.volumeProfile;
            }catch {}
        }

        if (checkCollisions)
        {
            if (_playerCollisionSelf.CheckPlayerInsideObject(restartPlayer: true, showBlackFade: false))
            {
                playersCollisionDeath++;
                Debug.Log(playersCollisionDeath + "PlayerCollisionDeath");
                switch (playersCollisionDeath)
                {
                    case 1:
                        DialogManager.Instance.IniciarDialogo(deathDialogInitial);
                        break;
                    default:
                        int dialogSelected = UnityEngine.Random.Range(0, deathDialogs.Length);
                        DialogManager.Instance.IniciarDialogo(deathDialogs[dialogSelected]);
                        break;
                }
            }
        }

        
    }

    private void FinishTimeChange()
    {
        isChangingTime = false;
        Time.timeScale = 1f;
    }

    private void UpdateCooldownDisplay()
    {
        GameManager gameManager = GameManager.Instance;
        gameManager.Hud.SetTimeTravelCooldown(cooldown, CooldownDuration);
    }
}
