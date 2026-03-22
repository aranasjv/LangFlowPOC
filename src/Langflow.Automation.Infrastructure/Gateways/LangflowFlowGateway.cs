using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Langflow.Automation.Application.Abstractions;
using Langflow.Automation.Domain.Common;
using Langflow.Automation.Domain.Flows;
using Langflow.Automation.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace Langflow.Automation.Infrastructure.Gateways;

internal sealed class LangflowFlowGateway(
    HttpClient httpClient,
    IOptionsMonitor<LangflowGatewayOptions> options) : ILangflowFlowGateway
{
    public async Task<IReadOnlyList<AutomationFlow>> ListFlowsAsync(
        bool includeExamples,
        CancellationToken cancellationToken)
    {
        var removeExamples = includeExamples ? "false" : "true";
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/v1/flows/?get_all=true&remove_example_flows={removeExamples}");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(request);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Langflow list flows failed with {(int)response.StatusCode}: {body}");
        }

        using var json = JsonDocument.Parse(body);
        var flows = ParseFlowList(json.RootElement);
        var exampleIds = await GetExampleFlowIdsAsync(cancellationToken);

        var normalized = flows
            .Select(flow => flow with { IsExample = exampleIds.Contains(flow.Id) })
            .ToList();

        if (!includeExamples)
        {
            normalized = normalized.Where(flow => !flow.IsExample).ToList();
        }

        return normalized.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<OperationResult<AutomationFlow>> CreateFlowAsync(
        CreateFlowCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
        {
            return OperationResult<AutomationFlow>.Fail("Flow name is required.");
        }

        var payload = new
        {
            name = command.Name.Trim(),
            description = command.Description?.Trim()
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/flows/");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(request);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return OperationResult<AutomationFlow>.Fail($"Langflow create flow failed with {(int)response.StatusCode}: {body}");
        }

        using var json = JsonDocument.Parse(body);
        var flow = ParseFlow(json.RootElement);
        return flow is null
            ? OperationResult<AutomationFlow>.Fail("Langflow created flow but payload was not parseable.")
            : OperationResult<AutomationFlow>.Ok("Flow created successfully.", flow);
    }

    public async Task<OperationResult<AutomationFlow>> CloneFromTemplateAsync(
        CloneFlowFromTemplateCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.TemplateFlowId))
        {
            return OperationResult<AutomationFlow>.Fail("Template flow ID is required.");
        }

        var exampleIds = await GetExampleFlowIdsAsync(cancellationToken);
        if (exampleIds.Contains(command.TemplateFlowId))
        {
            return OperationResult<AutomationFlow>.Fail(
                "Selected template is a built-in Langflow example. " +
                "Create your own team template flow first, then clone from that flow.");
        }

        var readTemplate = await ReadTemplateJsonAsync(command.TemplateFlowId, cancellationToken);
        if (!readTemplate.Success || string.IsNullOrWhiteSpace(readTemplate.TemplateJson))
        {
            return OperationResult<AutomationFlow>.Fail(readTemplate.Error ?? "Template read failed.");
        }

        using var templateJson = JsonDocument.Parse(readTemplate.TemplateJson);
        var root = templateJson.RootElement;
        var templateName = ReadString(root, "name") ?? "Template";

        object? dataObject = null;
        if (root.TryGetProperty("data", out var dataElement))
        {
            dataObject = JsonSerializer.Deserialize<object>(dataElement.GetRawText());
        }

        var payload = new Dictionary<string, object?>
        {
            ["name"] = string.IsNullOrWhiteSpace(command.Name)
                ? $"{templateName} Copy {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}"
                : command.Name.Trim(),
            ["description"] = string.IsNullOrWhiteSpace(command.Description)
                ? ReadString(root, "description")
                : command.Description.Trim(),
            ["data"] = dataObject
        };

        var folderId = ReadString(root, "folder_id") ?? ReadString(root, "folderId");
        if (!string.IsNullOrWhiteSpace(folderId))
        {
            payload["folder_id"] = folderId;
        }

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "api/v1/flows/");
        createRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(createRequest);
        createRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var createResponse = await httpClient.SendAsync(createRequest, cancellationToken);
        var createBody = await createResponse.Content.ReadAsStringAsync(cancellationToken);
        if (!createResponse.IsSuccessStatusCode)
        {
            return OperationResult<AutomationFlow>.Fail(
                $"Template clone failed with {(int)createResponse.StatusCode}: {createBody}");
        }

        using var createdJson = JsonDocument.Parse(createBody);
        var created = ParseFlow(createdJson.RootElement);
        return created is null
            ? OperationResult<AutomationFlow>.Fail("Template clone succeeded but flow payload was not parseable.")
            : OperationResult<AutomationFlow>.Ok("Flow created from template.", created);
    }

    private async Task<(bool Success, string? TemplateJson, string? Error)> ReadTemplateJsonAsync(
        string templateFlowId,
        CancellationToken cancellationToken)
    {
        var templateByIdRoute = $"api/v1/flows/{Uri.EscapeDataString(templateFlowId)}";
        var directRead = await SendGetAsync(templateByIdRoute, cancellationToken);
        if (directRead.IsSuccessStatusCode)
        {
            return (true, directRead.Body, null);
        }

        if (directRead.StatusCode != 404)
        {
            return (false, null, $"Template read failed with {directRead.StatusCode}: {directRead.Body}");
        }

        return (
            false,
            null,
            "Template is not clone-safe via API (likely a built-in catalog example). " +
            "Create a team template flow first, then clone from that flow ID.");
    }

    private async Task<(bool IsSuccessStatusCode, int StatusCode, string Body)> SendGetAsync(
        string route,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        AttachApiKey(request);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response.IsSuccessStatusCode, (int)response.StatusCode, body);
    }

    private async Task<HashSet<string>> GetExampleFlowIdsAsync(
        CancellationToken cancellationToken)
    {
        var examplesRead = await SendGetAsync("api/v1/flows/basic_examples/", cancellationToken);
        if (!examplesRead.IsSuccessStatusCode)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        using var examplesJson = JsonDocument.Parse(examplesRead.Body);
        if (examplesJson.RootElement.ValueKind != JsonValueKind.Array)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in examplesJson.RootElement.EnumerateArray())
        {
            var id = ReadString(item, "id") ?? ReadString(item, "flow_id");
            if (!string.IsNullOrWhiteSpace(id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    private void AttachApiKey(HttpRequestMessage request)
    {
        var apiKey = options.CurrentValue.ApiKey;
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.TryAddWithoutValidation("x-api-key", apiKey);
        }
    }

    private static IReadOnlyList<AutomationFlow> ParseFlowList(JsonElement root)
    {
        var result = new List<AutomationFlow>();

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
            {
                var flow = ParseFlow(item);
                if (flow is not null)
                {
                    result.Add(flow);
                }
            }

            return result;
        }

        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("items", out var itemsElement) &&
            itemsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in itemsElement.EnumerateArray())
            {
                var flow = ParseFlow(item);
                if (flow is not null)
                {
                    result.Add(flow);
                }
            }
        }

        return result;
    }

    private static AutomationFlow? ParseFlow(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var id = ReadString(element, "id") ?? ReadString(element, "flow_id");
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return new AutomationFlow(
            id,
            ReadString(element, "name") ?? "Untitled Flow",
            ReadString(element, "description"),
            ReadString(element, "updated_at") ?? ReadString(element, "updatedAt"),
            ReadString(element, "folder_id") ?? ReadString(element, "folderId"));
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }
}
