using System.Text.Json.Nodes;

namespace HemaFlow.DemoClient;

public sealed class Scenarios(ApiClient anonymous, ApiClient lab1, ApiClient lab2, ApiClient hospitalBratislava,
    ApiClient hospitalMartin)
{
    private const int MaxRaceRounds = 20;
    private const int MaxQuantity = 20;

    public int Failures { get; private set; }

    public async Task ForbiddenAccessAsync()
    {
        Title("1. Forbidden access");
        var id = await CreateRequestAsync(hospitalBratislava, 1);
        try
        {
            var noToken = await anonymous.GetAsync("/api/donors");
            Check("Request without a token", "401 UNAUTHORIZED", noToken);

            var donors = await hospitalBratislava.GetAsync("/api/donors");
            Check("Hospital reads donors", "403 FORBIDDEN", donors);

            var allocation = await hospitalBratislava.PostAsync($"/api/blood-requests/{id}/allocation");
            Check("Hospital allocates blood to its own request", "403 FORBIDDEN", allocation);

            var foreign = await hospitalMartin.PostAsync($"/api/blood-requests/{id}/cancellation");
            Check("Hospital cancels a request of another hospital", "404 NOT_FOUND", foreign);

            Check("The request is unchanged", "New", await StatusAsync(id));
        }
        finally
        {
            await CancelAsync(id);
        }
    }

    public async Task SimultaneousEditAsync()
    {
        Title("2. Two users edit the same donor at the same time");
        var path = await CreateDonorAsync();
        try
        {
            var seenByLab1 = await lab1.GetAsync(path);
            var seenByLab2 = await lab2.GetAsync(path);
            Check("Both load the same version", seenByLab1.ETag, seenByLab2.ETag);

            var replies = await Task.WhenAll(
                lab1.PutAsync(path, With(seenByLab1, "email", "lab1@example.com"), seenByLab1.ETag),
                lab2.PutAsync(path, With(seenByLab2, "firstName", "Lab2"), seenByLab2.ETag));
            Print("Lab technician 1", replies[0]);
            Print("Lab technician 2", replies[1]);
            Check("Saved changes", 1, replies.Count(r => r.Status == 200));
            Check("Reported conflicts", 1, replies.Count(IsConflict));

            var lab1Lost = IsConflict(replies[0]);
            var loser = lab1Lost ? lab1 : lab2;
            var current = await loser.GetAsync(path);
            var repeated = await loser.PutAsync(path,
                lab1Lost ? With(current, "email", "lab1@example.com") : With(current, "firstName", "Lab2"),
                current.ETag);
            Check("The loser reloads the donor and repeats the change", "200", repeated);
            Check("Change of lab technician 1 is kept", "lab1@example.com", repeated.Body!["email"]);
            Check("Change of lab technician 2 is kept", "Lab2", repeated.Body!["firstName"]);

            await PrintHistoryAsync(path);
        }
        finally
        {
            await lab1.DeleteAsync(path);
        }
    }

    public async Task LastUnitAsync()
    {
        Title("3. Two users want the last O- unit");
        var blockers = new List<int>();
        try
        {
            var free = await CountFreeUnitsAsync();
            if (free == 0) throw new InvalidOperationException("There is no O- red cell unit left in Bratislava.");
            while (free > 1)
            {
                var id = await CreateRequestAsync(hospitalBratislava, Math.Min(free - 1, MaxQuantity));
                blockers.Add(id);
                await lab1.PostAsync($"/api/blood-requests/{id}/allocation");
                free = await CountFreeUnitsAsync();
            }
            Check("Free O- units", 1, free);

            var taken = false;
            for (var round = 1; round <= MaxRaceRounds && !taken; round++) taken = await RaceAsync(round);
            Check("The loser was told that the unit is taken", true, taken);
        }
        finally
        {
            foreach (var id in blockers) await CancelAsync(id);
        }
    }

    public async Task ReconnectAsync()
    {
        Title("4. Client synchronizes after a lost connection");
        var path = await CreateDonorAsync();
        try
        {
            var local = await lab2.GetAsync(path);
            lab2.Connected = false;
            Check("Lab technician 2 saves while offline", "The client is offline.",
                await ErrorOfAsync(() => lab2.PutAsync(path, With(local, "firstName", "Lab2"), local.ETag)));

            var other = await lab1.PutAsync(path, With(local, "email", "lab1@example.com"), local.ETag);
            Check("Lab technician 1 changes the donor meanwhile", "200", other);

            lab2.Connected = true;
            var stale = await lab2.PutAsync(path, With(local, "firstName", "Lab2"), local.ETag);
            Check("Lab technician 2 is back and sends the old version", "409 STALE_VERSION", stale);

            local = await lab2.GetAsync(path);
            Check("The client loads the current version", other.ETag, local.ETag);
            Check("It now sees the change of lab technician 1", "lab1@example.com", local.Body!["email"]);

            var saved = await lab2.PutAsync(path, With(local, "firstName", "Lab2"), local.ETag);
            Check("Lab technician 2 repeats the change", "200", saved);
            Check("Nothing was lost", "lab1@example.com", saved.Body!["email"]);
        }
        finally
        {
            lab2.Connected = true;
            await lab1.DeleteAsync(path);
        }
    }

    private async Task<bool> RaceAsync(int round)
    {
        int[] ids = [await CreateRequestAsync(hospitalBratislava, 1), await CreateRequestAsync(hospitalMartin, 1)];
        try
        {
            var replies = await Task.WhenAll(
                lab1.PostAsync($"/api/blood-requests/{ids[0]}/allocation"),
                lab2.PostAsync($"/api/blood-requests/{ids[1]}/allocation"));
            string?[] statuses = [await StatusAsync(ids[0]), await StatusAsync(ids[1])];
            Print($"Round {round}, lab technician 1", $"{replies[0]}, request is {statuses[0]}");
            Print($"Round {round}, lab technician 2", $"{replies[1]}, request is {statuses[1]}");
            Check("Requests that got the unit", 1, statuses.Count(s => s == "Allocated"));

            var loser = Array.FindIndex(replies, r => r.Code == "BLOOD_UNIT_TAKEN");
            if (loser < 0) return false;

            await lab1.PostAsync($"/api/blood-requests/{ids[loser]}/allocation");
            Check("The loser repeats the allocation, no unit is left", "OnHold", await StatusAsync(ids[loser]));
            return true;
        }
        finally
        {
            foreach (var id in ids) await CancelAsync(id);
        }
    }

    private async Task<int> CountFreeUnitsAsync()
    {
        var reply = await lab1.GetAsync(
            "/api/blood-units?bloodGroup=O-&componentType=RedCells&status=Available&pageSize=100");
        return reply.Body!["items"]!.AsArray().Count(unit => !(bool)unit!["isExpired"]!);
    }

    private static async Task<int> CreateRequestAsync(ApiClient hospital, int quantity)
    {
        var reply = await hospital.PostAsync("/api/blood-requests", new
        {
            componentType = "RedCells", patientBloodGroup = "O-", quantity, priority = "Urgent", note = "Demo client"
        });
        return (int)Created(reply)["id"]!;
    }

    private async Task<string> CreateDonorAsync()
    {
        var reply = await lab1.PostAsync("/api/donors", new
        {
            firstName = "Demo", lastName = $"Client{DateTime.UtcNow.Ticks}", dateOfBirth = "1990-01-01",
            bloodGroup = "A+", email = "demo@example.com"
        });
        return $"/api/donors/{Created(reply)["id"]}";
    }

    private static JsonNode Created(Reply reply) =>
        reply.Status == 201 ? reply.Body! : throw new InvalidOperationException($"Record was not created: {reply}");

    private async Task<string?> StatusAsync(int requestId) =>
        (string?)(await lab1.GetAsync($"/api/blood-requests/{requestId}")).Body!["status"];

    private Task<Reply> CancelAsync(int requestId) =>
        lab1.PostAsync($"/api/blood-requests/{requestId}/cancellation");

    private static JsonNode With(Reply loaded, string field, string value)
    {
        var copy = loaded.Body!.DeepClone();
        copy[field] = value;
        return copy;
    }

    private static bool IsConflict(Reply reply) =>
        reply is { Status: 409, Code: "STALE_VERSION" or "CONCURRENT_UPDATE" };

    private static async Task<string> ErrorOfAsync(Func<Task> action)
    {
        try
        {
            await action();
            return "no error";
        }
        catch (HttpRequestException ex)
        {
            return ex.Message;
        }
    }

    private async Task PrintHistoryAsync(string path)
    {
        var history = await lab1.GetAsync($"{path}/history");
        foreach (var entry in history.Body!["items"]!.AsArray().Where(e => (string?)e!["action"] == "Updated"))
        foreach (var change in entry!["changes"]!.AsArray())
            Print($"History, {entry["changedByEmail"]}",
                $"{change!["field"]}: {change["oldValue"]} -> {change["newValue"]}");
    }

    private static void Title(string text) => Console.WriteLine($"\n{text}");

    private static void Print(string step, object? value) => Console.WriteLine($"       {step}: {value}");

    private void Check(string step, object? expected, object? actual)
    {
        var passed = $"{expected}" == $"{actual}";
        if (!passed) Failures++;
        Console.WriteLine(passed
            ? $"  OK   {step}: {actual}"
            : $"  FAIL {step}: expected {expected}, got {actual}");
    }
}