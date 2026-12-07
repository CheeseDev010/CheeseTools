using CheeseTools.src.Utils;
using HarmonyLib;
using OWML.Common;
using OWML.ModHelper;
using System.Reflection;
using UnityEngine.InputSystem;

namespace CheeseTools.src {
    public class CheeseTools : ModBehaviour {
        public const string Version = "2.0.0";

        public static CheeseTools instance;
        public static IModConsole Console => instance.ModHelper.Console;

        public void Awake() {
            instance = this;
            new Harmony("CheeseRunner1.CheeseTools").PatchAll(Assembly.GetExecutingAssembly());
        }

        public void Start() {
            KeyInput.Start();
            Settings.Start();

            LoadManager.OnCompleteSceneLoad += (prev, next) => ModHelper.Events.Unity.FireOnNextUpdate(() => OnCompleteSceneLoad(prev, next));
            OnCompleteSceneLoad(OWScene.TitleScreen, OWScene.TitleScreen);

            Console.WriteLine($"CheeseTools v{Version} enabled!", MessageType.Success);
        }

        public void OnCompleteSceneLoad(OWScene previousScene, OWScene newScene) {
            Settings.OnCompleteSceneLoad(previousScene, newScene);
            SceneLoadUtil.OnCompleteSceneLoad(previousScene, newScene);
        }

        public void Update() {
            KeybindsManager.Update();
            Settings.Update();
            SettingsGUI.Update();
        }

        public void FixedUpdate() {
            FixedUpdateDispatcher.FixedUpdate();
        }

        public void OnGUI() {
            SettingsGUI.OnGUI();
        }

        public void OnApplicationQuit() {
            Settings.OnApplicationQuit();
        }

    }
}

