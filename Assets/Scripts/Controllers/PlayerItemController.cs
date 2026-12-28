using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PlayerInteractor), typeof(PlayerController))]
public class PlayerItemController : MonoBehaviour
{
    PlayerInteractor _interactor;
    PlayerController _player;
    PlayerAudioManager _audio;
    PlayerHandController _hands;
    GameManager _manager;
    float _nextShot;
    DocumentReaderUI _documentReader;
    int _readerClosedFrame = -1;
    public bool IsDocumentOpen { get; private set; }
    bool OverlayOpen => IsInventoryOpen || IsDocumentOpen;
    CursorLockMode _previousLock;
    bool _previousCursorVisible;
    public ActiveItemSlots Slots { get; private set; }
    public PlayerInventory Inventory => _interactor.Inventory;
    public bool IsInventoryOpen { get; private set; }
    public bool GameplayActive => _player != null && !_player.StartupLocked && (_manager == null || _manager.currentState == GameState.Playing);
    public event Action ViewChanged;
    public string Feedback { get; private set; }
    float _feedbackUntil;

    void Awake()
    {
        _interactor = GetComponent<PlayerInteractor>();
        _player = GetComponent<PlayerController>();
        _hands = GetComponent<PlayerHandController>();
    }
    void Start()
    {
        _manager = FindFirstObjectByType<GameManager>();
        _audio = GetComponent<PlayerAudioManager>();
        Slots = new ActiveItemSlots(Inventory);
        Slots.Changed += Notify;
        Inventory.Changed += Notify;
        ViewChanged?.Invoke();
    }
    void Notify() => ViewChanged?.Invoke();
    public void SetInventoryOpen(bool open)
    {
        if (open && (!GameplayActive || Slots == null || IsDocumentOpen)) return;
        if (open == IsInventoryOpen) return;
        IsInventoryOpen = open;
        SetOverlayInputBlocked(open);
        Notify();
    }

    public bool TryOpenDocument(DocumentDefinition document) => TryOpenDocument(document, null);

    public bool TryOpenDocument(DocumentDefinition document, string textOverride)
    {
        if (document == null || !isActiveAndEnabled || !GameplayActive ||
            OverlayOpen || Time.timeScale <= 0f || _readerClosedFrame == Time.frameCount)
            return false;

        _documentReader ??= new DocumentReaderUI(transform, CloseDocument);
        _documentReader.Show(document, textOverride);
        IsDocumentOpen = true;
        SetOverlayInputBlocked(true);
        return true;
    }

    public void CloseDocument()
    {
        if (!IsDocumentOpen) return;

        _documentReader.Hide();
        IsDocumentOpen = false;
        _readerClosedFrame = Time.frameCount;
        SetOverlayInputBlocked(false);
    }

    void SetOverlayInputBlocked(bool open)
    {
        if (open)
        {
            _hands?.Cancel();
            _audio?.StopItemSounds();
            _previousLock = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            _player.SetInventoryInputBlocked(true);
            _interactor.SetInventoryInputBlocked(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            _player.SetInventoryInputBlocked(false);
            _interactor.SetInventoryInputBlocked(false);
            Cursor.lockState = GameplayActive && Time.timeScale > 0f ? _previousLock : CursorLockMode.None;
            Cursor.visible = !GameplayActive || Time.timeScale <= 0f || _previousCursorVisible;
        }
    }
    void Update()
    {
        if (!GameplayActive || Time.timeScale <= 0f) { _hands?.Cancel(); _audio?.StopItemSounds(); SetInventoryOpen(false); CloseDocument(); return; }
        if (!string.IsNullOrEmpty(Feedback) && Time.unscaledTime >= _feedbackUntil) { Feedback = ""; Notify(); }
        if (Slots == null || IsDocumentOpen || _readerClosedFrame == Time.frameCount) return;
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.iKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame) { SetInventoryOpen(!IsInventoryOpen); return; }
            for (int i = 0; i < ActiveItemSlots.Count; i++)
                if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Slots.Select(i);
        }
        if (IsInventoryOpen || Cursor.lockState != CursorLockMode.Locked) return;
        var mouse = Mouse.current;
        if (mouse != null && mouse.scroll.ReadValue().y != 0f) Slots.Cycle(mouse.scroll.ReadValue().y > 0f ? -1 : 1);
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame) TryReload();
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) TryUseSelected();
    }
    public bool TryReload()
    {
        if (!CanUse(out var entry) || entry.Definition.UseEffect != ItemUseEffect.Gun) return false;
        var item = entry.Definition;
        if (Inventory.LoadedRounds(item) >= item.MagazineCapacity) { ShowFeedback("Already loaded"); return false; }
        if (Inventory.Quantity(item.Ammunition) <= 0) { ShowFeedback("No ammunition"); return false; }
        var profile = item.HandPresentation;
        if (_hands != null && profile != null && profile.Reload != null)
            return _hands.TryItemAction(PlayerHandController.HandAction.Reload, profile.Reload, profile.ReloadEffectTime, () => CommitReload(entry));
        return CommitReload(entry);
    }
    bool CommitReload(InventoryEntry entry)
    {
        if (!CanCommit(entry)) return false;
        int loaded = Inventory.Reload(entry.Definition);
        if (loaded > 0) _audio?.PlayWeaponReload(entry.Definition.ReloadSound);
        ShowFeedback(loaded > 0 ? "Reloaded" : "Cannot reload");
        return loaded > 0;
    }
    bool CanCommit(InventoryEntry entry) => isActiveAndEnabled && GameplayActive && !OverlayOpen && _readerClosedFrame != Time.frameCount && Time.timeScale > 0f &&
        Slots?.Selected is InventoryEntry selected && selected.Equals(entry) && Inventory.Quantity(entry) > 0;
    bool CanUse(out InventoryEntry entry)
    {
        entry = Slots?.Selected ?? default;
        return isActiveAndEnabled && GameplayActive && !OverlayOpen && _readerClosedFrame != Time.frameCount && Time.timeScale > 0f &&
            (_hands == null || !_hands.IsBusy) && Slots?.Selected != null && Inventory.Quantity(entry) > 0 && !entry.IsInstance;
    }
    public bool TryUseSelected()
    {
        if (!CanUse(out var entry)) return false;
        var item = entry.Definition;
        if (item.UseEffect == ItemUseEffect.StaminaPotion)
        {
            if (_player.Stamina >= 100f || !float.IsFinite(item.StaminaRestored) || item.StaminaRestored <= 0f) { ShowFeedback("Stamina is full"); return false; }
            var profile = item.HandPresentation;
            if (_hands != null && profile != null && profile.Use != null)
                return _hands.TryItemAction(PlayerHandController.HandAction.Use, profile.Use, profile.UseEffectTime, () => CommitPotion(entry));
            return CommitPotion(entry);
        }
        if (item.UseEffect != ItemUseEffect.Gun || Time.time < _nextShot) return false;
        var camera = _player.PlayerCamera;
        if (camera == null) return false;
        if (!Inventory.ConsumeLoadedRound(item)) { ShowFeedback("Empty - press R to reload"); return false; }
        _nextShot = Time.time + Mathf.Max(0f, item.ShotCooldown);
        if (_hands != null && item.HandPresentation != null && item.HandPresentation.Use != null)
            _hands.TryItemAction(PlayerHandController.HandAction.Fire, item.HandPresentation.Use, 0f, null);
        PlayUseFeedback(item);
        var ray = new Ray(camera.transform.position, camera.transform.forward);
        var hits = Physics.RaycastAll(ray, Mathf.Max(0f, item.ShotRange), ~0, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            var monster = hit.collider.GetComponentInParent<MonsterController>();
            // Monster hitboxes are triggers so they do not change navigation or player collision.
            if (hit.collider.isTrigger && monster == null) continue;
            if (monster != null) monster.ApplyStun(item.StunSeconds);
            ShowFeedback(monster != null ? "Monster stunned" : "Shot fired");
            return true;
        }
        ShowFeedback("Shot fired");
        return true;
    }
    bool CommitPotion(InventoryEntry entry)
    {
        if (!CanCommit(entry) || !_player.RestoreStamina(entry.Definition.StaminaRestored)) return false;
        Inventory.RemoveItem(entry.Definition);
        PlayUseFeedback(entry.Definition); ShowFeedback("Stamina restored"); return true;
    }
    void PlayUseFeedback(ItemDefinition item)
    {
        _audio?.PlayItemUseSound(item.UseSound);
        if (item.UseAgitation != null) _manager?.ReportAgitation(transform.position, item.UseAgitation);
    }
    void ShowFeedback(string message) { Feedback = message; _feedbackUntil = Time.unscaledTime + 1.8f; Notify(); }
    void OnDisable() { _hands?.Cancel(); _audio?.StopItemSounds(); if (IsInventoryOpen) SetInventoryOpen(false); CloseDocument(); }
    void OnDestroy()
    {
        if (Slots != null) { Slots.Changed -= Notify; Slots.Dispose(); }
        if (_interactor != null && _interactor.Inventory != null) Inventory.Changed -= Notify;
    }
}
