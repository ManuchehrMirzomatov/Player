using Npgsql;
using Dapper;
using Player_Db;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


const string defaultConnectionString="Host=localhost;Port=5432;Database=players_db;Username=postgres;Password=admin123";


app.MapGet("/api/games", (string? genre) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    if(genre is null)
    {
        List<Game> games = conn.Query<Game>("select * from games").ToList();
        return Results.Ok(games);
    }
    else
    {
        List<Game> games = conn.Query<Game>("select * from games where genre ilike @genre", new {genre}).ToList();
        return Results.Ok(games);
    }
});


app.MapGet("/api/games/{id}", (int id) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    Game? game = conn.QueryFirstOrDefault<Game>("select * from games where id = @id", new {id});

    if(game is null) 
        return Results.NotFound();

    return Results.Ok(game);
});


app.MapPost("/api/games", (Game game) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    int res = conn.Execute("INSERT INTO games (title, genre, developer, release_year, price) VALUES(@title, @genre, @developer, @release_year, @price)", game);

    if(res==0) return Results.BadRequest();

    return Results.Ok();
});



app.MapPut("/api/games/{id}", (Game game, int id) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    int res = conn.Execute(""" 
    update games set title=@title, genre=@genre, developer=@developer,
    release_year=@release_year, price=@price where id=@id;
    """, new {title = game.Title, genre = game.Genre, developer = game.Developer, release_year = game.ReleaseYear, 
    price = game.Price, id});

    if(res==0) return Results.NotFound();

    return Results.Ok();

});

app.MapDelete("/api/games/{id}", (int id) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    int res = conn.Execute("delete from games where id=@id", new {id});

    if(res==0) return Results.NotFound();

    return Results.Ok();
});



app.MapGet("/api/reviews", (int? gameId) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    if(gameId is null)
    {
        List<Review> reviews = conn.Query<Review>("select * from reviews").ToList();
        return Results.Ok(reviews);
    }
    else
    {
        List<Review> reviews = conn.Query<Review>("select * from reviews where game_id = @gameId", new {gameId}).ToList();
        return Results.Ok(reviews);
    }
});


app.MapGet("/api/reviews/{id}", (int id) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    Review? review = conn.QueryFirstOrDefault<Review>("select * from reviews where id=@id", new {id});

    if(review is null) return Results.NotFound();

    return Results.Ok(review);
});


app.MapPost("/api/reviews", (Review review) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    bool k = conn.ExecuteScalar<bool>("select exists(select 1 from games where id = @id)", new {id = review.GameId});

    if(review.Rating<1 || review.Rating>10 || review.HoursPlayed<1)
        return Results.BadRequest();

    else if(k==false) return Results.NotFound();
    int res = conn.Execute("INSERT INTO reviews (game_id, author, rating, comment, hours_played) VALUES(@game_id, @author, @rating, @comment, @hours_played)", review);
    if(res==0) return Results.BadRequest();


    return Results.Ok();

});



app.MapPut("/api/reviews/{id}", (Review review, int id) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    bool k = conn.ExecuteScalar<bool>("select exists(select 1 from games where id = @id)", new {id = review.GameId});

    bool k1 = conn.ExecuteScalar<bool>("select exists(select 1 from reviews where id = @id)", new {id});


    bool k2 = conn.ExecuteScalar<bool>(""" 
    SELECT EXISTS(
    SELECT 1 FROM reviews
    WHERE game_id = @game_id
    AND author = @author
    AND id != @id)
    """, new {game_id=review.GameId, author=review.Author, id});

    if(review.Rating<1 || review.Rating>10 || review.HoursPlayed<1)
        return Results.BadRequest();

    else if(k==false || k1==false) return Results.NotFound();

    if(k2==true) return Results.Conflict();

    int res = conn.Execute(""" 
    update reviews set game_id=@game_id, author=@author, rating=@rating,
    comment=@comment, hours_played=@hours_played where id=@id;
    """, new {game_id = review.GameId, author = review.Author, rating = review.Rating, comment = review.Comment, 
    hours_played = review.HoursPlayed, id});

    if(res==0) return Results.NotFound();

    return Results.Ok();

});


app.MapDelete("/api/reviews/{id}", (int id) =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    int res = conn.Execute("delete from reviews where id=@id", new {id});

    if(res==0) return Results.NotFound();

    return Results.Ok();
});


app.MapGet("/api/stats/top-games", () =>
{
    using NpgsqlConnection conn = new NpgsqlConnection(defaultConnectionString);
    conn.Open();

    List<ResponseRew> rews = conn.Query<ResponseRew>("""
    select g.id, g.title, g.genre, count(*) as reviewsCount, round(avg(r.rating), 1) as averageRating,
    sum(r.hours_played) as totalHoursPlayed
    from games as g
    join reviews as r on r.game_id=g.id
    group by g.id, g.title, g.genre;
    """).ToList();

    return Results.Ok(rews);
});

app.Run();
