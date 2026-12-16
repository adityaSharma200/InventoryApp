using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<InventoryStore>();
var app = builder.Build();

// Built-in static files: wwwroot/index.html automatically serve hogi
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api/items");

api.MapGet("/", (InventoryStore s, string? q) => s.GetAll(q));

api.MapGet("/{id:guid}", (Guid id, InventoryStore s) =>
    s.Get(id) is { } item ? Results.Ok(item) : Results.NotFound());

api.MapPost("/", (ItemInput input, InventoryStore s) =>
{
    if (Validate(input) is { } err) return Results.BadRequest(new { error = err });
    var item = s.Add(input);
    return Results.Created($"/api/items/{item.Id}", item);
});

api.MapPut("/{id:guid}", (Guid id, ItemInput input, InventoryStore s) =>
{
    if (Validate(input) is { } err) return Results.BadRequest(new { error = err });
    return s.Update(id, input) is { } item ? Results.Ok(item) : Results.NotFound();
});

// Stock +/- : { "delta": 5 } ya { "delta": -2 }
api.MapPatch("/{id:guid}/stock", (Guid id, StockChange change, InventoryStore s) =>
{
    var (result, item) = s.AdjustStock(id, change.Delta);
    return result switch
    {
        StockResult.NotFound => Results.NotFound(),
        StockResult.Insufficient => Results.BadRequest(new { error = "Stock negative nahi ho sakta." }),
        _ => Results.Ok(item)
    };
});

//api.MapDelete("/{id:guid}", (Guid id, InventoryStore s) =>
//    s.Delete(id) ? Results.NoContent() : Results.NotFound());

app.Run();

static string? Validate(ItemInput i)
{
    if (string.IsNullOrWhiteSpace(i.Name)) return "Name required hai.";
    if (i.Quantity < 0) return "Quantity negative nahi ho sakti.";
    if (i.Price < 0) return "Price negative nahi ho sakta.";
    if (i.ReorderLevel < 0) return "Reorder level negative nahi ho sakta.";
    return null;
}

record ItemInput(string Name, string? Sku, int Quantity, decimal Price, int ReorderLevel);
record Item(Guid Id, string Name, string? Sku, int Quantity, decimal Price, int ReorderLevel, DateTime UpdatedAt);
record StockChange(int Delta);
enum StockResult { Ok, NotFound, Insufficient }

// In-memory store + JSON file persistence (restart ke baad bhi data rahega)
class InventoryStore
{
    private readonly object _lock = new();
    private readonly string _file;
    private List<Item> _items = new();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Default) { WriteIndented = true };

    public InventoryStore(IWebHostEnvironment env)
    {
        var dir = Path.Combine(env.ContentRootPath, "data");
        Directory.CreateDirectory(dir);
        _file = Path.Combine(dir, "inventory.json");
        if (File.Exists(_file))
            _items = JsonSerializer.Deserialize<List<Item>>(File.ReadAllText(_file)) ?? new();
    }

    private void Save()
    {
        var tmp = _file + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_items, Json));
        File.Move(tmp, _file, overwrite: true);
    }

    public List<Item> GetAll(string? q)
    {
        lock (_lock)
        {
            var query = _items.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(i => i.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                                      || (i.Sku?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false));
            return query.OrderBy(i => i.Name).ToList();
        }
    }

    public Item? Get(Guid id) { lock (_lock) return _items.FirstOrDefault(i => i.Id == id); }

    public Item Add(ItemInput d)
    {
        lock (_lock)
        {
            var item = new Item(Guid.NewGuid(), d.Name.Trim(), d.Sku?.Trim(), d.Quantity, d.Price, d.ReorderLevel, DateTime.UtcNow);
            _items.Add(item); Save(); return item;
        }
    }

    public Item? Update(Guid id, ItemInput d)
    {
        lock (_lock)
        {
            var idx = _items.FindIndex(i => i.Id == id);
            if (idx < 0) return null;
            var item = _items[idx] with { Name = d.Name.Trim(), Sku = d.Sku?.Trim(), Quantity = d.Quantity, Price = d.Price, ReorderLevel = d.ReorderLevel, UpdatedAt = DateTime.UtcNow };
            _items[idx] = item; Save(); return item; 
        }
    }

    public (StockResult, Item?) AdjustStock(Guid id, int delta)
    {
        lock (_lock)
        {
            var idx = _items.FindIndex(i => i.Id == id);
            if (idx < 0) return (StockResult.NotFound, null);
            var newQty = _items[idx].Quantity + delta;
            if (newQty < 0) return (StockResult.Insufficient, null);
            var item = _items[idx] with { Quantity = newQty, UpdatedAt = DateTime.UtcNow };
            _items[idx] = item; Save(); return (StockResult.Ok, item); 
        }
    }

    public bool Delete(Guid id)
    {
        lock (_lock)
        {
            var removed = _items.RemoveAll(i => i.Id == id) > 0;
            if (removed) Save();
            return removed;
        }
    }
}
