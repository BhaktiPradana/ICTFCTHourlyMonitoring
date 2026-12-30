# Security Policy

- **Secrets Management:** Never commit database credentials or API keys. Use `dotnet user-secrets` or environment variables.
- **SQL Injection Protection:** All SQL queries use parameterized Dapper queries.
- **XSS Protection:** All dynamic values rendered in the frontend are HTML-escaped.
- **Transport Security:** HTTPS/HSTS and encrypted SQL Server connections are enforced in production.
