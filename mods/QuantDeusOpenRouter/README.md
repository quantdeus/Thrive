# QuantDeus OpenRouter Assistant for Thrive

A standalone C# code mod that adds a small assistant panel to Thrive and sends the player's question to OpenRouter.

## What this first version does

- Adds a **QuantDeus AI** toggle and chat panel to Thrive scenes.
- Lets the player enter an OpenRouter API key and a model ID.
- Uses `openrouter/free` as the initial model ID; it can be replaced with any compatible model slug.
- Sends one user prompt at a time to `POST https://openrouter.ai/api/v1/chat/completions`.
- Shows the model response in the panel.

## Privacy and safety

- The API key is kept in memory for the current game session. The mod does not write it to a file, save it in the repository, or print it to the log.
- The key is sent only as the OpenRouter Bearer authorization header.
- The request contains the current scene name and the text entered by the player.
- The mod does **not** read save files, inspect organisms or simulation entities, collect telemetry, or execute model-generated gameplay actions.
- Each request is a separate chat turn; this version does not persist conversation history.
- Model use may incur charges depending on the selected model and the user's OpenRouter account. Set a spending limit for the API key in OpenRouter.

The mod runs C# code inside the game process. Install it only from a source you trust.

## Build

This project targets the same .NET runtime and references the generated game assemblies for the current `quantdeus/Thrive` source tree.

1. Build or export Thrive once with the matching Godot .NET version so the assemblies exist under `.godot/mono/temp/bin/Debug/`.
2. From the repository root, build the mod:

   ```sh
   dotnet build mods/QuantDeusOpenRouter/QuantDeusOpenRouter.csproj --configuration Release
   ```

3. The mod assembly is generated at:

   ```
   mods/QuantDeusOpenRouter/bin/Release/net11.0/QuantDeusOpenRouter.dll
   ```

## Install

1. Open Thrive's Mod Manager and use its **New** action to create a mod folder named `QuantDeusOpenRouter`.
2. Copy this folder's `thrive_mod.json` into that mod folder.
3. Copy the built `bin/Release/net11.0/QuantDeusOpenRouter.dll` to the matching relative `bin/Release/net11.0/` path inside the mod folder.
4. Enable **QuantDeus OpenRouter Assistant** in the Mod Manager and restart Thrive.
5. Open the **QuantDeus AI** panel, paste your OpenRouter key, choose a model, and send a test prompt.

You can also set `OPENROUTER_API_KEY` in the environment before launching Thrive; the field will be prefilled from that variable. The field itself is never saved by the mod.

## Current limitations

- This is a chat companion, not an autonomous player-cell controller.
- It currently adds only the active scene name as game context. It does not yet read live gameplay state.
- The panel is constructed in C# and does not require a custom scene or a GDScript attachment.
- Thrive's mod API and generated assembly paths can change between releases. The manifest currently targets Thrive `2.0.0.0`; update and retest it for later versions.
