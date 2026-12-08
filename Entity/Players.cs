

namespace Player_Db;

public class Game
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Genre { get; set; } = null!;
    public string Developer { get; set; } = null!;
    public int ReleaseYear { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedAt { get; set; }
}


public class Review
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public string Author { get; set; } = null!;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public int HoursPlayed { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ResponseRew
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Genre { get; set; } = null!;
    public int Rating { get; set; }
    public int HoursPlayed { get; set; }
}
