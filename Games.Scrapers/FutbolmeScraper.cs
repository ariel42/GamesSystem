using Games.Common.Abstractions;
using Games.Common.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Games.WebScrapers
{
    public class FutbolmeScraper : IScraper
    {
        public Scrapers Scraper => Scrapers.Futbolme;
        public int FetchIntervalSeconds { get; private set; }

        private readonly string baseUrl;

        public FutbolmeScraper() //can use DI for HttpClient, app settings, logging, etc.
        {
            //can be taken from app settings:
            FetchIntervalSeconds = 7;
            baseUrl = "https://futbolme.com/";
            //etc.
        }

        public async Task<string> Fetch()
        {
            using var httpClient = new HttpClient();
            //can add headers, auth, etc. here if needed
            var rawData = await httpClient.GetStringAsync(baseUrl);
            return rawData;
        }

        public Task<IEnumerable<Game>> ParseGames(string rawData)
        {
            //mock implementation, should parse actual rawData
            var games = Enumerable.Range(0, Random.Shared.Next(5))
                .Select(_ => new Game
                {
                    Sport = Sports.Football,
                    Competition = Random.Shared.Next(2) == 0 ? "Premier League" : "Champions League",
                    HomeTeam = Random.Shared.Next(2) == 0 ? "Manchester City" : "Liverpool",
                    AwayTeam = Random.Shared.Next(2) == 0 ? "Chelsea" : "Arsenal",
                    StartTime = Random.Shared.Next(2) == 0 ? DateTime.UtcNow : DateTime.UtcNow.AddHours(2)
                });
            return Task.FromResult(games);
        }
    }
}
