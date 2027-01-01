namespace Noir.Api.Security;

public static class SecurityHeaders
{
    // Browser-side protections that cost nothing: no MIME sniffing, no framing (clickjacking),
    // no leaking full URLs in the Referer header, no unneeded device features, and a policy
    // that only lets the page talk to this site. Inline scripts stay allowed because the storefront uses inline handlers.
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";

            // Orders and customer details must never be kept by a browser cache or a shared proxy.
            if (context.Request.Path.StartsWithSegments("/api/admin") || context.Request.Path.StartsWithSegments("/api/account"))
            {
                headers["Cache-Control"] = "no-store";
            }

            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            headers["Content-Security-Policy"] =
                "default-src 'self'; img-src 'self' data: blob: https://*.googleusercontent.com; " +
                "style-src 'self' 'unsafe-inline' https://accounts.google.com/gsi/style; " +
                "script-src 'self' 'unsafe-inline' https://accounts.google.com/gsi/client; " +
                "font-src 'self' data:; connect-src 'self' blob: data: https://accounts.google.com/gsi/; " +
                "frame-src https://accounts.google.com/gsi/; " +
                "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

            await next();
        });
    }

    // Cross-site pages cannot add a custom header without a CORS preflight, which this API never allows.
    // Requiring it on admin writes closes CSRF even if a browser ignores SameSite.
    public static IApplicationBuilder RequireAdminWriteHeader(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            bool isWrite = !HttpMethods.IsGet(context.Request.Method)
                && !HttpMethods.IsHead(context.Request.Method)
                && !HttpMethods.IsOptions(context.Request.Method);

            if (isWrite
                && (context.Request.Path.StartsWithSegments("/api/admin") || context.Request.Path.StartsWithSegments("/api/account"))
                && context.Request.Headers["X-Requested-With"] != "noir-admin")
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new { error = "Missing request header." });
                return;
            }

            await next();
        });
    }
}
