namespace LinkedArtNet.Workbench.Services;

/// <summary>Configuration section "Workbench": how people sign in. Who owns what is the back end's to say (its Api:Owners and each project's members), not this program's.</summary>
public sealed class WorkbenchOptions
{
    /// <summary>Lets anyone sign in by typing a name, for development on a laptop. Never on for a shared instance.</summary>
    public bool AllowLocalSignIn { get; set; }

    public GitHubOAuthOptions GitHub { get; set; } = new();

    public bool GitHubLoginConfigured => !string.IsNullOrWhiteSpace(GitHub.ClientId) && !string.IsNullOrWhiteSpace(GitHub.ClientSecret);
}

public sealed class GitHubOAuthOptions
{
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
}
