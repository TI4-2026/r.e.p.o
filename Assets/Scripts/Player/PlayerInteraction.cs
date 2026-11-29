using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction: MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CinemachineInputAxisController cameraInputAxisController;
    [SerializeField] private GameObject keyOnAliceHand;
    private PlayerMovement playerMovement;

    private bool isCursorLocked = true;
    private bool isTimeTravelLocked = false;

    private GameObject moveObject;  
    private Action moveObjectEnable;
    private Action moveObjectDisable;
    private bool isMoveObjectMode = false;

    public event Action<bool, bool> OnMoveObjectPromptChanged;
    public bool IsMoveObjectMode => isMoveObjectMode;
    public bool HasMoveObjectCandidate => moveObject != null;

    private void Awake()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.player = gameObject;
        }
    }

    void Start()
    {
        playerMovement = GetComponent<PlayerMovement>();
        LockCursor();

        TimeTravel.OnTimeChange.AddListener(RevokeInteraction);
        keyOnAliceHand.SetActive(false);
    }

    private void OnDestroy()
    {
        TimeTravel.OnTimeChange.RemoveListener(RevokeInteraction);
        UpdateMoveObjectPrompt(false, false);
    }

    // ----------------- Input Actions -----------------

    public void AlternateCursor(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            isCursorLocked = !isCursorLocked;

            if (isCursorLocked)
            {
                UnlockCursor();
                playerMovement.SetMovementEnabled(false);
                SetCameraInputEnabled(false);
            }
            else
            {
                LockCursor();
                playerMovement.SetMovementEnabled(true);
                SetCameraInputEnabled(true);
            }
        }
    }

    public void Interact(InputAction.CallbackContext context)
    {
        if (!context.started) return;

        if (TryMoveObject()) return;
    }

    public void OnChangeTime(InputAction.CallbackContext context)
    {
        if (!context.started) return;
        if (isTimeTravelLocked) return;
        
        TimeTravel.Instance.OnChangeTime();
    }

    // ----------------- Public Methods -----------------

    public void EnableKeyOnAliceHand()
    {
        if (keyOnAliceHand == null) return;
        
        keyOnAliceHand.SetActive(true);
    }

    public void DisableKeyOnAliceHand()
    {
        if (keyOnAliceHand == null) return;
        
        keyOnAliceHand.SetActive(false);
    }

    public void BlockTimeTravelInput()
    {
        isTimeTravelLocked = true;
    }

    public void UnblockTimeTravelInput()
    {
        isTimeTravelLocked = false;
    }
    
    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void PossibilityToMoveObject(GameObject go, Action enable, Action disable)
    {
        moveObject = go;
        moveObjectEnable = enable;
        moveObjectDisable = disable;

        if (!isMoveObjectMode && moveObject != null)
        {
            UpdateMoveObjectPrompt(true, false);
        }
    }

    public void RemovePossibilityToMoveObject(GameObject go)
    {
        if (isMoveObjectMode) return;
        if (moveObject != null && moveObject.Equals(go)) 
        {
            moveObject = null;
            moveObjectEnable = null;
            moveObjectDisable = null;
            UpdateMoveObjectPrompt(false, false);
        }
    }

    public void RevokeInteraction()
    {
        if (!isMoveObjectMode) return;
        TryMoveObject();
    }

    public bool TryMoveObject()
    {
        if (isMoveObjectMode)
        {
            if (moveObject != null)
            {
                isMoveObjectMode = false;
                if (playerMovement != null)
                {
                    playerMovement.SetMoveObjectMode(false, null);
                    playerMovement.SetDefaultSpeed();
                }
                moveObjectDisable?.Invoke();
                moveObject = null;
                moveObjectEnable = null;
                moveObjectDisable = null;
                UpdateMoveObjectPrompt(false, false);
                return true;
            }
        }else
        {
            if (moveObject != null)
            {
                isMoveObjectMode = true;
                if (playerMovement != null)
                {
                    playerMovement.SetMoveObjectMode(true, moveObject);
                    playerMovement.SetSpeed(playerMovement.GetSpeed()/2);
                }
                moveObjectEnable?.Invoke();
                UpdateMoveObjectPrompt(true, true);
                return true;
            }
        }  
        return false;

        // Retorna true se alguma interacao foi comecada ou terminada. False caso contrario.
        // Motivo: Na funcao interact(), ela vai usar esse return para saber se houve alguma acao.
    }
    
    // ----------------- Private Methods -----------------

    private void UpdateMoveObjectPrompt(bool visible, bool isCarrying)
    {
        OnMoveObjectPromptChanged?.Invoke(visible, isCarrying);

        Hud hud = GameManager.Instance != null ? GameManager.Instance.Hud : null;
        if (hud == null) return;

        if (visible)
        {
            hud.ShowMoveObjectPrompt(isCarrying);
        }
        else
        {
            hud.HideMoveObjectPrompt();
        }
    }

    private void SetCameraInputEnabled(bool enabled)
    {
        cameraInputAxisController.enabled = enabled;
    }
}
