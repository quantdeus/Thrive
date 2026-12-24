# QuantDeus Adaptive Intelligence 0.30 for Thrive

A standalone C# mod for Thrive 2.0.0.0. It connects to OpenRouter and adds four in-game panels: assistant chat, adaptive microbe pilot, persistent intelligent-being personas, and a prompt-driven content forge.

## Features

### OpenRouter Auto Router

- Defaults to `openrouter/auto`.
- Accepts any compatible OpenRouter model slug through the model field.
- Uses the OpenAI-compatible Chat Completions endpoint.
- Shows the actual routed model returned by OpenRouter.
- Keeps the API key in memory only. It is not written to the repo, agent store, save files, or logs.

### Adaptive microbe pilot

- Listens to Thrive's mod events for player damage, microbe spawn/death, chunks, and toxin emission.
- Reads the player microbe's position, health, movement direction, state, and toxin cooldown.
- Requests one bounded decision every 12 seconds while enabled.
- Applies only validated movement values through Thrive's existing `PlayerMicrobeInput` and allows two existing actions: toggle engulf and emit toxin.
- Stops on scene changes and can be paused at any time.

**Scope:** this first adaptive director controls the player's microbe in Microbe Stage. It does not replace Thrive's internal AI for other organisms, modify auto-evo, or directly rewrite the ECS world. Other creatures remain controlled by Thrive's simulation systems.

### Intelligent beings

- Create fictional intelligent-life profiles with name, species, role, personality, goals, backstory, and lore.
- Talk to them through the LLM.
- Each profile has persistent trust, fear, curiosity, memories, and a current behaviour.
- Those state values and memories are sent back in later turns, so the being's responses and declared behaviour evolve with the conversation.
- When asked, a being can add up to three new text entries per turn (lore, missions, encounters, codex entries, or species notes) and up to three adaptive behaviour rules. New entries are displayed in the dialogue and stored in that being's local profile.

**Scope:** these are mod-owned conversational beings, not yet native 3D NPCs or existing Thrive species. Thrive's public mod interface currently exposes stage and microbe events, not a stable general-purpose NPC dialogue/behaviour API.

### Agent Content Forge

- Describe a being in natural language.
- The LLM returns a profile plus up to 12 declarative behaviour rules.
- The mod validates each trigger, behaviour, and priority against an allowlist.
- Profiles are saved locally in `user://quantdeus_openrouter_agents.json` and appear in the Intelligent Beings tab.

The generated "scripts" are **data-only rules**, not arbitrary C#, GDScript, shell commands, or executable code. This lets an agent add persistent content and behavioural instructions without allowing model output to execute arbitrary code inside the game.

## Build

The mod targets the same .NET runtime and game assemblies as the current `quantdeus/Thrive` source tree.

1. Build Thrive once using its matching Godot .NET version so these assemblies exist:
   - `.godot/mono/temp/bin/Debug/GodotSharp.dll`
   - `.godot/mono/temp/bin/Debug/Thrive.dll`
   - `.godot/mono/temp/bin/Debug/Arch.dll`

2. From the repository root, build the mod:

   ```sh
   dotnet build mods/QuantDeusOpenRouter/QuantDeusOpenRouter.csproj --configuration Release
   ```

3. The assembly is generated at:

   ```
   mods/QuantDeusOpenRouter/bin/Release/net11.0/QuantDeusOpenRouter.dll
   ```

## Install

1. In Thrive's Mod Manager, create a mod folder named `QuantDeusOpenRouter`.
2. Copy `thrive_mod.json` into that folder.
3. Copy the built `QuantDeusOpenRouter.dll` while preserving the relative `bin/Release/net11.0/` path.
4. Enable **QuantDeus Adaptive Intelligence** and restart Thrive.
5. Open **QuantDeus AI 0.30**, enter your OpenRouter key, and keep `openrouter/auto` as the model for automatic routing.

You can also set `OPENROUTER_API_KEY` before launching Thrive. The UI field will be prefilled from that environment variable.

## Privacy, cost, and safety

- Requests include the prompt and the specific context described in each tab. The mod does not upload a save file.
- The director sends a compact player-microbe snapshot plus recent mod events; it does not send the complete simulation.
- Agent profiles are saved locally. The API key is never included in those files.
- OpenRouter Auto Router has no separate router surcharge; each request is billed at the selected model's rate. Set an appropriate OpenRouter account budget and inspect the model shown after each response.
- The mod does not compile or execute LLM-generated source code. All generated behaviour rules are validated data.

The mod runs C# code inside the game process. Install it only from a source you trust.

## Compatibility and verification

- Manifest target: Thrive `2.0.0.0`.
- This is a source release candidate. It has not yet been compiled or manually tested in the Thrive game in the current environment.
- Thrive's mod interface and internal stage classes can change between releases. Rebuild and retest against the exact game version you run.
