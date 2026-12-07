using CheeseTools.src.Utils;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;

namespace CheeseTools.src {
    public static class SettingsGUI {
        private class PopupSelectorData {
            public const float VisibleOptions = 10;
            public string id;
            public string[] options;
            public Rect windowRect;
            public float optionHeight;
            public Vector2 scrollView;
            public int createdFrameCount;
            public int selectedIndex = -1;
        }

        public static bool showSettingsWindow;
        public static bool mouseOverWindow;
        public static int selectedTab;

        public const int FontSize = 16;
        private const float UIScale = 1.4f;
        private const float WindowRatio = 4f / 3f;

        private enum Tab {General, Keybinds, PracticeStates, CustomPracticeStates, Info}
        private static string[] tabNames = {"General", "Keybinds", "Practice States", "Custom Practice States", "Info"};

        private static Rect windowRect;
        private static float scale;
        private static bool wasPaused;
        private static PopupSelectorData popupSelectorData;

        public static void Update() {
            if (KeyInput.WasPressedThisFrame(Key.Backquote)) {
                ToggleSettingsWindow();
            }
            if (showSettingsWindow && KeyInput.WasPressedThisFrame(Key.Escape)) {
                CheeseTools.instance.ModHelper.Events.Unity.FireInNUpdates(() => ToggleSettingsWindow(), 2);
            }

            if (popupSelectorData != null && popupSelectorData.createdFrameCount != Time.frameCount && (Mouse.current.leftButton.wasReleasedThisFrame || !showSettingsWindow)) {
                CheeseTools.instance.ModHelper.Events.Unity.FireOnNextUpdate(() => popupSelectorData = null);
            }
        }

        public static void ToggleSettingsWindow() {
            showSettingsWindow = !showSettingsWindow;
            Locator.GetMenuAudioController().PlayChangeTab();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (Locator.GetPlayerBody() == null) return;
            if (showSettingsWindow) {
                wasPaused = OWTime.IsPaused();
                if (!wasPaused) {
                    OWTime.Pause(OWTime.PauseType.Menu);
                }
            } else {
                if (!wasPaused) {
                    OWTime.Unpause(OWTime.PauseType.Menu);
                }
            }
        }

        public static void OnGUI() {
            if (!showSettingsWindow) return;

            scale = 1.3f * (Screen.height / 1080f);
            if (SettingsGUISkin.skin == null) SettingsGUISkin.BuildSkin();
            GUI.skin = SettingsGUISkin.skin;

            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float screenWidth = Screen.width / scale;
            float screenHeight = Screen.height / scale;
            float windowHeight = screenHeight / 1.5f;
            float windowWidth = windowHeight * WindowRatio;
            windowRect = new Rect(screenWidth / 2f - windowWidth / 2f, screenHeight / 2f - windowHeight / 2f, windowWidth, windowHeight);
            windowRect = GUI.Window(1000, windowRect, SettingsWindow, "");

            if (popupSelectorData != null) {
                GUI.Window(1001, popupSelectorData.windowRect, PopupSelectorWindow, "", SettingsGUISkin.popupSelectorWindowStyle);
                GUI.BringWindowToFront(1001);
            }
        }

        private static void SettingsWindow(int windowId) {
            GUI.changed = false;

            DrawTopbar();
            GUILayout.Space(10);
            selectedTab = GUILayout.Toolbar(selectedTab, tabNames, GUI.skin.button, GUI.ToolbarButtonSize.FitToContents, GUILayout.ExpandWidth(false));
            switch((Tab)selectedTab) {
                case Tab.General:
                    GeneralTab();
                    break;
                case Tab.Keybinds:
                    KeybindsTab();
                    break;
                case Tab.PracticeStates:
                    PracticeStatesTab();
                    break;
                case Tab.CustomPracticeStates:
                    CustomPracticeStatesTab();
                    break;
            }

            if (GUI.changed) {
                Locator.GetMenuAudioController()?.PlayButtonFocus();
                Settings.OnSettingsChanged();
            }
        }

        private static void GeneralTab() {
            Settings.data.watermark = DrawToggle(Settings.data.watermark, "Watermark");
            Settings.data.infiniteFuel = DrawToggle(Settings.data.infiniteFuel, "Infinite Fuel");
            Settings.data.infiniteOxygen = DrawToggle(Settings.data.infiniteOxygen, "Infinite Oxygen");
            Settings.data.playerInvincibility = DrawToggle(Settings.data.playerInvincibility, "Player Invincibility");
            Settings.data.shipInvincibility = DrawToggle(Settings.data.shipInvincibility, "Ship Invincibility");
            Settings.data.showLoopTime = DrawToggle(Settings.data.showLoopTime, "Show Loop Time");
            Settings.data.freezeSupernova = DrawToggle(Settings.data.freezeSupernova, "Freeze Supernova");
            Settings.data.noAltTabPause = DrawToggle(Settings.data.noAltTabPause, "No Alt Tab Pause");
            Settings.data.markStranger = DrawToggle(Settings.data.markStranger, "Mark Stranger");
            Settings.data.learnQuantumFrequency = DrawToggle(Settings.data.learnQuantumFrequency, "Learn Quantum Frequency");
            Settings.data.originalQuitMenuButtonPosition = DrawToggle(Settings.data.originalQuitMenuButtonPosition, "Original Quit Menu Button Position");
            Settings.data.showSectors = DrawToggle(Settings.data.showSectors, "Show Sectors");
        }

        private static void KeybindsTab() {
            DrawKeybind("Toggle Spacesuit: ", Settings.data.toggleSpacesuitKeybind);
            DrawKeybind("Load Expedition With Launch Codes: ", Settings.data.loadExpeditionWithLaunchCodesKeybind);
            DrawKeybind("Teleport Ship To Player: ", Settings.data.teleportShipToPlayerKeybind);
            DrawKeybind("Toggle Speedup: ", Settings.data.toggleSpeedupKeybind);

            GUILayout.BeginHorizontal();
            DrawKeybind("Enter/Exit Dreamworld: ", Settings.data.enterExitDreamworldKeybind);
            Settings.data.dreamCampfireType = (DreamWorldUtil.DreamCampfireType) DrawPopupSelector("#Dreamworld Campfire", (int)Settings.data.dreamCampfireType, DreamWorldUtil.dreamCampfireNames);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            DrawKeybind("Toggle bonk: ", Settings.data.toggleBonkKeybind);
            Settings.data.bonkType = (Settings.BonkType) DrawPopupSelector("#Bonk Type", (int)Settings.data.bonkType, Settings.bonkNames);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            
            DrawKeybind("Give Warp Core: ", Settings.data.giveWarpCoreKeybind);
            DrawKeybind("Give Dream Lantern: ", Settings.data.giveDreamLanternKeybind);
        }

        private static void PracticeStatesTab() {
        }

        private static void CustomPracticeStatesTab() {
        }

        private static void DrawTopbar() {
            if (Event.current.type == EventType.Repaint) {
                Texture2D topbarTexture = SettingsGUISkin.Solid(new Color(0.16f, 0.29f, 0.48f, 1.00f));
                Rect topbar = new Rect(0, 0, windowRect.width, 16 * scale);
                GUI.DrawTexture(topbar, SettingsGUISkin.accentActiveTexture);
                GUI.Label(new Rect(0, 0, topbar.width, topbar.height), $"CheeseTools v{CheeseTools.Version}");
            }
        }

        private static bool DrawToggle(bool value, string label) {
            value = GUILayout.Toggle(value, label);
            if (Event.current.type == EventType.Repaint) {
                Rect rect = GUILayoutUtility.GetLastRect();
                float size = 18f;
                Rect box = new(rect.x, rect.y + (rect.height - size) / 2f, size, size);
                GUI.DrawTexture(box, SettingsGUISkin.frameTexture);
                Rect inner = new(box.x + 3f, box.y + 3f, size - 6f, size - 6f);
                GUI.DrawTexture(inner, value ? SettingsGUISkin.accentActiveTexture : SettingsGUISkin.frameTexture);
            }
            return value;
        }

        private static void DrawKeybind(string label, Keybind keybind) {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label);
            string keybindText = keybind == KeybindsManager.rebinding ? "[...]" :
                (keybind.IsUnbound() ? "[Click to Bind]" : keybind.GetDisplayName());
            if (GUILayout.Button(keybindText)) {
                KeybindsManager.rebinding = keybind == KeybindsManager.rebinding ? null : keybind;
                KeybindsManager.rebindKeys = new();
            }
            if (!keybind.IsUsingDefaultKeys()) {
                if (GUILayout.Button("Reset To Default")) {
                    KeybindsManager.rebinding = null;
                    keybind.SetKeys(keybind.GetDefaultKeys());
                    Locator.GetMenuAudioController().PlayRebindKey();
                }
            }
            if (KeybindsManager.IsDuplicateKeybind(keybind)) {
                GUILayout.Label("<color=yellow>Duplicate keybind (Disabled)</color>");
            }
            GUILayout.EndHorizontal();
        }

        private static int DrawPopupSelector(string label, int selectedIndex, string[] options) {
            string longest = "";
            foreach (string str in options) {
                if (str.Length > longest.Length) {
                    longest = str;
                }
            }
            longest += " ▼";
            string buttonText = options[selectedIndex] + " ▼";

            GUILayout.BeginHorizontal();

            int index = label.IndexOf('#');
            string displayName = index >= 0 ? label.Substring(0, index) : label;
            GUILayout.Label(displayName);

            Rect rect = GUILayoutUtility.GetRect(new GUIContent(longest), GUI.skin.button);
            if (GUI.Button(rect, buttonText)) {
                if (popupSelectorData?.id == label) {
                    popupSelectorData = null;
                } else {
                    Vector2 pos = GUIUtility.GUIToScreenPoint(new Vector2(Unscale(rect.x), Unscale(rect.yMax)));
                    popupSelectorData = new();
                    popupSelectorData.id = label;
                    popupSelectorData.options = options;
                    popupSelectorData.windowRect = new Rect(pos.x, pos.y, rect.width, rect.height * Mathf.Min(PopupSelectorData.VisibleOptions, options.Length));
                    popupSelectorData.optionHeight = rect.height;
                    popupSelectorData.createdFrameCount = Time.frameCount;
                }
            }
            GUILayout.EndHorizontal();

            if (popupSelectorData != null && popupSelectorData.id == label && popupSelectorData.selectedIndex != -1) {
                int selected = popupSelectorData.selectedIndex;
                popupSelectorData = null;
                return selected;
            }
            return selectedIndex;
        }

        private static void PopupSelectorWindow(int windowId) {
            if (popupSelectorData == null) return;

            popupSelectorData.scrollView = GUI.BeginScrollView(
                 new Rect(0, 0, popupSelectorData.windowRect.width, popupSelectorData.windowRect.height),
                 popupSelectorData.scrollView,
                 new Rect(0, 0, 0, popupSelectorData.optionHeight * popupSelectorData.options.Length)
            );

            for (int i = 0; i < popupSelectorData.options.Length; i++) {
                string option = popupSelectorData.options[i];
                Rect rect = new(0, popupSelectorData.optionHeight * i, popupSelectorData.windowRect.width, popupSelectorData.optionHeight);
                if (GUI.Button(rect, option, SettingsGUISkin.popupSelectorOptionStyle)) {
                    Locator.GetMenuAudioController()?.PlayButtonFocus();
                    popupSelectorData.selectedIndex = i;
                }
            }

            GUI.EndScrollView(true);
        }

        public static float Scale(float num) {
            return num * scale;
        }

        public static float Unscale(float num) {
            return num / scale;
        }

        public static Rect ScaledRect(Rect rect) {
            return new Rect(rect.x * scale, rect.y * scale, rect.width * scale, rect.height * scale); 
        }

        public static RectOffset ScaledRectOffset(RectOffset rect) {
            return new RectOffset(Mathf.RoundToInt(rect.left * scale), Mathf.RoundToInt(rect.right * scale), Mathf.RoundToInt(rect.top * scale), Mathf.RoundToInt(rect.bottom * scale));
        }
    }

    [HarmonyPatch]
    public static class SettingsUIPatches {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BaseInputManager), nameof(BaseInputManager.GetInputMode))]
        public static bool BaseInputManager_GetInputMode(ref InputMode __result) {
            if (SettingsGUI.showSettingsWindow) {
                __result = InputMode.None;
                return false;
            }
            return true;
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BaseInputManager), nameof(BaseInputManager.IsInputMode))]
        public static bool BaseInputManager_IsInputMode(ref bool __result) {
            if (SettingsGUI.showSettingsWindow) {
                __result = false;
                return false;
            }
            return true;
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(EventSystem), nameof(EventSystem.RaycastAll))]
        public static void EventSystem_RaycastAll(List<RaycastResult> raycastResults) {
            if (SettingsGUI.showSettingsWindow) {
                raycastResults.Clear();
            }
        }
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CursorManager), nameof(CursorManager.RefreshCursorState))]
        public static bool CursorManager_RefreshCursorState() {
            return !SettingsGUI.showSettingsWindow;
        }
    }
}

