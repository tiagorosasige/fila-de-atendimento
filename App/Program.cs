using Microsoft.AspNetCore.Mvc;
using VendaERP.Core;
using VendaERP.Core.Security;

var builder = WebApplication.CreateBuilder(args);


// Conexão usada só no seu computador. Ela fica no appsettings.Local.json, que o Git ignora e que não vai
// para o servidor. No servidor a conexão vem da licença de quem abriu o app.
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.Configure<DBSettings>(builder.Configuration.GetSection("MongoConnection"));

// Uma conexão por licença. O DBAccess de cada requisição recebe o banco da licença que está na sessão.
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ConexoesPorLicenca>();
builder.Services.AddSingleton<VisualDoParceiro>();
builder.Services.AddScoped(servicos => new DBAccess(LicencaMiddleware.BancoAtual(servicos.GetRequiredService<IHttpContextAccessor>().HttpContext)));

// Add services to the container.
// Todo envio que não seja GET precisa do código antifalsificação que os formulários do app carregam.
builder.Services.AddControllersWithViews(opcoes =>
{
    opcoes.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // Campo de valor aceita "1.234,56".
    opcoes.ModelBinderProviders.Insert(0, new NumeroBrasileiroBinderProvider());
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Dashboard/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseMiddleware<CabecalhosDeSeguranca>();

app.UseHttpsRedirection();
app.UseStaticFiles();

// Precisa ficar antes do UseRouting: é aqui que a requisição ganha a licença, ou vira a tela de aviso.
// Só com DADOS_DE_EXEMPLO=1, em desenvolvimento, o app abre sem licença: nesse modo nada vai ao banco.
if (!(app.Environment.IsDevelopment() && app.Configuration["DADOS_DE_EXEMPLO"] == "1"))
    app.UseMiddleware<LicencaMiddleware>();

// No modo de exemplo nÃ£o hÃ¡ sessÃ£o para conferir: a conferÃªncia que o site.js faz antes de enviar um formulÃ¡rio
// responde que estÃ¡ tudo certo. Fora desse modo, quem responde Ã© o LicencaController.
if (app.Environment.IsDevelopment() && app.Configuration["DADOS_DE_EXEMPLO"] == "1")
    app.Use((contexto, proximo) =>
    {
        if (!contexto.Request.Path.Equals("/Licenca/Sessao", StringComparison.OrdinalIgnoreCase)) return proximo(contexto);
        contexto.Response.StatusCode = StatusCodes.Status204NoContent;
        return Task.CompletedTask;
    });

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=FilaAtendimento}/{action=Index}/{id?}");

await app.RunAsync();
