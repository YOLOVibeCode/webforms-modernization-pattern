using Acme.OrderDesk.App.Components;
using Acme.OrderDesk.App.Hosting;

var builder = WebApplication.CreateBuilder(args);

// "~" is the folder that holds App_Data: this application's folder, or the Web Forms site's, to
// run beside it on its database (DataRoot=../Acme.OrderDesk.Web; see README.md).
string contentRoot = builder.Environment.ContentRootPath;
string root = Path.GetFullPath(builder.Configuration["DataRoot"] ?? contentRoot, contentRoot);
OrderDeskHost.Configure(root);
OrderDeskHost.Start(Path.Combine(AppContext.BaseDirectory, "database"));

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddOrderDesk();

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
