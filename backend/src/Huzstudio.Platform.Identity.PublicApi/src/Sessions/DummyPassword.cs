using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class DummyPassword
{
    internal static readonly string Hash = new PasswordHasher<PublicUser>(Options.Create(new PasswordHasherOptions { IterationCount = RegistrationPolicy.HashIterations }))
        .HashPassword(new PublicUser(), Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
}
