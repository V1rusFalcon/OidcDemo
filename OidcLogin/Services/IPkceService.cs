namespace OidcLogin.Services
{
    public interface IPkceService
    {
        PkceParameters GeneratePkceParameters();
        string? GetCodeVerifier(string state);
        void ClearCodeVerifier(string state);
        Task<TokenResult> RequestTokenAsync(string code, string state);
    }

    public class PkceParameters
    {
        public required string State { get; set; }
        public required string CodeChallenge { get; set; }
        public required string CodeChallengeMethod { get; set; }
    }

    public class TokenResult
    {
        public bool Success { get; set; }
        public string? TokenResponse { get; set; }
        public string? Error { get; set; }
        public int StatusCode { get; set; }
    }
}
