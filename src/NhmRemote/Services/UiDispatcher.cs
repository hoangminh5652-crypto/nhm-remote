using System.Windows.Forms;

namespace NhmRemote.Services;

/// <summary>
/// Chuyen mot so thao tac (Clipboard, tao Form) ve dung luong STA cua UI thread,
/// vi cac request web den tren ThreadPool (MTA) khong goi truc tiep duoc Clipboard.
/// </summary>
public static class UiDispatcher
{
    private static Control? _control;

    public static void Initialize(Control control) => _control = control;

    public static T Invoke<T>(Func<T> func)
    {
        var control = _control;
        if (control is { IsHandleCreated: true } && control.InvokeRequired)
            return (T)control.Invoke(func);
        return func();
    }

    public static void Invoke(Action action)
    {
        var control = _control;
        if (control is { IsHandleCreated: true } && control.InvokeRequired)
            control.Invoke(action);
        else
            action();
    }
}
