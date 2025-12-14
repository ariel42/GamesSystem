namespace Games.Common.Entities
{
    public class Game
    {
        public int Id { get; set; }
        public Sports Sport { get; set; }
        public required string Competition { get; set; }
        public required string HomeTeam { get; set; }
        public required string AwayTeam { get; set; }
        public DateTime StartTime { get; set; }
    }

    public enum Sports
    {
        Football,
        Basketball,
        Tennis,
        Baseball
    }
}
