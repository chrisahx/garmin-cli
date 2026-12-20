namespace Garmin.Cli.Auth;

/// <summary>
/// Source of the encryption key protecting the credentials blob (D011). The value is persisted
/// in the credentials row and pinned for the life of the login; existing logins never migrate
/// providers automatically (switching requires logout/login).
/// </summary>
internal enum KeyProvider
{
    /// <summary>OS credential store via Latchkey; deleted on logout.</summary>
    Native = 0,

    /// <summary>GARMIN_ENCRYPTION_KEY environment variable; never deleted on logout.</summary>
    External = 1,

    /// <summary>CLI-generated private key file outside the data dir; deleted on logout.</summary>
    File = 2,
}
