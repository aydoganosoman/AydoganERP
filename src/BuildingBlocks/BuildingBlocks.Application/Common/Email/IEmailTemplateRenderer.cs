namespace BuildingBlocks.Application.Common.Email;

/// <summary>Renders an embedded HTML email template using the provided variable values.</summary>
public interface IEmailTemplateRenderer
{
    string Render(string templateName, IReadOnlyDictionary<string, string?> variables);
}
