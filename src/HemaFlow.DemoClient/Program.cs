using HemaFlow.DemoClient;

var address = new Uri(args.FirstOrDefault() ?? "http://localhost:5246");

try
{
    var scenarios = new Scenarios(
        new ApiClient(address),
        await ApiClient.LoginAsync(address, "laborant1.ba@hemaflow.local"),
        await ApiClient.LoginAsync(address, "laborant2.ba@hemaflow.local"),
        await ApiClient.LoginAsync(address, "nemocnica.ba@hemaflow.local"),
        await ApiClient.LoginAsync(address, "nemocnica.mt@hemaflow.local"));

    await scenarios.ForbiddenAccessAsync();
    await scenarios.SimultaneousEditAsync();
    await scenarios.LastUnitAsync();
    await scenarios.ReconnectAsync();

    Console.WriteLine($"\n{(scenarios.Failures == 0 ? "All steps passed." : $"Failed steps: {scenarios.Failures}")}");
    return scenarios.Failures == 0 ? 0 : 1;
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"The API at {address} is not available. Start it first. ({ex.Message})");
    return 1;
}