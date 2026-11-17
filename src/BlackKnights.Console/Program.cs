using System.Globalization;
using BlackKnights.Core.Content;
using BlackKnights.Terminal;
using Terminal.Gui;

if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.Error.WriteLine("Run Black Knights in an interactive terminal.");
    return 1;
}

// Numbers like "1.4s" look the same on every system locale.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var catalog = ContentCatalog.LoadBuiltIn();
var dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlackKnights.Console");
var data = UserData.Load(Path.Combine(dataDirectory, "settings.json"));
var replays = new ReplayLibrary(Path.Combine(dataDirectory, "Replays"));
Application.Init();
try
{
    using var screen = new GameScreen();
    using var controller = new GameController(catalog, screen, replays, data);
    screen.HandleKey = controller.Handle;
    controller.Start();
    Application.MainLoop.AddTimeout(TimeSpan.FromMilliseconds(40), _ =>
    {
        controller.Update();
        return true;
    });
    Application.Run(screen);
}
finally
{
    Application.Shutdown();
}

return 0;
