namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicAuthEmailCatalog
{
    internal static AuthEmailContent ForPurpose(string purpose) => purpose switch
    {
        "confirmation" => new("E-posta doğrulama", "E-posta adresinizi doğrulayın",
            "Huzstudio hesabınızı oluşturmayı tamamlamak için e-posta adresinizi doğrulayın.",
            "E-posta adresini doğrula", "Bu hesabı siz oluşturmadıysanız bu e-postayı yok sayabilirsiniz."),
        "password-reset" => new("Parola sıfırlama", "Parolanızı sıfırlayın",
            "Huzstudio hesabınız için yeni bir parola belirlemek üzere aşağıdaki bağlantıyı kullanın.",
            "Parolayı sıfırla", "Parola sıfırlama talebini siz başlatmadıysanız bu e-postayı yok sayabilirsiniz."),
        "email-change" => new("E-posta değişikliği", "Yeni e-posta adresinizi doğrulayın",
            "Huzstudio hesabınızdaki e-posta adresi değişikliğini tamamlamak için bu bağlantıyı kullanın.",
            "Yeni e-posta adresini doğrula", "Bu değişikliği siz başlatmadıysanız bu e-postayı yok sayabilirsiniz."),
        _ => throw new ArgumentException("Unsupported public email purpose.", nameof(purpose))
    };
}
