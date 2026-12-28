using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using SeaPower;
using SeapowerUI;
using SeapowerUI.ViewModels;

namespace Rats.Rigging.Notice;

/// <summary>
/// The game's own message box on the main menu, for a mod that has to tell the player something: the mod's name in the top bar, up
/// to three buttons. One box at a time over all R.A.T.S. mods: wait for <see cref="CanOpen"/> before the first <see cref="Show"/>.
/// A build whose UI differs throws in Show; everything else is caught.
/// </summary>
public sealed class MenuBox
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    // The mod whose notice is on, so two mods never put their boxes on top of each other.
    private static MenuBox holder;

    // Whose turn it is while no box is on. Two mods that wait for the same quiet menu would both be told yes in one frame and open
    // together, so the first to ask keeps the turn until it opens or has not asked for some frames.
    private static MenuBox next;
    private static int askedFrame;
    private const int TurnFrames = 30;

    private readonly string header;
    private readonly RigLog log;
    private object box;
    private object context;

    public MenuBox(string modName, RigLog log)
    {
        header = "MESSAGE  ·  " + modName;
        this.log = log;
    }

    /// <summary>The main menu is up, no other R.A.T.S. mod has a notice on, and none asked before this one.</summary>
    public bool CanOpen => (holder == null || holder == this || !holder.IsOpen) && OnMainMenu() && TakeTurn();

    private bool TakeTurn()
    {
        int frame = UnityEngine.Time.frameCount;
        if (next != null && next != this && frame - askedFrame <= TurnFrames)
            return false;
        next = this;
        askedFrame = frame;
        return true;
    }

    /// <summary>The box is on. It can also be gone without a click on a button: through the X of the game's window.</summary>
    public bool IsOpen
    {
        get
        {
            try
            {
                return box != null && StillHosted();
            }
            catch (Exception)
            {
                return false;   // gone with its view
            }
        }
    }

    /// <summary>One button: its label and what a click does. The middle one leaves the box open when <see cref="KeepsOpen"/> is set.</summary>
    public sealed class Button
    {
        public Button(string label, Action click = null, bool keepsOpen = false)
        {
            Label = label;
            Click = click;
            KeepsOpen = keepsOpen;
        }

        public string Label { get; }

        public Action Click { get; }

        public bool KeepsOpen { get; }
    }

    // The game's message box class is internal: built and filled by name (the same names on every 0.9 build).
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Show(string message, Button ok, Button cancel = null, Button middle = null)
    {
        Close();
        Type type = typeof(MessageBoxType).Assembly.GetType("SeapowerUI.ViewModels.MessageBoxViewModel", true);
        object b = Activator.CreateInstance(type, true);
        void Set(string name, object value) => type.GetProperty(name, Any).SetValue(b, value);
        void SetButton(string name, Button button)
        {
            if (button == null)
                return;
            Set(name + "CommandLabel", button.Label);
            Set(name + "Command", new DelegateCommand(_ => Clicked(button)));
        }
        Set("MessageBoxType", MessageBoxType.Info);
        Set("Header", header);
        Set("Message", message);
        SetButton("Acknowledge", ok);
        SetButton("Cancel", cancel);
        SetButton("Middle", middle);
        context = MainMenuView.Instance;
        WindowHostCommands.OpenWindowCommand.Execute(b, (Noesis.UIElement)context);
        box = b;
        holder = this;
        if (next == this)
            next = null;
    }

    public void SetText(string message) => Change("Message", message);

    public void SetMiddleLabel(string label) => Change("MiddleCommandLabel", label);

    /// <summary>Closes the box and lets the next mod's notice open.</summary>
    public void Close()
    {
        if (holder == this)
            holder = null;
        if (box == null)
            return;
        try
        {
            CloseCore();
        }
        catch (Exception)
        {
            // already gone with its view
        }
        box = null;
    }

    private void Clicked(Button button)
    {
        if (!button.KeepsOpen)
            Close();
        try
        {
            button.Click?.Invoke();
        }
        catch (Exception e)
        {
            log.Error($"Notice step failed: {e}");
        }
    }

    private void Change(string property, string value)
    {
        try
        {
            box?.GetType().GetProperty(property, Any)?.SetValue(box, value);
        }
        catch (Exception)
        {
            // the box is gone; the log still says what happens
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void CloseCore() => WindowHostCommands.CloseWindowCommand.Execute(box, (Noesis.UIElement)context);

    // The game's window host can close exactly the windows it has.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool StillHosted() => WindowHostCommands.CloseWindowCommand.CanExecute(box, (Noesis.UIElement)context);

    private static bool OnMainMenu()
    {
        try
        {
            return MenuUp();
        }
        catch (Exception)
        {
            return false;   // a game build without these views: no box
        }
    }

    // The start-up load screen is done and the main menu view exists, with no mission or campaign scene loaded.
    // LoadScreenView.Instance cannot tell it: the game sets it once and never clears it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool MenuUp() =>
        Singleton<UnitMetadataProvider>.InstanceExists() && Singleton<UnitMetadataProvider>.Instance.UnitData != null &&
        Singleton<LoadScreen>.InstanceExists() && Singleton<LoadScreen>.Instance.LoadText == "Done" &&
        MainMenuView.Instance != null &&
        !UnityEngine.SceneManagement.SceneManager.GetSceneByName("mission").isLoaded &&
        !UnityEngine.SceneManagement.SceneManager.GetSceneByName("linear-campaign").isLoaded;
}
