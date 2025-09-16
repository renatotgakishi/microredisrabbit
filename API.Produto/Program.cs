using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
//using Microsoft.AspNetCore.Connections;
using StackExchange.Redis;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect("localhost:6379"));

/* docker run -d -p 6379:6379 -i -t redis */

// Método para publicar no RabbitMQ
static void PublicarNoRabbitMQ(Produto produto)
{
    var json = JsonSerializer.Serialize(produto);
    /*
        docker run -d --hostname rabbitmq-host --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
    */
    var factory = new ConnectionFactory()
    {
        HostName = "localhost", // Altere se necessário
        Port = 5672,
        UserName = "guest",
        Password = "guest"
    };
    /*
     * http://localhost:15672 // para chamar o painel de controle do RabbitMQ
     */
    try
    {
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.QueueDeclare(
            queue: "produtos",
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        var body = Encoding.UTF8.GetBytes(json);

        var props = channel.CreateBasicProperties();
        props.ContentType = "application/json";

        channel.BasicPublish(
            exchange: "",
            routingKey: "produtos",
            basicProperties: props,
            body: body);

        Console.WriteLine($"Produto publicado no RabbitMQ: {json}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erro ao publicar no RabbitMQ: {ex.Message}");
        throw;
    }
}

builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


app.MapPost("/produtos", async (Produto produto, IConnectionMultiplexer redis) =>
{
    var db = redis.GetDatabase();
    produto = produto with { Id = Guid.NewGuid() };
    var json = JsonSerializer.Serialize(produto);
    await db.StringSetAsync(produto.Id.ToString(), json);

    // Publica no RabbitMQ
    PublicarNoRabbitMQ(produto);

    return Results.Created($"/produtos/{produto.Id}", produto);
});

app.MapGet("/produtos/{id:guid}", async (Guid id, IConnectionMultiplexer redis) =>
{
    var db = redis.GetDatabase();
    var json = await db.StringGetAsync(id.ToString());
    if (!json.HasValue) return Results.NotFound();
    var produto = JsonSerializer.Deserialize<Produto>(json!);
    return Results.Ok(produto);
});

app.MapGet("/produtos", async (IConnectionMultiplexer redis) =>
{
    var db = redis.GetDatabase();
    var server = redis.GetServer("localhost", 6379);
    var keys = server.Keys().ToArray();

    var produtos = new List<Produto>();
    foreach (var key in keys)
    {
        var json = await db.StringGetAsync(key);
        if (json.HasValue)
            produtos.Add(JsonSerializer.Deserialize<Produto>(json!)!);
    }

    return Results.Ok(produtos);
});

app.MapDelete("/produtos/{id:guid}", async (Guid id, IConnectionMultiplexer redis) =>
{
    var db = redis.GetDatabase();
    var removed = await db.KeyDeleteAsync(id.ToString());
    return removed ? Results.NoContent() : Results.NotFound();
});



app.Run();

public record Produto(Guid Id, string Nome, decimal Preco, int Quantidade);


