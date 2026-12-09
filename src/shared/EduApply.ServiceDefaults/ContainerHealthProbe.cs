namespace EduApply.ServiceDefaults;

public static class ContainerHealthProbe
{
    public static async Task<bool> TryRunAsync(string[] args)
    {
        if (!args.Contains("--health-check")) return false;
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
        try
        {
            using var result = await client.GetAsync("http://127.0.0.1:8080/health/ready");
            Environment.ExitCode = result.IsSuccessStatusCode ? 0 : 1;
        }
        catch (HttpRequestException) { Environment.ExitCode = 1; }
        catch (OperationCanceledException) { Environment.ExitCode = 1; }
        return true;
    }
}
