using System;
using System.Collections.Generic;

namespace QuantDeusOpenRouter;

/// <summary>
///   A mod-owned intelligent lifeform profile with persistent conversational state.
/// </summary>
public sealed class AgentProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Unnamed being";
    public string Species { get; set; } = "Unknown species";
    public string Role { get; set; } = "Explorer";
    public string Personality { get; set; } = "Curious";
    public string Goals { get; set; } = "Understand the world";
    public string Backstory { get; set; } = string.Empty;
    public string CurrentAction { get; set; } = "observe";
    public string Lore { get; set; } = string.Empty;
    public float Trust { get; set; }
    public float Fear { get; set; }
    public float Curiosity { get; set; } = 50;
    public List<string> Memories { get; set; } = new();
    public List<AgentRule> Rules { get; set; } = new();
    public List<AgentContentItem> GeneratedContent { get; set; } = new();
}

/// <summary>
///   Declarative agent rule. It is data, not executable C# or GDScript.
/// </summary>
public sealed class AgentRule
{
    public string Trigger { get; set; } = "player_communicates";
    public string Behaviour { get; set; } = "communicate";
    public int Priority { get; set; } = 1;
}

/// <summary>
///   A safe, text-only content item created by an agent.
/// </summary>
public sealed class AgentContentItem
{
    public string Kind { get; set; } = "codex_entry";
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
///   JSON response expected from the LLM for one agent dialogue turn.
/// </summary>
internal sealed class AgentTurn
{
    public string Say { get; set; } = string.Empty;
    public string NextAction { get; set; } = "observe";
    public int TrustDelta { get; set; }
    public int FearDelta { get; set; }
    public int CuriosityDelta { get; set; }
    public string Memory { get; set; } = string.Empty;
    public List<AgentRule> AddRules { get; set; } = new();
    public List<AgentContentItem> AddedContent { get; set; } = new();
}

/// <summary>
///   JSON response expected when the content forge creates a new being.
/// </summary>
internal sealed class AgentBlueprint
{
    public string Name { get; set; } = "New being";
    public string Species { get; set; } = "Unknown species";
    public string Role { get; set; } = "Explorer";
    public string Personality { get; set; } = "Curious";
    public string Goals { get; set; } = "Explore";
    public string Backstory { get; set; } = string.Empty;
    public string Lore { get; set; } = string.Empty;
    public List<AgentRule> Rules { get; set; } = new();
}

/// <summary>
///   JSON response for a bounded microbe autopilot decision.
/// </summary>
internal sealed class DirectorDecision
{
    public float Forward { get; set; }
    public float Strafe { get; set; }
    public float LookX { get; set; }
    public float LookZ { get; set; } = -1;
    public float Vertical { get; set; }
    public string Intent { get; set; } = "observe";
    public string Reason { get; set; } = string.Empty;
    public string Action { get; set; } = "none";
}
