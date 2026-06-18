using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace Extendable.Menu
{
    [BepInPlugin("instel.extendable.menu", "Extendable Menu", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ModMetadata[][] mods = new ModMetadata[][]
        {
            new ModMetadata[] { // Home
                new ModMetadata{name = "Settings", toggleable = false, EnableAction =() => currentMenu = 1 }
            },

            new ModMetadata[] // Settings
            {
                new ModMetadata{name = "Exit", toggleable = false, EnableAction =() => currentMenu = 0 },
                new ModMetadata{name = "Freeze Game in Menu", enabled = false, DisableAction = () => { Time.timeScale = savedTimeScale; } },
                new ModMetadata{name = "Enabled Color [<color=green>Green</color>]", enabled = false, EnableAction =() => ShuffleEnabledColor(), toggleable = false },
                new ModMetadata{name = "Disabled Color [<color=red>Red</color>]", enabled = false, EnableAction =() => ShuffleDisabledColor(), toggleable = false },
            }
        };

        public static void ShuffleEnabledColor()
        {
            enabledColorIndex++;
            if (enabledColorIndex > colors.Length) enabledColorIndex = 0;
            enabledColor = colors[enabledColorIndex];

            mods[1][2].name = "Enabled Color [<color=" + colorNames[enabledColorIndex] + ">" + colorNames[enabledColorIndex] + "</color>]";
        }

        public static void ShuffleDisabledColor()
        {
            disabledColorIndex++;
            if (disabledColorIndex > colors.Length) disabledColorIndex = 0;
            disabledColor = colors[disabledColorIndex];

            mods[1][3].name = "Disabled Color [<color=" + colorNames[disabledColorIndex] + ">" + colorNames[disabledColorIndex] + "</color>]";
        }

        public static float dragThingX = 10f;
        public static float dragThingY = 10f;
        public static bool dragging = false;

        public static int currentMenu = 0;
        public static bool menuOpen = false;

        public static Color enabledColor = Color.green;
        public static Color disabledColor = Color.red;

        public static Texture2D icon = null;

        private ConfigEntry<KeyCode> menuKey;

        private static bool lastMenuOpen;
        private static float savedTimeScale = 1f;
        private static CursorLockMode savedLock;
        private static bool savedVisible;

        public static Color[] colors =
        {
            Color.red,
            Color.yellow,
            Color.green,
            Color.blue,
            Color.magenta,
            Color.white,
            Color.black
        };
        
        public static string[] colorNames =
        {
            "Red",
            "Yellow",
            "Green",
            "Blue",
            "Magenta",
            "White",
            "Black"
        };

        public static int disabledColorIndex = 0;
        public static int enabledColorIndex = 2;

        public static void AddCategory(string name, ModMetadata[] categoryMods)
        {
            int categoryIndex = mods.Length;

            Array.Resize(ref categoryMods, categoryMods.Length + 1);

            for (int i = categoryMods.Length - 1; i > 0; i--)
            {
                categoryMods[i] = categoryMods[i - 1];
            }

            categoryMods[0] = new ModMetadata
            {
                name = "Exit",
                toggleable = false,
                EnableAction = () => currentMenu = 0
            };

            Array.Resize(ref mods, mods.Length + 1);
            mods[categoryIndex] = categoryMods;

            Array.Resize(ref mods[0], mods[0].Length + 1);
            mods[0][mods[0].Length - 1] = new ModMetadata
            {
                name = name,
                toggleable = false,
                EnableAction = () => currentMenu = categoryIndex
            };
        }

        public static Texture2D LoadTexture(string resourceName)
        {
            Assembly asm = Assembly.GetExecutingAssembly();

            using (Stream stream = asm.GetManifestResourceStream(resourceName))
            {
                byte[] data = new byte[stream.Length];
                stream.Read(data, 0, data.Length);

                Texture2D tex = new Texture2D(2, 2);
                tex.LoadImage(data);

                return tex;
            }
        }

        private void Awake()
        {
            icon = LoadTexture("Extendable.Menu.Resources.icon.png");
            menuKey = Config.Bind("General", "MenuKey", KeyCode.BackQuote);
        }

        private void Update()
        {
            if (Input.GetKeyDown(menuKey.Value)) menuOpen = !menuOpen;

            for (int i = 0; i < mods.Length; i++)
            {
                for (int j = 0; j < mods[i].Length; j++)
                {
                    if (mods[i][j].enabled && mods[i][j].UpdateAction != null) mods[i][j].UpdateAction.Invoke();
                }
            }
        }

        private void OnGUI()
        {
            for (int i = 0; i < mods.Length; i++)
            {
                for (int j = 0; j < mods[i].Length; j++)
                {
                    if (mods[i][j].enabled && mods[i][j].GUIAction != null) mods[i][j].GUIAction.Invoke();
                }
            }

            if (menuOpen)
            {
                if (!lastMenuOpen)
                {
                    savedTimeScale = Time.timeScale;
                    savedLock = Cursor.lockState;
                    savedVisible = Cursor.visible;
                    lastMenuOpen = true;
                }

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (mods[0][0].enabled) Time.timeScale = 0f;
            }
            else
            {
                if (lastMenuOpen)
                {
                    if (mods[0][0].enabled) Time.timeScale = savedTimeScale;
                    Cursor.lockState = savedLock;
                    Cursor.visible = savedVisible;
                    lastMenuOpen = false;
                }

                return;
            }

            GUI.Box(new Rect(dragThingX - 5, dragThingY - 5, 350, 500), "Extendable Menu");

            if (GUI.RepeatButton(new Rect(dragThingX, dragThingY, 15, 15), "")) dragging = true;

            GUI.DrawTexture(new Rect(dragThingX + 325, dragThingY, 15, 15), icon);

            if (dragging)
            {
                dragThingX = Event.current.mousePosition.x - 7.5f;
                dragThingY = Event.current.mousePosition.y - 7.5f;
            }
            else
            {
                if (dragThingX < 0) dragThingX = 0;
                if (dragThingX > Screen.width - 15) dragThingX = Screen.width - 15;

                if (dragThingY < 0) dragThingY = 0;
                if (dragThingY > Screen.height - 15) dragThingY = Screen.height - 15;
            }

            if (Input.GetMouseButtonUp(0)) dragging = false;

            for (int i = 0; i < mods[currentMenu].Length; i++)
            {
                var mod = mods[currentMenu][i];

                GUI.color = mod.enabled ? enabledColor : disabledColor;

                if (GUI.Button(new Rect(dragThingX, dragThingY + 20 + (i * 22), 340, 20), mod.name))
                {
                    if (mod.toggleable)
                    {
                        mod.enabled = !mod.enabled;

                        if (mod.enabled) mod.EnableAction?.Invoke();
                        else mod.DisableAction?.Invoke();
                    }
                    else
                    {
                        mod.EnableAction?.Invoke();
                    }
                }
            }
        }
    }

    public class ModMetadata
    {
        public bool enabled = false;

        public string name = "Unspecified";
        public bool toggleable = true;

        public Action UpdateAction = null;
        public Action GUIAction = null;
        public Action EnableAction = null;
        public Action DisableAction = null;
    }
}
