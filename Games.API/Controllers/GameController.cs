using Games.Common.Entities;
using Games.Common.GamesDB;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GamesAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class GamesController : ControllerBase
    {
        private readonly ILogger<GamesController> _logger;
        
        public GamesController(ILogger<GamesController> logger) 
        {
            _logger = logger;
        }

        [HttpGet(Name = "Games")]
        public async Task<ActionResult<List<Game>>> GetGames(Sports? sport = null)
        {
            try
            {
                //TODO: in a real production project we will use Redis for caching, so the query will be against the cached table from Redis
                //The Redis cache is in the network, so few pods can share the same cache for maximum efficiency
                //The cache will be invalidated when a new game is added, see the relevant comment in the parsing project
                using var context = new GamesDbContext();
                var games = await context.Games
                    .Where(g => !sport.HasValue || g.Sport == sport.Value)
                    .Select(g => (Game)g)
                    .ToListAsync();
                return games;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error fetching games: {ex}");
                return StatusCode(500, "Failed to fetch games");
            }
        }
    }
}
