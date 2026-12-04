using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using ShieldMeBruh.Configuration;
using ShieldMeBruh.Patches;
using UnityEngine;
using UnityEngine.UI;
using Vapok.Common.Managers.Configuration;
using Vapok.Common.Shared;
using YamlDotNet.Serialization;
using Object = UnityEngine.Object;

namespace ShieldMeBruh.Features;

public class AutoShieldSaveData
{
    public Vector2i SavedElement { get; set; }
    public string ItemName { get; set; }
}

public class AutoShield
{
    public const string CustomDataKey = "vapok.mods.shieldmebruh.selected";
    private const string LegacyPlayerDataKey = "vapok.mods.shieldmebruh";

    private static readonly IDeserializer _yamlDeserializer = new DeserializerBuilder().Build();
    private static readonly ISerializer _yamlSerializer = new SerializerBuilder().Build();

    private InventoryGrid _activeInstance;
    private Sprite _shield;

    public Sprite Shield => _shield;
    public InventoryElement CurrentElement;
    public bool FeatureInitialized = false;
    public ItemDrop.ItemData SelectedShield;

    public ConfigEntry<bool> EnableAutoShield;
    public ConfigEntry<bool> EnableAutoUnequip;

    public AutoShield()
    {
        ConfigRegistry.Waiter.StatusChanged += (_, _) => RegisterConfigurationFile();
    }

    public void LoadAssets()
    {
        string path = "ShieldMeBruh.Resources";
        _shield = LoadSprite($"{path}.shield.png", new Rect(0, 0, 1024, 1024));
    }

    public void SetActiveInstance(InventoryGrid instance)
    {
        _activeInstance = instance;
    }

    public InventoryGrid GetActiveInstance()
    {
        if (_activeInstance != null)
            return _activeInstance;

        if (InventoryGui.instance != null && InventoryGui.instance.m_playerGrid != null)
        {
            _activeInstance = InventoryGui.instance.m_playerGrid;
        }

        return _activeInstance;
    }

    public static bool IsMarkedShield(ItemDrop.ItemData item)
    {
        return item != null &&
               item.m_shared != null &&
               item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield &&
               item.m_customData != null &&
               item.m_customData.ContainsKey(CustomDataKey);
    }

    public static void SetShieldMarked(ItemDrop.ItemData item, bool marked)
    {
        if (item == null)
            return;

        if (marked)
        {
            if (item.m_customData == null)
                item.m_customData = new Dictionary<string, string>();

            item.m_customData[CustomDataKey] = "true";
        }
        else if (item.m_customData != null)
        {
            item.m_customData.Remove(CustomDataKey);
        }
    }

    public void EnsureLegacyDataMigrated(Player player)
    {
        if (player == null || player != Player.m_localPlayer)
            return;

        if (player.m_customData == null || !player.m_customData.TryGetValue(LegacyPlayerDataKey, out string rawYaml))
            return;

        Inventory inventory = player.GetInventory();
        if (inventory == null)
            return;

        bool alreadyHasMarkedShield = false;
        List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
        if (allItems != null)
        {
            for (int i = 0; i < allItems.Count; i++)
            {
                if (IsMarkedShield(allItems[i]))
                {
                    alreadyHasMarkedShield = true;
                    break;
                }
            }
        }

        if (!alreadyHasMarkedShield && !string.IsNullOrEmpty(rawYaml))
        {
            try
            {
                AutoShieldSaveData legacyData = _yamlDeserializer.Deserialize<AutoShieldSaveData>(rawYaml);
                if (legacyData != null && legacyData.SavedElement.x >= 0 && legacyData.SavedElement.y >= 0)
                {
                    ItemDrop.ItemData legacyItem = inventory.GetItemAt(legacyData.SavedElement.x, legacyData.SavedElement.y);
                    if (legacyItem != null && legacyItem.m_shared != null && legacyItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
                    {
                        SetShieldMarked(legacyItem, true);
                        SelectedShield = legacyItem;
                    }
                }
            }
            catch (Exception ex)
            {
                ShieldMeBruh.Log.Warning($"Failed to migrate legacy shield data: {ex.Message}");
            }
        }

        player.m_customData.Remove(LegacyPlayerDataKey);
    }

    public ItemDrop.ItemData FindMarkedShield(Player player)
    {
        if (player == null || player.GetInventory() == null)
            return null;

        EnsureLegacyDataMigrated(player);

        Inventory inventory = player.GetInventory();
        List<ItemDrop.ItemData> items = inventory.GetAllItems();
        if (items == null || items.Count == 0)
        {
            SelectedShield = null;
            return null;
        }

        ItemDrop.ItemData primaryMarked = null;
        if (SelectedShield != null && IsMarkedShield(SelectedShield) && inventory.ContainsItem(SelectedShield))
        {
            primaryMarked = SelectedShield;
        }

        for (int i = 0; i < items.Count; i++)
        {
            ItemDrop.ItemData candidate = items[i];
            if (!IsMarkedShield(candidate))
                continue;

            if (primaryMarked == null)
            {
                primaryMarked = candidate;
            }
            else if (candidate != primaryMarked)
            {
                SetShieldMarked(candidate, false);
            }
        }

        SelectedShield = primaryMarked;
        return primaryMarked;
    }

    public void UnmarkItemOnRemoval(ItemDrop.ItemData item)
    {
        if (item == null)
            return;

        SetShieldMarked(item, false);

        if (Player.m_localPlayer != null && Player.m_localPlayer.m_customData != null)
        {
            Player.m_localPlayer.m_customData.Remove(LegacyPlayerDataKey);
        }

        if (SelectedShield == item)
        {
            DisableShieldImage(CurrentElement);
            CurrentElement = null;
            SelectedShield = null;
        }
    }

    public void UpdateGridElements(InventoryGrid grid)
    {
        if (grid == null || grid.m_inventory == null || grid.m_elements == null)
            return;

        Player player = Player.m_localPlayer;
        if (player == null || grid.m_inventory != player.GetInventory())
            return;

        _activeInstance = grid;
        ItemDrop.ItemData markedShield = FindMarkedShield(player);
        bool featureEnabled = EnableAutoShield == null || EnableAutoShield.Value;
        FeatureInitialized = featureEnabled;

        InventoryElement matchedElement = null;

        for (int i = 0; i < grid.m_elements.Count; i++)
        {
            InventoryElement element = grid.m_elements[i];
            if (element == null || element.gameObject == null)
                continue;

            bool isMarkedSlot = markedShield != null &&
                                markedShield.m_gridPos.x == element.Position.x &&
                                markedShield.m_gridPos.y == element.Position.y;

            if (isMarkedSlot)
            {
                matchedElement = element;
                Image shieldImage = GetShield(element);
                if (shieldImage != null && shieldImage.enabled != featureEnabled)
                {
                    shieldImage.enabled = featureEnabled;
                }
            }
            else
            {
                DisableShieldImage(element);
            }
        }

        CurrentElement = matchedElement;
    }

    private void RegisterConfigurationFile()
    {
        ConfigSyncBase.UnsyncedConfig("Local Config", "Enable Auto Shield", true,
            new ConfigDescription(
                "When enabled, selected shield will automatically equip when a one handed weapon is equipped.",
                null,
                new ConfigurationManagerAttributes { Order = 1 }), ref EnableAutoShield);

        if (EnableAutoShield != null)
        {
            EnableAutoShield.SettingChanged += (_, _) => SetEnabledStatus();
        }

        ConfigSyncBase.UnsyncedConfig("Local Config", "Enable Auto Unequip", true,
            new ConfigDescription(
                "When enabled, when one handed weapon is unequipped, the marked equipped shield, will also unequip.",
                null,
                new ConfigurationManagerAttributes { Order = 1 }), ref EnableAutoUnequip);
    }

    public static Texture2D LoadImage(byte[] bytes)
    {
        Texture2D texture = new Texture2D(2, 2);

        MethodInfo loadImage = AccessTools.Method(typeof(ImageConversion), nameof(ImageConversion.LoadImage), new[] { typeof(Texture2D), typeof(byte[]) });
        bool isSuccess = (bool)loadImage.Invoke(null, new object[] { texture, bytes });

        if (!isSuccess)
            throw new Exception("Failed to load image data into texture from byte array");

        return texture;
    }

    public Sprite LoadSprite(string path, Rect size, Vector2? pivot = null, int units = 100)
    {
        if (pivot == null)
            pivot = new Vector2(0.5f, 0.5f);

        Assembly assembly = Assembly.GetExecutingAssembly();
        Stream imageStream = assembly.GetManifestResourceStream(path);

        byte[] imageData = ReadToEnd(imageStream);
        Texture2D texture = LoadImage(imageData);

        if (texture == null)
            ShieldMeBruh.Log.Error("Missing Embedded Resource: " + path);

        return Sprite.Create(texture, size, pivot.Value, units, 0, SpriteMeshType.Tight);
    }

    private byte[] ReadToEnd(Stream stream)
    {
        long originalPosition = stream.Position;
        stream.Position = 0;

        try
        {
            byte[] readBuffer = new byte[4096];

            int totalBytesRead = 0;
            int bytesRead;

            while ((bytesRead = stream.Read(readBuffer, totalBytesRead, readBuffer.Length - totalBytesRead)) > 0)
            {
                totalBytesRead += bytesRead;

                if (totalBytesRead == readBuffer.Length)
                {
                    int nextByte = stream.ReadByte();
                    if (nextByte != -1)
                    {
                        byte[] temp = new byte[readBuffer.Length * 2];
                        Buffer.BlockCopy(readBuffer, 0, temp, 0, readBuffer.Length);
                        Buffer.SetByte(temp, totalBytesRead, (byte)nextByte);
                        readBuffer = temp;
                        totalBytesRead++;
                    }
                }
            }

            byte[] buffer = readBuffer;
            if (readBuffer.Length != totalBytesRead)
            {
                buffer = new byte[totalBytesRead];
                Buffer.BlockCopy(readBuffer, 0, buffer, 0, totalBytesRead);
            }

            return buffer;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }

    private Image CreateShieldedImage(Image baseImg, Image noTeleport)
    {
        Image obj = Object.Instantiate(baseImg, baseImg.transform.parent);
        Transform transform = obj.transform;
        transform.name = "shield";

        obj.sprite = _shield;
        obj.name = "shield";
        obj.color = noTeleport.color;
        obj.type = noTeleport.type;

        return obj;
    }

    private static void DisableShieldImage(InventoryElement element)
    {
        if (element == null || element.gameObject == null)
            return;

        ShieldMeElementData data = element.GetComponent<ShieldMeElementData>();
        if (data != null && data.ShieldImage != null && data.ShieldImage.enabled)
        {
            data.ShieldImage.enabled = false;
        }
    }

    public void OnMiddleClick(UIInputHandler middleClick)
    {
        Player player = Player.m_localPlayer;
        InventoryGrid activeGrid = GetActiveInstance();
        if (!FeatureInitialized || player == null || activeGrid == null || activeGrid.m_inventory == null)
            return;

        if (activeGrid.m_inventory != player.GetInventory())
            return;

        if (middleClick == null || middleClick.gameObject == null)
            return;

        EnsureLegacyDataMigrated(player);

        Vector2i buttonPos = activeGrid.GetButtonPos(middleClick.gameObject);
        ShieldMeBruh.Log.Debug($"Button Pressed on {buttonPos.x},{buttonPos.y}");

        ItemDrop.ItemData itemAt = activeGrid.m_inventory.GetItemAt(buttonPos.x, buttonPos.y);
        if (itemAt == null || itemAt.m_shared == null)
            return;

        InventoryElement selectedElement = activeGrid.GetElement(buttonPos.x, buttonPos.y, activeGrid.m_width);

        if (itemAt.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon)
        {
            if (ShieldMeBruh.WeaponExclusion != null)
            {
                ShieldMeBruh.WeaponExclusion.ToggleExclusion(itemAt, selectedElement);
            }
            return;
        }

        if (itemAt.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Shield)
            return;

        bool shieldEquipped = player.m_leftItem != null && player.m_leftItem.m_shared != null && player.m_leftItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield;
        ItemDrop.ItemData currentEquippedShield = shieldEquipped ? player.m_leftItem : null;
        ItemDrop.ItemData existingMarked = FindMarkedShield(player);

        if (existingMarked == itemAt)
        {
            ResetCurrentSheildElement(selectedElement);

            if (shieldEquipped)
            {
                player.UnequipItem(currentEquippedShield);
            }
        }
        else
        {
            ResetCurrentSheildElement();
            ApplyShieldToElement(selectedElement, itemAt, true);

            if (shieldEquipped && currentEquippedShield != itemAt)
            {
                player.UnequipItem(currentEquippedShield);
                player.EquipItem(itemAt);
            }
        }
    }

    public void SetShieldStatus(bool statusSetTo)
    {
        if (EnableAutoShield == null)
            return;

        FeatureInitialized = EnableAutoShield.Value;

        if (EnableAutoShield.Value)
        {
            if (statusSetTo && Player.m_localPlayer != null)
            {
                ItemDrop.ItemData markedShield = FindMarkedShield(Player.m_localPlayer);
                if (markedShield == null)
                    statusSetTo = false;
            }

            if (CurrentElement != null)
            {
                Image shieldImg = GetShield(CurrentElement);
                if (shieldImg != null)
                    shieldImg.enabled = statusSetTo;
            }
        }
    }

    public void SetEnabledStatus()
    {
        if (EnableAutoShield == null)
            return;

        FeatureInitialized = EnableAutoShield.Value;

        if (CurrentElement != null)
        {
            Image shieldImg = GetShield(CurrentElement);
            if (shieldImg != null)
                shieldImg.enabled = EnableAutoShield.Value;
        }
    }

    public void ResetCurrentSheildElement(InventoryElement selectedElement = null)
    {
        if (CurrentElement != null)
        {
            DisableShieldImage(CurrentElement);
        }

        if (selectedElement != null)
        {
            DisableShieldImage(selectedElement);
        }

        if (SelectedShield != null)
        {
            SetShieldMarked(SelectedShield, false);
        }

        if (Player.m_localPlayer != null)
        {
            Inventory inventory = Player.m_localPlayer.GetInventory();
            if (inventory != null)
            {
                List<ItemDrop.ItemData> items = inventory.GetAllItems();
                if (items != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (IsMarkedShield(items[i]))
                        {
                            SetShieldMarked(items[i], false);
                        }
                    }
                }
            }

            if (Player.m_localPlayer.m_customData != null)
            {
                Player.m_localPlayer.m_customData.Remove(LegacyPlayerDataKey);
            }
        }

        CurrentElement = null;
        SelectedShield = null;
    }

    public void ApplyShieldToElement(InventoryElement selectedElement, ItemDrop.ItemData itemAt, bool allowReset = false)
    {
        if (itemAt == null || itemAt.m_shared == null || itemAt.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Shield)
            return;

        if (Player.m_localPlayer != null && Player.m_localPlayer.GetInventory() != null)
        {
            List<ItemDrop.ItemData> items = Player.m_localPlayer.GetInventory().GetAllItems();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    ItemDrop.ItemData candidate = items[i];
                    if (candidate != itemAt && IsMarkedShield(candidate))
                    {
                        SetShieldMarked(candidate, false);
                    }
                }
            }

            if (Player.m_localPlayer.m_customData != null)
            {
                Player.m_localPlayer.m_customData.Remove(LegacyPlayerDataKey);
            }
        }

        if (CurrentElement != null && CurrentElement != selectedElement)
        {
            DisableShieldImage(CurrentElement);
        }

        SetShieldMarked(itemAt, true);
        SelectedShield = itemAt;
        CurrentElement = selectedElement;

        if (selectedElement != null)
        {
            Image img = GetShield(selectedElement);
            if (img != null)
                img.enabled = true;
        }

        SetEnabledStatus();
    }

    private Image GetShield(InventoryElement element)
    {
        if (element == null || element.gameObject == null || element.m_icon == null || element.m_noteleport == null)
        {
            return null;
        }

        ShieldMeElementData data = element.GetComponent<ShieldMeElementData>();
        if (data == null)
        {
            data = element.gameObject.AddComponent<ShieldMeElementData>();
        }

        if (data.ShieldImage == null)
        {
            data.ShieldImage = CreateShieldedImage(element.m_icon, element.m_noteleport);
            data.ShieldImage.enabled = false;
        }

        return data.ShieldImage;
    }

    public void ResetAutoShieldOnPlayerAwake()
    {
        if (DeathEvent.DeathInProgress)
            return;

        ShieldMeBruh.Log.Debug("Resetting Player Context");
        _activeInstance = null;
        CurrentElement = null;
        SelectedShield = null;
    }

    public AutoShieldSaveData GetShieldSaveData()
    {
        AutoShieldSaveData outputData = new AutoShieldSaveData
        {
            SavedElement = new Vector2i(-1, -1)
        };

        if (Player.m_localPlayer != null)
        {
            ItemDrop.ItemData markedShield = FindMarkedShield(Player.m_localPlayer);
            if (markedShield != null)
            {
                outputData.SavedElement = markedShield.m_gridPos;
                outputData.ItemName = markedShield.m_shared != null ? markedShield.m_shared.m_name : null;
                return outputData;
            }
        }

        return outputData;
    }

    public void SaveShieldSaveData(AutoShieldSaveData savedData)
    {
        if (Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null || savedData == null)
            return;

        if (savedData.SavedElement.x < 0 || savedData.SavedElement.y < 0)
        {
            ResetCurrentSheildElement();
            return;
        }

        ItemDrop.ItemData target = Player.m_localPlayer.GetInventory().GetItemAt(savedData.SavedElement.x, savedData.SavedElement.y);
        if (target != null && target.m_shared != null && target.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
        {
            SetShieldMarked(target, true);
            SelectedShield = target;
        }
    }

    public static class ResetEvent
    {
        public static void PerformReset(Player player)
        {
            if (Jotunn.Managers.GUIManager.IsHeadless())
                return;

            if (Player.m_localPlayer == null || player == null || player != Player.m_localPlayer)
                return;

            try
            {
                if (player.m_rightItem != null)
                    player.UnequipItem(player.m_rightItem, false);
                if (player.m_leftItem != null)
                    player.UnequipItem(player.m_leftItem, false);
                if (ShieldMeBruh.AutoShield != null)
                    OnResetEvent?.Invoke(ShieldMeBruh.AutoShield, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                ShieldMeBruh.Log.Warning($"Exception during PerformReset: {ex.Message}");
            }
        }

        public static event EventHandler OnResetEvent;
    }
}
