using SafetyOrbit.Web.Middleware;using Microsoft.AspNetCore.Http;
namespace SafetyOrbit.Tests;
public class SecurityHeadersMiddlewareTests
{
 [Fact]public async Task Adds_security_and_correlation_headers()
 {
   var context=new DefaultHttpContext();var middleware=new SecurityHeadersMiddleware(_=>Task.CompletedTask);
   await middleware.InvokeAsync(context);
   Assert.Equal("nosniff",context.Response.Headers["X-Content-Type-Options"]);
   Assert.Equal("DENY",context.Response.Headers["X-Frame-Options"]);
   Assert.False(string.IsNullOrWhiteSpace(context.Response.Headers["Content-Security-Policy"]));
   Assert.True(Guid.TryParse(context.Response.Headers["X-Correlation-ID"],out _));
 }
 [Fact]public async Task Rejects_untrusted_correlation_id()
 {
   var context=new DefaultHttpContext();context.Request.Headers["X-Correlation-ID"]="attacker-controlled";
   await new SecurityHeadersMiddleware(_=>Task.CompletedTask).InvokeAsync(context);
   Assert.NotEqual("attacker-controlled",context.Response.Headers["X-Correlation-ID"].ToString());
 }
}
