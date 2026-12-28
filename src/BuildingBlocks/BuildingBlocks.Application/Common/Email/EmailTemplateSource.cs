using System.Reflection;

namespace BuildingBlocks.Application.Common.Email;

/// <summary>Registers an assembly and manifest resource prefix containing embedded HTML email templates.</summary>
public sealed record EmailTemplateSource(Assembly Assembly, string ResourcePrefix);
