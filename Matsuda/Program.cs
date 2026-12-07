using Matsuda.Models;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDataContext>();
var app = builder.Build();

app.MapGet("/", () => "API de Folha de Pagamento");

// ===== CADASTRAR =====
app.MapPost("/api/folha/cadastrar", ([FromBody] Folha folha, [FromServices] AppDataContext ctx) =>
{
    // 1. validar
    if (string.IsNullOrWhiteSpace(folha.Cpf))
        return Results.BadRequest("CPF é obrigatório");
    if (folha.Mes < 1 || folha.Mes > 12)
        return Results.BadRequest("Mês deve estar entre 1 e 12");
    if (folha.Ano < 2000)
        return Results.BadRequest("Ano deve ser maior ou igual a 2000");
    if (ctx.Folhas.Any(f => f.Cpf == folha.Cpf && f.Mes == folha.Mes && f.Ano == folha.Ano))
        return Results.Conflict("Já existe folha para esse CPF, mês e ano");

    // 2. calcular
    folha.SalarioBruto = folha.HorasTrabalhadas * folha.ValorHora;
    folha.ImpostoRenda = CalcularIR(folha.SalarioBruto);
    folha.Inss = CalcularInss(folha.SalarioBruto);
    folha.Fgts = Math.Round(folha.SalarioBruto * 0.08, 2);
    folha.SalarioLiquido = Math.Round(folha.SalarioBruto - folha.ImpostoRenda - folha.Inss, 2);

    // 3. salvar e responder
    ctx.Folhas.Add(folha);
    ctx.SaveChanges();
    return Results.Created($"/api/folha/buscar/{folha.Cpf}/{folha.Mes}/{folha.Ano}", folha);
});

// ===== LISTAR =====
app.MapGet("/api/folha/listar", ([FromServices] AppDataContext ctx) =>
{
    var folhas = ctx.Folhas.ToList();
    if (folhas.Count == 0)
        return Results.NotFound("Nenhuma folha cadastrada");
    return Results.Ok(folhas);
});

app.Run();

// ===== FUNÇÕES DE CÁLCULO (sempre depois do app.Run) =====
static double CalcularIR(double bruto)
{
    if (bruto <= 1903.98) return 0;
    double aliquota, deduzir;
    if (bruto <= 2826.65)      { aliquota = 0.075; deduzir = 142.80; }
    else if (bruto <= 3751.05) { aliquota = 0.15;  deduzir = 354.80; }
    else if (bruto <= 4664.68) { aliquota = 0.225; deduzir = 636.13; }
    else                       { aliquota = 0.275; deduzir = 869.36; }
    return Math.Round(bruto * aliquota - deduzir, 2);
}

static double CalcularInss(double bruto)
{
    if (bruto <= 1693.72) return Math.Round(bruto * 0.08, 2);
    if (bruto <= 2822.90) return Math.Round(bruto * 0.09, 2);
    if (bruto <= 5645.80) return Math.Round(bruto * 0.11, 2);
    return 621.03;
}