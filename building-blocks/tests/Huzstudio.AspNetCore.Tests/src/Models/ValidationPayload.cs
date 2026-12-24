using System.ComponentModel.DataAnnotations;

namespace Huzstudio.AspNetCore.Tests;

public sealed record ValidationPayload([property: Required(ErrorMessage = "private-input-sentinel")] string? Name);
