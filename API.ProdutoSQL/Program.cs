using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//String de conexão
var connectionString = "Server=localhost;Database=ProdutoDb;Trusted_Connection=True;TrustServerCertificate=True;";
//var connectionString = "Server=localhost;Database=ToDoDb;User Id=ToDoUser;Password=SuaSenhaForte123!;";

// Registrar o DbContext
builder.Services.AddDbContext<ProdutoDbContext>(options =>
    options.UseSqlServer(connectionString));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


// Criar o banco e as tabelas automaticamente
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProdutoDbContext>();
    db.Database.EnsureCreated();
}

// Endpoints da Minimal API
app.MapGet("/produtos", async (ProdutoDbContext db) =>
    await db.Produtos.ToListAsync());

app.MapGet("/produtos/{id}", async (int id, ProdutoDbContext db) =>
    await db.Produtos.FindAsync(id) is Produto produto
        ? Results.Ok(produto)
        : Results.NotFound());

app.MapPost("/produtos", async (Produto todo, ProdutoDbContext db) =>
{
    db.Produtos.Add(todo);
    await db.SaveChangesAsync();
    return Results.Created($"/produtos/{todo.Id}", todo);
});

app.MapPut("/produtos/{id}", async (int id, Produto input, ProdutoDbContext db) =>
{
    var produto = await db.Produtos.FindAsync(id);
    if (produto is null) return Results.NotFound();

    produto.Nome = input.Nome;
    produto.Preco = input.Preco;

    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapDelete("/produtos/{id}", async (int id, ProdutoDbContext db) =>
{
    var todo = await db.Produtos.FindAsync(id);
    if (todo is null) return Results.NotFound();

    db.Produtos.Remove(todo);
    await db.SaveChangesAsync();
    return Results.NoContent();
});


app.Run();

public class ProdutoDbContext : DbContext
{
    public ProdutoDbContext(DbContextOptions<ProdutoDbContext> options)
        : base(options) { }

    public DbSet<Produto> Produtos => Set<Produto>();
}

public class Produto
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public bool fgAprovado { get; set; }
}