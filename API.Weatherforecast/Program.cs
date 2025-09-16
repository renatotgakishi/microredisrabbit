using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();

//conecao redis
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6380"; // Substitua pelo endereço do seu servidor Redis
   // options.InstanceName = "SampleInstance";
});

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect("localhost:6380"));


builder.Services.AddSwaggerGen();



var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/produtos", async ([FromServices] IConnectionMultiplexer redis) =>
{
    var server = redis.GetServer(redis.GetEndPoints()[0]);
    var db = redis.GetDatabase();

    var produtos = new List<Produto>();

    foreach (var key in server.Keys())
    {
        var tipo = await db.ExecuteAsync("TYPE", key);

        var value = await db.StringGetAsync(key);
        //var value = await db.HashGetAllAsync(key);

        if (true)
        {
            try
            {
                var produto = System.Text.Json.JsonSerializer.Deserialize<Produto>(value);
                if (produto != null)
                {
                    produtos.Add(produto);
                }
            }
            catch
            {
                Console.WriteLine($"Erro ao desserializar chave: {key}");
            }
        }
    }

    return Results.Ok(produtos);
});


app.MapGet("/produtos/{id}", async (Guid id, IDistributedCache cache) =>
{
    
    var produtoJson = await cache.GetStringAsync($"produto:{id.ToString()}");
    if (produtoJson is null)
    {
        return Results.NotFound();
    }
    var produto = System.Text.Json.JsonSerializer.Deserialize<Produto>(produtoJson);
    return Results.Ok(produto);
});

app.MapPost("/produtos", async (Produto produto, IDistributedCache cache) =>
{
    
    await cache.SetStringAsync( $"produto:{produto.Id}" , System.Text.Json.JsonSerializer.Serialize(produto));
    
    return Results.Created($"/carrinho/{produto.Id}", produto);
});

app.Run();


public class Produto
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public bool fgAprovado { get; set; }
}