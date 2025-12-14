using Games.Common.Abstractions;
using Games.Common.Entities;
using Games.WebScrapers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Games.WebScrapers
{
    public class ScrapersFactory
    {
        public IScraper Build(Fetch fetch)
        {
            IScraper scraper = fetch.Scraper switch
            {
                Scrapers.Futbolme => new FutbolmeScraper(),
                Scrapers.LiveScores => new LiveScoresScraper(),
                Scrapers.SuperPlacar => new SuperPlacarScraper(),
                _ => throw new ArgumentException($"Invalid scraper ID: {fetch.Scraper}")
            };
            return scraper;
        }
    }
}
