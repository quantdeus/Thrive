using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace QuantDeusOpenRouter;

/// <summary>
///   Loads and saves mod-owned beings without changing the original game data or saves.
/// </summary>
internal sealed class AgentStore
{
    private const string STORE_FILE = "user://quantdeus_openrouter_agents.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public List<AgentProfile> Load()
    {
        if (!FileAccess.FileExists(STORE_FILE))
            return new List<AgentProfile>();

        try
        {
            var json = FileAccess.GetFileAsString(STORE_FILE);
            return JsonSerializer.Deserialize<List<AgentProfile>>(json, JsonOptions) ??
                new List<AgentProfile>();
        }
        catch (Exception exception)
        {
            GD.PrintErr("Could not load QuantDeus agent store: ", exception.Message);
            return new List<AgentProfile>();
        }
    }

    public bool Save(IReadOnlyCollection<AgentProfile> profiles)
    {
        try
        {
            using var file = FileAccess.Open(STORE_FILE, FileAccess.ModeFlags.Write);
            if (file == null)
            {
                GD.PrintErr("Could not open QuantDeus agent store for writing: ", FileAccess.GetOpenError());
                return false;
            }

            file.StoreString(JsonSerializer.Serialize(profiles, JsonOptions));
            return true;
        }
        catch (Exception exception)
        {
            GD.PrintErr("Could not save QuantDeus agent store: ", exception.Message);
            return false;
        }
    }
}
