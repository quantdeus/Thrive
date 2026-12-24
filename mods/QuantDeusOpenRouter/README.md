# QuantDeus Adaptive Intelligence 0.50 for Thrive

A standalone C# code mod for Thrive 2.0.0.0. It connects to OpenRouter and provides four in-game tools:

1. General assistant chat.
2. A stage-aware adaptive director for all nine Thrive stages.
3. Persistent LLM-driven intelligent-being personas.
4. A prompt-driven content forge with validated, data-only behaviour rules.

## OpenRouter Auto Router

- Defaults to `openrouter/auto`.
- Accepts any compatible OpenRouter model slug through the model field.
- Uses the OpenAI-compatible Chat Completions endpoint.
- Displays the routed model returned by OpenRouter.
- Holds the API key in memory only. It is not written to the repository, agent store, or game save files.

## Multi-Stage Director 0.50

The director identifies the stage from the actual Thrive stage objects and adjusts its snapshot, prompt, and action allowlist.

| Thrive stage | Actual Thrive implementation | 0.50 behaviour |
|---|---|---|
| Microbe | `MicrobeStage` | LLM-guided movement, engulf toggle, toxin emission |
| Multicellular | `MicrobeStage` with a multicellular player species | Same microbe controller, labelled separately |
| Macroscopic | `MacroscopicStage` | Creature movement and swim/jump axis, inventory UI |
| Aware | `MacroscopicStage` with `MacroscopicSpeciesType.Aware` | Same macroscopic controller, inventory UI, stage-aware prompt |
| Awakening | `MacroscopicStage` with `MacroscopicSpeciesType.Awakened` | Same macroscopic controller, inventory and build-menu UI |
| Society | `SocietyStage` | Research screen and build-menu UI assistance |
| Industrial | `IndustrialStage` | Research screen and camera reset; industrial construction input is not implemented in the public player-input class |
| Space | `SpaceStage` | Research screen and camera reset |
| Ascension | `SpaceStage` with `Ascended == true` | Ascension-aware strategy assistance |

### How the director operates

- Requests decisions every 15 seconds in creature stages and every 45 seconds in strategy stages while enabled.
- Reads only a compact stage-specific snapshot and a bounded list of recent mod events.
- Validates every requested action against a stage-specific allowlist before applying it.
- Creature stages use the existing Thrive player input methods for movement and permitted actions.
- Strategy stages use exposed, non-destructive UI methods. The director does not spend resources, place buildings, choose technologies, issue fleet orders, or alter the ECS world autonomously.
- Strategy and macroscopic UI actions have a 40-second cooldown to avoid repeatedly opening and closing menus.
- The player can pause the director at any time. It automatically pauses when the scene changes.

**Important boundary:** "all nine stages" means all nine stages are recognised and receive stage-specific reasoning. It does not mean every stage has full autonomous gameplay control. Thrive's current mod API and player-input classes do not expose safe public actions for every strategic operation. The mod deliberately avoids inventing APIs or directly mutating simulation state.

## Intelligent Beings

- Create fictional intelligent-life profiles with name, species, role, personality, goals, backstory, and lore.
- Talk to them through the LLM.
- Each profile keeps trust, fear, curiosity, recent memories, and a current behaviour.
- During dialogue a being can add up to three new text entries per turn (lore, missions, encounters, codex entries, or species notes) and up to three adaptive behaviour rules.
- New content and rules are displayed in the dialogue and stored in that being's local profile.

**Scope:** these are mod-owned conversational beings, not yet native 3D NPCs or existing Thrive species. They influence their own persistent persona state and future responses. They do not yet drive the behaviour of actual world entities.

## Agent Content Forge

- Describe a being in natural language.
- The LLM returns a profile plus declarative behaviour rules.
- The mod validates each trigger, behaviour, and priority against an allowlist.
- Profiles and generated text content are saved locally in `user://quantdeus_openrouter_agents.json`.

Generated "scripts" are **data-only rules**, not arbitrary C#, GDScript, shell commands, or executable code. This allows agents to extend their own lore, missions, encounters, and behavioural priorities without executing model-generated source code inside the game.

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
4. Enable **QuantDeus Adaptive Intelligence 0.50** and restart Thrive.
5. Open **QuantDeus AI 0.50**, enter your OpenRouter key, and keep `openrouter/auto` as the model for automatic routing.

You can also set `OPENROUTER_API_KEY` before launching Thrive. The UI field will be prefilled from that environment variable.

## Privacy, cost, and safety

- Requests include only the prompt and the specific context described in each tab. The mod does not upload a save file.
- The director sends a compact stage snapshot plus recent mod events; it does not send the complete simulation.
- Agent profiles and generated content are saved locally. The API key is never included in those files.
- OpenRouter Auto Router has no separate router surcharge; each request is billed at the selected model's rate. Set an appropriate OpenRouter account budget and inspect the model shown after each response.
- The mod does not compile or execute LLM-generated source code. Generated behaviour rules are validated data.

The mod runs C# code inside the game process. Install it only from a source you trust.

## Compatibility and verification

- Manifest target: Thrive `2.0.0.0`.
- Version: `0.50`.
- This is a source release candidate. The code has been inspected against the Thrive source APIs, but it has not yet been compiled or manually tested in the Thrive game in the current environment.
- Thrive's internal stage classes and input methods can change between releases. Rebuild and retest against the exact game version you run.
