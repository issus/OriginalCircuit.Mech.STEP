// Blazor Server "STEP multi-view viewer"
// ======================================
// Drop a STEP file in the browser and get its three orthographic views (front, top, right) plus
// an isometric view, rendered as outline SVGs entirely server-side by this library.
//
// This is a standard .NET Blazor Web App with the Interactive Server render mode.

using BlazorStepViewer.Components;

var builder = WebApplication.CreateBuilder(args);

// Razor components with interactive server-side rendering (the upload page needs a live circuit).
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
