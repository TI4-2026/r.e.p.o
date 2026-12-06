using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction: MonoBehaviour
{
    private struct MoveObjectCandidate
    {
        public GameObject GameObject;
        public Action Enable;
        public Action Disable;
    }

    [Header("References")]
    [SerializeField] private CinemachineInputAxisController cameraInputAxisController;
    [SerializeField] private GameObject keyOnAliceHand;
    private PlayerMovement playerMovement;

    private bool isCursorLocked = true;
    private int timeTravelLockCount = 0;

    private GameObject moveObject;  
    private Action moveObjectEnable;
    private Action moveObjectDisable;
    private readonly List<MoveObjectCandidate> nearbyMoveObjects = new List<MoveObjectCandidate>();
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
        if (timeTravelLockCount > 0) return;
        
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
        timeTravelLockCount++;
    }

    public void UnblockTimeTravelInput()
    {
        timeTravelLockCount = Mathf.Max(0, timeTravelLockCount - 1);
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
        if (go == null) return;

        UpsertMoveObjectCandidate(go, enable, disable);

        // Não sobrescreve a referência da caixa atualmente carregada ao encostar em outra.
        if (isMoveObjectMode) return;

        SetActiveMoveObjectCandidate(go, enable, disable);
        UpdateMoveObjectPrompt(true, false);
    }

    public void RemovePossibilityToMoveObject(GameObject go)
    {
        RemoveMoveObjectCandidate(go);

        if (isMoveObjectMode) return;
        if (moveObject != null && moveObject.Equals(go)) 
        {
            if (TryGetLastValidMoveObjectCandidate(out MoveObjectCandidate fallback))
            {
                SetActiveMoveObjectCandidate(fallback.GameObject, fallback.Enable, fallback.Disable);
                UpdateMoveObjectPrompt(true, false);
            }
            else
            {
                ClearActiveMoveObjectCandidate();
                UpdateMoveObjectPrompt(false, false);
            }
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
            isMoveObjectMode = false;
            if (playerMovement != null)
            {
                playerMovement.SetMoveObjectMode(false, null);
                playerMovement.SetDefaultSpeed();
            }
            if (moveObject != null)
            {
                moveObjectDisable?.Invoke();
            }
            nearbyMoveObjects.Clear();
            ClearActiveMoveObjectCandidate();
            UpdateMoveObjectPrompt(false, false);
            return true;
        }
        else if (moveObject != null)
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
        return false;

        // Retorna true se alguma interacao foi comecada ou terminada. False caso contrario.
        // Motivo: Na funcao interact(), ela vai usar esse return para saber se houve alguma acao.
    }
    
    // ----------------- Private Methods -----------------

    private void SetActiveMoveObjectCandidate(GameObject go, Action enable, Action disable)
    {
        moveObject = go;
        moveObjectEnable = enable;
        moveObjectDisable = disable;
    }

    private void ClearActiveMoveObjectCandidate()
    {
        moveObject = null;
        moveObjectEnable = null;
        moveObjectDisable = null;
    }

    private void UpsertMoveObjectCandidate(GameObject go, Action enable, Action disable)
    {
        for (int i = 0; i < nearbyMoveObjects.Count; i++)
        {
            if (nearbyMoveObjects[i].GameObject == go)
            {
                nearbyMoveObjects[i] = new MoveObjectCandidate
                {
                    GameObject = go,
                    Enable = enable,
                    Disable = disable
                };
                return;
            }
        }

        nearbyMoveObjects.Add(new MoveObjectCandidate
        {
            GameObject = go,
            Enable = enable,
            Disable = disable
        });
    }

    private void RemoveMoveObjectCandidate(GameObject go)
    {
        for (int i = nearbyMoveObjects.Count - 1; i >= 0; i--)
        {
            if (nearbyMoveObjects[i].GameObject == null || nearbyMoveObjects[i].GameObject == go)
            {
                nearbyMoveObjects.RemoveAt(i);
            }
        }
    }

    private bool TryGetLastValidMoveObjectCandidate(out MoveObjectCandidate candidate)
    {
        for (int i = nearbyMoveObjects.Count - 1; i >= 0; i--)
        {
            if (nearbyMoveObjects[i].GameObject != null)
            {
                candidate = nearbyMoveObjects[i];
                return true;
            }

            nearbyMoveObjects.RemoveAt(i);
        }

        candidate = default;
        return false;
    }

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
