using Velopack;

namespace TimeLog;

/// <summary>
/// The entry point. WPF would generate a Main of its own, but Velopack must run first thing at start-up: when the
/// installer or an update starts the app with special arguments, Run() does its job and exits before any window opens.
/// </summary>
public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build().SetArgs(args).Run();   // must run before anything else
        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
