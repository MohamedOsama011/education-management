using System.Globalization;
using EducationManagement.API.Security;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace EducationManagement.API;

/// <summary>
/// Validates required startup configuration. Failures name the missing setting and never echo
/// the configured value, because it may contain a credential or secret.
/// </summary>
public static class StartupConfiguration
{
    public const string ConnectionStringName = "ConnectionStrings:Default";

    public const string EnvironmentVariableName = "ConnectionStrings__Default";

    private const int MinimumJwtSigningKeyBytes = 32;

    private const int MaximumAccessTokenLifetimeMinutes = 60;

    private const int MaximumRefreshTokenLifetimeDays = 366;

    private static readonly string[] AllowedSameSiteValues = ["Strict", "Lax", "None"];

    public static string GetValidatedConnectionString(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var value = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"The database connection string '{ConnectionStringName}' is missing. "
                + $"Set it with the '{EnvironmentVariableName}' environment variable or with user secrets.");
        }

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(value);
            if (string.IsNullOrWhiteSpace(builder.Host) || string.IsNullOrWhiteSpace(builder.Database))
            {
                throw new InvalidOperationException(
                    $"The database connection string '{ConnectionStringName}' must name a host and a database. "
                    + "The configured value is not printed.");
            }
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException(
                $"The database connection string '{ConnectionStringName}' is not a valid PostgreSQL connection string. "
                + "The configured value is not printed.");
        }

        return value;
    }

    /// <summary>
    /// Validates and materializes the typed auth/security configuration for the host environment.
    /// </summary>
    public static AuthSecurityOptions GetValidatedAuthSecurityOptions(
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        return GetValidatedAuthSecurityOptions(configuration, environment.IsDevelopment());
    }

    /// <summary>
    /// Validates and materializes the typed auth/security configuration for tests and startup.
    /// </summary>
    public static AuthSecurityOptions GetValidatedAuthSecurityOptions(
        IConfiguration configuration,
        bool isDevelopment)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var issuer = ReadRequiredString(configuration, "Auth:Jwt:Issuer");
        var audience = ReadRequiredString(configuration, "Auth:Jwt:Audience");
        var signingKey = ReadRequiredString(configuration, "Auth:Jwt:SigningKey");
        if (System.Text.Encoding.UTF8.GetByteCount(signingKey) < MinimumJwtSigningKeyBytes)
        {
            throw new InvalidOperationException(
                "The JWT signing key setting 'Auth:Jwt:SigningKey' is too short. "
                + "The configured value is not printed.");
        }

        var accessLifetimeMinutes = ReadInt(
            configuration,
            "Auth:Jwt:AccessTokenLifetimeMinutes",
            defaultValue: 15,
            minimum: 1,
            maximum: MaximumAccessTokenLifetimeMinutes);
        var refreshLifetimeDays = ReadInt(
            configuration,
            "Auth:RefreshToken:LifetimeDays",
            defaultValue: 7,
            minimum: 1,
            maximum: MaximumRefreshTokenLifetimeDays);

        var refreshCookieName = ReadString(configuration, "Auth:Cookies:RefreshCookieName", "em_refresh");
        if (string.IsNullOrWhiteSpace(refreshCookieName))
        {
            throw new InvalidOperationException("The setting 'Auth:Cookies:RefreshCookieName' must not be empty.");
        }

        var antiforgeryCookieName = ReadString(configuration, "Auth:Cookies:AntiforgeryCookieName", "em_csrf");
        if (string.IsNullOrWhiteSpace(antiforgeryCookieName))
        {
            throw new InvalidOperationException("The setting 'Auth:Cookies:AntiforgeryCookieName' must not be empty.");
        }

        if (!string.IsNullOrWhiteSpace(configuration["Auth:Cookies:Domain"]))
        {
            throw new InvalidOperationException(
                "The setting 'Auth:Cookies:Domain' is not permitted; auth cookies must not set a Domain.");
        }

        var cookiePath = ReadString(configuration, "Auth:Cookies:Path", "/api/v1/auth");
        if (!string.Equals(cookiePath, "/api/v1/auth", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The setting 'Auth:Cookies:Path' must be '/api/v1/auth'.");
        }

        var sameSiteValue = ReadString(configuration, "Auth:Cookies:SameSite", "Strict");
        if (!AllowedSameSiteValues.Contains(sameSiteValue, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The setting 'Auth:Cookies:SameSite' must be one of Strict, Lax, or None.");
        }

        var sameSite = Enum.Parse<SameSiteMode>(sameSiteValue, ignoreCase: true);
        var secureSetting = ReadOptionalBool(configuration, "Auth:Cookies:Secure");
        var secureCookies = secureSetting ?? !isDevelopment;
        if (!secureCookies && !isDevelopment)
        {
            throw new InvalidOperationException(
                "The setting 'Auth:Cookies:Secure' must be true outside the Development environment.");
        }

        if (sameSite == SameSiteMode.None && !secureCookies)
        {
            throw new InvalidOperationException(
                "The setting 'Auth:Cookies:SameSite' cannot be None when secure cookies are disabled.");
        }

        var passwordMinimumLength = ReadInt(
            configuration,
            "Auth:Password:MinimumLength",
            defaultValue: 12,
            minimum: 1,
            maximum: 256);
        var passwordMaximumLength = ReadInt(
            configuration,
            "Auth:Password:MaximumLength",
            defaultValue: 128,
            minimum: 1,
            maximum: 256);
        if (passwordMaximumLength < passwordMinimumLength)
        {
            throw new InvalidOperationException(
                "The setting 'Auth:Password:MaximumLength' must be greater than or equal to 'Auth:Password:MinimumLength'.");
        }

        var passwordPolicy = new PasswordPolicySettings
        {
            MinimumLength = passwordMinimumLength,
            MaximumLength = passwordMaximumLength,
            RequireUppercase = ReadBool(configuration, "Auth:Password:RequireUppercase", defaultValue: true),
            RequireLowercase = ReadBool(configuration, "Auth:Password:RequireLowercase", defaultValue: true),
            RequireDigit = ReadBool(configuration, "Auth:Password:RequireDigit", defaultValue: true),
            RequireNonAlphanumeric = ReadBool(configuration, "Auth:Password:RequireNonAlphanumeric", defaultValue: true),
        };

        var allowedOrigins = ReadValidatedCorsOrigins(configuration, isDevelopment);
        var preflightMaxAgeSeconds = ReadInt(
            configuration,
            "Cors:PreflightMaxAgeSeconds",
            defaultValue: 600,
            minimum: 0,
            maximum: 86400);

        var rateLimiting = new RateLimitSettings
        {
            Register = ReadRateLimit(configuration, "Register", defaultPermitLimit: 5, defaultWindowMinutes: 10),
            Login = ReadRateLimit(configuration, "Login", defaultPermitLimit: 10, defaultWindowMinutes: 5),
            AuthCookie = ReadRateLimit(configuration, "AuthCookie", defaultPermitLimit: 30, defaultWindowMinutes: 5),
            AuthSensitive = ReadRateLimit(configuration, "AuthSensitive", defaultPermitLimit: 30, defaultWindowMinutes: 5),
            Csrf = ReadRateLimit(configuration, "Csrf", defaultPermitLimit: 30, defaultWindowMinutes: 5),
        };

        return new AuthSecurityOptions
        {
            Jwt = new JwtOptions
            {
                Issuer = issuer,
                Audience = audience,
                SigningKey = signingKey,
                AccessTokenLifetimeMinutes = accessLifetimeMinutes,
            },
            RefreshToken = new RefreshTokenOptions
            {
                LifetimeDays = refreshLifetimeDays,
            },
            Cookies = new CookieOptionsSettings
            {
                RefreshCookieName = refreshCookieName,
                AntiforgeryCookieName = antiforgeryCookieName,
                Secure = secureCookies,
                SameSite = sameSite,
                Path = cookiePath,
                Domain = null,
            },
            Antiforgery = new AntiforgerySettings
            {
                HeaderName = ReadString(configuration, "Auth:Antiforgery:HeaderName", "X-CSRF-TOKEN"),
            },
            Password = passwordPolicy,
            PublicRegistration = new PublicRegistrationSettings
            {
                Enabled = ReadBool(configuration, "Auth:PublicRegistration:Enabled", defaultValue: false),
            },
            CorsAllowedOrigins = allowedOrigins,
            CorsPreflightMaxAgeSeconds = preflightMaxAgeSeconds,
            RateLimiting = rateLimiting,
        };
    }

    private static IReadOnlyList<string> ReadValidatedCorsOrigins(IConfiguration configuration, bool isDevelopment)
    {
        var rawOrigins = configuration.GetSection("Cors:AllowedOrigins")
            .GetChildren()
            .Select(child => child.Value)
            .Where(value => value is not null)
            .Cast<string>()
            .ToArray();

        if (rawOrigins.Length == 0)
        {
            throw new InvalidOperationException(
                "The CORS allow-list setting 'Cors:AllowedOrigins' must contain at least one explicit origin.");
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var validated = new List<string>(rawOrigins.Length);

        foreach (var rawOrigin in rawOrigins)
        {
            if (string.IsNullOrWhiteSpace(rawOrigin)
                || !string.Equals(rawOrigin, rawOrigin.Trim(), StringComparison.Ordinal)
                || rawOrigin.EndsWith('/')
                || string.Equals(rawOrigin, "*", StringComparison.Ordinal)
                || string.Equals(rawOrigin, "null", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "The setting 'Cors:AllowedOrigins' contains an invalid, wildcard, or 'null' origin.");
            }

            if (!Uri.TryCreate(rawOrigin, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !string.IsNullOrEmpty(uri.Query)
                || !string.IsNullOrEmpty(uri.Fragment)
                || !string.Equals(uri.AbsolutePath, "/", StringComparison.Ordinal)
                || !string.Equals(rawOrigin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "The setting 'Cors:AllowedOrigins' contains a malformed origin.");
            }

            if (uri.Scheme != Uri.UriSchemeHttps)
            {
                var isLoopback = uri.IsLoopback;
                if (!isDevelopment || !isLoopback)
                {
                    throw new InvalidOperationException(
                        "The setting 'Cors:AllowedOrigins' must use HTTPS outside local Development.");
                }
            }

            if (!seen.Add(rawOrigin))
            {
                throw new InvalidOperationException(
                    "The setting 'Cors:AllowedOrigins' contains a duplicate origin.");
            }

            validated.Add(rawOrigin);
        }

        return validated;
    }

    private static RateLimitPolicySettings ReadRateLimit(
        IConfiguration configuration,
        string policyName,
        int defaultPermitLimit,
        int defaultWindowMinutes)
    {
        var prefix = $"Auth:RateLimiting:{policyName}";
        return new RateLimitPolicySettings
        {
            PermitLimit = ReadInt(
                configuration,
                $"{prefix}:PermitLimit",
                defaultPermitLimit,
                minimum: 1,
                maximum: 100000),
            WindowMinutes = ReadInt(
                configuration,
                $"{prefix}:WindowMinutes",
                defaultWindowMinutes,
                minimum: 1,
                maximum: 1440),
        };
    }

    private static string ReadRequiredString(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"The required setting '{key}' is missing or empty. The configured value is not printed.");
        }

        return value.Trim();
    }

    private static string ReadString(IConfiguration configuration, string key, string defaultValue)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim();
    }

    private static int ReadInt(
        IConfiguration configuration,
        string key,
        int defaultValue,
        int minimum,
        int maximum)
    {
        var raw = configuration[key];
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            || value < minimum
            || value > maximum)
        {
            throw new InvalidOperationException(
                $"The setting '{key}' must be an integer between {minimum} and {maximum}. "
                + "The configured value is not printed.");
        }

        return value;
    }

    private static bool ReadBool(IConfiguration configuration, string key, bool defaultValue)
    {
        var value = ReadOptionalBool(configuration, key);
        return value ?? defaultValue;
    }

    private static bool? ReadOptionalBool(IConfiguration configuration, string key)
    {
        var raw = configuration[key];
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (!bool.TryParse(raw, out var value))
        {
            throw new InvalidOperationException(
                $"The setting '{key}' must be a boolean. The configured value is not printed.");
        }

        return value;
    }
}
