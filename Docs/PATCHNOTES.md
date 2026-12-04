# 2.1.10 - Marked Shield Persistence & Upgrade Fixes
* **Item-Bound Shield Persistence & Legacy Save Migration (`Features/AutoShield.cs`)**:
  * Migrated marked shield tracking from fragile `(x, y)` grid slot coordinates in `Player.m_customData["vapok.mods.shieldmebruh"]` to per-item `ItemDrop.ItemData.m_customData["vapok.mods.shieldmebruh.selected"]`, resolving GitHub issue [#16](https://github.com/Vapok/ShieldMeBruh/issues/16).
  * Added `EnsureLegacyDataMigrated` to automatically migrate existing character save entries to `ItemData.m_customData` on load and clean up the legacy key.
  * Added `FindMarkedShield` enforcing a strict single-marked-shield invariant across `Player.m_localPlayer.GetInventory()`, and `UpdateGridElements` to synchronize shield badge state dynamically without instantiating `Image` components on unmarked slots.
* **Player-Inventory Reference Isolation (`Patches/MoveProtection.cs`)**:
  * Replaced string `"Inventory"` name comparisons and `(x, y)` coordinate collisions in `MoveItemPatch` and `MoveItemToThisPatch` with reference equality checks against `Player.m_localPlayer.GetInventory()`, preventing container-to-container moves from resetting the player's marked shield.
  * Added re-entrant `_internalPlayerMoveDepth` guards (`Prefix` + `Finalizer`) on intra-player `Inventory.MoveItemToThis` and `InventoryGrid.DropItem` swaps so `Inventory.AddItem` cloning and `RemoveItem` cleanup preserve `ItemData.m_customData`.
  * Added `UnmarkItemOnRemoval` hooks across outbound `MoveItemToThis`, `Inventory.RemoveItem`, `Inventory.RemoveOneItem`, `ItemStand.UpdateAttach`, and `ArmorStand.UpdateAttach` so shields explicitly removed from player inventory outside of death clear their mark cleanly.
* **Station Upgrade, Tombstone & UI Hot-Path Hardening (`Patches/InventoryGui_Patches.cs`, `Patches/DeathEvent.cs`, `Patches/InventoryGrid_Patches.cs`, `Patches/Humanoid_Patches.cs`, `Patches/Player_Patches.cs`)**:
  * Added `DoCraftingPatch` (`Prefix`, `Postfix`, `Finalizer`) on `InventoryGui.DoCrafting` to carry marked-shield and weapon-exclusion `m_customData` across item upgrades when `DoCrafting` replaces the source `ItemData`.
  * Wrapped `Player.OnDeath` with `Prefix` and `Finalizer` in `DeathEvent.cs` so tombstone transfers retain `m_customData` across shifted recovery slots without leaking `DeathInProgress`.
  * Replaced per-frame `__instance.name` C++ string allocations in `InventoryGridUpdateGuiPatch` with direct `InventoryGui.instance.m_playerGrid` reference comparison and bound element tracking.

# 2.1.9 - Store Packaging & Dependency Alignment
* **Dual-Flavor Store Build Pipeline**:
  * Updated internalized dependency `Vapok.Valheim.Common` to `3.1032.2`.
  * Added MSBuild `StoreTarget=Hexium` configuration so Thunderstore `Release` builds link the clean public NuGet package while Hexium, Nexus Mods, and GitHub Releases link the guarded `Hexium` build.

# 2.1.8 - Valheim 1.0.32 Update & Dependency Alignment
* **Dependency & Engine Alignment**:
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1032.1.
  * Updated `JotunnLib` to 2.30.3 and aligned game assembly references to Valheim 1.0.32.

# 2.1.7 - Valheim 1.0.30 Update & Dependency Alignment
* **Dependency & Engine Alignment**:
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1030.1.
  * Aligned game assembly references to Valheim 1.0.30.

# 2.1.6 - Valheim 1.0.21 Update & Auto-Shield Fixes
* **AutoShield & Equip Patch Hardening (`SHIELDMEBRUH-A`, `SHIELDMEBRUH-C`, `SHIELDMEBRUH-D`, `SHIELDMEBRUH-E`)**:
  * Added null guards on `EnableAutoShield`, `EnableAutoUnequip`, `GetShield` UI images, and `ItemData.m_shared` across `AutoShield` and `Humanoid_Patches`.
* **Dependency & Engine Alignment**:
  * Inherited `VapokModBase` to declare `[BepInIncompatibility("IAmOnTheInternetAndItIsScary.NoPopUpsInMyValheim")]`.
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1021.2.
  * Aligned game assembly references to Valheim 1.0.21 and BepInEx 5.4.2360.

# 2.1.5 - Dependency Updates & Valheim 1.0.20 Alignment
* **Dependency & Engine Alignment**:
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1020.1.
  * Aligned game assembly references to Valheim 1.0.20.

# 2.1.4 - Startup Screen Stability & Dependency Updates
* **Startup Screen Stability**:
  * In `Vapok.Valheim.Common` 3.1017.1, resolved `NullReferenceException` in `ModSplashManager` during startup notice display and component destruction ([SHIELDMEBRUH-9](https://vapok-gaming.sentry.io/issues/SHIELDMEBRUH-9)).
* **Dependency & Engine Alignment**:
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1017.1.
  * Aligned game assembly references to Valheim 1.0.17.

# 2.1.3 - Compatibility Stability
* **Compatibility Stability**: Updated dependencies for third party mod compatibilities.

# 2.1.2 - Inventory Protection & Stability Fix
* **Move Protection Bounds Checking**:
  * In `MoveProtection.cs` (`MoveItemToThisPatch.Prefix`), added explicit destination grid boundary checks (`fromPos.x >= __instance.m_width || fromPos.y >= __instance.m_height`) and verified `fromInventory != __instance` before evaluating `AutoShield.ProtectedPositions.Contains(fromPos)`, preventing `IndexOutOfRangeException` when moving items across containers of varying grid dimensions (resolves Sentry issue [SHIELDMEBRUH-8](https://vapok-gaming.sentry.io/issues/SHIELDMEBRUH-8)).

# 2.1.1 - Performance, Server Hardening & Sentry Fixes
* **Performance Optimizations & Allocation Reduction**:
  * Implemented `Features/ShieldMeElementData.cs`, attaching a lightweight MonoBehaviour to each `InventoryGrid.Element.m_go` to cache `Image` references for both `ShieldImage` and `ExcludedImage`.
  * In `AutoShield.GetShield` and `WeaponExclusion.GetExcludedImage`, replaced iterative `transform.GetChild()` and `GetComponent<Image>()` traversals with O(1) cached lookups, eliminating hundreds of native Unity hierarchy calls per frame in `InventoryGrid.UpdateGui`.
  * Replaced per-call `new DeserializerBuilder().Build()` and `new SerializerBuilder().Build()` allocations in `AutoShield.SaveShieldConfig` and `LoadShieldConfig` with static, thread-safe instances (`_yamlDeserializer`, `_yamlSerializer`).
  * Removed empty `Update()` lifecycle hook from `ShieldMeBruh.cs` to eliminate unnecessary Unity engine overhead.
* **Dedicated Server Hardening & Headless Isolation**:
  * Replaced forbidden `SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null` check with canonical `GUIManager.IsHeadless()`.
  * In `ShieldMeBruh.Awake` and `Start`, guarded client UI/equipment Harmony patches and embedded asset loading behind `!GUIManager.IsHeadless()`.
  * In `Player_Patches.cs` (`SetLocalPlayerPatch`), bypassed `AutoShield.ResetEvent.PerformReset` on headless servers and verified `__instance == Player.m_localPlayer`, resolving dedicated server crash [SHIELDMEBRUH-2](https://vapok-gaming.sentry.io/issues/SHIELDMEBRUH-2).
* **Multiplayer Isolation**:
  * In `Humanoid_Patches.cs` (`HumanoidEquipItemPatch` and `HumanoidUnequipItemPatch`), added `player != Player.m_localPlayer` guards to prevent remote players' equipment events from triggering local shield logic.
  * In `DeathEvent.cs` (`OnDeathEventPatch` and `TombstoneTakeAllEventPatch`), isolated death event handling and tombstone recovery strictly to `Player.m_localPlayer`.
* **Sentry Defensiveness & Move Protection**:
  * In `MoveProtection.cs`, added null guards for `__instance`, `fromInventory`, `item`, and `__instance.m_name` prior to accessing `AutoShield`, resolving [SHIELDMEBRUH-3](https://vapok-gaming.sentry.io/issues/SHIELDMEBRUH-3).
  * In `InventoryGui_Patches.cs`, hardened `DoCraftingPatch` and `HidePatch` with null safety guards.
* **Code Modernization & Type Safety**:
  * Removed all lazy `var` keywords across the codebase in favor of explicit C# types (`InventoryGrid`, `InventoryGrid.Element`, `ItemDrop.ItemData`, `RectTransform`, `Image`, etc.).
  * Synchronized `JotunnLib` to `2.30.2` and internalized `Vapok.Valheim.Common` `3.19.1015`.

# 2.1.0 - 1-Handed Weapon Exclusion & Red X Badges
* **Weapon Exclusion Feature Architecture**:
  * Added `Features/WeaponExclusion.cs` to manage one-handed weapon exclusion logic, asset loading, and dynamic slot synchronizations.
  * Tagged excluded items with custom data key `vapok.mods.shieldmebruh.excluded` via Valheim's native `ItemDrop.ItemData.m_customData` for persistent per-item exclusion.
  * Embedded high-resolution `Resources/excluded.png` (1024x1024 RGBA) positioned in the lower-right quadrant matching `shield.png`.
* **Middle-Click Routing**:
  * In `AutoShield.OnMiddleClick`, added detection for `ItemDrop.ItemData.ItemType.OneHandedWeapon`, delegating to `WeaponExclusion.ToggleExclusion` while preserving single-shield selection behavior on shields.
* **Harmony Intercept Updates**:
  * In `Humanoid_Patches.cs`, updated `HumanoidEquipItemPatch` and `HumanoidUnequipItemPatch` to check `WeaponExclusion.IsExcluded(item)` and bypass automatic shield deployment/retraction.
  * In `InventoryGrid_Patches.cs`, updated `InventoryGridUpdateGuiPatch.Postfix` to execute `WeaponExclusion.UpdateGridElements` on `PlayerGrid`, ensuring the red X badge automatically tracks across inventory moves, swaps, and container operations.
* **Configuration**:
  * Added `Enable Weapon Exclusion` boolean setting to `Local Config` with `ConfigurationManagerAttributes`.

# 2.0.8 - Dedicated Server AutoShield Reset Fix & Valheim 1.0.15 Alignment
* **AutoShield Null Safety Guards**:
  * In `AutoShield.cs`, updated `AutoShield.ResetEvent.PerformReset` to verify `player != null` and invoke `OnResetEvent?.Invoke(...)` safely, preventing unhandled `NullReferenceException` crashes on dedicated servers when no client UI handlers are registered.
* **Valheim 1.0.15 Game Reference Alignment**:
  * Updated game assembly bindings to target Valheim `1.0.15`.
  * Internalized `Vapok.Valheim.Common` v3.13.1015.

# 2.0.7 - Splash Window Updates & Valheim 1.0.14 Alignment
* **Splash Window Updates**:
  * Updated telemetry default to unchecked on first launch (Opt-In).
  * Added Send Error Logs toggle (Opt-Out) to capture anonymous crash diagnostics and error reports.
  * Added in-game scrollable Privacy Policy overlay with responsive mouse wheel support.
  * Added interactive tooltip data disclaimers on checkbox hover.
* **Valheim 1.0.14 Alignment**:
  * Aligned publicized game assembly and UnityEngine references to Valheim 1.0.14.
  * Updated internalized  dependency to 3.12.1014.

# 2.0.6 - Jewelcrafting Font Compatibility
* **Compatibility Fix**: Fixed issue where Jewelcrafting packages its own font which was overriding part of a vanilla font, causing the Splash screen to appear blank.
* **Vapok.Common Dependency Bump**: Updated internalized dependency to `Vapok.Valheim.Common` 3.11.1012.

# 2.0.5 - Updated README with Telemetry Information
* **Documentation Update**: Updated the README.md with Anonymous Telemetry and Privacy section per request of mod stores.
* **Vapok.Common Dependency Bump**: Updated internalized dependency to `Vapok.Valheim.Common` 3.9.1012.

# 2.0.4 - Unified Splash Screen & Telemetry Controls
* **Unified Startup Splash Screen & Telemetry**:
  * Updated `Vapok.Valheim.Common` dependency reference to `v3.5.1012`.
  * Registered mod metadata with centralized `ModSplashManager`.
  * Added `ShowSplashOnStartup` and `Enable Anonymous Telemetry` configuration bindings to `ConfigRegistry`.

# 2.0.2 - Dependency & Compatibility Maintenance
* **Runtime & Dependency Updates**:
  * Synchronized package manifest and project references with Jotunn `2.30.0` and BepInEx `5.4.2350`.
  * Verified build pipeline and ILRepack bundling with `Vapok.Valheim.Common` `3.2.1012`.
* **Compatibility & Documentation**:
  * Validated shield auto-equipping triggers and inventory icon badge renderers against current Valheim 1.0 builds.
  * Standardized mod documentation, changelog tiers, and release staging.

# 2.0.1 - Container Quick Move Mark Persistence Fix
* **Quick Move Item Deserialization Guard**:
  * Fixed an issue where using Quick Move (<kbd>Ctrl</kbd> + Left Click) to transfer items into a container inadvertently cleared custom data marks on marked shields.
  * Preserved `CustomDataManager` metadata across inventory batch operations and rapid transfer hooks.

# 2.0.0 - Valheim 1.0+ Update & Shield Marking Mechanics
* **Valheim 1.0 Compatibility**:
  * Updated assembly references for Valheim 1.0 (`1.0.12`), BepInEx 5.4.2350, and Jotunn 2.30.0.
  * Rebuilt on .NET Framework 4.8.
  * Bundled `Vapok.Valheim.Common` 3.2.1012 via ILRepack.
* **Auto-Equip Mechanics Overhaul**:
  * Refactored shield selection mechanics: marking a new shield while holding a one-handed weapon with a shield equipped now instantly auto-swaps and equips the newly marked shield.
  * Added visual badge indicator persistence on inventory item icons for marked shields.
* **Harmony Intercept Patches**:
  * Updated Harmony patches on `Humanoid.EquipItem` and `Humanoid.UnequipItem` to handle one-handed weapon detection and secondary item slot pairing safely.

# 1.1.2 - Dependency Maintenance
* Updated runtime dependencies to latest versions.

# 1.1.1 - Dedicated Server Config Syncing Fix
* Resolved regression preventing server configuration synchronization from enforcing client settings on dedicated servers.
* Added `BepInDependency` flags for graceful handling.

# 1.1.0 - Valheim 0.221.4 & Unity Engine Updates
* Updated for Valheim 0.221.4 and Unity engine runtime adjustments.

# 1.0.0 - Initial Release of Shield Me Bruh!
* Initial release of automatic shield pairing and auto-equipping when wielding one-handed weapons.
* Implemented middle-click shield marking in player inventory.
