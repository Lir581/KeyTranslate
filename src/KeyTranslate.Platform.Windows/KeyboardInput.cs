using System.Runtime.InteropServices;

namespace KeyTranslate.Platform.Windows;

internal static class KeyboardInput
{
    public static readonly UIntPtr Signature = new(0x4B545254);

    private const uint InputKeyboard = 1;
    private const uint KeyEventExtended = 0x0001;
    private const uint KeyEventKeyUp = 0x0002;

    public static void Chord(params ushort[] keys)
    {
        var inputs = new Native.Input[keys.Length * 2];
        for (var i = 0; i < keys.Length; i++)
        {
            inputs[i] = Create(keys[i], keyUp: false);
            inputs[inputs.Length - 1 - i] = Create(keys[i], keyUp: true);
        }

        var sent = Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.Input>());
        if (sent != inputs.Length)
            throw new Core.UserFacingException("Windows blocked simulated key presses (the target app may be running as administrator).");
    }

    private static Native.Input Create(ushort vk, bool keyUp)
    {
        var flags = keyUp ? KeyEventKeyUp : 0;
        if (VirtualKeys.IsExtended(vk)) flags |= KeyEventExtended;
        return new Native.Input
        {
            Type = InputKeyboard,
            Data = new Native.InputUnion
            {
                Keyboard = new Native.KeyboardInput
                {
                    Vk = vk,
                    Scan = (ushort)Native.MapVirtualKey(vk, 0),
                    Flags = flags,
                    ExtraInfo = Signature,
                },
            },
        };
    }

    public static bool AnyModifierDown() =>
        IsDown(VirtualKeys.Control) || IsDown(VirtualKeys.Menu) || IsDown(VirtualKeys.Shift) || IsDown(VirtualKeys.LWin) || IsDown(VirtualKeys.RWin);

    private static bool IsDown(int vk) => (Native.GetAsyncKeyState(vk) & 0x8000) != 0;
}
