using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace QuantDeusOpenRouter;

/// <summary>
///   Adds a small OpenRouter-powered assistant panel to Thrive scenes.
/// </summary>
/// <remarks>
///   The first version is deliberately read-only: it sends the player's prompt and the current scene name.
///   It does not read save files, inspect simulation entities, or issue gameplay commands.
/// </remarks>
public sealed class QuantDeusOpenRouterMod : IMod
{
    private const string API_ENDPOINT = "https://openrouter.ai/api/v1/chat/completions";
    private const string DEFAULT_MODEL = "openrouter/free";
    private const string OVERLAY_NAME = "QuantDeusOpenRouterOverlay";

    private const string SYSTEM_PROMPT =
        "Ты — QuantDeus AI Assistant, помощник внутри игры Thrive. " +
        "Помогай разбираться в эволюции, экологии и игровых механиках. " +
        "Отделяй проверенные сведения от гипотез и не выдумывай состояние игрового мира. " +
        "Тебе передаётся только название текущей сцены и текст вопроса игрока; " +
        "ты не видишь сохранения, параметры организмов или симуляцию в реальном времени. " +
        "Не утверждай, что можешь управлять игрой. Отвечай по-русски, если игрок не попросил другой язык.";

    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(90),
    };

    private IModInterface? modInterface;
    private CanvasLayer? activeOverlay;
    private LineEdit? apiKeyInput;
    private LineEdit? modelInput;
    private TextEdit? promptInput;
    private TextEdit? responseOutput;
    private Label? statusLabel;
    private Button? sendButton;
    private string sessionApiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? string.Empty;
    private string selectedModel = DEFAULT_MODEL;

    /// <inheritdoc/>
    public bool Initialize(IModInterface modInterface, ModInfo currentModInfo)
    {
        this.modInterface = modInterface;
        modInterface.OnSceneChanged += OnSceneChanged;

        GD.Print("QuantDeus OpenRouter Assistant loaded");
        return true;
    }

    /// <inheritdoc/>
    public bool Unload()
    {
        if (modInterface != null)
            modInterface.OnSceneChanged -= OnSceneChanged;

        if (activeOverlay != null && GodotObject.IsInstanceValid(activeOverlay))
            activeOverlay.QueueFree();

        activeOverlay = null;
        ClearControlReferences();
        sessionApiKey = string.Empty;
        selectedModel = DEFAULT_MODEL;
        modInterface = null;
        return true;
    }

    /// <inheritdoc/>
    public void CanAttachNodes(Node currentScene)
    {
        AttachOverlay(currentScene);
    }

    private void OnSceneChanged(Node newScene)
    {
        activeOverlay = null;
        ClearControlReferences();
        AttachOverlay(newScene);
    }

    private void AttachOverlay(Node scene)
    {
        if (!GodotObject.IsInstanceValid(scene))
            return;

        if (scene.GetNodeOrNull<CanvasLayer>(OVERLAY_NAME) != null)
            return;

        var canvasLayer = new CanvasLayer
        {
            Name = OVERLAY_NAME,
            Layer = 100,
        };

        scene.AddChild(canvasLayer);
        activeOverlay = canvasLayer;

        var root = new Control
        {
            Name = "OverlayRoot",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        canvasLayer.AddChild(root);

        var toggleButton = new Button
        {
            Name = "ToggleAssistant",
            Text = "QuantDeus AI",
            Position = new Vector2(22, 22),
            Size = new Vector2(150, 42),
        };
        root.AddChild(toggleButton);

        var panel = new PanelContainer
        {
            Name = "AssistantPanel",
            Position = new Vector2(22, 72),
            Size = new Vector2(540, 570),
            CustomMinimumSize = new Vector2(540, 570),
            Visible = true,
        };
        root.AddChild(panel);

        var layout = new VBoxContainer
        {
            Name = "AssistantLayout",
        };
        panel.AddChild(layout);

        layout.AddChild(new Label
        {
            Text = "QuantDeus OpenRouter Assistant",
        });

        layout.AddChild(new Label
        {
            Text = "Ключ OpenRouter API (только на время сессии)",
        });

        apiKeyInput = new LineEdit
        {
            Name = "ApiKey",
            Secret = true,
            PlaceholderText = "sk-or-v1-…",
            Text = sessionApiKey,
            CustomMinimumSize = new Vector2(0, 36),
        };
        layout.AddChild(apiKeyInput);

        layout.AddChild(new Label
        {
            Text = "Идентификатор модели",
        });

        modelInput = new LineEdit
        {
            Name = "Model",
            Text = selectedModel,
            PlaceholderText = "например, openai/gpt-5.2",
            CustomMinimumSize = new Vector2(0, 36),
        };
        layout.AddChild(modelInput);

        layout.AddChild(new Label
        {
            Text = "Вопрос",
        });

        promptInput = new TextEdit
        {
            Name = "Prompt",
            PlaceholderText = "Спроси об эволюции, экологии или механиках Thrive…",
            CustomMinimumSize = new Vector2(0, 105),
        };
        layout.AddChild(promptInput);

        sendButton = new Button
        {
            Name = "Send",
            Text = "Отправить в OpenRouter",
            CustomMinimumSize = new Vector2(0, 40),
        };
        sendButton.Pressed += SendPrompt;
        layout.AddChild(sendButton);

        statusLabel = new Label
        {
            Name = "Status",
            Text = "Готово. Игровые данные автоматически не отправляются.",
        };
        layout.AddChild(statusLabel);

        responseOutput = new TextEdit
        {
            Name = "Response",
            Editable = false,
            CustomMinimumSize = new Vector2(0, 215),
            PlaceholderText = "Ответ модели появится здесь.",
        };
        layout.AddChild(responseOutput);

        toggleButton.Pressed += () => panel.Visible = !panel.Visible;
    }

    private async void SendPrompt()
    {
        var key = apiKeyInput?.Text.Trim() ?? string.Empty;
        var model = modelInput?.Text.Trim() ?? string.Empty;
        var prompt = promptInput?.Text.Trim() ?? string.Empty;

        var output = responseOutput;
        var status = statusLabel;
        var button = sendButton;

        if (string.IsNullOrWhiteSpace(key))
        {
            SetStatus(status, "Сначала укажи ключ OpenRouter API.");
            return;
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            SetStatus(status, "Укажи идентификатор модели.");
            return;
        }

        if (string.IsNullOrWhiteSpace(prompt))
        {
            SetStatus(status, "Сначала напиши вопрос.");
            return;
        }

        sessionApiKey = key;
        selectedModel = model;

        if (button != null && GodotObject.IsInstanceValid(button))
            button.Disabled = true;

        SetStatus(status, "Отправляю запрос в OpenRouter…");

        try
        {
            var sceneName = modInterface?.CurrentScene?.Name.ToString() ?? "Unknown";
            var userMessage =
                $"Текущая сцена Thrive: {sceneName}\n" +
                "Параметры симуляции, сохранение и другие игровые данные не передаются.\n\n" +
                prompt;

            var requestBody = new
            {
                model,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = SYSTEM_PROMPT,
                    },
                    new
                    {
                        role = "user",
                        content = userMessage,
                    },
                },
                max_tokens = 900,
                stream = false,
            };

            using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            using var request = new HttpRequestMessage(HttpMethod.Post, API_ENDPOINT);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            using var response = await HttpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseContentRead,
                cancellation.Token);

            var responseBody = await response.Content.ReadAsStringAsync(cancellation.Token);

            if (!response.IsSuccessStatusCode)
            {
                var detail = ExtractError(responseBody);
                throw new InvalidOperationException(
                    $"OpenRouter вернул HTTP {(int)response.StatusCode}: {detail}");
            }

            var answer = ExtractAssistantAnswer(responseBody);

            if (string.IsNullOrWhiteSpace(answer))
                throw new InvalidOperationException("OpenRouter вернул пустой ответ.");

            SetOutput(output, answer);
            SetStatus(status, $"Готово • {model}");
        }
        catch (OperationCanceledException)
        {
            SetStatus(status, "Время ожидания истекло (90 секунд).");
        }
        catch (Exception exception)
        {
            GD.PrintErr("QuantDeus OpenRouter request failed: ", exception.Message);
            SetStatus(status, $"Ошибка: {exception.Message}");
        }
        finally
        {
            if (button != null && GodotObject.IsInstanceValid(button))
                button.Disabled = false;
        }
    }

    private static string ExtractAssistantAnswer(string responseBody)
    {
        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        if (!root.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("В ответе API отсутствует массив choices.");
        }

        var message = choices[0].GetProperty("message");

        if (!message.TryGetProperty("content", out var content))
            throw new InvalidOperationException("В ответе API отсутствует текст сообщения.");

        return content.ValueKind == JsonValueKind.String ? content.GetString() ?? string.Empty : content.ToString();
    }

    private static string ExtractError(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);

            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? error.ToString();
            }
        }
        catch (JsonException)
        {
            // The service may return a non-JSON error page.
        }

        return responseBody.Length <= 700 ? responseBody : responseBody[..700];
    }

    private static void SetStatus(Label? label, string message)
    {
        if (label != null && GodotObject.IsInstanceValid(label))
            label.Text = message;
    }

    private static void SetOutput(TextEdit? output, string message)
    {
        if (output != null && GodotObject.IsInstanceValid(output))
            output.Text = message;
    }

    private void ClearControlReferences()
    {
        apiKeyInput = null;
        modelInput = null;
        promptInput = null;
        responseOutput = null;
        statusLabel = null;
        sendButton = null;
    }
}
