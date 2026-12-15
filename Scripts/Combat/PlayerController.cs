using UnityEngine;

namespace CircleRoyale
{
    public class PlayerController : MonoBehaviour
    {
        private CharacterEntity _entity;
        private Camera _cam;

        public string CurrentInteractPrompt { get; private set; }
        public bool IsInventoryOpen { get; set; }

        private LootChest _nearestChest;
        private PickupItem _nearestPickup;
        private HouseDoor _nearestDoor;
        private WeaponUpgradeStation _nearestUpgradeStation;
        private CharacterEntity _nearestDownedTeammate;
        private float _interactRadius = 2.25f;
        private float _shakeIntensity;
        private float _scanTimer;
        private readonly Collider2D[] _interactBuffer = new Collider2D[24];
        private ContactFilter2D _interactFilter;
        private ContactFilter2D _aimLosFilter;
        private readonly RaycastHit2D[] _aimLosHits = new RaycastHit2D[16];
        private Vector2 _controllerAimDir = Vector2.right;
        private float _lastStickAimTime = -10f;
        private bool _controllerAimInitialized;
        private bool _lastPromptIsController;

        public void AddCameraShake(float amount)
        {
            _shakeIntensity = Mathf.Min(0.55f, _shakeIntensity + amount);
        }

        private void Awake()
        {
            _entity = GetComponent<CharacterEntity>();
            _cam = Camera.main;
            _interactFilter = new ContactFilter2D();
            _interactFilter.NoFilter();
            _interactFilter.useTriggers = true;
            _aimLosFilter = new ContactFilter2D();
            _aimLosFilter.NoFilter();
            _aimLosFilter.useTriggers = false;
        }

        private void Update()
        {
            InputAdapter.PollActiveDevice();
            if (_entity == null || !_entity.IsAlive) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (InputAdapter.GetInventoryToggleDown())
            {
                IsInventoryOpen = !IsInventoryOpen;
            }
            if (IsInventoryOpen && (InputAdapter.GetCancelDown() || (InputAdapter.IsUsingController && InputAdapter.GetControllerBackDown())))
            {
                IsInventoryOpen = false;
            }

            UpdateAimAndInput();
        }

        private void LateUpdate()
        {
            if (_entity == null || !_entity.IsAlive) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            UpdateCameraFollow();
        }

        private void UpdateAimAndInput()
        {
            bool pauseOpen = GameManager.Instance != null && GameManager.Instance.UI != null && GameManager.Instance.UI.IsPauseOpen;
            if (pauseOpen)
            {
                _entity.Move(Vector2.zero, false);
                _entity.HandleTrigger(false, false);
                return;
            }

            ScanInteractables();

            bool augmentOpen = GameManager.Instance != null && GameManager.Instance.UI != null && GameManager.Instance.UI.IsAugmentPickerOpen;
            bool orbitalMapOpen = GameManager.Instance != null && GameManager.Instance.UI != null && GameManager.Instance.UI.IsOrbitalMapOpen;
            bool freezeMoveForUi = orbitalMapOpen || (IsInventoryOpen && InputAdapter.IsUsingController);

            // Movement always works (like Fortnite/2D BRs), except when controller navigates Orbital Map or Inventory
            Vector2 move = freezeMoveForUi ? Vector2.zero : InputAdapter.GetMoveVector();
            bool sprint = !freezeMoveForUi && InputAdapter.GetSprintHeld();
            _entity.Move(move, sprint);

            if (!IsInventoryOpen && !augmentOpen && !orbitalMapOpen)
            {
                UpdateAim(move);
                _entity.HandleTrigger(InputAdapter.GetFireHeld(), InputAdapter.GetFireDown());

                if (InputAdapter.GetReloadDown())
                    _entity.TryStartReload();

                if (InputAdapter.GetInteractDown())
                    TryInteract();

                if (InputAdapter.GetDropDown())
                    _entity.Inventory.DropSlot(_entity.Inventory.activeSlotIndex, transform.position);

                if (InputAdapter.GetDashDown())
                    _entity.TriggerDash(move);

                if (InputAdapter.GetPingDown())
                {
                    if (_cam == null) _cam = Camera.main;
                    if (_cam != null && GameManager.Instance != null)
                    {
                        Vector2 aimScreen = InputAdapter.GetAimScreenPosition(transform.position, _entity.AimDirection, _cam);
                        Vector3 world = _cam.ScreenToWorldPoint(new Vector3(aimScreen.x, aimScreen.y, -_cam.transform.position.z));
                        GameManager.Instance.PlaceSquadPing(world, _entity);
                    }
                }

                if (GameManager.Instance != null && GameManager.Instance.IsTdmMode && _entity.HasReadyKillstreak && InputAdapter.GetKillstreakDown())
                {
                    Vector2 targetPos = GetAimWorldTargetForKillstreak();
                    _entity.TryUseNextKillstreak(targetPos);
                }
            }

            if (orbitalMapOpen)
                return;

            // Augment choice (1-5 or Controller) takes priority over hotbar switching while picker is open
            if (augmentOpen)
            {
                int hotbarKey = InputAdapter.GetHotbarKeyDown();
                if (hotbarKey >= 0 && hotbarKey <= 4)
                {
                    _entity.ChooseAugmentOption(hotbarKey);
                }
                else if (InputAdapter.IsUsingController)
                {
                    int augPick = InputAdapter.GetAugmentControllerPick();
                    if (augPick >= 0 && augPick <= 4)
                        _entity.ChooseAugmentOption(augPick);
                }
                return;
            }

            int slotKey = InputAdapter.GetHotbarKeyDown();
            if (slotKey >= 0)
            {
                _entity.Inventory.SelectSlot(slotKey);
            }

            float scroll = InputAdapter.GetScrollDelta();
            int cycleDir = InputAdapter.GetHotbarCycleDir();
            if (Mathf.Abs(scroll) > 0.05f)
                cycleDir = scroll > 0 ? -1 : 1;

            if (cycleDir != 0)
            {
                int next = (_entity.Inventory.activeSlotIndex + cycleDir + InventorySystem.SlotCount) % InventorySystem.SlotCount;
                _entity.Inventory.SelectSlot(next);
            }
        }

        public Vector2 GetAimWorldTargetForKillstreak()
        {
            if (_cam == null) _cam = Camera.main;
            Vector2 myPos = transform.position;
            if (!InputAdapter.IsUsingController && _cam != null)
            {
                Vector2 mouseScreen = InputAdapter.GetMouseScreenPosition();
                Vector3 world = _cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_cam.transform.position.z));
                Vector2 delta = (Vector2)world - myPos;
                float dist = delta.magnitude;
                if (dist > 0.25f)
                    return myPos + delta.normalized * Mathf.Clamp(dist, 4f, 18f);
            }
            Vector2 dir = _entity != null && _entity.AimDirection.sqrMagnitude > 0.01f
                ? _entity.AimDirection.normalized
                : Vector2.right;
            return myPos + dir * 11f;
        }

        public Vector2 GetAimWorldTarget(float maxRange)
        {
            if (_cam == null) _cam = Camera.main;
            Vector2 myPos = transform.position;
            if (!InputAdapter.IsUsingController && _cam != null)
            {
                Vector2 mouseScreen = InputAdapter.GetMouseScreenPosition();
                Vector3 world = _cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_cam.transform.position.z));
                Vector2 delta = (Vector2)world - myPos;
                float dist = delta.magnitude;
                if (dist > 0.25f)
                    return myPos + delta.normalized * Mathf.Clamp(dist, 2.0f, maxRange);
            }
            Vector2 dir = _entity != null && _entity.AimDirection.sqrMagnitude > 0.01f
                ? _entity.AimDirection.normalized
                : Vector2.right;
            float ctrlDist = _entity != null ? Mathf.Clamp(_entity.DesiredAimDistance, 4.5f, maxRange) : Mathf.Min(12f, maxRange);
            return myPos + dir * ctrlDist;
        }

        private void UpdateAim(Vector2 moveInput)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            if (!InputAdapter.IsUsingController)
            {
                Vector2 mouseScreen = InputAdapter.GetMouseScreenPosition();
                Vector3 world = _cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_cam.transform.position.z));
                Vector2 dir = (Vector2)world - (Vector2)transform.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    _entity.AimDirection = dir.normalized;
                    _controllerAimDir = _entity.AimDirection;
                    _controllerAimInitialized = true;
                }
                return;
            }

            // Controller Twin-Stick Aim + Fortnite-style Aim Assist (slowdown bubble + gentle magnetism)
            if (!_controllerAimInitialized)
            {
                _controllerAimDir = _entity.AimDirection.sqrMagnitude > 0.01f ? _entity.AimDirection.normalized : Vector2.right;
                _controllerAimInitialized = true;
            }

            Vector2 rightStick = InputAdapter.GetRightStickAimVector();
            bool stickActive = rightStick.sqrMagnitude > 0.0004f;
            bool precisionHeld = InputAdapter.GetPrecisionAimHeld();
            bool fireHeld = InputAdapter.GetFireHeld();
            float ctrlSens = InputAdapter.ControllerSensitivity;

            if (stickActive)
                _lastStickAimTime = Time.time;

            var slot = _entity.Inventory.ActiveSlot;
            WeaponDefinition wDef = !slot.IsEmpty && slot.itemType == SlotItemType.Weapon
                ? WeaponDatabase.Instance.GetWeapon(slot.itemId)
                : null;
            bool allowAssist = wDef == null || (wDef.category != WeaponCategory.Placeable && wDef.category != WeaponCategory.HandShield);
            if (!slot.IsEmpty && slot.itemType == SlotItemType.Heal) allowAssist = false;

            float angleToTargetDeg = 999f;
            Vector2 dirToTarget = _controllerAimDir;
            CharacterEntity assistTarget = null;
            if (allowAssist)
            {
                Vector2 searchDir = stickActive ? rightStick.normalized : _controllerAimDir;
                assistTarget = FindControllerAimAssistTarget(searchDir, wDef, maxConeDeg: 26f, out angleToTargetDeg, out dirToTarget);
                if (assistTarget == null && stickActive)
                {
                    assistTarget = FindControllerAimAssistTarget(_controllerAimDir, wDef, maxConeDeg: 26f, out angleToTargetDeg, out dirToTarget);
                }
            }
            if (assistTarget == null)
            {
                angleToTargetDeg = 999f;
                dirToTarget = _controllerAimDir;
            }

            // 1) Right-Stick Aim Assist + Sensitivity Slowdown Bubble
            if (stickActive)
            {
                Vector2 stickDir = rightStick.normalized;
                float stickMag = Mathf.Clamp01(rightStick.magnitude);
                Vector2 effectiveStickDir = stickDir;

                if (assistTarget != null)
                {
                    float stickErrDeg = Vector2.Angle(stickDir, dirToTarget);
                    if (stickErrDeg <= 26f)
                    {
                        float coneFactor = 1f - Mathf.Pow(Mathf.Clamp01(stickErrDeg / 26f), 1.35f);
                        float targetDist = Vector2.Distance(transform.position, assistTarget.transform.position);
                        float distFactor = Mathf.Lerp(1.18f, 0.88f, Mathf.Clamp01(targetDist / 22f));
                        float basePull = precisionHeld ? 0.62f : (fireHeld ? 0.54f : 0.44f);
                        float pullRatio = Mathf.Clamp(basePull * coneFactor * distFactor, 0f, 0.74f);
                        effectiveStickDir = RotateDirectionTowards(stickDir, dirToTarget, stickErrDeg * pullRatio);
                    }
                }

                float curAimErr = assistTarget != null ? Vector2.Angle(_controllerAimDir, dirToTarget) : 999f;
                float baseTurnDegPerSec = (precisionHeld ? 520f : 860f) * ctrlSens * Mathf.Lerp(0.45f, 1.0f, stickMag);

                if (assistTarget != null && curAimErr < 16f)
                {
                    float bubbleT = Mathf.Clamp01(curAimErr / 16f);
                    float minFriction = precisionHeld ? 0.36f : 0.48f;
                    baseTurnDegPerSec *= Mathf.Lerp(minFriction, 1.0f, bubbleT);
                }

                _controllerAimDir = RotateDirectionTowards(_controllerAimDir, effectiveStickDir, baseTurnDegPerSec * Time.deltaTime);
            }
            else if (!precisionHeld && !fireHeld && Time.time - _lastStickAimTime > 0.65f && moveInput.sqrMagnitude > 0.16f)
            {
                // Natural movement follow only when thumbstick has been idle and player is moving
                _controllerAimDir = RotateDirectionTowards(_controllerAimDir, moveInput.normalized, 360f * Mathf.Lerp(0.75f, 1.25f, (ctrlSens - 0.3f) / 2.2f) * Time.deltaTime);
            }

            // 2) Rotational Sticky Tracking when LT/Fire engaged (or trailing an enemy)
            if (assistTarget != null && (precisionHeld || fireHeld))
            {
                float curAngle = Vector2.Angle(_controllerAimDir, dirToTarget);
                if (curAngle > 0.6f && curAngle <= 26f)
                {
                    float centerFade = Mathf.Clamp01((curAngle - 0.6f) / 2.0f);
                    float edgeFade = 1f - Mathf.Pow(Mathf.Clamp01(curAngle / 26f), 1.45f);
                    float engageBoost = precisionHeld ? 1.50f : 1.25f;
                    float maxMagnetDegPerSec = (stickActive ? 28f : 44f) * engageBoost * centerFade * edgeFade;
                    _controllerAimDir = RotateDirectionTowards(_controllerAimDir, dirToTarget, maxMagnetDegPerSec * Time.deltaTime);
                }
            }

            if (assistTarget != null)
                _entity.DesiredAimDistance = Vector2.Distance(transform.position, assistTarget.transform.position);
            else
                _entity.DesiredAimDistance = 12f;

            if (_controllerAimDir.sqrMagnitude > 0.001f)
                _entity.AimDirection = _controllerAimDir.normalized;
        }

        private static Vector2 RotateDirectionTowards(Vector2 current, Vector2 target, float maxDegrees)
        {
            if (current.sqrMagnitude < 0.0001f) return target.normalized;
            if (target.sqrMagnitude < 0.0001f) return current.normalized;
            float angle = Vector2.SignedAngle(current, target);
            float step = Mathf.Clamp(angle, -maxDegrees, maxDegrees);
            return (Quaternion.Euler(0f, 0f, step) * current).normalized;
        }

        private CharacterEntity FindControllerAimAssistTarget(
            Vector2 aimDir, WeaponDefinition wDef, float maxConeDeg,
            out float bestAngleDeg, out Vector2 bestDir)
        {
            bestAngleDeg = maxConeDeg;
            bestDir = aimDir;
            if (GameManager.Instance == null) return null;

            float assistRange = wDef != null ? Mathf.Clamp(wDef.range * 1.15f, 11f, 38f) : 16f;
            float maxDistSq = assistRange * assistRange;
            Vector2 myPos = transform.position;
            CharacterEntity best = null;
            float bestScore = float.MaxValue;

            var all = GameManager.Instance.AllCombatants;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == _entity || !c.IsAlive || c.IsDropping || _entity.IsSameTeam(c)) continue;
                Vector2 delta = (Vector2)c.transform.position - myPos;
                float distSq = delta.sqrMagnitude;
                if (distSq > maxDistSq || distSq < 0.04f) continue;

                if (c.IsHiddenInBush(myPos)) continue;

                Vector2 dir = delta / Mathf.Sqrt(distSq);
                float angle = Vector2.Angle(aimDir, dir);
                if (angle > maxConeDeg) continue;

                if (!HasAimLineOfSight(myPos, c.transform.position)) continue;

                float dist = Mathf.Sqrt(distSq);
                float score = angle + dist * 0.22f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = c;
                    bestAngleDeg = angle;
                    bestDir = dir;
                }
            }

            return best;
        }

        private bool HasAimLineOfSight(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.3f) return true;
            int count = Physics2D.Raycast(from, delta / dist, _aimLosFilter, _aimLosHits, dist);
            for (int i = 0; i < count; i++)
            {
                var col = _aimLosHits[i].collider;
                if (col == null || col.gameObject == gameObject) continue;
                if (col.CompareTag("Wall") || col.CompareTag("Obstacle"))
                    return false;
            }
            return true;
        }

        private void UpdateCameraFollow()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 target = new Vector3(transform.position.x, transform.position.y, -15f);
            float smoothFactor = 1f - Mathf.Exp(-16f * Time.deltaTime);
            Vector3 smoothed = Vector3.Lerp(_cam.transform.position, target, smoothFactor);

            if (_shakeIntensity > 0.002f)
            {
                Vector2 offset = Random.insideUnitCircle * _shakeIntensity;
                smoothed.x += offset.x;
                smoothed.y += offset.y;
                _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, Time.deltaTime * 14f);
            }
            else
            {
                _shakeIntensity = 0f;
            }
            _cam.transform.position = smoothed;

            float targetOrtho = 11.5f;
            float targetVision = 18.5f;
            var slot = _entity.Inventory.ActiveSlot;
            if (slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    if (def.category == WeaponCategory.SniperRifle)
                    {
                        targetOrtho = 15.8f;
                        targetVision = 26.0f;
                    }
                    else if (def.category == WeaponCategory.DMR || def.category == WeaponCategory.SingleShotRifle || def.id == "hpistol_sniper")
                    {
                        targetOrtho = 13.5f;
                        targetVision = 22.0f;
                    }
                }
            }

            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, Time.deltaTime * 5f);
            GameManager.Instance?.FogOfWar?.SetTargetVisionRadius(targetVision);
        }

        private void ScanInteractables()
        {
            if (!_entity.IsDowned && _nearestDownedTeammate != null && _nearestDownedTeammate.IsAlive && _nearestDownedTeammate.IsDowned)
            {
                if (Vector2.Distance(transform.position, _nearestDownedTeammate.transform.position) < 2.45f)
                {
                    if (InputAdapter.GetInteractHeld())
                    {
                        float deltaProg = Time.deltaTime / 3.5f;
                        _nearestDownedTeammate.AddReviveProgress(deltaProg, _entity);
#if UNITY_RELAY_ENABLED
                        if (NetworkSessionManager.Instance != null && NetworkSessionManager.Instance.Role == NetSessionRole.Client &&
                            RelayMatchSync.Instance != null)
                        {
                            RelayMatchSync.Instance.SendClientRevive(_nearestDownedTeammate.CombatantIndex, deltaProg);
                        }
#endif
                    }
                }
            }

            if (InputAdapter.IsUsingController != _lastPromptIsController)
            {
                _lastPromptIsController = InputAdapter.IsUsingController;
                _scanTimer = 0f;
            }

            _scanTimer -= Time.deltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = 0.08f;

            _nearestChest = null;
            _nearestPickup = null;
            _nearestDoor = null;
            _nearestUpgradeStation = null;
            _nearestDownedTeammate = null;
            CurrentInteractPrompt = null;

            if (!_entity.IsDowned && GameManager.Instance != null)
            {
                var all = GameManager.Instance.AllCombatants;
                float bestTeammateDist = 2.4f;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    if (c == null || c == _entity || !c.IsAlive || !c.IsDowned || !_entity.IsSameTeam(c)) continue;
                    float d = Vector2.Distance(transform.position, c.transform.position);
                    if (d < bestTeammateDist)
                    {
                        bestTeammateDist = d;
                        _nearestDownedTeammate = c;
                    }
                }
                if (_nearestDownedTeammate != null)
                {
                    CurrentInteractPrompt = FormatInteractPrompt($"[E halten] {_nearestDownedTeammate.PlayerName} wiederbeleben ({Mathf.RoundToInt(_nearestDownedTeammate.ReviveProgress * 100f)}%)");
                    return;
                }
            }

            float bestDist = _interactRadius;
            int hitCount = Physics2D.OverlapCircle(transform.position, _interactRadius, _interactFilter, _interactBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                var c = _interactBuffer[i];
                if (c == null || c.gameObject == gameObject) continue;

                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    float d = Vector2.Distance(transform.position, chest.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        _nearestChest = chest;
                        _nearestPickup = null;
                        _nearestDoor = null;
                        _nearestUpgradeStation = null;
                    }
                    continue;
                }

                var station = c.GetComponent<WeaponUpgradeStation>();
                if (station != null)
                {
                    float d = Vector2.Distance(transform.position, station.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        _nearestUpgradeStation = station;
                        _nearestChest = null;
                        _nearestPickup = null;
                        _nearestDoor = null;
                    }
                    continue;
                }

                var pickup = c.GetComponent<PickupItem>();
                if (pickup != null && pickup.kind != PickupKind.Ammo)
                {
                    float d = Vector2.Distance(transform.position, pickup.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        _nearestPickup = pickup;
                        _nearestChest = null;
                        _nearestDoor = null;
                        _nearestUpgradeStation = null;
                    }
                    continue;
                }

                var door = c.GetComponent<HouseDoor>();
                if (door != null)
                {
                    float d = Vector2.Distance(transform.position, door.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        _nearestDoor = door;
                        _nearestChest = null;
                        _nearestPickup = null;
                        _nearestUpgradeStation = null;
                    }
                }
            }

            if (_nearestChest != null)
                CurrentInteractPrompt = FormatInteractPrompt(_nearestChest.GetPromptLabel());
            else if (_nearestUpgradeStation != null)
                CurrentInteractPrompt = FormatInteractPrompt(_nearestUpgradeStation.GetPromptLabel(_entity));
            else if (_nearestPickup != null)
                CurrentInteractPrompt = FormatInteractPrompt(_nearestPickup.GetPromptLabel());
            else if (_nearestDoor != null)
                CurrentInteractPrompt = FormatInteractPrompt(_nearestDoor.GetPromptLabel());
        }

        private static string FormatInteractPrompt(string raw)
        {
            if (string.IsNullOrEmpty(raw) || !InputAdapter.IsUsingController) return raw;
            return raw.Replace("[E halten]", "[B halten]").Replace("[E]", "[B]");
        }

        private void TryInteract()
        {
            if (_nearestChest != null && !_nearestChest.IsOpened)
            {
                _nearestChest.Open(_entity);
                _scanTimer = 0f;
                return;
            }
            if (_nearestUpgradeStation != null)
            {
                _nearestUpgradeStation.TryUpgrade(_entity);
                _scanTimer = 0f;
                return;
            }
            if (_nearestPickup != null)
            {
                _nearestPickup.TryPickUp(_entity, allowSwapActive: true);
                _scanTimer = 0f;
                return;
            }
            if (_nearestDoor != null)
            {
                _nearestDoor.Toggle(playSound: true);
                _scanTimer = 0f;
            }
        }
    }
}
