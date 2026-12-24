using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminPasswordWork
{
    private static readonly PasswordHasher<AdminUser> Hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = AdminSecurityPolicy.HashIterations }));
    private static readonly string Dummy = Hasher.HashPassword(new(), Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    internal static void RejectUnknown(string password) => Hasher.VerifyHashedPassword(new(), Dummy, password);
}
