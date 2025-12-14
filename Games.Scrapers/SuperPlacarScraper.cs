using Games.Common.Abstractions;
using Games.Common.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Games.WebScrapers
{
    public class SuperPlacarScraper : IScraper
    {
        public Scrapers Scraper => Scrapers.SuperPlacar;
        public int FetchIntervalSeconds { get; private set; }

        private readonly string baseUrl;

        public SuperPlacarScraper() //can use DI for HttpClient, app settings, logging, etc.
        {
            //can be taken from app settings:
            FetchIntervalSeconds = 12;
            baseUrl = "https://superplacar.com.br/";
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
                    Sport = Sports.Tennis,
                    Competition = Random.Shared.Next(2) == 0 ? "Australian Open" : "French Open",
                    HomeTeam = Random.Shared.Next(2) == 0 ? "Novak Djokovic" : "Rafael Nadal",
                    AwayTeam = Random.Shared.Next(2) == 0 ? "Roger Federer" : "Andy Murray",
                    StartTime = Random.Shared.Next(2) == 0 ? DateTime.UtcNow : DateTime.UtcNow.AddHours(2)
                });
            return Task.FromResult(games);
        }
    }
}
