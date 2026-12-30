using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
var mvcBuilder = builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

#if DEBUG
#pragma warning disable ASPDEPR003
mvcBuilder.AddRazorRuntimeCompilation();
#pragma warning restore ASPDEPR003
#endif

var app = builder.Build();
app.UseExceptionHandler("/Error/Error");
app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache" });
app.UseRouting();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Person}/{action=Index}/{id?}");
app.Run();