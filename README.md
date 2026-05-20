# quicksheet-ssl

A [QuickSheet](https://github.com/cemheren/QuickSheet) extension that checks SSL/TLS certificate expiry for any domain — right on your desktop wallpaper.

## Usage

Type in any cell:

```
ssl: github.com
ssl: example.com:8443
ssl: api.internal.company.com:9443
```

Output (7 rows × 1 column):

```
Host:      github.com:443
Status:    🟢 Valid
Expires:   2026-08-02 (74 days left)
Subject:   github.com
Issuer:    Sectigo Public Server Authentication CA DV E36
Not Before: 2026-05-04
Serial:    00E7CECC3B13FB3B7B8A46EA8CD0AEB71C
```

### Status indicators

| Status | Meaning |
|--------|---------|
| 🟢 Valid | Certificate is healthy (30+ days remaining) |
| 🟡 EXPIRING SOON | Expires in < 30 days — time to renew |
| 🔴 CRITICAL | Expires in < 7 days — urgent |
| 🔴 EXPIRED | Certificate has expired |

## Use cases

- **SRE dashboard** — watch multiple production endpoints side-by-side
- **Homelab** — monitor self-hosted services with custom ports
- **Pre-release check** — verify staging cert before deploy
- **Multi-domain** — put `ssl: api.example.com`, `ssl: cdn.example.com`, `ssl: app.example.com` in adjacent cells

## Install

### Via QuickSheet extension system

Type in any cell:

```
ext: github:Deskworks/quicksheet-ssl
```

### Manual

```bash
git clone https://github.com/Deskworks/quicksheet-ssl
cd quicksheet-ssl
dotnet build -c Release
```

Update `quicksheet-extension.json` → `entry` to point at the built binary or keep `dotnet run --project`.

## Requirements

- .NET 9 SDK or Runtime
- Network access to the target host
- [QuickSheet](https://github.com/cemheren/QuickSheet) v0.26.0+

## Protocol

Uses the [QuickSheet extension protocol](https://github.com/cemheren/QuickSheet/blob/main/docs/extension-protocol.md) — JSON-lines over stdin/stdout. Certificates are cached for 30 minutes to avoid repeated TLS handshakes.

## Zero dependencies

No NuGet packages. Uses only BCL `System.Net.Security.SslStream` and `System.Security.Cryptography.X509Certificates`.
