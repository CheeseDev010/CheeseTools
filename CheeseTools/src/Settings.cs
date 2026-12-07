using System;
using System.IO;
using UnityEngine;
using OWML.Common;
using OWML.Utils;
using HarmonyLib;
using Newtonsoft.Json;
using System.Reflection;
using UnityEngine.InputSystem;
using CheeseTools.src.Utils;
using UnityEngine.UI;

namespace CheeseTools.src {
    public static class Settings {
        public class Data {
            public bool watermark = true;
            public bool infiniteFuel = false;
            public bool infiniteOxygen = false;
            public bool playerInvincibility = false;
            public bool shipInvincibility = false;
            public bool showLoopTime = false;
            public bool freezeSupernova = false;
            public bool noAltTabPause = false;
            public bool markStranger = false;
            public bool learnQuantumFrequency = false;
            public bool originalQuitMenuButtonPosition = false;
            public bool showSectors = false;
            public DreamWorldUtil.DreamCampfireType dreamCampfireType = DreamWorldUtil.DreamCampfireType.RiverLowlands;
            public BonkType bonkType = BonkType.Ship;

            public Keybind toggleSpacesuitKeybind = new();
            public Keybind loadExpeditionWithLaunchCodesKeybind = new();
            public Keybind teleportShipToPlayerKeybind = new();
            public Keybind toggleSpeedupKeybind = new();
            public Keybind enterExitDreamworldKeybind = new();
            public Keybind toggleBonkKeybind = new();
            public Keybind giveWarpCoreKeybind = new();
            public Keybind giveDreamLanternKeybind = new();
        }

        public static Data data;

        public enum BonkType {Ship, Shuttle, HEL, Stranger, Cave}
        public static string[] bonkNames = {"Ship", "Shuttle", "HEL", "Stranger", "0g Cave"};

        private const string FileName = "cheesetools-settings.json";
        // TODO: dont forget to set AutosaveInterval to 60f
        private const float AutosaveInterval = 1f;

        private static ScreenPrompt watermark = new($"CheeseTools v{CheeseTools.Version}: Press {Keyboard.current[Key.Backquote].displayName} for settings");
        private static ScreenPrompt loopTimeText = new("");

        private static string path;
        private static float lastAutosaveTime;
        private static string lastJson;

        public static void Start() {
            InputSystem.onDeviceChange += OnDeviceChanged;

            string dirPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            path = Path.Combine(dirPath, FileName);
            Load();

            data.toggleSpacesuitKeybind.SetDefaultKeys(Key.Slash, Key.R);
            data.loadExpeditionWithLaunchCodesKeybind.SetDefaultKeys(Key.Slash, Key.T);
            data.teleportShipToPlayerKeybind.SetDefaultKeys(Key.Slash, Key.Y);
            data.toggleSpeedupKeybind.SetDefaultKeys(Key.Slash, Key.U);
            data.enterExitDreamworldKeybind.SetDefaultKeys(Key.Slash, Key.I);
            data.toggleBonkKeybind.SetDefaultKeys(Key.Slash, Key.P);
            data.giveWarpCoreKeybind.SetDefaultKeys(Key.I, Key.Digit1);
            data.giveDreamLanternKeybind.SetDefaultKeys(Key.I, Key.Digit2);
        }

        public static void OnApplicationQuit() {
            Save();
        }

        public static void Update() {
            if (Time.unscaledTime - lastAutosaveTime > AutosaveInterval) {
                lastAutosaveTime = Time.unscaledTime;
                // TODO: Add a settings changed flag to avoid unnecessary saving
                Save();
           }

            UpdateWatermark();
            CheckInput();

            if (Locator.GetPlayerBody() == null) return;

            UpdateInfiniteResources();
            UpdateLoopTimeText();

            if (EntitlementsManager.IsDlcOwned() != EntitlementsManager.AsyncOwnershipStatus.Owned) return;

            UpdateStrangerMarker();
        }

        public static void OnCompleteSceneLoad(OWScene previousScene, OWScene newScene) {
            if (newScene == OWScene.SolarSystem) {
                Locator.GetPlayerSectorDetector().OnEnterSector += OnEnterSector;
                Locator.GetPlayerSectorDetector().OnExitSector += OnExitSector;

                if (data.learnQuantumFrequency) {
                    PlayerData.LearnFrequency(SignalFrequency.Quantum);
                }
            }

            if (Locator.GetPlayerBody() == null) return;
            UpdateInvincibility();
        }

        public static void OnSettingsChanged() {
            Application.runInBackground = data.noAltTabPause;

            if (Locator.GetPlayerBody() == null) return;

            if (data.learnQuantumFrequency) {
                PlayerData.LearnFrequency(SignalFrequency.Quantum);
            }

            UpdateInvincibility();
            UpdateSectorText();
        }

        public static void CheckInput() {
            if (data.loadExpeditionWithLaunchCodesKeybind.WasPressedThisFrame()) {
                PlayerData.LearnLaunchCodes();
                if (PlayerData._currentGameSave.loopCount < 3) {
                    PlayerData.SaveLoopCount(3);
                }
                SceneLoadUtil.LoadSolarSystemScene(null, false);
            }

            if (Locator.GetPlayerBody() == null) return;

            if (data.toggleSpacesuitKeybind.WasPressedThisFrame()) {
                PlayerUtil.ToggleSpacesuit(false);
            }
            if (data.teleportShipToPlayerKeybind.WasPressedThisFrame()) {
                TeleportationUtil.TeleportShipToPlayer();
            }
            if (data.toggleSpeedupKeybind.WasPressedThisFrame()) {
                GeneralUtil.ToggleSpeedup();
            }
            if (data.toggleBonkKeybind.WasPressedThisFrame() && LoadManager.GetCurrentScene() == OWScene.SolarSystem) {
                if (data.bonkType == BonkType.Ship) {
                    if (GeneralUtil.ToggleBonk("Ship Bonk: Enabled", GameObject.Find("ShipGravityEntryTrigger").GetComponent<EntrywayTrigger>(), GameObject.Find("ShipGeneralEntryTrigger").GetComponent<EntrywayTrigger>())) {
                        PlayerState._isAttached = true;
                        HatchController hatchController = GameObject.FindObjectOfType<HatchController>();
                        hatchController.OpenHatch();
                        ShipTractorBeamSwitch tractorBeam = GameObject.FindObjectOfType<ShipTractorBeamSwitch>();
                        tractorBeam.DeactivateTractorBeam();
                    } else {
                        PlayerState._isAttached = false;
                        HatchController hatchController = GameObject.FindObjectOfType<HatchController>();
                        hatchController.OpenHatch();
                        ShipTractorBeamSwitch tractorBeam = GameObject.FindObjectOfType<ShipTractorBeamSwitch>();
                        tractorBeam.ActivateTractorBeam();
                    }
                }
                else if (data.bonkType == BonkType.Shuttle) {
                    GeneralUtil.ToggleBonk("Shuttle Bonk: Enabled", GameObject.Find("ShuttleVolume/EntrywayTrigger").GetComponent<EntrywayTrigger>());
                }
                else if (data.bonkType == BonkType.HEL) {
                    GeneralUtil.ToggleBonk("HEL Bonk: Enabled", GameObject.Find("EntrywayTrigger_TLE_1").GetComponent<EntrywayTrigger>());
                }
                else if (data.bonkType == BonkType.Stranger && EntitlementsManager.IsDlcOwned() == EntitlementsManager.AsyncOwnershipStatus.Owned) {
                    OWTriggerVolume volume = GameObject.Find("RingInteriorSectorTriggerVolume").GetComponent<OWTriggerVolume>();
                    string screenPromptText = "Stranger Bonk: Enabled";
                    ScreenPrompt screenPrompt = GeneralUtil.GetScreenPrompt(screenPromptText, PromptPosition.LowerLeft);
                    if (screenPrompt == null) {
                        GeneralUtil.AddScreenPrompt(screenPromptText, PromptPosition.LowerLeft);
                        volume.AddObjectToVolume(Locator.GetPlayerDetector());
                        volume.AddObjectToVolume(Locator.GetPlayerCameraDetector());
                    }
                    else {
                        GeneralUtil.RemoveScreenPrompt(screenPromptText, PromptPosition.LowerLeft);
                        volume.RemoveObjectFromVolume(Locator.GetPlayerDetector());
                        volume.RemoveObjectFromVolume(Locator.GetPlayerCameraDetector());
                    }
                }
                else if (data.bonkType == BonkType.Cave) {
                    GeneralUtil.ToggleBonk("0g Cave Bonk: Enabled", GameObject.Find("EntryWayTrigger_ZeroGCave").GetComponent<EntrywayTrigger>());
                }
            }
            if (data.giveWarpCoreKeybind.WasPressedThisFrame()) {
                ItemsUtil.PickUpItem(ItemsUtil.GetWarpCore());
            }

            if (EntitlementsManager.IsDlcOwned() != EntitlementsManager.AsyncOwnershipStatus.Owned) return;

            if (data.enterExitDreamworldKeybind.WasPressedThisFrame() && Locator.GetDreamWorldController() != null) {
                if (!Locator.GetDreamWorldController()._insideDream) {
                    DreamWorldUtil.EnterDreamWorld();
                } else {
                    DreamWorldUtil.ExitDreamWorld();
                }
            }
            if (data.giveDreamLanternKeybind.WasPressedThisFrame()) {
                ItemsUtil.PickUpItem(ItemsUtil.GetDreamLantern());
            }
        }

        public static void OnEnterSector(Sector sector) {
            if (data.showSectors) {
                GeneralUtil.AddScreenPrompt(sector.gameObject.name, PromptPosition.BottomCenter);
            }
        }

        public static void OnExitSector(Sector sector) {
            if (data.showSectors) {
                GeneralUtil.RemoveScreenPrompt(sector.gameObject.name, PromptPosition.BottomCenter);
            }
        }

        public static void OnDeviceChanged(InputDevice device, InputDeviceChange change) {
            watermark.SetText($"CheeseTools v{CheeseTools.Version}: Press {Keyboard.current[Key.Backquote].displayName} for settings");
        }

        private static void Load() {
            Data loaded = null;
            try {
                if (File.Exists(path)) {
                    var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, ObjectCreationHandling = ObjectCreationHandling.Replace };
                    loaded = JsonConvert.DeserializeObject<Data>(File.ReadAllText(path), settings);
                }
            } catch (Exception e) {
                CheeseTools.Console.WriteLine("Failed to load settings: " + e.Message, MessageType.Error);
                // TODO: Tell the player in-game that data failed to load
                try {
                    string corruptPath = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ".corrupt.json");
                    File.Copy(path, corruptPath, true);
                    File.Delete(path);
                    CheeseTools.Console.WriteLine("Backed up corrupt settings at: " + corruptPath, MessageType.Error);
                } catch (Exception ex) {
                    CheeseTools.Console.WriteLine("Failed to backup corrupt settings: " + ex.Message, MessageType.Error);
                }
            }
            data = loaded ?? new Data();
        }

        private static void Save() {
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            if (json == lastJson) return;
            File.WriteAllText(path, json);
            lastJson = json;
            CheeseTools.Console.WriteLine($"[{Time.unscaledTime}] Saved to file", MessageType.Success);
        }

        private static void UpdateWatermark() {
            if (data.watermark) {
                if (Locator.GetPromptManager()?.GetScreenPromptList(PromptPosition.LowerLeft)?.Contains(watermark) == false) {
                    Locator.GetPromptManager().AddScreenPrompt(watermark, true);
                }
            } else {
                if (Locator.GetPromptManager()?.GetScreenPromptList(PromptPosition.LowerLeft)?.Contains(watermark) == true) {
                    Locator.GetPromptManager().RemoveScreenPrompt(watermark, PromptPosition.LowerLeft);
                }
            }
        }

        private static void UpdateInfiniteResources() {
            if (Locator.GetPlayerTransform()?.TryGetComponent(out PlayerResources resources) == true) {
                if (data.infiniteFuel)
                    resources.SetValue("_currentFuel", resources.GetValue<float>("_maxFuel"));
                if (data.infiniteOxygen)
                    resources.SetValue("_currentOxygen", resources.GetValue<float>("_maxOxygen"));
            }
        }

        private static void UpdateInvincibility() {
            ShipDamageController damageController = Locator.GetShipTransform()?.GetComponent<ShipDamageController>();
            if (damageController) {
                damageController._invincible = data.shipInvincibility;
                if (data.shipInvincibility) GeneralUtil.RepairShip();
            }

            PlayerResources resources = Locator.GetPlayerTransform()?.GetComponent<PlayerResources>();
            resources._invincible = data.playerInvincibility;
            if (data.playerInvincibility) {
                resources._currentHealth = PlayerResources._maxHealth;
                resources.PatchAllPunctures();
            }
        }

        private static void UpdateLoopTimeText() {
            if (data.showLoopTime && TimeLoop.GetSecondsElapsed() > 0f) {
                loopTimeText.SetText($"Loop Time: {TimeSpan.FromSeconds(TimeLoop.GetSecondsElapsed()).ToString(@"mm\:ss")} [{(int)TimeLoop.GetSecondsElapsed()}]");
                if (!Locator.GetPromptManager().GetScreenPromptList(PromptPosition.LowerLeft).Contains(loopTimeText)) {
                    Locator.GetPromptManager().AddScreenPrompt(loopTimeText, PromptPosition.LowerLeft, true);
                }
            }
            else {
                Locator.GetPromptManager().RemoveScreenPrompt(loopTimeText);
            }
        }

        private static void UpdateSectorText() {
            if (data.showSectors) {
                foreach (Sector sector in Locator.GetPlayerSectorDetector()._sectorList) {
                    GeneralUtil.AddScreenPrompt(sector.gameObject.name, PromptPosition.BottomCenter);
                }
            }
            else {
                foreach (Sector sector in Locator.GetPlayerSectorDetector()._sectorList) {
                    GeneralUtil.RemoveScreenPrompt(sector.gameObject.name, PromptPosition.BottomCenter);
                }
            }
        }

        private static void UpdateStrangerMarker() {
            var stranger = Locator.GetAstroObject(AstroObject.Name.RingWorld)?.GetOWRigidbody();
            if (stranger == null) return;

            var strangerMarker = GeneralUtil.SetMarker("THE STRANGER", stranger);
            bool visible = data.markStranger && !Locator.GetDreamWorldController()._insideDream && strangerMarker.GetMarkerDistance() > 1000;
            if (strangerMarker.IsVisible() != visible) {
                strangerMarker.SetVisibility(visible);
            }
        }
    }

    [HarmonyPatch]
    public static class SettingsPatches {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DeathManager), nameof(DeathManager.KillPlayer))]
        public static bool DeathManager_KillPlayer() {
            return !Settings.data.playerInvincibility;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SunController), nameof(SunController.Update))]
        public static bool SunController_Update() {
            return !Settings.data.freezeSupernova;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Menu), nameof(Menu.EnableMenu))]
        public static void Menu_EnableMenu() {
            if (Settings.data.originalQuitMenuButtonPosition) {
                GameObject.Find("Button-ExitToCheeseToolsMenu")?.transform?.SetSiblingIndex(4);
            }
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(JetpackThrusterController), nameof(JetpackThrusterController.OnRemoveSuit))]
        public static void JetpackThrusterController_OnRemoveSuit(JetpackThrusterController __instance) {
            __instance._isRollPressed = false;
            __instance._isRollMode = false;
        }
    }
}
