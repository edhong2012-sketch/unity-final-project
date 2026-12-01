using LowSignal.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LowSignal
{
    // First scene. Waits for a click or key so the browser allows audio, then opens the title.
    public sealed class BootScreen : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset font;

        public void Configure(TMP_FontAsset typeface) => font = typeface;

        void Awake()
        {
            var ui = new DeskUi(font);
            var canvas = ui.Panel(ui.Canvas(transform, "Boot Canvas", 0), "Background", new Rect(0, 0, 1280, 720), DeskUi.Background);
            ui.Text(canvas, GameInfo.Title, new Rect(0, 250, 1280, 110), 86, style: FontStyles.Bold,
                alignment: TextAlignmentOptions.Center).overflowMode = TextOverflowModes.Overflow;
            ui.Text(canvas, "Click or press any key to start", new Rect(0, 380, 1280, 40), 22, DeskUi.Muted,
                alignment: TextAlignmentOptions.Center);
        }

        void Update()
        {
            bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            if (mouse || key) SceneManager.LoadScene(OperationsMenu.MenuScene);
        }
    }
}
