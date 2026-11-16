using BlackKnights.Core.Content;
using BlackKnights.Terminal;
using Terminal.Gui;

if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.Error.WriteLine("Uruchom Black Knights w interaktywnym terminalu.");
    return 1;
}

var catalog = ContentCatalog.LoadBuiltIn();
var replayDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "BlackKnights.Console", "Replays");
var replays = new ReplayLibrary(replayDirectory);
Application.Init();
try
{
    using var screen = new GameScreen();
    using var controller = new GameController(catalog, screen, replays);
    screen.HandleKey = controller.Handle;
    controller.ShowHome();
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
