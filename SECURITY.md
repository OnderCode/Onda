# Security Policy

## Supported versions

| Version | Supported |
|---|---|
| 1.6.x | ✅ |
| 1.5.x | ✅ (security fixes) |
| < 1.5 | ❌ |

## Reporting a vulnerability

Please **do not open a public issue** for security problems.

Report privately through GitHub: **Security → Report a vulnerability** on this repository ([direct link](https://github.com/OnderCode/Onda/security/advisories/new)). Include the Onda version, target framework (.NET Framework 4.8 / .NET 8 / .NET 10), steps to reproduce and the impact you expect.

You will get an acknowledgement within 7 days. Confirmed issues are fixed in a patch release and credited in the release notes unless you prefer to stay anonymous.

## Scope notes

Onda is a UI component library: it does not open network connections, store credentials or execute downloaded code. Areas worth reviewing are text parsing (filter expressions, theme and signature data formats), clipboard and file handling (`OndaFileDrop`, printing to PDF) and the source generator.
