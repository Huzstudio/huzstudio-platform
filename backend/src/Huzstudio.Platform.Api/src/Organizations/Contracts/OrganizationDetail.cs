namespace Huzstudio.Platform.Api;

public sealed record OrganizationDetail(Organization Organization, OrganizationMember[] Members, string[] Products);
