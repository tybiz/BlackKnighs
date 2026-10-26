namespace BlackKnights.Application.Features.Users;

internal static class EmailDispatch
{
    // The email service logs failures; a failed send must not fail the request or reveal whether the account exists.
    public static async Task TrySendAsync(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception)
        {
        }
    }
}
